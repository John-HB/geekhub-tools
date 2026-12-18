using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DuplicateFinder
{
    public class MainForm : Form
    {
        private readonly TextBox txtDir = new TextBox();
        private readonly Button btnBrowse = new Button();
        private readonly CheckBox chkRecursive = new CheckBox();
        private readonly TextBox txtExt = new TextBox();
        private readonly Button btnScan = new Button();
        private readonly Button btnCancel = new Button();
        private readonly ListView lv = new ListView();
        private readonly Button btnKeepEarliest = new Button();
        private readonly RadioButton rbRecycle = new RadioButton();
        private readonly RadioButton rbDirect = new RadioButton();
        private readonly Button btnDelete = new Button();
        private readonly Label lblSummary = new Label();

        private CancellationTokenSource cts;
        private volatile bool closed;

        private class FileEntry
        {
            public string Path;
            public long Size;
            public DateTime Created;
            public string Fast;
            public string Md5;
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "重复文件查找";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(856, 500);
            MinimumSize = new Size(760, 440);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new Label { Text = "目录：", AutoSize = true, Location = new Point(12, 16) };
            txtDir.SetBounds(60, 13, 520, 23);
            btnBrowse.Text = "浏览...";
            btnBrowse.SetBounds(586, 12, 66, 25);
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { Description = "选择要查找重复文件的目录" })
                {
                    if (Directory.Exists(txtDir.Text)) fbd.SelectedPath = txtDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK) txtDir.Text = fbd.SelectedPath;
                }
            };
            chkRecursive.Text = "包含子目录";
            chkRecursive.SetBounds(660, 14, 120, 24);
            chkRecursive.Checked = true;

            var lblExt = new Label { Text = "扩展名过滤（如 .jpg, .png，留空=全部）：", AutoSize = true, Location = new Point(12, 47) };
            txtExt.SetBounds(250, 44, 300, 23);
            btnScan.Text = "开始扫描";
            btnScan.SetBounds(570, 43, 100, 27);
            btnScan.Click += BtnScan_Click;
            btnCancel.Text = "取消";
            btnCancel.SetBounds(680, 43, 70, 27);
            btnCancel.Enabled = false;
            btnCancel.Click += (s, e) => { try { cts?.Cancel(); } catch (ObjectDisposedException) { } };

            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.GridLines = true;
            lv.HideSelection = false;
            lv.CheckBoxes = true;
            lv.Columns.Add("文件路径", 360);
            lv.Columns.Add("大小", 100);
            lv.Columns.Add("创建时间", 130);
            lv.Columns.Add("MD5", 150);
            lv.SetBounds(12, 78, 832, 320);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            btnKeepEarliest.Text = "保留每组最早创建的文件、选中其余";
            btnKeepEarliest.SetBounds(12, 408, 260, 28);
            btnKeepEarliest.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnKeepEarliest.Enabled = false;
            btnKeepEarliest.Click += BtnKeepEarliest_Click;

            var lblWay = new Label { Text = "删除方式：", AutoSize = true, Location = new Point(284, 414) };
            lblWay.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            rbRecycle.Text = "移入回收站";
            rbRecycle.SetBounds(360, 412, 110, 24);
            rbRecycle.Checked = true;
            rbRecycle.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            rbDirect.Text = "直接删除";
            rbDirect.SetBounds(474, 412, 90, 24);
            rbDirect.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnDelete.Text = "删除选中项";
            btnDelete.SetBounds(580, 408, 120, 28);
            btnDelete.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnDelete.Enabled = false;
            btnDelete.Click += BtnDelete_Click;

            lblSummary.AutoSize = true;
            lblSummary.SetBounds(12, 446, 820, 18);
            lblSummary.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblSummary.Text = "请选择目录并开始扫描";

            Controls.AddRange(new Control[]
            {
                lblDir, txtDir, btnBrowse, chkRecursive, lblExt, txtExt, btnScan, btnCancel,
                lv, btnKeepEarliest, lblWay, rbRecycle, rbDirect, btnDelete, lblSummary
            });

            FormClosing += (s, e) => { closed = true; try { cts?.Cancel(); } catch (ObjectDisposedException) { } };
        }

        private static void Collect(string dir, bool recursive, HashSet<string> exts, List<FileEntry> acc, CancellationToken token)
        {
            string[] files = new string[0], subs = new string[0];
            try { files = Directory.GetFiles(dir); }
            catch (UnauthorizedAccessException) { return; }
            catch (IOException) { return; }
            foreach (var p in files)
            {
                if (exts.Count > 0 && !exts.Contains(Path.GetExtension(p))) continue;
                var fi = new FileInfo(p);
                DateTime created;
                try { created = fi.CreationTime; }
                catch { created = DateTime.MinValue; }
                long len;
                try { len = fi.Length; }
                catch { continue; }
                acc.Add(new FileEntry { Path = p, Size = len, Created = created });
            }
            if (recursive)
            {
                try { subs = Directory.GetDirectories(dir); }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
                foreach (var sub in subs)
                {
                    token.ThrowIfCancellationRequested();
                    Collect(sub, true, exts, acc, token);
                }
            }
        }

        private static string FastHash(string path)
        {
            // 只读前 64KB 做快速哈希，用于快速筛掉明显不同的文件
            try
            {
                using (var md5 = MD5.Create())
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024))
                {
                    var buf = new byte[64 * 1024];
                    int n = fs.Read(buf, 0, buf.Length);
                    md5.TransformFinalBlock(buf, 0, n);
                    return Hex(md5.Hash);
                }
            }
            catch
            {
                return null;
            }
        }

        private static string FullMd5(string path, CancellationToken token)
        {
            try
            {
                using (var md5 = MD5.Create())
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024))
                {
                    var buf = new byte[1024 * 1024];
                    int n;
                    while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                    {
                        token.ThrowIfCancellationRequested();
                        md5.TransformBlock(buf, 0, n, buf, 0);
                    }
                    md5.TransformFinalBlock(buf, 0, 0);
                    return Hex(md5.Hash);
                }
            }
            catch
            {
                return null;
            }
        }

        private static string Hex(byte[] hash)
        {
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        private static HashSet<string> ParseExts(string text)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text)) return set;
            foreach (var part in text.Split(new[] { ',', ';', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var e = part.Trim().TrimStart('*').TrimStart('.').Trim();
                if (e.Length > 0) set.Add("." + e);
            }
            return set;
        }

        private static string FormatSize(long b)
        {
            if (b < 1024) return b + " B";
            if (b < 1024 * 1024) return (b / 1024.0).ToString("0.#") + " KB";
            if (b < 1024L * 1024 * 1024) return (b / 1024.0 / 1024).ToString("0.##") + " MB";
            return (b / 1024.0 / 1024 / 1024).ToString("0.##") + " GB";
        }

        private void Ui(Action a)
        {
            if (closed || IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void SetSummary(string text)
        {
            Ui(() => lblSummary.Text = text);
        }

        private void SetButtons(bool enabled)
        {
            Ui(() =>
            {
                btnScan.Enabled = enabled;
                btnCancel.Enabled = !enabled;
                btnKeepEarliest.Enabled = enabled && lv.Groups.Count > 0;
                btnDelete.Enabled = enabled && lv.Groups.Count > 0;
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
            lv.Items.Clear();
            lv.Groups.Clear();
            SetButtons(false);
            lblSummary.Text = "正在扫描……";
            cts = new CancellationTokenSource();
            var token = cts.Token;
            bool recursive = chkRecursive.Checked;
            var exts = ParseExts(txtExt.Text);

            Task.Run(() =>
            {
                try
                {
                    // 第一级：收集文件
                    SetSummary("正在收集文件……");
                    var all = new List<FileEntry>();
                    Collect(dir, recursive, exts, all, token);
                    token.ThrowIfCancellationRequested();

                    // 第二级：按大小分组，组内 >= 2 才继续
                    SetSummary("已收集 " + all.Count + " 个文件，正在按大小分组……");
                    var sizeGroup = all.GroupBy(f => f.Size)
                        .Where(g => g.Count() >= 2)
                        .SelectMany(g => g)
                        .ToList();

                    // 第三级：前 64KB 快速哈希
                    var fastMap = new Dictionary<string, List<FileEntry>>();
                    int i = 0, unreadable = 0;
                    foreach (var f in sizeGroup)
                    {
                        token.ThrowIfCancellationRequested();
                        f.Fast = FastHash(f.Path);
                        i++;
                        if (i % 10 == 0 || i == sizeGroup.Count)
                            SetSummary("快速哈希进度 " + i + "/" + sizeGroup.Count);
                        if (f.Fast == null) { unreadable++; continue; }
                        string key = f.Size + "|" + f.Fast;
                        List<FileEntry> list;
                        if (!fastMap.TryGetValue(key, out list)) { list = new List<FileEntry>(); fastMap[key] = list; }
                        list.Add(f);
                    }
                    var fastGroup = fastMap.Values.Where(g => g.Count >= 2).SelectMany(g => g).ToList();

                    // 第四级：整文件 MD5
                    var fullMap = new Dictionary<string, List<FileEntry>>();
                    int j = 0;
                    foreach (var f in fastGroup)
                    {
                        token.ThrowIfCancellationRequested();
                        f.Md5 = FullMd5(f.Path, token);
                        j++;
                        if (j % 5 == 0 || j == fastGroup.Count)
                            SetSummary("MD5 计算进度 " + j + "/" + fastGroup.Count);
                        if (f.Md5 == null) { unreadable++; continue; }
                        string key = f.Size + "|" + f.Md5;
                        List<FileEntry> list;
                        if (!fullMap.TryGetValue(key, out list)) { list = new List<FileEntry>(); fullMap[key] = list; }
                        list.Add(f);
                    }
                    var dupGroups = fullMap.Values.Where(g => g.Count >= 2)
                        .ToList();
                    foreach (var g in dupGroups)
                        g.Sort((a, b) =>
                        {
                            int c = a.Created.CompareTo(b.Created);
                            return c != 0 ? c : StringComparer.CurrentCulture.Compare(a.Path, b.Path);
                        });
                    token.ThrowIfCancellationRequested();

                    Ui(() => Populate(dupGroups, unreadable));
                }
                catch (OperationCanceledException)
                {
                    SetSummary("扫描已取消。");
                    SetButtons(true);
                }
                catch (Exception ex)
                {
                    SetSummary("扫描失败：" + ex.Message);
                    SetButtons(true);
                    Ui(() => MessageBox.Show("扫描失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning));
                }
            });
        }

        private void Populate(List<List<FileEntry>> dupGroups, int unreadable)
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            lv.Groups.Clear();
            int n = 0;
            foreach (var g in dupGroups)
            {
                n++;
                long size = g[0].Size;
                var group = new ListViewGroup("组 " + n + "：" + g.Count + " 份 × " + FormatSize(size) +
                                              "（保留一份可释放 " + FormatSize(size * (g.Count - 1)) + "）");
                lv.Groups.Add(group);
                foreach (var f in g)
                {
                    var row = new ListViewItem(new[]
                    {
                        f.Path,
                        FormatSize(f.Size),
                        f.Created.ToString("yyyy-MM-dd HH:mm:ss"),
                        f.Md5.Length <= 16 ? f.Md5 : f.Md5.Substring(0, 16) + "…"
                    });
                    row.Tag = f;
                    row.Group = group;
                    lv.Items.Add(row);
                }
            }
            lv.EndUpdate();
            long free = dupGroups.Sum(g => g[0].Size * (g.Count - 1));
            lblSummary.Text = "发现 " + dupGroups.Count + " 组重复，共 " +
                              dupGroups.Sum(g => g.Count) + " 个文件；每组保留一份可释放 " + FormatSize(free) +
                              (unreadable > 0 ? "；有 " + unreadable + " 个文件无法读取已跳过" : "");
            SetButtons(true);
        }

        private void BtnKeepEarliest_Click(object sender, EventArgs e)
        {
            foreach (ListViewGroup g in lv.Groups)
            {
                var rows = g.Items.OfType<ListViewItem>().ToList();
                if (rows.Count < 2) continue;
                ListViewItem keep = null;
                DateTime best = DateTime.MaxValue;
                foreach (var r in rows)
                {
                    var f = (FileEntry)r.Tag;
                    if (f.Created < best) { best = f.Created; keep = r; }
                }
                foreach (var r in rows) r.Checked = r != keep;
            }
            lblSummary.Text = "已自动勾选每组除最早创建外的其余文件，请核对后点击“删除选中项”。";
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var rows = lv.Items.OfType<ListViewItem>().Where(r => r.Checked).ToList();
            if (rows.Count == 0)
            {
                MessageBox.Show("请先勾选要删除的文件（可用“保留每组最早创建的文件”快速勾选）。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool recycle = rbRecycle.Checked;
            long total = rows.Sum(r => ((FileEntry)r.Tag).Size);
            string msg = "将" + (recycle ? "移入回收站" : "直接删除") + " " + rows.Count + " 个文件，共 " + FormatSize(total) + "。"
                         + (recycle ? "" : "\r\n\r\n【警告：直接删除不经过回收站，不可恢复！】")
                         + "\r\n\r\n确定继续吗？";
            if (MessageBox.Show(msg, "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            int ok = 0, failed = 0;
            var errs = new StringBuilder();
            foreach (var r in rows)
            {
                var f = (FileEntry)r.Tag;
                try
                {
                    if (recycle)
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(f.Path,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                    else
                        File.Delete(f.Path);
                    ok++;
                    lv.Items.Remove(r);
                }
                catch (Exception ex)
                {
                    failed++;
                    if (errs.Length < 2000) errs.AppendLine(f.Path + "：" + ex.Message);
                }
            }
            lblSummary.Text = "删除完成：成功 " + ok + "，失败 " + failed;
            if (failed > 0)
                MessageBox.Show("有 " + failed + " 个文件删除失败：\r\n" + errs, "删除结果",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
