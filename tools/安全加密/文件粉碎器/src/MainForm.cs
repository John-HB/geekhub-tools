using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

class MainForm : Form
{
    ListBox lstFiles;
    ComboBox cboPass;
    CheckBox chkConfirm;
    Button btnShred, btnCancel;
    ProgressBar pbar;
    Label lblStatus;
    TextBox txtReport;
    volatile bool cancelFlag;
    bool running;

    const int ChunkSize = 1024 * 1024; // 1MB 分块覆写

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "文件粉碎器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(880, 640);
        MinimumSize = new Size(780, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
    }

    void BuildUI()
    {
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 40 };
        var btnAddFiles = new Button { Text = "添加文件", Location = new Point(10, 6), Width = 90 };
        btnAddFiles.Click += (s, e) => AddFiles();
        pnlTop.Controls.Add(btnAddFiles);
        var btnAddDir = new Button { Text = "添加文件夹", Location = new Point(105, 6), Width = 100 };
        btnAddDir.Click += (s, e) => AddFolder();
        pnlTop.Controls.Add(btnAddDir);
        var btnRemove = new Button { Text = "移除选中", Location = new Point(210, 6), Width = 90 };
        btnRemove.Click += (s, e) =>
        {
            foreach (var it in lstFiles.SelectedItems)
                lstFiles.Items.Remove(it);
        };
        pnlTop.Controls.Add(btnRemove);
        var btnClear = new Button { Text = "清空列表", Location = new Point(305, 6), Width = 90 };
        btnClear.Click += (s, e) => lstFiles.Items.Clear();
        pnlTop.Controls.Add(btnClear);
        new Label
        {
            Text = "提示：大文件覆写耗时与磁盘速度相关，请耐心等待。",
            Location = new Point(420, 12),
            AutoSize = true,
            ForeColor = Color.DimGray,
            Parent = pnlTop
        };
        Controls.Add(pnlTop);

        lstFiles = new ListBox { Location = new Point(12, 56), Size = new Size(840, 240), SelectionMode = SelectionMode.MultiExtended };
        Controls.Add(lstFiles);

        var gOpt = new GroupBox { Text = "覆写方式", Location = new Point(12, 306), Size = new Size(500, 92) };
        cboPass = new ComboBox { Location = new Point(16, 28), Width = 460, DropDownStyle = ComboBoxStyle.DropDownList };
        cboPass.Items.AddRange(new object[]
        {
            "单次随机覆写（快，适合一般敏感文件）",
            "三次覆写（随机 + 全 0x00 + 随机）",
            "七次覆写（Gutmann 简化版：随机/全0/全FF 交替）"
        });
        cboPass.SelectedIndex = 1;
        gOpt.Controls.Add(cboPass);
        gOpt.Controls.Add(new Label { Text = "覆写完成后文件会被重命名为随机名并删除。", Location = new Point(16, 60), AutoSize = true, ForeColor = Color.DimGray });
        Controls.Add(gOpt);

        chkConfirm = new CheckBox
        {
            Text = "我了解此操作不可恢复，数据粉碎后无法用任何软件还原",
            Location = new Point(12, 406),
            AutoSize = true,
            ForeColor = Color.Firebrick
        };
        Controls.Add(chkConfirm);

        btnShred = new Button { Text = "粉 碎", Location = new Point(12, 436), Width = 130, Height = 38, BackColor = Color.Firebrick, ForeColor = Color.White };
        btnShred.Click += (s, e) => StartShred();
        Controls.Add(btnShred);

        btnCancel = new Button { Text = "取消", Location = new Point(152, 436), Width = 80, Height = 38, Enabled = false };
        btnCancel.Click += (s, e) => cancelFlag = true;
        Controls.Add(btnCancel);

        lblStatus = new Label { Location = new Point(250, 446), Size = new Size(600, 26), AutoSize = false };
        Controls.Add(lblStatus);

        pbar = new ProgressBar { Location = new Point(12, 484), Size = new Size(840, 20) };
        Controls.Add(pbar);

