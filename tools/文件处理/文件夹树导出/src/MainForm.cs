using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TreeExport
{
    public class MainForm : Form
    {
        private readonly TextBox txtDir = new TextBox();
        private readonly Button btnBrowse = new Button();
        private readonly NumericUpDown numDepth = new NumericUpDown();
        private readonly CheckBox chkFiles = new CheckBox();
        private readonly TextBox txtIgnore = new TextBox();
        private readonly Button btnBuild = new Button();
        private readonly Button btnCancel = new Button();
        private readonly Button btnCopy = new Button();
        private readonly Button btnSave = new Button();
        private readonly TextBox txtPreview = new TextBox();
        private readonly Label lblSummary = new Label();

        private CancellationTokenSource cts;
        private volatile bool closed;
        private int dirVisited;

        private const int MaxLines = 5000;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "文件夹树导出";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(856, 500);
            MinimumSize = new Size(760, 440);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new Label { Text = "目录：", AutoSize = true, Location = new Point(12, 16) };
            txtDir.SetBounds(60, 13, 540, 23);
            btnBrowse.Text = "浏览...";
            btnBrowse.SetBounds(606, 12, 64, 25);
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { Description = "选择要导出目录树的目录" })
                {
                    if (Directory.Exists(txtDir.Text)) fbd.SelectedPath = txtDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK) txtDir.Text = fbd.SelectedPath;
                }
            };

            var lblDepth = new Label { Text = "最大深度：", AutoSize = true, Location = new Point(12, 47) };
            numDepth.SetBounds(85, 44, 50, 23);
            numDepth.Minimum = 0;
            numDepth.Maximum = 20;
            numDepth.Value = 4;
            var lblDepthHint = new Label { Text = "(0=不限)", AutoSize = true, ForeColor = Color.Gray, Location = new Point(140, 47) };
            chkFiles.Text = "包含文件";
            chkFiles.SetBounds(220, 45, 90, 24);
            chkFiles.Checked = true;
            var lblIgnore = new Label { Text = "忽略名称（逗号分隔）：", AutoSize = true, Location = new Point(320, 47) };
            txtIgnore.SetBounds(450, 44, 396, 23);
            txtIgnore.Text = "node_modules,.git,.svn,dist,bin,obj";

            btnBuild.Text = "导出预览";
            btnBuild.SetBounds(12, 76, 100, 28);
            btnBuild.Click += BtnBuild_Click;
            btnCancel.Text = "取消";
            btnCancel.SetBounds(120, 76, 70, 28);
            btnCancel.Enabled = false;
            btnCancel.Click += (s, e) => { try { cts?.Cancel(); } catch (ObjectDisposedException) { } };
            btnCopy.Text = "复制到剪贴板";
            btnCopy.SetBounds(200, 76, 120, 28);
            btnCopy.Click += (s, e) =>
            {
                if (txtPreview.Text.Length == 0)
                {
                    MessageBox.Show("请先导出预览。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    Clipboard.SetText(txtPreview.Text);
                    lblSummary.Text = "已复制到剪贴板（" + txtPreview.Lines.Length + " 行）";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            btnSave.Text = "保存为 txt";
            btnSave.SetBounds(330, 76, 110, 28);
            btnSave.Click += BtnSave_Click;

            txtPreview.Multiline = true;
            txtPreview.ReadOnly = true;
            txtPreview.ScrollBars = ScrollBars.Both;
            txtPreview.WordWrap = false;
            txtPreview.SetBounds(12, 112, 832, 340);
            txtPreview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            lblSummary.AutoSize = true;
            lblSummary.SetBounds(450, 84, 400, 18);
            lblSummary.Text = "请选择目录并导出预览";

            Controls.AddRange(new Control[]
            {
                lblDir, txtDir, btnBrowse, lblDepth, numDepth, lblDepthHint, chkFiles, lblIgnore, txtIgnore,
                btnBuild, btnCancel, btnCopy, btnSave, txtPreview, lblSummary
            });

            FormClosing += (s, e) => { closed = true; try { cts?.Cancel(); } catch (ObjectDisposedException) { } };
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

        private void BtnBuild_Click(object sender, EventArgs e)
        {
            string dir = txtDir.Text.Trim();
            if (dir.Length == 0 || !Directory.Exists(dir))
            {
                MessageBox.Show("目录不存在或不可访问：" + dir, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int maxDepth = (int)numDepth.Value;
            bool includeFiles = chkFiles.Checked;
            var ignore = new HashSet<string>(
                txtIgnore.Text.Split(new[] { ',', '，', ';', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim().ToLowerInvariant()));

            btnBuild.Enabled = false;
            btnCancel.Enabled = true;
            lblSummary.Text = "正在生成……";
            cts = new CancellationTokenSource();
            var token = cts.Token;
            dirVisited = 0;

            Task.Run(() =>
            {
                var lines = new List<string>();
                bool truncated = false;

                Action<string> addLine = s =>
                {
                    if (truncated) return;
                    lines.Add(s);
                    if (lines.Count >= MaxLines)
                    {
                        truncated = true;
                        lines.Add("……（内容超过 " + MaxLines + " 行，已截断）");
                    }
                };

                Action<string, string, int> walk = null;
                walk = (d, prefix, depth) =>
                {
                    if (truncated || token.IsCancellationRequested) return;
                    if (maxDepth > 0 && depth > maxDepth) return;
                    int visited = Interlocked.Increment(ref dirVisited);
                    if (visited % 200 == 0)
                        Ui(() => lblSummary.Text = "已遍历 " + visited + " 个目录……");

                    string[] subDirs;
                    try { subDirs = Directory.GetDirectories(d); }
                    catch (Exception)
                    {
                        addLine(prefix + "[该目录无法读取]");
                        return;
                    }
                    subDirs = subDirs.Where(x => !ignore.Contains(Path.GetFileName(x).ToLowerInvariant())).ToArray();
                    Array.Sort(subDirs, StringComparer.CurrentCultureIgnoreCase);

                    string[] fileNames = new string[0];
                    if (includeFiles)
                    {
                        try { fileNames = Directory.GetFiles(d); }
                        catch (Exception) { fileNames = new string[0]; }
                        Array.Sort(fileNames, StringComparer.CurrentCultureIgnoreCase);
                    }

                    var entries = new List<Tuple<bool, string>>(subDirs.Length + fileNames.Length);
                    foreach (var sd in subDirs) entries.Add(Tuple.Create(true, sd));
                    foreach (var f in fileNames) entries.Add(Tuple.Create(false, f));

                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (truncated || token.IsCancellationRequested) return;
                        var ent = entries[i];
                        bool last = i == entries.Count - 1;
                        string conn = last ? "└─ " : "├─ ";
                        if (ent.Item1)
                        {
                            addLine(prefix + conn + Path.GetFileName(ent.Item2) + "/");
                            walk(ent.Item2, prefix + (last ? "    " : "│   "), depth + 1);
                        }
                        else
                        {
                            long len = 0;
                            try { len = new FileInfo(ent.Item2).Length; }
                            catch { }
                            addLine(prefix + conn + Path.GetFileName(ent.Item2) + "  (" + FormatSize(len) + ")");
                        }
                    }
                };

                string rootName = Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (rootName.Length == 0) rootName = dir;
                addLine(rootName + "/");
                walk(dir, "", 1);

                bool wasTruncated = truncated;
                bool wasCancelled = token.IsCancellationRequested;
                Ui(() =>
                {
                    txtPreview.Text = string.Join("\r\n", lines);
                    lblSummary.Text = "已生成 " + lines.Count + " 行"
                                      + (wasTruncated ? "（已按 " + MaxLines + " 行截断）" : "")
                                      + (wasCancelled ? "（已取消，结果不完整）" : "");
                    btnBuild.Enabled = true;
                    btnCancel.Enabled = false;
                });
            });
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (txtPreview.Text.Length == 0)
            {
                MessageBox.Show("请先导出预览。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string dirName = Path.GetFileName(txtDir.Text.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(dirName)) dirName = "目录";
            using (var sfd = new SaveFileDialog
            {
                Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
                FileName = dirName + "_目录树.txt"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(sfd.FileName, txtPreview.Text, new UTF8Encoding(true));
                    lblSummary.Text = "已保存：" + sfd.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("保存失败：" + ex.Message + "\r\n文件可能被占用或无写入权限。", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
