using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TextReplacer
{
    public class MainForm : Form
    {
        private readonly TextBox txtDir = new TextBox();
        private readonly Button btnBrowse = new Button();
        private readonly CheckBox chkRecursive = new CheckBox();
        private readonly TextBox txtExts = new TextBox();
        private readonly TextBox txtFind = new TextBox();
        private readonly TextBox txtReplace = new TextBox();
        private readonly RadioButton rbLiteral = new RadioButton();
        private readonly RadioButton rbRegex = new RadioButton();
        private readonly CheckBox chkCase = new CheckBox();
        private readonly CheckBox chkBackup = new CheckBox();
        private readonly Button btnScan = new Button();
        private readonly Button btnExec = new Button();
        private readonly Button btnCancel = new Button();
        private readonly ListView lv = new ListView();
        private readonly Label lblSummary = new Label();

        private CancellationTokenSource cts;
        private volatile bool closed;
        private List<HitItem> scanResults;

        // 记录扫描时的条件，执行前校验条件未变
        private string scanFind;
        private bool scanUseRegex;
        private bool scanIgnoreCase;

        private class HitItem
        {
            public string Path;
            public int Hits;
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "文本批量替换";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(856, 520);
            MinimumSize = new Size(760, 460);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new Label { Text = "目录：", AutoSize = true, Location = new Point(12, 16) };
            txtDir.SetBounds(60, 13, 500, 23);
            btnBrowse.Text = "浏览...";
            btnBrowse.SetBounds(566, 12, 64, 25);
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { Description = "选择要处理的目录" })
                {
                    if (Directory.Exists(txtDir.Text)) fbd.SelectedPath = txtDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK) txtDir.Text = fbd.SelectedPath;
                }
            };
            chkRecursive.Text = "包含子目录";
            chkRecursive.SetBounds(638, 14, 120, 24);
            chkRecursive.Checked = true;

            var lblExts = new Label { Text = "扩展名（逗号分隔）：", AutoSize = true, Location = new Point(12, 47) };
            txtExts.SetBounds(140, 44, 460, 23);
            txtExts.Text = "txt,md,csv,json,xml,html,htm,js,css,cs,py,java";

            var lblFind = new Label { Text = "查找内容：", AutoSize = true, Location = new Point(12, 81) };
            txtFind.SetBounds(90, 78, 360, 23);
            var lblRepl = new Label { Text = "替换为：", AutoSize = true, Location = new Point(465, 81) };
            txtReplace.SetBounds(528, 78, 300, 23);

            rbLiteral.Text = "字面替换";
            rbLiteral.SetBounds(12, 108, 90, 24);
            rbLiteral.Checked = true;
            rbRegex.Text = "正则替换";
            rbRegex.SetBounds(105, 108, 90, 24);
            chkCase.Text = "区分大小写";
            chkCase.SetBounds(210, 108, 100, 24);
            chkCase.Checked = true;
            chkBackup.Text = "生成 .bak 备份";
            chkBackup.SetBounds(320, 108, 130, 24);
            chkBackup.Checked = true;

            btnScan.Text = "扫描预览";
            btnScan.SetBounds(470, 106, 110, 28);
            btnScan.Click += BtnScan_Click;
            btnExec.Text = "执行替换";
            btnExec.SetBounds(590, 106, 110, 28);
            btnExec.Enabled = false;
            btnExec.Click += BtnExec_Click;
            btnCancel.Text = "取消";
            btnCancel.SetBounds(710, 106, 70, 28);
            btnCancel.Enabled = false;
            btnCancel.Click += (s, e) => { try { cts?.Cancel(); } catch (ObjectDisposedException) { } };

            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.GridLines = true;
            lv.HideSelection = false;
            lv.Columns.Add("文件", 420);
            lv.Columns.Add("命中次数", 90);
            lv.Columns.Add("状态", 300);
            lv.SetBounds(12, 142, 832, 330);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            lblSummary.AutoSize = true;
            lblSummary.SetBounds(12, 482, 820, 18);
            lblSummary.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblSummary.Text = "请选择目录，先扫描预览再执行替换";

            Controls.AddRange(new Control[]
            {
                lblDir, txtDir, btnBrowse, chkRecursive, lblExts, txtExts,
                lblFind, txtFind, lblRepl, txtReplace,
                rbLiteral, rbRegex, chkCase, chkBackup,
                btnScan, btnExec, btnCancel, lv, lblSummary
            });

            FormClosing += (s, e) => { closed = true; try { cts?.Cancel(); } catch (ObjectDisposedException) { } };
        }

        private static void Collect(string dir, bool recursive, HashSet<string> exts, List<string> acc)
        {
            string[] files = new string[0], subs = new string[0];
            try { files = Directory.GetFiles(dir); }
            catch (UnauthorizedAccessException) { return; }
            catch (IOException) { return; }
            foreach (var p in files)
                if (exts.Count == 0 || exts.Contains(Path.GetExtension(p)))
                    acc.Add(p);
            if (recursive)
            {
                try { subs = Directory.GetDirectories(dir); }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
                foreach (var sub in subs)
                    Collect(sub, true, exts, acc);
            }
        }

        private static HashSet<string> ParseExts(string text)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text)) return set;
            foreach (var part in text.Split(new[] { ',', '，', ';', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var e = part.Trim().TrimStart('*').TrimStart('.').Trim();
                if (e.Length > 0) set.Add("." + e);
            }
            return set;
        }

        // 读取文本并检测编码：仅支持 UTF-8/UTF-16；无 BOM 时严格按 UTF-8 解码，失败视为非文本
        private static bool TryLoadText(string path, out string text, out Encoding writeEnc, out string desc, out string error)
        {
            text = null;
            writeEnc = null;
            desc = "";
            error = null;
            byte[] bytes;
            try { bytes = File.ReadAllBytes(path); }
            catch (Exception ex) { error = "无法读取：" + ex.Message; return false; }
            int bom = 0;
            Encoding readEnc;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                bom = 3; desc = "UTF-8 BOM";
                readEnc = new UTF8Encoding(false, true);
                writeEnc = new UTF8Encoding(true);
            }
            else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                bom = 2; desc = "UTF-16 LE";
                readEnc = new UnicodeEncoding(false, false, true);
                writeEnc = new UnicodeEncoding(false, true);
            }
            else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                bom = 2; desc = "UTF-16 BE";
                readEnc = new UnicodeEncoding(true, false, true);
                writeEnc = new UnicodeEncoding(true, true);
            }
            else
            {
                desc = "UTF-8";
                readEnc = new UTF8Encoding(false, true);
                writeEnc = new UTF8Encoding(false);
            }
            try
            {
                text = readEnc.GetString(bytes, bom, bytes.Length - bom);
                return true;
            }
            catch (DecoderFallbackException)
            {
                error = "非 UTF-8 编码（已跳过）";
                return false;
            }
            catch (Exception)
            {
                error = "解码失败（已跳过）";
                return false;
            }
        }

        private static int CountLiteral(string text, string find, bool ignoreCase)
        {
            int count = 0, idx = 0;
            var cmp = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            while ((idx = text.IndexOf(find, idx, cmp)) >= 0)
            {
                count++;
                idx += find.Length;
            }
            return count;
        }

        private static string ReplaceLiteral(string text, string find, string repl, bool ignoreCase)
        {
            var sb = new StringBuilder(text.Length);
            int idx = 0;
            var cmp = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            while (true)
            {
                int pos = text.IndexOf(find, idx, cmp);
                if (pos < 0)
                {
                    sb.Append(text, idx, text.Length - idx);
                    break;
                }
                sb.Append(text, idx, pos - idx);
                sb.Append(repl);
                idx = pos + find.Length;
            }
            return sb.ToString();
        }

        private static int CountMatches(string text, string find, bool useRegex, bool ignoreCase)
        {
            if (find.Length == 0) return 0;
            if (useRegex)
            {
                try
                {
                    return Regex.Matches(text, find, ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None).Count;
                }
                catch
                {
                    return 0;
                }
            }
            return CountLiteral(text, find, ignoreCase);
        }

        private void Ui(Action a)
        {
            if (closed || IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void SetButtons(bool idle)
        {
            Ui(() =>
            {
                btnScan.Enabled = idle;
                btnCancel.Enabled = !idle;
            });
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            string dir = txtDir.Text.Trim();
            if (dir.Length == 0 || !Directory.Exists(dir))
            {
                MessageBox.Show("目录不存在或不可访问：" + dir, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string find = txtFind.Text;
            if (find.Length == 0)
            {
                MessageBox.Show("请输入查找内容。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (rbRegex.Checked)
            {
                try { new Regex(find); }
                catch (ArgumentException ex)
                {
                    MessageBox.Show("正则表达式无效：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            var exts = ParseExts(txtExts.Text);
            if (exts.Count == 0)
            {
                MessageBox.Show("请填写要处理的扩展名列表。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var files = new List<string>();
            Collect(dir, chkRecursive.Checked, exts, files);
            files.Sort(StringComparer.CurrentCulture);

            lv.Items.Clear();
            btnExec.Enabled = false;
            SetButtons(false);
            lblSummary.Text = "正在扫描 0/" + files.Count + "……";

            cts = new CancellationTokenSource();
            var token = cts.Token;
            bool ignoreCase = !chkCase.Checked;
            bool useRegex = rbRegex.Checked;
            scanFind = find;
            scanUseRegex = useRegex;
            scanIgnoreCase = ignoreCase;
            var results = new List<HitItem>();

            Task.Run(() =>
            {
                try
                {
                    int i = 0, skippedEnc = 0;
                    foreach (var f in files)
                    {
                        token.ThrowIfCancellationRequested();
                        i++;
                        if (i % 15 == 0 || i == files.Count)
                            Ui(() => lblSummary.Text = "正在扫描 " + i + "/" + files.Count + "……");
                        string text, desc, err;
                        Encoding enc;
                        if (!TryLoadText(f, out text, out enc, out desc, out err)) { skippedEnc++; continue; }
                        int hits = CountMatches(text, find, useRegex, ignoreCase);
                        if (hits > 0) results.Add(new HitItem { Path = f, Hits = hits });
                    }
                    token.ThrowIfCancellationRequested();
                    Ui(() =>
                    {
                        foreach (var r in results)
                        {
                            var row = new ListViewItem(new[] { r.Path, r.Hits.ToString(), "等待替换" });
                            row.Tag = r;
                            lv.Items.Add(row);
                        }
                        scanResults = results;
                        lblSummary.Text = "扫描完成：命中文件 " + results.Count + " 个，共 " +
                                          results.Sum(r => r.Hits) + " 处" +
                                          (skippedEnc > 0 ? "（" + skippedEnc + " 个非 UTF-8/UTF-16 文件已跳过）" : "");
                        btnScan.Enabled = true;
                        btnExec.Enabled = results.Count > 0;
                        btnCancel.Enabled = false;
                    });
                }
                catch (OperationCanceledException)
                {
                    Ui(() => lblSummary.Text = "扫描已取消");
                    SetButtons(true);
                }
                catch (Exception ex)
                {
                    Ui(() => lblSummary.Text = "扫描失败：" + ex.Message);
                    SetButtons(true);
                }
            });
        }

        private void BtnExec_Click(object sender, EventArgs e)
        {
            if (scanResults == null || scanResults.Count == 0)
            {
                MessageBox.Show("请先“扫描预览”，确认命中后再执行替换。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool ignoreCase = !chkCase.Checked;
            bool useRegex = rbRegex.Checked;
            if (txtFind.Text != scanFind || useRegex != scanUseRegex || ignoreCase != scanIgnoreCase)
            {
                MessageBox.Show("查找条件已变化，请重新扫描预览后再执行。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            long hits = scanResults.Sum(r => r.Hits);
            string confirm = "将在 " + scanResults.Count + " 个文件中替换共约 " + hits + " 处"
                             + (chkBackup.Checked ? "（每个文件先写入 .bak 备份）" : "（未开启备份！）")
                             + "。\r\n\r\n确定执行吗？";
            if (MessageBox.Show(confirm, "确认执行替换", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            btnExec.Enabled = false;
            SetButtons(false);
            string find = txtFind.Text, repl = txtReplace.Text;
            bool backup = chkBackup.Checked;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            var list = scanResults.ToList();

            Task.Run(() =>
            {
                int okFiles = 0, failFiles = 0, totalHits = 0;
                var errs = new StringBuilder();
                foreach (var r in list)
                {
                    if (token.IsCancellationRequested || closed) break;
                    try
                    {
                        string text, desc, err;
                        Encoding enc;
                        if (!TryLoadText(r.Path, out text, out enc, out desc, out err))
                            throw new Exception(err);
                        int n;
                        string replaced;
                        if (useRegex)
                        {
                            var re = new Regex(find, ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
                            n = re.Matches(text).Count;
                            replaced = re.Replace(text, repl);
                        }
                        else
                        {
                            n = CountLiteral(text, find, ignoreCase);
                            replaced = ReplaceLiteral(text, find, repl, ignoreCase);
                        }
                        if (n == 0)
                        {
                            SetRowStatus(r, "文件已变化，无命中（跳过）");
                            continue;
                        }
                        if (backup)
                            File.Copy(r.Path, r.Path + ".bak", true); // 覆盖旧备份
                        File.WriteAllText(r.Path, replaced, enc);
                        okFiles++;
                        totalHits += n;
                        SetRowStatus(r, "已替换 " + n + " 处（" + desc + "）");
                    }
                    catch (Exception ex)
                    {
                        failFiles++;
                        if (errs.Length < 3000) errs.AppendLine(Path.GetFileName(r.Path) + "：" + ex.Message);
                        SetRowStatus(r, "失败：" + ex.Message);
                    }
                }
                bool cancelled = token.IsCancellationRequested;
                Ui(() =>
                {
                    lblSummary.Text = "替换完成：成功 " + okFiles + " 个文件 / 共 " + totalHits + " 处 / 失败 " + failFiles + " 个"
                                      + (cancelled ? "（已取消）" : "");
                    btnScan.Enabled = true;
                    btnExec.Enabled = true;
                    btnCancel.Enabled = false;
                    if (failFiles > 0)
                        MessageBox.Show("以下 " + failFiles + " 个文件替换失败：\r\n" + errs, "执行结果",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                });
            });
        }

        private void SetRowStatus(HitItem r, string status)
        {
            Ui(() =>
            {
                foreach (ListViewItem row in lv.Items)
                {
                    if (ReferenceEquals(row.Tag, r))
                    {
                        row.SubItems[2].Text = status;
                        return;
                    }
                }
            });
        }
    }
}