        txtReport = new TextBox
        {
            Location = new Point(12, 512),
            Size = new Size(840, 90),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White
        };
        Controls.Add(txtReport);
    }

    void AddFiles()
    {
        using (var dlg = new OpenFileDialog { Filter = "全部文件|*.*", Multiselect = true, Title = "选择要粉碎的文件" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            foreach (var f in dlg.FileNames)
                AddPath(f);
        }
    }

    void AddFolder()
    {
        using (var dlg = new FolderBrowserDialog { Description = "选择要粉碎的文件夹（递归处理所有文件）" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            AddPath(dlg.SelectedPath);
        }
    }

    void AddPath(string path)
    {
        foreach (var it in lstFiles.Items)
            if (string.Equals(it.ToString(), path, StringComparison.OrdinalIgnoreCase)) return;
        lstFiles.Items.Add(path);
    }

    // 系统目录保护：拒绝粉碎 %SystemRoot%、Program Files、驱动器根目录等
    static bool IsProtected(string path)
    {
        string full;
        try { full = Path.GetFullPath(path); }
        catch { return true; }
        full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        var roots = new List<string>
        {
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            Environment.GetFolderPath(Environment.SpecialFolder.SystemX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86),
            Environment.GetEnvironmentVariable("SystemRoot") ?? "",
            Environment.GetEnvironmentVariable("windir") ?? ""
        };
        foreach (var r in roots)
        {
            if (string.IsNullOrEmpty(r)) continue;
            string rr = r.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (full.Equals(rr, StringComparison.OrdinalIgnoreCase) ||
                full.StartsWith(rr + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        // 驱动器根目录
        string drive = Path.GetPathRoot(full);
        if (!string.IsNullOrEmpty(drive) && full.Equals(drive.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            return true;
        return false;
    }

    void StartShred()
    {
        if (running) return;
        if (lstFiles.Items.Count == 0) { MessageBox.Show("请先添加要粉碎的文件或文件夹。", "提示"); return; }
        if (!chkConfirm.Checked)
        {
            MessageBox.Show("请先勾选「我了解此操作不可恢复」。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            // 展开文件清单（文件夹递归）
            var files = new List<string>();
            var dirs = new List<string>();
            foreach (var it in lstFiles.Items)
            {
                string p = it.ToString();
                if (IsProtected(p)) { MessageBox.Show("拒绝粉碎受保护的系统路径：\n" + p, "已拒绝", MessageBoxButtons.OK, MessageBoxIcon.Stop); return; }
                if (Directory.Exists(p))
                {
                    dirs.Add(p);
                    files.AddRange(Directory.GetFiles(p, "*", SearchOption.AllDirectories));
                }
                else if (File.Exists(p)) files.Add(p);
            }
            if (files.Count == 0) { MessageBox.Show("没有可粉碎的文件。", "提示"); return; }

            // 双重确认：输入文件数
            long totalBytes = 0;
            foreach (var f in files)
            {
                try { totalBytes += new FileInfo(f).Length; } catch { }
            }
            using (var cf = new ConfirmShredForm(files.Count, totalBytes))
            {
                if (cf.ShowDialog() != DialogResult.OK) return;
            }

            var snapshot = files.ToArray();
            var dirSnapshot = dirs.ToArray();
            int passMode = cboPass.SelectedIndex;
            cancelFlag = false;
            running = true;
            btnShred.Enabled = false;
            btnCancel.Enabled = true;
            pbar.Value = 0;
            txtReport.Text = "";
            lblStatus.Text = "准备粉碎…";

            Task.Run(() =>
            {
                var sw = Stopwatch.StartNew();
                int done = 0, failed = 0, cancelled = 0;
                long bytesShredded = 0;
                var fails = new StringBuilder();
                var rnd = new Random();

                for (int i = 0; i < snapshot.Length; i++)
                {
                    if (cancelFlag) { cancelled = snapshot.Length - i; break; }
                    string f = snapshot[i];
                    try
                    {
                        long len = ShredFile(f, passMode, i, snapshot.Length, totalBytes, rnd,
                            (pct, msg) => SafeInvoke(() => { pbar.Value = pct; lblStatus.Text = msg; }));
                        bytesShredded += len;
                        done++;
                    }
                    catch (Exception ex)
                    {
                        if (cancelFlag) { cancelled++; break; }
                        failed++;
                        fails.AppendLine("失败: " + f + " — " + ex.Message);
                    }
                }

                // 目录：文件已删，清理空目录树
                foreach (var d in dirSnapshot)
                {
                    try { if (Directory.Exists(d)) Directory.Delete(d, true); }
                    catch (Exception ex) { fails.AppendLine("目录删除失败: " + d + " — " + ex.Message); }
                }
                sw.Stop();

                SafeInvoke(() =>
                {
                    running = false;
                    btnShred.Enabled = true;
                    btnCancel.Enabled = false;
                    var sb = new StringBuilder();
                    sb.AppendLine("=== 粉碎完成报告 ===");
                    sb.AppendLine("成功粉碎文件：" + done + " 个，共 " + bytesShredded.ToString("N0") + " 字节（" + (bytesShredded / 1048576.0).ToString("N1") + " MB）");
                    sb.AppendLine("耗时：" + sw.Elapsed.TotalSeconds.ToString("0.0") + " 秒");
                    if (failed > 0) sb.AppendLine("失败：" + failed + " 个");
                    if (cancelled > 0) sb.AppendLine("已取消，剩余 " + cancelled + " 个未处理");
                    if (fails.Length > 0) sb.AppendLine(fails.ToString());
                    txtReport.Text = sb.ToString();
                    lblStatus.Text = "粉碎结束。";
                    lstFiles.Items.Clear();
                });
            });
        }
        catch (Exception ex)
        {
            running = false;
            btnShred.Enabled = true;
            btnCancel.Enabled = false;
            MessageBox.Show("粉碎失败：" + ex.Message, "错误");
        }
    }

    // 单文件粉碎：按选定次数覆写 → 重命名随机名 → 删除。返回文件字节数。
    long ShredFile(string path, int passMode, int idx, int total, long totalBytes, Random rnd, Action<int, string> progress)
    {
        var fi = new FileInfo(path);
        long len = fi.Length;
        try { if (fi.IsReadOnly) File.SetAttributes(path, FileAttributes.Normal); } catch { }

        // 覆写序列：-1=随机, 0=全0, 1=全FF
        int[] passes;
        if (passMode == 0) passes = new[] { -1 };
        else if (passMode == 1) passes = new[] { -1, 0, -1 };
        else passes = new[] { -1, 0, 1, -1, 0, 1, -1 };

        if (len > 0)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None))
            {
                var buf = new byte[ChunkSize];
                long doneBytes = 0;
                foreach (int pat in passes)
                {
                    fs.Seek(0, SeekOrigin.Begin);
                    long left = len;
                    while (left > 0)
                    {
                        if (cancelFlag) throw new OperationCanceledException();
                        int n = (int)Math.Min(ChunkSize, left);
                        if (pat == -1) rnd.NextBytes(buf);
                        else if (pat == 0) Array.Clear(buf, 0, ChunkSize);
                        else
                        {
                            for (int i = 0; i < ChunkSize; i += 8)
                            {
                                for (int k = 0; k < 8 && i + k < ChunkSize; k++) buf[i + k] = 0xFF;
                            }
                        }
                        fs.Write(buf, 0, n);
                        fs.Flush();
                        left -= n;
                        doneBytes += n;
                        int pct = (int)(doneBytes * 100 / Math.Max(1, totalBytes));
                        if (pct > 100) pct = 100;
                        progress(pct, "正在粉碎 (" + (idx + 1) + "/" + total + ")：" + Path.GetFileName(path) + "  " + pct + "%");
                    }
                }
            }
        }

        // 重命名为随机名再删除，抹掉原文件名痕迹
        string dir = Path.GetDirectoryName(path);
        string tmp = Path.Combine(dir ?? ".", Guid.NewGuid().ToString("N") + ".tmp");
        try { File.Move(path, tmp); File.Delete(tmp); }
        catch { File.Delete(path); } // 改名失败则直接删
        return len;
    }

    void SafeInvoke(Action a)
    {
        try
        {
            if (IsHandleCreated && !IsDisposed) Invoke(a);
        }
        catch (ObjectDisposedException) { }
    }
}

// 双重确认对话框：必须手动输入文件数才能继续
class ConfirmShredForm : Form
{
    public ConfirmShredForm(int fileCount, long totalBytes)
    {
        Text = "粉碎确认";
        Font = new Font("Microsoft YaHei UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false; MinimizeBox = false;
        ClientSize = new Size(420, 190);

        new Label
        {
            Text = "即将彻底粉碎 " + fileCount + " 个文件（共 " + totalBytes.ToString("N0") + " 字节）。\n粉碎后数据无法用任何软件恢复！",
            Location = new Point(16, 14),
            Size = new Size(390, 52),
            ForeColor = Color.Firebrick,
            Parent = this
        };
        new Label { Text = "请输入上方文件数（" + fileCount + "）以确认：", Location = new Point(16, 72), AutoSize = true, Parent = this };
        var box = new TextBox { Location = new Point(240, 68), Width = 90, Parent = this };
        var ok = new Button { Text = "确认粉碎", DialogResult = DialogResult.OK, Location = new Point(130, 130), Width = 110, Parent = this };
        var no = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(260, 130), Width = 90, Parent = this };
        AcceptButton = ok; CancelButton = no;

        FormClosing += (s, e) =>
        {
            if (DialogResult != DialogResult.OK) return;
            if (box.Text.Trim() != fileCount.ToString())
            {
                MessageBox.Show("输入的数字与文件数不符。", "确认失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
            }
        };
    }
}
