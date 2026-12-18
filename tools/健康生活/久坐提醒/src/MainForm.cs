using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Text;
using System.Windows.Forms;

namespace SedentaryReminder
{
    public class MainForm : Form
    {
        NumericUpDown numInterval;
        CheckBox chkBalloon, chkPopup, chkSound;
        Label lblStats, lblNext, lblPause;
        Button btnPause, btnResetTimer;
        NotifyIcon tray;
        Timer tmrCheck, tmrPause;
        DateTime remindAt;
        DateTime pauseUntil = DateTime.MinValue;
        int todayReminds;
        DateTime sittingSince;

        string Dir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "久坐提醒");
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "久坐提醒";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(500, 420);
            MinimumSize = new Size(460, 380);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var pnCfg = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            pnCfg.Controls.Add(new Label { Text = "提醒间隔(分钟)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            numInterval = new NumericUpDown { Minimum = 1, Maximum = 480, Value = 45, Width = 70 };
            numInterval.ValueChanged += (s, e) => { ResetTimer(); SaveSettings(); };
            pnCfg.Controls.Add(numInterval);
            root.Controls.Add(pnCfg);

            var pnWays = new GroupBox { Text = "提醒方式（可多选）", AutoSize = true, Width = 440, Padding = new Padding(8) };
            var flp = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            chkBalloon = new CheckBox { Text = "托盘气泡", Checked = true, AutoSize = true };
            chkPopup = new CheckBox { Text = "置顶小提醒窗", Checked = true, AutoSize = true };
            chkSound = new CheckBox { Text = "提示音", Checked = true, AutoSize = true };
            foreach (var c in new[] { chkBalloon, chkPopup, chkSound }) c.CheckedChanged += (s, e) => SaveSettings();
            flp.Controls.AddRange(new Control[] { chkBalloon, chkPopup, chkSound });
            pnWays.Controls.Add(flp);
            root.Controls.Add(pnWays);

            lblStats = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 8, 0, 0) };
            root.Controls.Add(lblStats);

            lblNext = new Label { AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblNext);

            lblPause = new Label { AutoSize = true, ForeColor = Color.OrangeRed, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblPause);

            var pnBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
            btnPause = new Button { Text = "暂停 1 小时", AutoSize = true };
            btnPause.Click += (s, e) =>
            {
                pauseUntil = DateTime.Now.AddHours(1);
                tmrPause.Start();
                lblPause.Text = "已暂停提醒至 " + pauseUntil.ToString("HH:mm");
            };
            btnResetTimer = new Button { Text = "刚活动过，重新计时", AutoSize = true };
            btnResetTimer.Click += (s, e) => ResetTimer();
            var lblTip = new Label { Text = "关闭窗口 = 最小化到托盘", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(10, 6, 0, 0) };
            pnBtn.Controls.Add(btnPause);
            pnBtn.Controls.Add(btnResetTimer);
            pnBtn.Controls.Add(lblTip);
            root.Controls.Add(pnBtn);

            Controls.Add(root);

            tray = new NotifyIcon
            {
                Icon = Icon,
                Text = "久坐提醒",
                Visible = true,
                ContextMenuStrip = MakeTrayMenu()
            };
            tray.DoubleClick += (s, e) => RestoreWindow();

            tmrCheck = new Timer { Interval = 1000 };
            tmrCheck.Tick += (s, e) => Check();
            tmrPause = new Timer { Interval = 1000 };
            tmrPause.Tick += (s, e) => CheckPause();

