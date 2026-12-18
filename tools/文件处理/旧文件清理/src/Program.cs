using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OldFileCleaner
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine + (ex == null ? "未知错误" : ex.Message),
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public class FileEntry
    {
        public string Path;
        public long Size;
        public DateTime Modified;
    }

    public class MainForm : Form
    {
        private TextBox txtDir;
        private NumericUpDown numDays;
        private TextBox txtExt;
        private CheckBox chkRecursive;
        private Button btnScan;
        private ListView lv;
        private Label lblStats, lblErr;
        private Button btnRecycle, btnDelete, btnClearSel;
        private TextBox txtLog;

        private List<FileEntry> _found = new List<FileEntry>();
        private CancellationTokenSource _cts;
        private volatile bool _scanning;

        // 排除的系统目录名（小写比较）
        private static readonly string[] SystemDirs = new string[]
        {
            "windows", "program files", "program files (x86)", "programdata",
            "$recycle.bin", "system volume information", "appdata", "recovery"
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "旧文件清理";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(860, 620);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new Label();
            lblDir.Text = "目标目录：";
            lblDir.SetBounds(14, 20, 76, 24);
            lblDir.Parent = this;
            txtDir = new TextBox();
            txtDir.SetBounds(90, 16, 560, 26);
            txtDir.ReadOnly = true;
            txtDir.Parent = this;
            var btnBrowse = new Button();
            btnBrowse.Text = "选择目录…";
            btnBrowse.SetBounds(660, 15, 90, 28);
            btnBrowse.Parent = this;
            btnBrowse.Click += OnBrowse;

            var lblDays = new Label();
            lblDays.Text = "超过多少天未修改：";
            lblDays.SetBounds(14, 56, 130, 24);
            lblDays.Parent = this;
            numDays = new NumericUpDown();
            numDays.Minimum = 1;
            numDays.Maximum = 3650;
            numDays.Value = 90;
            numDays.SetBounds(148, 52, 70, 26);
            numDays.Parent = this;
            var lblDaysUnit = new Label();
            lblDaysUnit.Text = "天";
            lblDaysUnit.SetBounds(222, 56, 24, 24);
            lblDaysUnit.Parent = this;

            var lblExt = new Label();
            lblExt.Text = "扩展名过滤：";
            lblExt.SetBounds(258, 56, 90, 24);
            lblExt.Parent = this;
            txtExt = new TextBox();
            txtExt.SetBounds(348, 52, 200, 26);
            txtExt.Parent = this;
            var lblExtTip = new Label();
            lblExtTip.Text = "如 .tmp,.log（留空=全部文件）";
            lblExtTip.ForeColor = Color.Gray;
            lblExtTip.SetBounds(554, 56, 220, 24);
            lblExtTip.Parent = this;

            chkRecursive = new CheckBox();
            chkRecursive.Text = "包含子目录（递归）";
            chkRecursive.Checked = true;
            chkRecursive.SetBounds(14, 88, 160, 24);
            chkRecursive.Parent = this;
            lblErr = new Label();
            lblErr.ForeColor = Color.Red;
            lblErr.SetBounds(190, 90, 460, 24);
            lblErr.Parent = this;

            btnScan = new Button();
            btnScan.Text = "开始扫描";
            btnScan.SetBounds(760, 82, 86, 30);
            btnScan.Parent = this;
            btnScan.Click += OnScan;

            lv = new ListView();
            lv.View = View.Details;
            lv.CheckBoxes = true;
            lv.FullRowSelect = true;
            lv.GridLines = true;
            lv.SetBounds(14, 122, 832, 300);
            lv.Parent = this;
            lv.Columns.Add("文件名", 240);
            lv.Columns.Add("所在目录", 300);
            lv.Columns.Add("大小", 90);
            lv.Columns.Add("最后修改时间", 160);

            lblStats = new Label();
            lblStats.SetBounds(14, 428, 500, 24);
            lblStats.Parent = this;

            btnClearSel = new Button();
            btnClearSel.Text = "取消全选";
            btnClearSel.SetBounds(560, 424, 90, 28);
            btnClearSel.Parent = this;
            btnClearSel.Click += (s, e) => { foreach (ListViewItem it in lv.Items) it.Checked = false; };

            var btnSelAll = new Button();
            btnSelAll.Text = "全选";
            btnSelAll.SetBounds(656, 424, 70, 28);
            btnSelAll.Parent = this;
            btnSelAll.Click += (s, e) => { foreach (ListViewItem it in lv.Items) it.Checked = true; };

            btnRecycle = new Button();
            btnRecycle.Text = "移入回收站";
            btnRecycle.BackColor = Color.FromArgb(250, 240, 210);
            btnRecycle.SetBounds(736, 424, 110, 28);
            btnRecycle.Parent = this;
            btnRecycle.Click += (s, e) => DeleteSelected(true);

            btnDelete = new Button();
            btnDelete.Text = "直接删除（危险）";
            btnDelete.BackColor = Color.FromArgb(250, 220, 220);
            btnDelete.SetBounds(14, 458, 150, 32);
            btnDelete.Parent = this;
            btnDelete.Click += (s, e) => DeleteSelected(false);

            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.SetBounds(14, 498, 832, 110);
            txtLog.Parent = this;
        }

        private void OnBrowse(object sender, EventArgs e)
        {
            if (_scanning) return;
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择要清理旧文件的目录";
                dlg.ShowNewFolderButton = false;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    txtDir.Text = dlg.SelectedPath;
            }
        }

        private static bool IsSystemDirName(string name)
        {
            string n = name.ToLowerInvariant();
            foreach (string s in SystemDirs) if (n == s) return true;
            return false;
        }

        private static bool InSystemDir(string path)
        {
            string root = Path.GetPathRoot(path);
            string rest = root == null ? path : path.Substring(root.Length);
            string[] parts = rest.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
                if (IsSystemDirName(p)) return true;
            return false;
        }

        private static List<string> ParseExts(string text)
        {
            var list = new List<string>();
            if (text == null) return list;
            string[] tokens = text.Split(new char[] { ',', '，', ';', '；', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in tokens)
            {
                string t = raw.Trim().ToLowerInvariant();
                if (t.Length == 0) continue;
                if (t.StartsWith("*.")) t = t.Substring(1);
                if (!t.StartsWith(".")) t = "." + t;
                if (!list.Contains(t)) list.Add(t);
            }
            return list;
        }

        private static string FormatSize(long bytes)
        {
            double v = bytes;
            if (v < 1024) return bytes + " B";
            v /= 1024;
            if (v < 1024) return v.ToString("0.0") + " KB";
            v /= 1024;
            if (v < 1024) return v.ToString("0.0") + " MB";
            v /= 1024;
            return v.ToString("0.00") + " GB";
        }

        // ---------- 扫描 ----------
        private void OnScan(object sender, EventArgs e)
        {
            if (_scanning)
            {
                if (_cts != null) _cts.Cancel();
                return;
            }
            string root = txtDir.Text.Trim();
            if (root.Length == 0 || !Directory.Exists(root))
            {
                lblErr.Text = "请先选择一个存在的目录";
                return;
            }
            if (InSystemDir(root))
            {
                lblErr.Text = "所选目录位于系统目录内，为安全起见已禁止扫描";
                return;
            }
            lblErr.Text = "";
            int days = (int)numDays.Value;
            List<string> exts = ParseExts(txtExt.Text);
            bool recursive = chkRecursive.Checked;
            DateTime cutoff = DateTime.Now.AddDays(-days);
            string rootFull = Path.GetFullPath(root);

            lv.Items.Clear();
            _found = new List<FileEntry>();
            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] 开始扫描：" + rootFull + "（超过 " + days + " 天未修改）\r\n");
            SetScanning(true);
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            Task.Run(delegate
            {
                List<FileEntry> found = new List<FileEntry>();
                try
                {
                    ScanDir(rootFull, recursive, exts, cutoff, found, token);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    BeginInvoke((Action)(() => txtLog.AppendText("扫描出错：" + ex.Message + "\r\n")));
                }
                BeginInvoke((Action)(() =>
                {
                    SetScanning(false);
                    if (token.IsCancellationRequested)
                    {
                        lblStats.Text = "扫描已取消";
                        return;
                    }
                    _found = found;
                    FillList();
                    long total = 0;
                    foreach (FileEntry f in _found) total += f.Size;
                    txtLog.AppendText("扫描完成：共 " + _found.Count + " 个文件，合计 " + FormatSize(total) + "\r\n");
                }));
            });
        }

        private void SetScanning(bool on)
        {
            _scanning = on;
            btnScan.Text = on ? "取消扫描" : "开始扫描";
            btnRecycle.Enabled = !on;
            btnDelete.Enabled = !on;
            Cursor = on ? Cursors.WaitCursor : Cursors.Default;
        }

        private void ScanDir(string dir, bool recursive, List<string> exts, DateTime cutoff, List<FileEntry> found, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var di = new DirectoryInfo(dir);
            foreach (FileInfo f in di.EnumerateFiles())
            {
                token.ThrowIfCancellationRequested();
                FileAttributes attr = f.Attributes;
                if ((attr & FileAttributes.Hidden) != 0 || (attr & FileAttributes.System) != 0) continue;
                if (f.LastWriteTime >= cutoff) continue;
                if (exts.Count > 0 && !exts.Contains(f.Extension.ToLowerInvariant())) continue;
                lock (found)
                {
                    found.Add(new FileEntry { Path = f.FullName, Size = f.Length, Modified = f.LastWriteTime });
                    if (found.Count % 500 == 0)
                    {
                        int n = found.Count;
                        BeginInvoke((Action)(() => lblStats.Text = "扫描中… 已发现 " + n + " 个文件"));
                    }
                }
            }
            if (!recursive) return;
            foreach (DirectoryInfo sd in di.EnumerateDirectories())
            {
                token.ThrowIfCancellationRequested();
                FileAttributes attr = sd.Attributes;
                if ((attr & FileAttributes.ReparsePoint) != 0) continue;
                if ((attr & FileAttributes.Hidden) != 0 || (attr & FileAttributes.System) != 0) continue;
                if (IsSystemDirName(sd.Name)) continue;
                ScanDir(sd.FullName, recursive, exts, cutoff, found, token);
            }
        }

        private void FillList()
        {
            const int displayLimit = 5000;
            lv.BeginUpdate();
            lv.Items.Clear();
            int shown = Math.Min(_found.Count, displayLimit);
            for (int i = 0; i < shown; i++)
            {
                FileEntry f = _found[i];
                var item = new ListViewItem(System.IO.Path.GetFileName(f.Path));
                item.SubItems.Add(System.IO.Path.GetDirectoryName(f.Path));
                item.SubItems.Add(FormatSize(f.Size));
                item.SubItems.Add(f.Modified.ToString("yyyy-MM-dd HH:mm"));
                item.Tag = f;
                item.Checked = true;
                lv.Items.Add(item);
            }
            lv.EndUpdate();
            long total = 0;
            foreach (FileEntry f in _found) total += f.Size;
            lblStats.Text = "共发现 " + _found.Count + " 个文件，合计 " + FormatSize(total) +
                (_found.Count > displayLimit ? "（仅显示前 " + displayLimit + " 个，请缩小范围）" : "，已全选");
        }

        // ---------- 删除 ----------
        private void DeleteSelected(bool recycle)
        {
            if (_scanning) return;
            var targets = new List<FileEntry>();
            long totalSize = 0;
            foreach (ListViewItem it in lv.Items)
            {
                if (!it.Checked) continue;
                var f = it.Tag as FileEntry;
                if (f != null) { targets.Add(f); totalSize += f.Size; }
            }
            if (targets.Count == 0)
            {
                MessageBox.Show("请先在列表中勾选要处理的文件", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string action = recycle ? "移入回收站" : "直接删除";
            DialogResult dr = MessageBox.Show(
                string.Format("即将{0} {1} 个文件，共 {2}。\r\n\r\n确定继续吗？", action, targets.Count, FormatSize(totalSize)),
                "第一次确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            dr = MessageBox.Show(
                recycle
                    ? "第二次确认：文件将移入系统回收站，可随时找回。确定执行吗？"
                    : "第二次确认：直接删除不经过回收站，文件将无法恢复！\r\n确定要永久删除这 " + targets.Count + " 个文件吗？",
                "第二次确认", MessageBoxButtons.YesNo,
                recycle ? MessageBoxIcon.Question : MessageBoxIcon.Stop,
                MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;

            SetDeleting(true);
            List<FileEntry> list = targets;
            Task.Run(delegate
            {
                int ok = 0;
                long freed = 0;
                var fails = new List<string>();
                foreach (FileEntry f in list)
                {
                    try
                    {
                        if (recycle)
                        {
                            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                                f.Path,
                                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                        }
                        else
                        {
                            File.SetAttributes(f.Path, FileAttributes.Normal);
                            File.Delete(f.Path);
                        }
                        ok++;
                        freed += f.Size;
                    }
                    catch (Exception ex)
                    {
                        fails.Add(f.Path + " —— " + ex.Message);
                    }
                }
                BeginInvoke((Action)(() =>
                {
                    SetDeleting(false);
                    RemoveEntries(list, ok, fails);
                    txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + action +
                        "：成功 " + ok + " 个，释放空间 " + FormatSize(freed) + "，失败 " + fails.Count + " 个\r\n");
                    foreach (string s in fails) txtLog.AppendText("  ✕ " + s + "\r\n");
                    MessageBox.Show(string.Format("{0}完成：成功 {1} 个，释放空间 {2}{3}",
                        action, ok, FormatSize(freed), fails.Count > 0 ? "；失败 " + fails.Count + " 个（详情见日志）" : ""),
                        "报告", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }));
            });
        }

        private void SetDeleting(bool on)
        {
            btnRecycle.Enabled = !on;
            btnDelete.Enabled = !on;
            btnScan.Enabled = !on;
            Cursor = on ? Cursors.WaitCursor : Cursors.Default;
        }

        private void RemoveEntries(List<FileEntry> list, int ok, List<string> fails)
        {
            var removed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (FileEntry f in list)
            {
                if (!File.Exists(f.Path)) removed.Add(f.Path); // 成功删除或已不存在
            }
            _found.RemoveAll(x => removed.Contains(x.Path));
            foreach (ListViewItem it in lv.Items)
            {
                var f = it.Tag as FileEntry;
                if (f != null && removed.Contains(f.Path)) it.Remove();
            }
            lblStats.Text = "剩余待处理 " + lv.Items.Count + " 个文件";
        }
    }
}
