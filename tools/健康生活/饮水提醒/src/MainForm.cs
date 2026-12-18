using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Text;
using System.Windows.Forms;

namespace WaterReminder
{
    public class MainForm : Form
    {
        NumericUpDown numInterval, numGoal;
        Button btnDrink, btnReset;
        ProgressBar progress;
        Label lblCount, lblNext;
        NotifyIcon tray;
        Timer tmrRemind, tmrDate;
        int todayCount;
        DateTime remindAt;

        string Dir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "饮水提醒");
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "饮水提醒";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(480, 360);
            MinimumSize = new Size(440, 320);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var pnCfg = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            pnCfg.Controls.Add(new Label { Text = "提醒间隔(分钟)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            numInterval = new NumericUpDown { Minimum = 1, Maximum = 720, Value = 60, Width = 70 };
            numInterval.ValueChanged += (s, e) => { ResetRemindTimer(); SaveSettings(); };
            pnCfg.Controls.Add(numInterval);
            pnCfg.Controls.Add(new Label { Text = "    每日目标(杯)：", AutoSize = true, Margin = new Padding(8, 6, 0, 0) });
            numGoal = new NumericUpDown { Minimum = 1, Maximum = 30, Value = 8, Width = 60 };
            numGoal.ValueChanged += (s, e) => { RefreshUI(); SaveSettings(); };
            pnCfg.Controls.Add(numGoal);
            root.Controls.Add(pnCfg);

            lblCount = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold), ForeColor = Color.DarkCyan, Margin = new Padding(0, 10, 0, 0) };
            root.Controls.Add(lblCount);