            Shown += (s, e) => { LoadSettings(); LoadToday(); ResetTimer(); tmrCheck.Start(); };
            Resize += (s, e) => { if (WindowState == FormWindowState.Minimized) Hide(); };
            FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                }
                else tray.Visible = false;
            };
        }

        ContextMenuStrip MakeTrayMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("打开主窗口", null, (s, e) => RestoreWindow());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("刚活动过，重新计时", null, (s, e) => ResetTimer());
            menu.Items.Add("暂停 1 小时", null, (s, e) =>
            {
                pauseUntil = DateTime.Now.AddHours(1);
                tmrPause.Start();
                lblPause.Text = "已暂停提醒至 " + pauseUntil.ToString("HH:mm");
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => { tray.Visible = false; Application.Exit(); });
            return menu;
        }

        void RestoreWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        void ResetTimer()
        {
            remindAt = DateTime.Now.AddMinutes((double)numInterval.Value);
            sittingSince = DateTime.Now;
            RefreshUI();
        }

        void Check()
        {
            // 跨天自动清零
            LoadToday();
            if (DateTime.Now >= remindAt)
            {
                DoRemind();
                ResetTimer();
            }
            RefreshUI();
        }

        void DoRemind()
        {
            todayReminds++;
            SaveToday();
            try
            {
                if (chkBalloon.Checked)
                    tray.ShowBalloonTip(5000, "该起来活动了 🧍",
                        string.Format("已久坐 {0} 分钟，建议起身活动 2-3 分钟。", (int)numInterval.Value),
                        ToolTipIcon.Warning);
                if (chkSound.Checked)
                    SystemSounds.Exclamation.Play();
            }
            catch { /* 气泡/声音失败忽略 */ }
            if (chkPopup.Checked)
            {
                var w = new RemindPopup();
                w.Show();
            }
        }

        void CheckPause()
        {
            if (DateTime.Now < pauseUntil)
            {
                lblPause.Text = string.Format("提醒已暂停，剩余 {0:F0} 分钟", (pauseUntil - DateTime.Now).TotalMinutes);
                RefreshUI();
            }
            else
            {
                tmrPause.Stop();
                lblPause.Text = "";
                remindAt = DateTime.Now.AddMinutes((double)numInterval.Value);
            }
        }

        void LoadToday()
        {
            try
            {
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                int n = 0;
                string path = Path.Combine(Dir(), "log.txt");
                if (File.Exists(path))
                {
                    foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        var p = line.Split(',');
                        if (p.Length >= 2 && p[0].Trim() == today) int.TryParse(p[1].Trim(), out n);
                    }
                }
                todayReminds = n;
            }
            catch { /* 读取失败用 0 */ }
        }

        void SaveToday()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                string path = Path.Combine(Dir(), "log.txt");
                var sb = new StringBuilder();
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                if (File.Exists(path))
                    foreach (var l in File.ReadAllLines(path, Encoding.UTF8))
                        if (!string.IsNullOrWhiteSpace(l) && !l.StartsWith(today)) sb.AppendLine(l);
                sb.AppendLine(today + "," + todayReminds);
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch { /* 保存失败忽略 */ }
        }

        void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                File.WriteAllText(Path.Combine(Dir(), "settings.txt"),
                    numInterval.Value + "\n" + (chkBalloon.Checked ? 1 : 0) + "\n" +
                    (chkPopup.Checked ? 1 : 0) + "\n" + (chkSound.Checked ? 1 : 0), Encoding.UTF8);
            }
            catch { /* 忽略 */ }
        }

        void LoadSettings()
        {
            try
            {
                string path = Path.Combine(Dir(), "settings.txt");
                if (!File.Exists(path)) return;
                var lines = File.ReadAllLines(path, Encoding.UTF8);
                decimal v;
                if (lines.Length >= 1 && decimal.TryParse(lines[0].Trim(), out v))
                    numInterval.Value = Math.Max(numInterval.Minimum, Math.Min(numInterval.Maximum, v));
                if (lines.Length >= 2) chkBalloon.Checked = lines[1].Trim() == "1";
                if (lines.Length >= 3) chkPopup.Checked = lines[2].Trim() == "1";
                if (lines.Length >= 4) chkSound.Checked = lines[3].Trim() == "1";
            }
            catch { /* 忽略 */ }
        }

        void RefreshUI()
        {
            var sitting = DateTime.Now - sittingSince;
            lblStats.Text = string.Format("今日已提醒：{0} 次    本次连续久坐：{1:hh\\:mm\\:ss}", todayReminds, sitting);
            double mins = (remindAt - DateTime.Now).TotalMinutes;
            lblNext.Text = "下次提醒：约 " + Math.Max(0, mins).ToString("F0") + " 分钟后";
            tray.Text = string.Format("久坐提醒（今日 {0} 次）", todayReminds);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && tray != null) tray.Visible = false;
            base.Dispose(disposing);
        }
    }

    // 置顶小提醒窗：10 秒后自动关闭，也可点击关闭
    public class RemindPopup : Form
    {
        Timer tmrClose;
        public RemindPopup()
        {
            Text = "久坐提醒";
            Font = new Font("Microsoft YaHei UI", 10F);
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            Size = new Size(360, 150);
            StartPosition = FormStartPosition.Manual;
            var wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 20, wa.Bottom - Height - 20);
            TopMost = true;
            ShowInTaskbar = false;

            var lbl = new Label
            {
                Text = "🧍 您已经久坐一段时间了\n建议起身活动 2-3 分钟，看看远处放松眼睛。",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft YaHei UI", 10.5F)
            };
            var btn = new Button { Text = "知道了", Dock = DockStyle.Bottom, Height = 32 };
            btn.Click += (s, e) => Close();
            Controls.Add(lbl);
            Controls.Add(btn);

            tmrClose = new Timer { Interval = 10000 };
            tmrClose.Tick += (s, e) => Close();
            tmrClose.Start();
            FormClosed += (s, e) => tmrClose.Dispose();
        }
    }
}
