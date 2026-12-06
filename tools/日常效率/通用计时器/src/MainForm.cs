using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace TimerTool
{
    public class MainForm : Form
    {
        private Label lblTime, lblStatus;
        private Button btnStart, btnPause, btnReset;
        private NumericUpDown numMin, numSec;
        private ProgressBar progress;
        private NotifyIcon tray;
        private Timer tick;
        private TimeSpan remaining, total, elapsed;
        private bool running, paused, countUp;
        private RadioButton rbDown, rbUp;

        private string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "计时器", "settings.txt");

        public MainForm()
        {
            Text = "通用计时器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(420, 430);
            MinimumSize = new Size(380, 400);
            StartPosition = FormStartPosition.CenterScreen;
            FormClosing += MainForm_FormClosing;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(16) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // 模式
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100)); // 时间显示
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // 进度
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // 设置
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // 预设
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // 按钮
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // 状态
            Controls.Add(root);

            var pnMode = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0), FlowDirection = FlowDirection.LeftToRight };
            rbDown = new RadioButton { Text = "倒计时", Checked = true, AutoSize = true, Margin = new Padding(0, 4, 16, 0) };
            rbUp = new RadioButton { Text = "正计时", AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            rbDown.CheckedChanged += (s, e) => { countUp = rbUp.Checked; ResetTimer(); };
            pnMode.Controls.Add(rbDown); pnMode.Controls.Add(rbUp);
            root.Controls.Add(pnMode);

            lblTime = new Label
            {
                Text = "00:00", Font = new Font("Consolas", 44F, FontStyle.Bold),
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(0, 122, 204)
            };
            root.Controls.Add(lblTime);

            progress = new ProgressBar { Dock = DockStyle.Top, Height = 12, Maximum = 100, Value = 0, Margin = new Padding(0, 0, 0, 10) };
            root.Controls.Add(progress);

            var pnSet = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            pnSet.Controls.Add(new Label { Text = "分：", AutoSize = true, Margin = new Padding(0, 6, 2, 0) });
            numMin = new NumericUpDown { Minimum = 0, Maximum = 999, Value = 25, Width = 64 };
            pnSet.Controls.Add(numMin);
            pnSet.Controls.Add(new Label { Text = "  秒：", AutoSize = true, Margin = new Padding(6, 6, 2, 0) });
            numSec = new NumericUpDown { Minimum = 0, Maximum = 59, Value = 0, Width = 56 };
            pnSet.Controls.Add(numSec);
            pnSet.Controls.Add(new Label { Text = "  （倒计时时长）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(4, 6, 0, 0) });
            root.Controls.Add(pnSet);

            var pnPreset = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 10) };
            pnPreset.Controls.Add(new Label { Text = "快捷：", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
            foreach (int m in new[] { 1, 5, 15, 25, 45 })
            {
                var b = new Button { Text = m + " 分钟", AutoSize = true, Margin = new Padding(2, 0, 2, 0) };
                int mm = m;
                b.Click += (s, e) => { numMin.Value = mm; numSec.Value = 0; ResetTimer(); };
                pnPreset.Controls.Add(b);
            }
            root.Controls.Add(pnPreset);

            var pnBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            btnStart = new Button { Text = "开始", Width = 92, Height = 34, BackColor = Color.FromArgb(0, 122, 204), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnPause = new Button { Text = "暂停", Width = 92, Height = 34, Enabled = false };
            btnReset = new Button { Text = "重置", Width = 92, Height = 34 };
            btnStart.Click += (s, e) => StartTimer();
            btnPause.Click += (s, e) => PauseTimer();
            btnReset.Click += (s, e) => ResetTimer();
            pnBtn.Controls.Add(btnStart); pnBtn.Controls.Add(btnPause); pnBtn.Controls.Add(btnReset);
            root.Controls.Add(pnBtn);

            lblStatus = new Label { Text = "就绪", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 10, 0, 0) };
            root.Controls.Add(lblStatus);

            tick = new Timer { Interval = 200 };
            tick.Tick += Tick_Tick;

            tray = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = "通用计时器",
                Visible = true
            };
            tray.DoubleClick += (s, e) => { Show(); WindowState = FormWindowState.Normal; Activate(); };
            var menu = new ContextMenuStrip();
            menu.Items.Add("显示/隐藏", null, (s, e) => { Visible = !Visible; if (Visible) Activate(); });
            menu.Items.Add("开始/暂停", null, (s, e) => { if (running) PauseTimer(); else StartTimer(); });
            menu.Items.Add("重置", null, (s, e) => ResetTimer());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => { tray.Visible = false; Application.Exit(); });
            tray.ContextMenuStrip = menu;

            LoadSettings();
            ResetTimer();
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                var lines = File.ReadAllLines(SettingsPath);
                foreach (var line in lines)
                {
                    var kv = line.Split('=');
                    if (kv.Length != 2) continue;
                    if (kv[0] == "min" && int.TryParse(kv[1], out int m)) numMin.Value = Math.Min(numMin.Maximum, Math.Max(numMin.Minimum, m));
                    if (kv[0] == "sec" && int.TryParse(kv[1], out int s)) numSec.Value = Math.Min(numSec.Maximum, Math.Max(numSec.Minimum, s));
                    if (kv[0] == "countUp") rbUp.Checked = kv[1] == "1";
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                var dir = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllLines(SettingsPath, new[]
                {
                    "min=" + numMin.Value,
                    "sec=" + numSec.Value,
                    "countUp=" + (rbUp.Checked ? "1" : "0")
                });
            }
            catch { }
        }

        private void StartTimer()
        {
            if (running && !paused) return;
            if (!running || remaining <= TimeSpan.Zero)
            {
                total = TimeSpan.FromMinutes((double)numMin.Value) + TimeSpan.FromSeconds((double)numSec.Value);
                if (!countUp && total <= TimeSpan.Zero) { MessageBox.Show("请设置大于 0 的时长", "计时器", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                remaining = countUp ? TimeSpan.Zero : total;
                elapsed = TimeSpan.Zero;
            }
            running = true; paused = false;
            tick.Start();
            btnStart.Enabled = false; btnPause.Enabled = true;
            btnPause.Text = "暂停";
            lblStatus.Text = countUp ? "正在正计时…" : "倒计时进行中…";
            numMin.Enabled = false; numSec.Enabled = false; rbDown.Enabled = false; rbUp.Enabled = false;
            SaveSettings();
        }

        private void PauseTimer()
        {
            if (!running) return;
            if (!paused)
            {
                paused = true; tick.Stop();
                btnPause.Text = "继续";
                lblStatus.Text = "已暂停";
            }
            else
            {
                paused = false; tick.Start();
                btnPause.Text = "暂停";
                lblStatus.Text = countUp ? "正在正计时…" : "倒计时进行中…";
            }
        }

        private void ResetTimer()
        {
            tick.Stop(); running = false; paused = false;
            total = TimeSpan.FromMinutes((double)numMin.Value) + TimeSpan.FromSeconds((double)numSec.Value);
            remaining = countUp ? TimeSpan.Zero : total;
            elapsed = TimeSpan.Zero;
            btnStart.Enabled = true; btnPause.Enabled = false; btnPause.Text = "暂停";
            numMin.Enabled = true; numSec.Enabled = true; rbDown.Enabled = true; rbUp.Enabled = true;
            lblStatus.Text = "就绪";
            UpdateDisplay();
        }

        private void Tick_Tick(object sender, EventArgs e)
        {
            if (countUp) elapsed = elapsed.Add(TimeSpan.FromMilliseconds(tick.Interval));
            else remaining = remaining.Subtract(TimeSpan.FromMilliseconds(tick.Interval));

            if (!countUp && remaining <= TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
                Finish();
                return;
            }
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            TimeSpan shown = countUp ? elapsed : remaining;
            int secs = (int)Math.Ceiling(shown.TotalSeconds);
            lblTime.Text = string.Format("{0:00}:{1:00}", secs / 60, secs % 60);
            if (countUp)
            {
                progress.Value = 100;
            }
            else
            {
                double pct = total.TotalSeconds > 0 ? (1 - shown.TotalSeconds / total.TotalSeconds) * 100 : 0;
                progress.Value = (int)Math.Max(0, Math.Min(100, pct));
                lblTime.ForeColor = shown.TotalSeconds <= 10 ? Color.FromArgb(192, 57, 43) : Color.FromArgb(0, 122, 204);
            }
            tray.Text = "计时器 " + lblTime.Text;
        }

        private void Finish()
        {
            tick.Stop(); running = false; paused = false;
            btnStart.Enabled = true; btnPause.Enabled = false;
            numMin.Enabled = true; numSec.Enabled = true; rbDown.Enabled = true; rbUp.Enabled = true;
            lblStatus.Text = "时间到！";
            progress.Value = 100;
            lblTime.ForeColor = Color.FromArgb(192, 57, 43);

            string label = numMin.Value > 0 ? numMin.Value + " 分 " + numSec.Value + " 秒" : numSec.Value + " 秒";
            tray.ShowBalloonTip(10000, "计时器 · 时间到", label + " 已结束", ToolTipIcon.Info);
            try { SystemSounds.Asterisk.Play(); } catch { }
            try
            {
                for (int i = 0; i < 3; i++) { SystemSounds.Beep.Play(); System.Threading.Thread.Sleep(180); }
            }
            catch { }
            MessageBox.Show(this, "⏰ 时间到！\n\n" + label + " 已结束", "计时器", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                tray.ShowBalloonTip(2000, "计时器", "已最小化到托盘，双击图标可恢复", ToolTipIcon.Info);
            }
        }
    }
}