            btnDrink = new Button { Text = "💧 喝了一杯 (+1)", Height = 64, Dock = DockStyle.Top, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), BackColor = Color.FromArgb(220, 240, 255) };
            btnDrink.Click += (s, e) => AddOne();
            root.Controls.Add(btnDrink);

            progress = new ProgressBar { Height = 22, Dock = DockStyle.Top, Margin = new Padding(0, 8, 0, 0) };
            root.Controls.Add(progress);

            lblNext = new Label { AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0) };
            root.Controls.Add(lblNext);

            var pnBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            btnReset = new Button { Text = "今日清零", AutoSize = true };
            btnReset.Click += (s, e) =>
            {
                if (MessageBox.Show("确定清零今日已喝杯数吗？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    todayCount = 0; SaveLog(); RefreshUI(); ResetRemindTimer();
                }
            };
            var lblTip = new Label { Text = "关闭窗口 = 最小化到托盘，到点气泡提醒", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(10, 6, 0, 0) };
            pnBtn.Controls.Add(btnReset);
            pnBtn.Controls.Add(lblTip);
            root.Controls.Add(pnBtn);

            Controls.Add(root);

            // 托盘图标
            tray = new NotifyIcon
            {
                Icon = Icon,
                Text = "饮水提醒",
                Visible = true,
                ContextMenuStrip = MakeTrayMenu()
            };
            tray.DoubleClick += (s, e) => RestoreWindow();

            // 提醒定时器：1 秒 tick 检查是否到点
            tmrRemind = new Timer { Interval = 1000 };
            tmrRemind.Tick += (s, e) => CheckRemind();

            // 每分钟检查日期变化（跨天自动清零）
            tmrDate = new Timer { Interval = 60000 };
            tmrDate.Tick += (s, e) => LoadToday(true);

            Load += (s, e) => { LoadToday(false); ResetRemindTimer(); };
            Resize += (s, e) => { if (WindowState == FormWindowState.Minimized) Hide(); };
            FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                    tray.ShowBalloonTip(1500, "饮水提醒", "已最小化到托盘，双击图标重新打开。", ToolTipIcon.Info);
                }
                else
                {
                    tray.Visible = false;
                }
            };
        }

        ContextMenuStrip MakeTrayMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("打开主窗口", null, (s, e) => RestoreWindow());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("喝一杯 (+1)", null, (s, e) => AddOne());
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

        void LoadToday(bool checkDate)
        {
            try
            {
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                int count = 0;
                string path = Path.Combine(Dir(), "log.txt");
                if (File.Exists(path))
                {
                    foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        var p = line.Split(',');
                        if (p.Length >= 2 && p[0].Trim() == today)
                            int.TryParse(p[1].Trim(), out count);
                    }
                }
                todayCount = count;
                RefreshUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取饮水记录失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void SaveLog()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                string path = Path.Combine(Dir(), "log.txt");
                var lines = new StringBuilder();
                if (File.Exists(path))
                {
                    // 只保留最近 60 天，避免无限增长
                    string[] old = File.ReadAllLines(path, Encoding.UTF8);
                    string today = DateTime.Now.ToString("yyyy-MM-dd");
                    foreach (var l in old)
                        if (!string.IsNullOrWhiteSpace(l) && !l.StartsWith(today)) lines.AppendLine(l);
                }
                lines.AppendLine(DateTime.Now.ToString("yyyy-MM-dd") + "," + todayCount);
                File.WriteAllText(path, lines.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存饮水记录失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                File.WriteAllText(Path.Combine(Dir(), "settings.txt"),
                    numInterval.Value + "\n" + numGoal.Value, Encoding.UTF8);
            }
            catch { /* 设置保存失败不影响使用 */ }
        }

        void LoadSettings()
        {
            try
            {
                string path = Path.Combine(Dir(), "settings.txt");
                if (!File.Exists(path)) return;
                var lines = File.ReadAllLines(path, Encoding.UTF8);
                decimal v;
                if (lines.Length >= 1 && decimal.TryParse(lines[0].Trim(), out v)) numInterval.Value = Math.Max(numInterval.Minimum, Math.Min(numInterval.Maximum, v));
                if (lines.Length >= 2 && decimal.TryParse(lines[1].Trim(), out v)) numGoal.Value = Math.Max(numGoal.Minimum, Math.Min(numGoal.Maximum, v));
            }
            catch { /* 忽略 */ }
        }

        void ResetRemindTimer()
        {
            remindAt = DateTime.Now.AddMinutes((double)numInterval.Value);
            tmrRemind.Start();
            RefreshUI();
        }

        void CheckRemind()
        {
            if (DateTime.Now >= remindAt)
            {
                try
                {
                    tray.ShowBalloonTip(5000, "该喝水了 💧",
                        string.Format("今日已喝 {0}/{1} 杯，起来喝杯水休息一下吧！", todayCount, (int)numGoal.Value),
                        ToolTipIcon.Info);
                    SystemSounds.Asterisk.Play();
                }
                catch { /* 气泡失败忽略 */ }
                ResetRemindTimer();
            }
            RefreshUI();
        }

        void AddOne()
        {
            todayCount++;
            SaveLog();
            RefreshUI();
            if (todayCount == (int)numGoal.Value)
                tray.ShowBalloonTip(3000, "目标达成 🎉", "今日饮水目标已达成，继续保持！", ToolTipIcon.Info);
        }

        void RefreshUI()
        {
            lblCount.Text = string.Format("今日已喝：{0} / {1} 杯", todayCount, (int)numGoal.Value);
            progress.Maximum = (int)numGoal.Value;
            progress.Value = Math.Min(todayCount, progress.Maximum);
            double mins = (remindAt - DateTime.Now).TotalMinutes;
            lblNext.Text = remindAt == default(DateTime) ? "" :
                (mins > 0 ? string.Format("下次提醒：{0:F0} 分钟后（{1:HH:mm}）", mins, remindAt) : "提醒即将触发…");
            tray.Text = string.Format("饮水提醒 {0}/{1} 杯", todayCount, (int)numGoal.Value);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LoadSettings();
            LoadToday(false);
            ResetRemindTimer();
            tmrDate.Start();
        }
    }
}
