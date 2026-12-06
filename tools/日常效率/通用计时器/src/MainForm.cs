using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TimerTool
{
    public class MapTimer
    {
        public string Name;
        public int Minutes;
        public MapTimer(string n, int m) { Name = n; Minutes = m; }
    }

    public class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool FlashWindow(IntPtr hwnd, bool bInvert);

        private ListBox lstMaps;
        private Label lblTime, lblMap, lblStatus, lblToday;
        private ProgressBar progress;
        private Button btnStart, btnPause, btnReset, btnDock;
        private TextBox txtRemind;
        private CheckBox chkTop, chkSound;
        private NotifyIcon tray;
        private System.Windows.Forms.Timer tick, flashTimer;
        private List<MapTimer> maps = new List<MapTimer>();
        private int selected = -1;
        private TimeSpan remaining, total;
        private bool running, paused;
        private HashSet<int> fired = new HashSet<int>();
        private List<int> remindPoints = new List<int> { 10, 5, 3, 1 };
        private int todayCount, flashCount;
        private string today = "";

        private string DataDir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "通用计时器");
        private string SettingsFile => Path.Combine(DataDir, "settings.txt");
        private string StatsFile => Path.Combine(DataDir, "stats.txt");

        public MainForm()
        {
            Text = "通用计时器 · 地图倒计时";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(780, 540);
            MinimumSize = new Size(700, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormClosing += MainForm_FormClosing;
            KeyPreview = true;
            KeyDown += MainForm_KeyDown;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 左侧：地图列表
            var left = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            var lblMaps = new Label { Text = "地图预设（双击开始）", Dock = DockStyle.Top, Height = 28, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            lstMaps = new ListBox { Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 10F), IntegralHeight = false };
            lstMaps.DoubleClick += (s, e) => { if (lstMaps.SelectedIndex >= 0) SelectMap(lstMaps.SelectedIndex); };
            lstMaps.SelectedIndexChanged += (s, e) => { selected = lstMaps.SelectedIndex; UpdateMapLabel(); };
            var mapBtns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, FlowDirection = FlowDirection.LeftToRight };
            var bAdd = new Button { Text = "添加", Width = 66, Height = 30 };
            var bEdit = new Button { Text = "改", Width = 44, Height = 30 };
            var bDel = new Button { Text = "删", Width = 44, Height = 30 };
            bAdd.Click += (s, e) => EditMap(-1);
            bEdit.Click += (s, e) => { if (selected >= 0) EditMap(selected); };
            bDel.Click += (s, e) => DeleteMap();
            mapBtns.Controls.Add(bAdd); mapBtns.Controls.Add(bEdit); mapBtns.Controls.Add(bDel);
            left.Controls.Add(lstMaps); left.Controls.Add(mapBtns); left.Controls.Add(lblMaps);
            root.Controls.Add(left, 0, 0);

            // 右侧
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8 };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));   // 当前地图
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));  // 时间
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));   // 进度
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));   // 按钮
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));   // 提醒设置
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));   // 开关
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));   // 今日统计
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // 状态
            root.Controls.Add(right, 1, 0);

            lblMap = new Label { Text = "未选择地图", Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), ForeColor = Color.FromArgb(0, 122, 204) };
            right.Controls.Add(lblMap);

            lblTime = new Label
            {
                Text = "00:00", Dock = DockStyle.Fill, Font = new Font("Consolas", 50F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(0, 122, 204)
            };
            right.Controls.Add(lblTime);

            progress = new ProgressBar { Dock = DockStyle.Top, Height = 12, Maximum = 100, Value = 0, Margin = new Padding(0, 0, 0, 6) };
            right.Controls.Add(progress);

            var pnBtn = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            btnStart = new Button { Text = "开始 (F1)", Width = 110, Height = 36, BackColor = Color.FromArgb(0, 122, 204), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnPause = new Button { Text = "暂停 (F2)", Width = 100, Height = 36, Enabled = false };
            btnReset = new Button { Text = "重置 (F3)", Width = 90, Height = 36 };
            btnDock = new Button { Text = "大退到托盘 (F4)", Width = 140, Height = 36, BackColor = Color.FromArgb(46, 160, 67), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnStart.Click += (s, e) => StartTimer();
            btnPause.Click += (s, e) => PauseTimer();
            btnReset.Click += (s, e) => ResetTimer();
            btnDock.Click += (s, e) => DockToTray();
            pnBtn.Controls.Add(btnStart); pnBtn.Controls.Add(btnPause); pnBtn.Controls.Add(btnReset); pnBtn.Controls.Add(btnDock);
            right.Controls.Add(pnBtn);

            var pnRemind = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            pnRemind.Controls.Add(new Label { Text = "提前提醒（分钟，逗号分隔）：", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
            txtRemind = new TextBox { Text = "10,5,3,1", Width = 180, Height = 26, Margin = new Padding(0, 4, 0, 0) };
            txtRemind.TextChanged += (s, e) => { ParseRemind(); SaveSettings(); };
            pnRemind.Controls.Add(txtRemind);
            pnRemind.Controls.Add(new Label { Text = "  例：10,5,3,1 = 剩这些分钟时各提醒一次", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 8, 0, 0) });
            right.Controls.Add(pnRemind);

            var pnOpt = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            chkTop = new CheckBox { Text = "窗口置顶", AutoSize = true, Margin = new Padding(0, 8, 16, 0) };
            chkSound = new CheckBox { Text = "声音提醒", Checked = true, AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            chkTop.CheckedChanged += (s, e) => { TopMost = chkTop.Checked; SaveSettings(); };
            chkSound.CheckedChanged += (s, e) => SaveSettings();
            pnOpt.Controls.Add(chkTop); pnOpt.Controls.Add(chkSound);
            right.Controls.Add(pnOpt);

            lblToday = new Label { Text = "今日完成 0 局", Dock = DockStyle.Top, Height = 26, ForeColor = Color.FromArgb(46, 160, 67), Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            right.Controls.Add(lblToday);

            lblStatus = new Label { Text = "就绪 · 双击左侧地图开始倒计时", Dock = DockStyle.Top, Height = 50, ForeColor = Color.Gray, Padding = new Padding(0, 6, 0, 0) };
            right.Controls.Add(lblStatus);

            tick = new System.Windows.Forms.Timer { Interval = 200 };
            tick.Tick += Tick_Tick;
            flashTimer = new System.Windows.Forms.Timer { Interval = 500 };
            flashTimer.Tick += FlashTimer_Tick;

            tray = new NotifyIcon { Icon = SystemIcons.Application, Text = "通用计时器", Visible = true };
            tray.DoubleClick += (s, e) => { Show(); WindowState = FormWindowState.Normal; Activate(); };
            var menu = new ContextMenuStrip();
            menu.Items.Add("显示/隐藏", null, (s, e) => { Visible = !Visible; if (Visible) Activate(); });
            menu.Items.Add("开始/暂停", null, (s, e) => { if (running) PauseTimer(); else StartTimer(); });
            menu.Items.Add("重置", null, (s, e) => ResetTimer());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => { tray.Visible = false; Application.Exit(); });
            tray.ContextMenuStrip = menu;

            LoadData();
            RefreshMapList();
            ParseRemind();
            if (maps.Count > 0) lstMaps.SelectedIndex = 0;
            ResetTimer();
        }

        private void DefaultMaps()
        {
            maps.Clear();
            maps.Add(new MapTimer("零号大坝", 30));
            maps.Add(new MapTimer("长弓溪谷", 30));
            maps.Add(new MapTimer("航天基地", 35));
            maps.Add(new MapTimer("巴克什", 30));
            maps.Add(new MapTimer("潮汐监狱", 35));
            maps.Add(new MapTimer("攀升", 20));
            maps.Add(new MapTimer("烬区", 20));
            maps.Add(new MapTimer("临界点", 20));
        }

        private void RefreshMapList()
        {
            lstMaps.Items.Clear();
            foreach (var m in maps) lstMaps.Items.Add(m.Name + "  ·  " + m.Minutes + " 分钟");
            if (selected >= lstMaps.Items.Count) selected = lstMaps.Items.Count - 1;
            if (selected >= 0 && selected < lstMaps.Items.Count) lstMaps.SelectedIndex = selected;
            SaveSettings();
        }

        private void EditMap(int index)
        {
            string oldName = index >= 0 ? maps[index].Name : "";
            int oldMin = index >= 0 ? maps[index].Minutes : 30;
            using (var dlg = new Form())
            {
                dlg.Text = index >= 0 ? "修改地图" : "添加地图";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.Size = new Size(330, 165);
                dlg.MinimizeBox = false; dlg.MaximizeBox = false;
                var tb = new TextBox { Text = oldName, Left = 90, Top = 22, Width = 210 };
                var num = new NumericUpDown { Minimum = 1, Maximum = 600, Value = oldMin, Left = 90, Top = 56, Width = 100 };
                dlg.Controls.Add(new Label { Text = "地图名：", Left = 16, Top = 25, AutoSize = true });
                dlg.Controls.Add(new Label { Text = "时长(分)：", Left = 16, Top = 59, AutoSize = true });
                dlg.Controls.Add(tb); dlg.Controls.Add(num);
                var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Left = 110, Top = 92, Width = 80 };
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 200, Top = 92, Width = 80 };
                dlg.Controls.Add(ok); dlg.Controls.Add(cancel);
                dlg.AcceptButton = ok; dlg.CancelButton = cancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string name = tb.Text.Trim();
                if (string.IsNullOrEmpty(name)) { MessageBox.Show("请输入地图名", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                if (index >= 0) { maps[index].Name = name; maps[index].Minutes = (int)num.Value; }
                else { maps.Add(new MapTimer(name, (int)num.Value)); selected = maps.Count - 1; }
                RefreshMapList();
            }
        }

        private void DeleteMap()
        {
            if (selected < 0 || selected >= maps.Count) return;
            var m = maps[selected];
            if (MessageBox.Show("删除地图「" + m.Name + "」？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            tick.Stop(); running = false; flashTimer.Stop();
            maps.RemoveAt(selected);
            selected = maps.Count > 0 ? 0 : -1;
            RefreshMapList();
            ResetTimer();
        }

        private void SelectMap(int index)
        {
            selected = index;
            if (lstMaps.SelectedIndex != index) lstMaps.SelectedIndex = index;
            ResetTimer();
            StartTimer();
        }

        private void UpdateMapLabel()
        {
            if (selected >= 0 && selected < maps.Count)
                lblMap.Text = maps[selected].Name + "  ·  " + maps[selected].Minutes + " 分钟";
            else lblMap.Text = "未选择地图";
        }

        private void ParseRemind()
        {
            remindPoints.Clear();
            foreach (var p in txtRemind.Text.Split(new[] { ',', '，', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(p.Trim(), out int v) && v > 0) remindPoints.Add(v);
            remindPoints.Sort();
        }

        private void StartTimer()
        {
            if (selected < 0 || selected >= maps.Count)
            {
                MessageBox.Show("请先选择（或双击）一个地图", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (running && !paused) return;
            if (!running)
            {
                total = TimeSpan.FromMinutes(maps[selected].Minutes);
                remaining = total;
                fired.Clear();
            }
            running = true; paused = false;
            tick.Start();
            btnStart.Enabled = false; btnPause.Enabled = true; btnPause.Text = "暂停 (F2)";
            lblStatus.Text = "计时中 · 可以点「大退到托盘」，到点会提醒你";
            UpdateDisplay();
        }

        private void PauseTimer()
        {
            if (!running) return;
            paused = !paused;
            if (paused) { tick.Stop(); btnPause.Text = "继续 (F2)"; lblStatus.Text = "已暂停"; }
            else { tick.Start(); btnPause.Text = "暂停 (F2)"; lblStatus.Text = "计时中"; }
        }

        private void ResetTimer()
        {
            tick.Stop(); flashTimer.Stop(); running = false; paused = false;
            fired.Clear();
            total = selected >= 0 && selected < maps.Count ? TimeSpan.FromMinutes(maps[selected].Minutes) : TimeSpan.FromMinutes(30);
            remaining = total;
            btnStart.Enabled = true; btnPause.Enabled = false; btnPause.Text = "暂停 (F2)";
            lblStatus.Text = "就绪 · 双击左侧地图开始倒计时";
            lblTime.ForeColor = Color.FromArgb(0, 122, 204);
            UpdateMapLabel();
            UpdateDisplay();
        }

        private void Tick_Tick(object sender, EventArgs e)
        {
            if (paused) return;
            remaining = remaining.Subtract(TimeSpan.FromMilliseconds(tick.Interval));
            if (remaining <= TimeSpan.Zero) { remaining = TimeSpan.Zero; Finish(); return; }
            double leftMin = remaining.TotalMinutes;
            foreach (int rp in remindPoints)
            {
                if (leftMin <= rp && leftMin > rp - 0.05 && !fired.Contains(rp))
                {
                    fired.Add(rp);
                    Notify("还剩 " + rp + " 分钟", (selected >= 0 && selected < maps.Count ? maps[selected].Name : "地图") + " · 还剩 " + rp + " 分钟，准备进场！");
                }
            }
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            int secs = (int)Math.Ceiling(remaining.TotalSeconds);
            lblTime.Text = string.Format("{0:00}:{1:00}", secs / 60, secs % 60);
            double pct = total.TotalSeconds > 0 ? (1 - remaining.TotalSeconds / total.TotalSeconds) * 100 : 0;
            progress.Value = (int)Math.Max(0, Math.Min(100, pct));
            bool urgent = remaining.TotalMinutes <= 5;
            lblTime.ForeColor = urgent ? Color.FromArgb(192, 57, 43) : Color.FromArgb(0, 122, 204);
            tray.Text = "通用计时器 " + lblTime.Text + (selected >= 0 && selected < maps.Count ? " · " + maps[selected].Name : "");
        }

        private void Finish()
        {
            tick.Stop(); running = false; paused = false;
            btnStart.Enabled = true; btnPause.Enabled = false;
            lblStatus.Text = "时间到！可以进场了";
            progress.Value = 100;
            lblTime.ForeColor = Color.FromArgb(192, 57, 43);
            todayCount++; SaveStats(); UpdateToday();
            Notify("时间到 · 可以进场", (selected >= 0 && selected < maps.Count ? maps[selected].Name : "地图") + " 倒计时结束，进场吧！", true);
        }

        private void Notify(string title, string text, bool strong = false)
        {
            tray.ShowBalloonTip(strong ? 15000 : 8000, title, text, ToolTipIcon.Info);
            if (chkSound.Checked)
            {
                try
                {
                    SystemSounds.Asterisk.Play();
                    if (strong) for (int i = 0; i < 5; i++) { SystemSounds.Beep.Play(); System.Threading.Thread.Sleep(200); }
                }
                catch { }
            }
            if (!Visible || WindowState == FormWindowState.Minimized)
            {
                flashCount = strong ? 12 : 6;
                flashTimer.Start();
            }
            else if (strong) FlashWindow(Handle, true);
            lblStatus.Text = text;
        }

        private void FlashTimer_Tick(object sender, EventArgs e)
        {
            FlashWindow(Handle, true);
            if (--flashCount <= 0) flashTimer.Stop();
        }

        private void DockToTray()
        {
            Hide();
            tray.ShowBalloonTip(3000, "已大退到托盘", "倒计时继续运行，到点会提醒你", ToolTipIcon.Info);
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1) { StartTimer(); e.Handled = true; }
            else if (e.KeyCode == Keys.F2) { PauseTimer(); e.Handled = true; }
            else if (e.KeyCode == Keys.F3) { ResetTimer(); e.Handled = true; }
            else if (e.KeyCode == Keys.F4) { DockToTray(); e.Handled = true; }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; DockToTray(); }
        }

        private void LoadData()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    foreach (var line in File.ReadAllLines(SettingsFile))
                    {
                        if (line.StartsWith("map="))
                        {
                            var p = line.Substring(4).Split('|');
                            if (p.Length == 2 && int.TryParse(p[1], out int m)) maps.Add(new MapTimer(p[0], m));
                        }
                        else if (line.StartsWith("remind=")) txtRemind.Text = line.Substring(7);
                        else if (line.StartsWith("top=")) chkTop.Checked = line.Substring(4) == "1";
                        else if (line.StartsWith("sound=")) chkSound.Checked = line.Substring(6) == "1";
                    }
                }
                if (maps.Count == 0) DefaultMaps();
                if (File.Exists(StatsFile))
                {
                    var parts = File.ReadAllText(StatsFile).Split('|');
                    if (parts.Length == 2 && parts[0] == DateTime.Now.ToString("yyyy-MM-dd") && int.TryParse(parts[1], out int c)) todayCount = c;
                }
            }
            catch { if (maps.Count == 0) DefaultMaps(); }
            today = DateTime.Now.ToString("yyyy-MM-dd");
            UpdateToday();
            TopMost = chkTop.Checked;
        }

        private void SaveSettings()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                var lines = new List<string>();
                foreach (var m in maps) lines.Add("map=" + m.Name + "|" + m.Minutes);
                lines.Add("remind=" + txtRemind.Text);
                lines.Add("top=" + (chkTop.Checked ? "1" : "0"));
                lines.Add("sound=" + (chkSound.Checked ? "1" : "0"));
                File.WriteAllLines(SettingsFile, lines);
            }
            catch { }
        }

        private void SaveStats()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                today = DateTime.Now.ToString("yyyy-MM-dd");
                File.WriteAllText(StatsFile, today + "|" + todayCount);
            }
            catch { }
        }

        private void UpdateToday() { lblToday.Text = "今日完成 " + todayCount + " 局"; }
    }
}
