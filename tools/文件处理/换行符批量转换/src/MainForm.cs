using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LineEndingConverter
{
    // 单个文件的扫描/转换结果
    public class FileEntry
    {
        public string FullPath, RelPath;
        public string Style = "", Status = "";
        public long Changes;
    }

    public class MainForm : Form
    {
        TextBox txtDir, txtExts;
        CheckBox chkRecursive, chkBackup;
        RadioButton rbCrlf, rbLf, rbCr;
        Button btnBrowse, btnScan, btnRun, btnCancel;
        ListView list;
        ProgressBar progress;
        Label lblStatus;
        CancellationTokenSource cts;
        List<FileEntry> scanned;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "换行符批量转换";
            MinimumSize = new Size(860, 620);
            Size = new Size(900, 640);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new Label { Text = "目录：", Location = new Point(12, 14), AutoSize = true };
            txtDir = new TextBox { Location = new Point(56, 10), Width = 620 };
            btnBrowse = new Button { Text = "浏览…", Location = new Point(682, 8), Size = new Size(64, 25) };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog { Description = "选择要处理的目录" })
                    if (dlg.ShowDialog() == DialogResult.OK) txtDir.Text = dlg.SelectedPath;
            };
            chkRecursive = new CheckBox { Text = "递归子目录", Checked = true, AutoSize = true, Location = new Point(756, 10) };

            var lblExts = new Label { Text = "扩展名（分号分隔）：", Location = new Point(12, 44), AutoSize = true };
            txtExts = new TextBox { Text = "txt;md;csv;json;xml;html;js;css;cs;py;java;sql;sh;bat", Location = new Point(140, 40), Width = 520 };
            chkBackup = new CheckBox { Text = "转换前备份（生成 .bak）", Checked = true, AutoSize = true, Location = new Point(672, 42) };

            var grp = new GroupBox { Text = "目标换行符", Location = new Point(12, 70), Size = new Size(400, 40) };
            rbCrlf = new RadioButton { Text = "CRLF (\\r\\n，Windows)", Checked = true, AutoSize = true, Location = new Point(12, 15) };
            rbLf = new RadioButton { Text = "LF (\\n，Unix)", AutoSize = true, Location = new Point(160, 15) };
            rbCr = new RadioButton { Text = "CR (\\r，旧Mac)", AutoSize = true, Location = new Point(260, 15) };
            grp.Controls.AddRange(new Control[] { rbCrlf, rbLf, rbCr });

            btnScan = new Button { Text = "扫描预览", Location = new Point(430, 76), Size = new Size(90, 28) };
            btnRun = new Button { Text = "执行转换", Location = new Point(530, 76), Size = new Size(90, 28), Enabled = false };
            btnCancel = new Button { Text = "取消", Location = new Point(630, 76), Size = new Size(60, 28), Enabled = false };
            btnScan.Click += (s, e) => Scan();
            btnRun.Click += (s, e) => Run();
            btnCancel.Click += (s, e) => cts?.Cancel();

            list = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, Location = new Point(12, 112), Size = new Size(860, 420), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            list.Columns.Add("文件（相对路径）", 420);
            list.Columns.Add("当前换行符", 100);
            list.Columns.Add("将变更行数", 100);
            list.Columns.Add("状态", 200);

            progress = new ProgressBar { Location = new Point(12, 546), Size = new Size(600, 18), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            lblStatus = new Label { Text = "就绪。请先「扫描预览」再「执行转换」", Location = new Point(12, 576), AutoSize = true, Anchor = AnchorStyles.Bottom | AnchorStyles.Left, ForeColor = Color.DimGray };

            Controls.AddRange(new Control[] { lblDir, txtDir, btnBrowse, chkRecursive, lblExts, txtExts, chkBackup, grp, btnScan, btnRun, btnCancel, list, progress, lblStatus });
        }

        string TargetStyle()
        {
            return rbCrlf.Checked ? "CRLF" : rbLf.Checked ? "LF" : "CR";
        }

        string TargetEnding()
        {
            return rbCrlf.Checked ? "\r\n" : rbLf.Checked ? "\n" : "\r";
        }

        async void Scan()
        {
            var files = GetFilteredFiles();
            if (files == null) return;
            btnScan.Enabled = false; btnRun.Enabled = false;
            scanned = new List<FileEntry>();
            lblStatus.Text = "扫描中… 0/" + files.Count;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            int done = 0;
            try
            {
                await Task.Run(() =>
                {
                    foreach (var f in files)
                    {
                        token.ThrowIfCancellationRequested();
                        var e = new FileEntry { FullPath = f, RelPath = MakeRel(f) };
                        Analyze(f, e);
                        lock (scanned) scanned.Add(e);
                        done++;
                        if (done % 20 == 0 || done == files.Count)
                        {
                            int d = done, total = files.Count;
                            BeginInvoke((Action)(() => lblStatus.Text = "扫描中… " + d + "/" + total));
                        }
                    }
                }, token);
                ShowEntries();
                int conv = scanned.Count(x => x.Status == "待转换");
                int ok = scanned.Count(x => x.Status == "已符合目标");
                int bin = scanned.Count(x => x.Status == "二进制，跳过");
                btnRun.Enabled = conv > 0;
                lblStatus.Text = "扫描完成：待转换 " + conv + "，已符合 " + ok + "，二进制跳过 " + bin + "，其他 " + (scanned.Count - conv - ok - bin);
            }
            catch (OperationCanceledException) { lblStatus.Text = "已取消"; }
            catch (Exception ex) { MessageBox.Show("扫描失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { btnScan.Enabled = true; btnCancel.Enabled = false; cts.Dispose(); cts = null; }
        }

        List<string> GetFilteredFiles()
        {
            string dir = txtDir.Text.Trim();
            if (dir.Length == 0 || !Directory.Exists(dir)) { MessageBox.Show("请选择有效目录", "提示"); return null; }
            var exts = txtExts.Text.Split(new[] { ';', '；', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().TrimStart('.').ToLowerInvariant()).Where(x => x.Length > 0).ToHashSet();
            if (exts.Count == 0) { MessageBox.Show("扩展名过滤为空", "提示"); return null; }
            try
            {
                var option = chkRecursive.Checked ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                return Directory.EnumerateFiles(dir, "*.*", option)
                    .Where(f => { var ext = Path.GetExtension(f); return ext.Length > 1 && exts.Contains(ext.Substring(1).ToLowerInvariant()); })
                    .OrderBy(f => f).ToList();
            }
            catch (Exception ex) { MessageBox.Show("枚举失败：" + ex.Message, "错误"); return null; }
        }

        string MakeRel(string f)
        {
            string dir = txtDir.Text.Trim().TrimEnd('\\', '/') + "\\";
            return f.StartsWith(dir) ? f.Substring(dir.Length) : f;
        }

        // 分析当前换行符构成与需变更行数；二进制（前 8KB 含 \0）直接标记跳过
        void Analyze(string path, FileEntry e)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var head = new byte[8192];
                    int hn = fs.Read(head, 0, head.Length);
                    for (int i = 0; i < hn; i++)
                        if (head[i] == 0) { e.Status = "二进制，跳过"; return; }
                    fs.Seek(0, SeekOrigin.Begin);
                    long crlf = 0, lf = 0, cr = 0;
                    // 单次遍历统计三种结束符（跨块边界用 lastCr 状态衔接）
                    var buf = new byte[1024 * 64];
                    int n; bool lastCr = false;
                    while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            byte c = buf[i];
                            if (c == 13) lastCr = true;
                            else if (c == 10) { if (lastCr) crlf++; else lf++; lastCr = false; }
                            else { if (lastCr) cr++; lastCr = false; }
                        }
                    }
                    if (lastCr) cr++;
                    e.Changes = ComputeChanges(crlf, lf, cr);
                    e.Style = crlf > 0 && lf == 0 && cr == 0 ? "CRLF" : lf > 0 && crlf == 0 && cr == 0 ? "LF" :
                              cr > 0 && crlf == 0 && lf == 0 ? "CR" : "混合";
                    if (e.Changes == 0) e.Status = "已符合目标";
                    else e.Status = "待转换";
                }
            }
            catch (Exception ex) { e.Status = "读取失败：" + ex.Message; }
        }

        long ComputeChanges(long crlf, long lf, long cr)
        {
            string t = TargetStyle();
            if (t == "CRLF") return lf + cr;
            if (t == "LF") return crlf + cr;
            return crlf + lf;
        }

        void ShowEntries()
        {
            list.Items.Clear();
            foreach (var e in scanned)
            {
                var item = new ListViewItem(new[] { e.RelPath, e.Style, e.Changes.ToString(), e.Status });
                if (e.Status == "待转换") item.ForeColor = Color.Black;
                else if (e.Status == "已符合目标") item.ForeColor = Color.Gray;
                else item.ForeColor = Color.Firebrick;
                list.Items.Add(item);
            }
        }

        async void Run()
        {
            if (scanned == null || scanned.Count(x => x.Status == "待转换") == 0) { MessageBox.Show("没有待转换文件，请先扫描预览", "提示"); return; }
            int conv = scanned.Count(x => x.Status == "待转换");
            string msg = "将转换 " + conv + " 个文件为 " + TargetStyle() + " 换行符。" +
                (chkBackup.Checked ? "\n每个文件会先备份为 .bak。" : "\n注意：未开启备份，转换不可撤销！") + "\n是否继续？";
            if (MessageBox.Show(msg, "确认转换", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            btnRun.Enabled = false; btnScan.Enabled = false; btnCancel.Enabled = true;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            int done = 0, converted = 0, skipped = 0;
            var failed = new List<string>();
            progress.Value = 0;
            progress.Maximum = scanned.Count;
            try
            {
                await Task.Run(() =>
                {
                    foreach (var e in scanned)
                    {
                        token.ThrowIfCancellationRequested();
                        if (e.Status != "待转换") { skipped++; continue; }
                        try
                        {
                            ConvertFile(e.FullPath, TargetEnding());
                            lock (failed) converted++;
                            e.Status = "已转换";
                        }
                        catch (Exception ex)
                        {
                            lock (failed) failed.Add(e.RelPath + "：" + ex.Message);
                            e.Status = "失败";
                        }
                        done++;
                        int d = done;
                        BeginInvoke((Action)(() => { progress.Value = Math.Min(d, progress.Maximum); }));
                    }
                }, token);
                ShowEntries();
                string report = "转换完成：成功 " + converted + " / 跳过 " + skipped + " / 失败 " + failed.Count;
                if (failed.Count > 0) report += "\n\n失败明细：\n" + string.Join("\n", failed.Take(20)) + (failed.Count > 20 ? "\n…" : "");
                MessageBox.Show(report, "报告", MessageBoxButtons.OK, failed.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                lblStatus.Text = "转换 N=" + converted + " / 跳过 M=" + skipped + " / 失败 " + failed.Count;
            }
            catch (OperationCanceledException) { lblStatus.Text = "已取消（已处理 " + done + " 个）"; ShowEntries(); }
            catch (Exception ex) { MessageBox.Show("转换失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { btnRun.Enabled = true; btnScan.Enabled = true; btnCancel.Enabled = false; cts.Dispose(); cts = null; }
        }

        // 文本读取→统一换行符→按原编码/BOM 写回
        void ConvertFile(string path, string ending)
        {
            var info = new FileInfo(path);
            if (info.Length > 200L * 1024 * 1024) throw new IOException("文件超过 200MB，已跳过");
            Encoding enc;
            string text;
            using (var reader = new StreamReader(path, new UTF8Encoding(false, true), true))
            {
                enc = reader.CurrentEncoding;
                text = reader.ReadToEnd();
            }
            var outEnc = new UTF8Encoding(false) as Encoding;
            // StreamWriter 按检测到的编码写回，保持 BOM 状态
            bool bom = info.Length >= 3 && HasBom(path, enc);
            Encoding writeEnc = enc;
            if (enc is UTF8Encoding) writeEnc = bom ? new UTF8Encoding(true) : new UTF8Encoding(false);

            if (chkBackup.Checked)
            {
                string bak = path + ".bak";
                try { info.CopyTo(bak, true); }
                catch (Exception ex) { throw new IOException("备份失败：" + ex.Message); }
            }

            var sb = new StringBuilder(text.Length + text.Length / 4);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                    sb.Append(ending);
                }
                else if (c == '\n') sb.Append(ending);
                else sb.Append(c);
            }
            string convertedText = sb.ToString();
            if (convertedText == text) return; // 内容未变不重写
            File.WriteAllText(path, convertedText, writeEnc);
        }

        static bool HasBom(string path, Encoding enc)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var bom = enc.GetPreamble();
                    if (bom.Length == 0) return false;
                    var head = new byte[bom.Length];
                    int n = fs.Read(head, 0, head.Length);
                    if (n != bom.Length) return false;
                    for (int i = 0; i < bom.Length; i++)
                        if (head[i] != bom[i]) return false;
                    return true;
                }
            }
            catch { return false; }
        }
    }
}
