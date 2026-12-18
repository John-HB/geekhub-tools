using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HostsEditor
{
    public class MainForm : Form
    {
        private static readonly string HostsPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                "drivers", "etc", "hosts");
        private static readonly string SnapshotDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "HostsEditor");
        private static readonly string SnapshotPath = Path.Combine(SnapshotDir, "hosts.initial");

        private RichTextBox _rtb;
        private TextBox _txtIp;
        private TextBox _txtDomain;
        private Label _lblStat;
        private bool _dirty;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "Hosts 文件编辑器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(860, 640);
            MinimumSize = new Size(720, 540);
            StartPosition = FormStartPosition.CenterScreen;
            BuildLayout();
            Load += (s, e) => LoadHosts();
        }

        private void BuildLayout()
        {
            var quick = new GroupBox { Text = "快捷添加映射", Dock = DockStyle.Top, Height = 64, Padding = new Padding(8) };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            flow.Controls.Add(new Label { Text = "IP:", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtIp = new TextBox { Width = 130, Text = "0.0.0.0" };
            flow.Controls.Add(_txtIp);
            flow.Controls.Add(new Label { Text = "域名:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
            _txtDomain = new TextBox { Width = 240 };
            flow.Controls.Add(_txtDomain);
            var btnAdd = new Button { Text = "添加映射", Width = 90 };
            btnAdd.Click += OnAddMapping;
            flow.Controls.Add(btnAdd);
            quick.Controls.Add(flow);

            var topBtns = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, WrapContents = false, Padding = new Padding(8, 4, 0, 0) };
            var btnSave = new Button { Text = "保存（自动备份）", Width = 130 };
            btnSave.Click += OnSave;
            var btnCopy = new Button { Text = "复制全部内容", Width = 110 };
            btnCopy.Click += (s, e) => { Clipboard.SetText(_rtb.Text); MessageBox.Show("已复制到剪贴板", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); };
            var btnFlush = new Button { Text = "刷新 DNS 缓存", Width = 120 };
            btnFlush.Click += OnFlushDns;
            var btnRestore = new Button { Text = "恢复默认", Width = 100 };
            btnRestore.Click += OnRestore;
            topBtns.Controls.AddRange(new Control[] { btnSave, btnCopy, btnFlush, btnRestore });

            _lblStat = new Label { Dock = DockStyle.Top, Height = 24, Text = "", Padding = new Padding(8, 2, 0, 0) };

            _rtb = new RichTextBox
            {
                Dock = DockStyle.Fill, Font = new Font("Consolas", 9F),
                WordWrap = false, DetectUrls = false, AcceptsTab = true
            };
            _rtb.TextChanged += (s, e) => { _dirty = true; UpdateStats(_rtb.Text); };
            var editorGroup = new GroupBox { Text = "hosts 内容（# 开头为注释，灰色显示）", Dock = DockStyle.Fill, Padding = new Padding(8) };
            editorGroup.Controls.Add(_rtb);

            Controls.Add(editorGroup);
            Controls.Add(_lblStat);
            Controls.Add(topBtns);
            Controls.Add(quick);
            _rtb.BringToFront();
        }

        private void LoadHosts()
        {
            // 首次启动记录初始快照，用于「恢复默认」
            if (!File.Exists(SnapshotPath))
            {
                try
                {
                    Directory.CreateDirectory(SnapshotDir);
                    File.Copy(HostsPath, SnapshotPath, true);
                }
                catch { /* 无权限时跳过快照 */ }
            }
            LoadText();
        }

        private void LoadText()
        {
            try
            {
                // 优先 UTF-8 无 BOM，异常时回退默认编码
                string text;
                try { text = File.ReadAllText(HostsPath, new UTF8Encoding(false)); }
                catch (DecoderFallbackException) { text = File.ReadAllText(HostsPath, Encoding.Default); }
                _dirty = false;
                _rtb.Text = text;
                Colorize();
                UpdateStats(text);
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("读取 hosts 失败：需要管理员权限。\n请右键 GeekHub 平台选择「以管理员身份运行」。",
                    "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (IOException ex)
            {
                MessageBox.Show("hosts 文件被占用（可能被其他编辑器锁定）：" + ex.Message,
                    "读取失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 简单逐行着色：注释灰、有效映射黑
        private void Colorize()
        {
            _rtb.SuspendLayout();
            foreach (var line in _rtb.Lines)
            {
                int idx = _rtb.Find(line, _rtb.Text.IndexOf(line, StringComparison.Ordinal), RichTextBoxFinds.MatchCase);
                if (idx < 0) continue;
                var t = line.TrimStart();
                _rtb.SelectionStart = idx;
                _rtb.SelectionLength = line.Length;
                _rtb.SelectionColor = t.StartsWith("#") || t.Length == 0 ? Color.Gray : Color.Black;
            }
            _rtb.SelectionStart = 0;
            _rtb.SelectionLength = 0;
            _rtb.SelectionColor = _rtb.ForeColor;
            _rtb.ResumeLayout();
        }

        private void UpdateStats(string text)
        {
            int valid = 0, comments = 0;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("#")) { comments++; continue; }
                // 去掉行内注释后看是否有两个 token
                var body = line.Split('#')[0].Trim();
                if (body.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length >= 2)
                    valid++;
            }
            _lblStat.Text = string.Format("有效映射 {0} 条  |  注释 {1} 行  |  总行数 {2}", valid, comments,
                text.Split('\n').Length);
        }

        private void OnAddMapping(object sender, EventArgs e)
        {
            string ip = _txtIp.Text.Trim();
            string domain = _txtDomain.Text.Trim();
            if (domain.Length == 0)
            {
                MessageBox.Show("请输入域名", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!IsValidIp(ip))
            {
                MessageBox.Show("IP 格式不正确（可用 0.0.0.0 屏蔽域名）", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _rtb.AppendText("\r\n" + ip + " " + domain);
            _dirty = true;
            Colorize();
            _txtDomain.Clear();
        }

        private static bool IsValidIp(string s)
        {
            var p = s.Split('.');
            if (p.Length != 4) return false;
            int v;
            return p.All(x => int.TryParse(x, out v) && v >= 0 && v <= 255);
        }

        private void OnSave(object sender, EventArgs e)
        {
            try
            {
                // 先备份再写回
                var backup = Path.Combine(
                    Path.GetDirectoryName(HostsPath),
                    "hosts.bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                if (File.Exists(HostsPath))
                    File.Copy(HostsPath, backup, true);

                File.WriteAllText(HostsPath, _rtb.Text, new UTF8Encoding(false));
                _dirty = false;
                MessageBox.Show("已保存，备份文件：" + Path.GetFileName(backup) +
                    "\n建议点击「刷新 DNS 缓存」使修改生效。", "完成",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("保存失败：需要管理员权限！\n\n解决办法：\n1. 右键 GeekHub 平台 → 以管理员身份运行；\n2. 或点击「复制全部内容」后手动粘贴到 hosts 文件。",
                    "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (IOException ex)
            {
                MessageBox.Show("保存失败：hosts 文件被占用（请关闭占用它的编辑器/杀软后再试）。\n" + ex.Message,
                    "文件被占用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnFlushDns(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            btn.Enabled = false;
            Task.Run(() =>
            {
                var psi = new ProcessStartInfo("ipconfig", "/flushdns")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.Default
                };
                try
                {
                    using (var p = Process.Start(psi))
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(10000);
                        return output;
                    }
                }
                catch (Exception ex) { return "执行失败：" + ex.Message; }
            }).ContinueWith(t =>
            {
                btn.Enabled = true;
                MessageBox.Show(t.Result, "刷新 DNS 缓存", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void OnRestore(object sender, EventArgs e)
        {
            if (!File.Exists(SnapshotPath))
            {
                MessageBox.Show("未找到初始快照（%LOCALAPPDATA%\\GeekHubTools\\HostsEditor\\hosts.initial），可能是首次记录时权限不足。",
                    "无法恢复", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var r = MessageBox.Show("将恢复到本工具首次启动时记录的初始内容，确定？",
                "恢复默认", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            try
            {
                string text = File.ReadAllText(SnapshotPath, new UTF8Encoding(false));
                _rtb.Text = text;
                _dirty = true;
                Colorize();
                UpdateStats(text);
                MessageBox.Show("已载入初始内容，请点击「保存」写回 hosts 文件。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("恢复失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_dirty && _rtb.Text.Length > 0)
            {
                var r = MessageBox.Show("内容已修改但未保存，确定关闭？", "提示",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.No) { e.Cancel = true; return; }
            }
            base.OnFormClosing(e);
        }
    }
}
