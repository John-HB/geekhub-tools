using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TimerTool
{
    public class MapTimer
    {
        public string Name;
        public int Minutes;      // 对局总时长
        public int EnterEarly;   // 提前几分钟进场（默认10）
        public MapTimer(string n, int m, int early)
        {
            Name = n; Minutes = m; EnterEarly = early > 0 ? early : 10;
        }
        public int EnterAtMinutes => Math.Max(0, Minutes - EnterEarly);
    }

    public class MainForm : Form
    {
        [DllImport("user32.dll")] private static extern bool FlashWindow(IntPtr hwnd, bool bInvert);
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        // ===== 科技风配色 =====
        private static readonly Color C_BG = Color.FromArgb(10, 14, 20);
        private static readonly Color C_PANEL = Color.FromArgb(18, 24, 33);
        private static readonly Color C_PANEL2 = Color.FromArgb(24, 32, 44);
        private static readonly Color C_CYAN = Color.FromArgb(0, 212, 255);
        private static readonly Color C_GREEN = Color.FromArgb(0, 255, 136);
        private static readonly Color C_RED = Color.FromArgb(255, 51, 102);
        private static readonly Color C_TEXT = Color.FromArgb(201, 209, 217);
        private static readonly Color C_DIM = Color.FromArgb(110, 118, 129);
        private static readonly Color C_GRID = Color.FromArgb(26, 34, 48);

        private Font fTitle, fBig, fLabel, fSmall, fMono, fChip;
        private System.Windows.Forms.Timer tick, flashTimer, uiTimer;
        private NotifyIcon tray;
        private List<MapTimer> maps = new List<MapTimer>();
        private int selected = -1, hoverMap = -1, hoverBtn = -1, hoverChip = -1;
        private TimeSpan remaining, total;
        private bool running, paused;
        private HashSet<int> fired = new HashSet<int>();
        private int todayCount, flashCount;
        private bool topMost, soundOn = true;
        private string statusText = "就绪 · 双击地图开始倒计时";
        private List<Rectangle> mapRects = new List<Rectangle>();
        private List<Rectangle> btnRects = new List<Rectangle>();
        private List<Rectangle> chipRects = new List<Rectangle>();
        private Rectangle rcTop, rcSound;
        private int scroll = 0;

        private string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "通用计时器");
        private string SettingsFile => Path.Combine(DataDir, "settings.txt");
        private string StatsFile => Path.Combine(DataDir, "stats.txt");

        public MainForm()
        {
            Text = "通用计时器";
            ClientSize = new Size(860, 560);
            MinimumSize = new Size(760, 500);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = C_BG;

            fTitle = new Font("Consolas", 15F, FontStyle.Bold);
            fBig = new Font("Consolas", 46F, FontStyle.Bold);
            fMono = new Font("Consolas", 12F, FontStyle.Bold);
            fLabel = new Font("Microsoft YaHei UI", 11F);
            fSmall = new Font("Microsoft YaHei UI", 9F);
            fChip = new Font("Consolas", 10F, FontStyle.Bold);

            tick = new System.Windows.Forms.Timer { Interval = 200 }; tick.Tick += Tick_Tick;
            flashTimer = new System.Windows.Forms.Timer { Interval = 500 }; flashTimer.Tick += FlashTimer_Tick;
            uiTimer = new System.Windows.Forms.Timer { Interval = 40 }; uiTimer.Tick += (s, e) => Invalidate();
            uiTimer.Start();

            tray = new NotifyIcon { Icon = SystemIcons.Application, Text = "通用计时器", Visible = true };
            tray.DoubleClick += (s, e) => { Show(); Activate(); };
            var menu = new ContextMenuStrip();
            menu.BackColor = C_PANEL; menu.ForeColor = C_TEXT;
            menu.Items.Add("显示 / 隐藏", null, (s, e) => { Visible = !Visible; if (Visible) Activate(); });
            menu.Items.Add("开始 / 暂停", null, (s, e) => { if (running) PauseTimer(); else StartTimer(); });
            menu.Items.Add("重置", null, (s, e) => ResetTimer());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => { tray.Visible = false; Application.Exit(); });
            tray.ContextMenuStrip = menu;

            MouseDown += MainForm_MouseDown;
            MouseMove += MainForm_MouseMove;
            MouseDoubleClick += MainForm_MouseDoubleClick;
            MouseWheel += MainForm_MouseWheel;
            KeyPreview = true; KeyDown += MainForm_KeyDown;

            LoadData();
            if (maps.Count > 0) selected = 0;
            ResetTimer();
        
        UiSkin.Skin(this);
}

        // ===== 绘制 =====
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C_BG);
            DrawGrid(g);
            DrawHeader(g);
            DrawMapPanel(g);
            DrawMainPanel(g);
            DrawFooter(g);
        }

        private void DrawGrid(Graphics g)
        {
            using (var p = new Pen(C_GRID, 1))
                for (int x = 0; x < Width; x += 32) g.DrawLine(p, x, 0, x, Height);
            using (var p = new Pen(C_GRID, 1))
                for (int y = 0; y < Height; y += 32) g.DrawLine(p, 0, y, Width, y);
        }

        private void DrawHeader(Graphics g)
        {
            var r = new Rectangle(0, 0, Width, 52);
            using (var br = new SolidBrush(C_PANEL)) g.FillRectangle(br, r);
            using (var p = new Pen(C_CYAN, 2)) g.DrawLine(p, 0, 51, Width, 51);
            DrawGlowText(g, "TACTICAL TIMER", fTitle, C_CYAN, 18, 14, 8);
            g.DrawString("// 地图倒计时系统", fSmall, new SolidBrush(C_DIM), 210, 18);
            // 右上角状态灯
            using (var br = new SolidBrush(running ? C_GREEN : C_DIM)) g.FillEllipse(br, Width - 40, 20, 10, 10);
            g.DrawString(running ? "RUNNING" : "STANDBY", fChip, new SolidBrush(running ? C_GREEN : C_DIM), Width - 130, 19);
            // 关闭按钮
            g.DrawString("✕", fLabel, new SolidBrush(C_DIM), Width - 30, 15);
        }

        private void DrawMapPanel(Graphics g)
        {
            int px = 14, py = 64, pw = 232, ph = Height - 130;
            using (var br = new SolidBrush(C_PANEL)) g.FillRectangle(br, px, py, pw, ph);
            using (var p = new Pen(C_CYAN, 1)) g.DrawRectangle(p, px, py, pw, ph);
            g.DrawString("MAP PRESETS  /  地图预设", fSmall, new SolidBrush(C_CYAN), px + 12, py + 10);

            mapRects.Clear();
            int y = py + 34 - scroll;
            for (int i = 0; i < maps.Count; i++)
            {
                var mr = new Rectangle(px + 8, y, pw - 16, 46);
                if (mr.Bottom < py + 28 || mr.Top > py + ph - 8) { y += 50; continue; }
                mapRects.Add(mr);
                bool sel = i == selected, hov = i == hoverMap;
                using (var br = new SolidBrush(sel ? C_PANEL2 : (hov ? Color.FromArgb(22, 30, 42) : C_BG)))
                    g.FillRectangle(br, mr);
                if (sel) { using (var p = new Pen(C_CYAN, 1.5f)) g.DrawRectangle(p, mr); }
                else if (hov) { using (var p = new Pen(Color.FromArgb(50, 90, 110), 1)) g.DrawRectangle(p, mr); }
                using (var br = new SolidBrush(sel ? C_CYAN : C_DIM)) g.FillRectangle(br, mr.X, mr.Y + 6, 3, mr.Height - 12);
                g.DrawString(maps[i].Name, fLabel, new SolidBrush(sel ? Color.White : C_TEXT), mr.X + 14, mr.Y + 4);
                g.DrawString("对局 " + maps[i].Minutes + " 分 · 提前 " + maps[i].EnterEarly + " 分进场", fChip, new SolidBrush(sel ? C_CYAN : C_DIM), mr.X + 14, mr.Y + 25);
                if (sel && running) g.DrawString("▶", fChip, new SolidBrush(C_GREEN), mr.Right - 28, mr.Y + 12);
                y += 50;
            }
            // 底部操作
            int by = py + ph - 30;
            g.DrawString("[ + 添加   改   删 ]", fSmall, new SolidBrush(C_DIM), px + 12, by);
        }

        private void DrawMainPanel(Graphics g)
        {
            int px = 258, py = 64, pw = Width - 272, ph = Height - 130;
            using (var br = new SolidBrush(C_PANEL)) g.FillRectangle(br, px, py, pw, ph);
            using (var p = new Pen(Color.FromArgb(30, 50, 70), 1)) g.DrawRectangle(p, px, py, pw, ph);

            // 当前地图名
            string mapName = selected >= 0 && selected < maps.Count ? maps[selected].Name : "NO MAP SELECTED";
            DrawGlowText(g, mapName, new Font("Microsoft YaHei UI", 16F, FontStyle.Bold), C_CYAN, px + 20, py + 14, 6, 6);

            // 环形进度
            int cx = px + pw / 2, cy = py + 168, rad = 92;
            DrawRing(g, cx, cy, rad);

            // 大号时间（发光）
            int secs = (int)Math.Ceiling(remaining.TotalSeconds);
            string t = string.Format("{0:00}:{1:00}", secs / 60, secs % 60);
            Color tc = remaining.TotalMinutes <= 5 ? C_RED : C_CYAN;
            DrawGlowText(g, t, fBig, tc, cx - 74, cy - 30, 0, 10);

            // 状态
            g.DrawString(statusText, fSmall, new SolidBrush(C_DIM), cx - 200, cy + 72);

            // 控制按钮
            btnRects.Clear();
            string[] labels = { running ? "PAUSE" : "START", "RESET", "HIDE 大退" };
            Color[] cols = { C_CYAN, C_DIM, C_GREEN };
            int bx = px + 20, bwidth = 118, bgap = 10;
            for (int i = 0; i < labels.Length; i++)
            {
                var br = new Rectangle(bx + i * (bwidth + bgap), py + ph - 108, bwidth, 40);
                btnRects.Add(br);
                bool hov = i == hoverBtn;
                using (var b = new SolidBrush(hov ? Color.FromArgb(30, 44, 58) : C_PANEL2)) g.FillRectangle(b, br);
                using (var pen = new Pen(cols[i], hov ? 2 : 1)) g.DrawRectangle(pen, br);
                g.DrawString((i + 1) + "  " + labels[i], fMono, new SolidBrush(cols[i]), br.X + 12, br.Y + 11);
            }

            // 提前进场分钟数选择（当前地图）
            int early = selected >= 0 && selected < maps.Count ? maps[selected].EnterEarly : 10;
            g.DrawString("提前进场 / ENTER", fSmall, new SolidBrush(C_DIM), px + 20, py + ph - 54);
            chipRects.Clear();
            int[] presets = { 3, 5, 10, 15, 20 };
            int chipX = px + 140;
            foreach (int rp in presets)
            {
                var cr = new Rectangle(chipX, py + ph - 58, 44, 26);
                chipRects.Add(cr);
                bool on = early == rp;
                using (var b = new SolidBrush(on ? Color.FromArgb(0, 80, 100) : C_PANEL2)) g.FillRectangle(b, cr);
                using (var pen = new Pen(on ? C_CYAN : C_DIM, 1)) g.DrawRectangle(pen, cr);
                g.DrawString(rp + "m", fChip, new SolidBrush(on ? C_CYAN : C_DIM), cr.X + 10, cr.Y + 6);
                chipX += 50;
            }

            // 开关
            rcTop = new Rectangle(px + 20, py + ph - 22, 90, 18);
            rcSound = new Rectangle(px + 130, py + ph - 22, 90, 18);
            g.DrawString(topMost ? "◉ 置顶" : "○ 置顶", fSmall, new SolidBrush(topMost ? C_CYAN : C_DIM), rcTop.X, rcTop.Y);
            g.DrawString(soundOn ? "◉ 声音" : "○ 声音", fSmall, new SolidBrush(soundOn ? C_CYAN : C_DIM), rcSound.X, rcSound.Y);
        }

        private void DrawRing(Graphics g, int cx, int cy, int rad)
        {
            // 外轨道
            using (var p = new Pen(Color.FromArgb(30, 48, 64), 8)) g.DrawEllipse(p, cx - rad, cy - rad, rad * 2, rad * 2);
            // 刻度
            for (int a = 0; a < 360; a += 30)
            {
                double r = a * Math.PI / 180;
                int x1 = cx + (int)((rad + 12) * Math.Cos(r)), y1 = cy + (int)((rad + 12) * Math.Sin(r));
                int x2 = cx + (int)((rad + (a % 90 == 0 ? 20 : 16)) * Math.Cos(r)), y2 = cy + (int)((rad + (a % 90 == 0 ? 20 : 16)) * Math.Sin(r));
                using (var p = new Pen(C_DIM, 1)) g.DrawLine(p, x1, y1, x2, y2);
            }
            // 进度弧
            double pct = total.TotalSeconds > 0 ? (1 - remaining.TotalSeconds / total.TotalSeconds) : 0;
            Color arc = remaining.TotalMinutes <= 5 ? C_RED : C_CYAN;
            using (var p = new Pen(arc, 8))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawArc(p, cx - rad, cy - rad, rad * 2, rad * 2, -90, (float)(pct * 360));
            }
            // 发光点
            double ang = (-90 + pct * 360) * Math.PI / 180;
            int dx = cx + (int)(rad * Math.Cos(ang)), dy = cy + (int)(rad * Math.Sin(ang));
            using (var br = new SolidBrush(arc)) g.FillEllipse(br, dx - 5, dy - 5, 10, 10);
        }

        private void DrawFooter(Graphics g)
        {
            g.DrawString("F1 START   F2 PAUSE   F3 RESET   F4 HIDE", fChip, new SolidBrush(C_DIM), 18, Height - 26);
            g.DrawString("今日完成 " + todayCount + " 局", fSmall, new SolidBrush(C_GREEN), Width - 160, Height - 26);
        }

        private void DrawGlowText(Graphics g, string text, Font font, Color color, float x, float y, int glow = 6, int spread = 4)
        {
            for (int i = glow; i >= 1; i -= 2)
            {
                using (var br = new SolidBrush(Color.FromArgb(18, color.R, color.G, color.B)))
                    g.DrawString(text, font, br, x - i / 2, y - i / 2);
            }
            using (var br = new SolidBrush(color)) g.DrawString(text, font, br, x, y);
        }

        // ===== 交互 =====
        private void MainForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            // 标题栏拖动
            if (e.Y < 52) { if (e.X > Width - 40) { tray.Visible = false; Application.Exit(); return; } ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero); return; }
            // 地图
            for (int i = 0; i < mapRects.Count; i++)
                if (mapRects[i].Contains(e.Location)) { selected = i; Invalidate(); return; }
            // 地图底部添加按钮
            if (e.X > 26 && e.X < 70 && e.Y > Height - 96 && e.Y < Height - 74) { EditMap(-1); return; }
            if (e.X > 74 && e.X < 100 && e.Y > Height - 96 && e.Y < Height - 74 && selected >= 0) { EditMap(selected); return; }
            if (e.X > 104 && e.X < 130 && e.Y > Height - 96 && e.Y < Height - 74 && selected >= 0) { DeleteMap(); return; }
            // 控制按钮
            for (int i = 0; i < btnRects.Count; i++)
                if (btnRects[i].Contains(e.Location))
                {
                    if (i == 0) { if (running) PauseTimer(); else StartTimer(); }
                    else if (i == 1) ResetTimer();
                    else DockToTray();
                    return;
                }
            // 提前进场 chips：设置当前地图的提前分钟数
            for (int i = 0; i < chipRects.Count; i++)
                if (chipRects[i].Contains(e.Location))
                {
                    if (selected < 0 || selected >= maps.Count) { statusText = "请先选择地图"; return; }
                    maps[selected].EnterEarly = new[] { 3, 5, 10, 15, 20 }[i];
                    ResetTimer(); SaveSettings(); return;
                }
            if (rcTop.Contains(e.Location)) { topMost = !topMost; TopMost = topMost; SaveSettings(); return; }
            if (rcSound.Contains(e.Location)) { soundOn = !soundOn; SaveSettings(); return; }
        }

        private void MainForm_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            for (int i = 0; i < mapRects.Count; i++)
                if (mapRects[i].Contains(e.Location)) { selected = i; ResetTimer(); StartTimer(); return; }
        }

        private void MainForm_MouseMove(object sender, MouseEventArgs e)
        {
            int mh = -1, bh = -1, ch = -1;
            for (int i = 0; i < mapRects.Count; i++) if (mapRects[i].Contains(e.Location)) mh = i;
            for (int i = 0; i < btnRects.Count; i++) if (btnRects[i].Contains(e.Location)) bh = i;
            for (int i = 0; i < chipRects.Count; i++) if (chipRects[i].Contains(e.Location)) ch = i;
            if (mh != hoverMap || bh != hoverBtn || ch != hoverChip) { hoverMap = mh; hoverBtn = bh; hoverChip = ch; Invalidate(); }
        }

        private void MainForm_MouseWheel(object sender, MouseEventArgs e)
        {
            int max = Math.Max(0, maps.Count * 50 - (Height - 170));
            scroll = Math.Max(0, Math.Min(max, scroll - e.Delta / 3));
            Invalidate();
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1) StartTimer();
            else if (e.KeyCode == Keys.F2) PauseTimer();
            else if (e.KeyCode == Keys.F3) ResetTimer();
            else if (e.KeyCode == Keys.F4) DockToTray();
            else return;
            e.Handled = true;
        }

        // ===== 业务逻辑（保留） =====
        private void DefaultMaps()
        {
            // 时长由用户实测提供（2026-12-06）
            maps.Clear();
            maps.Add(new MapTimer("零号大坝·常规", 30, 10));
            maps.Add(new MapTimer("零号大坝·机密", 25, 10));
            maps.Add(new MapTimer("长弓溪谷·常规", 35, 10));
            maps.Add(new MapTimer("长弓溪谷·机密", 35, 10));
            maps.Add(new MapTimer("AZ3·常规", 30, 10));
            maps.Add(new MapTimer("AZ3·机密", 30, 10));
            maps.Add(new MapTimer("巴克什·常规", 30, 10));
            maps.Add(new MapTimer("巴克什·机密", 30, 10));
            maps.Add(new MapTimer("航天基地·常规", 30, 10));
            maps.Add(new MapTimer("航天基地·机密", 30, 10));
            maps.Add(new MapTimer("潮汐监狱", 30, 10));
            maps.Add(new MapTimer("攀升", 0, 10));
            maps.Add(new MapTimer("烬区", 0, 10));
            maps.Add(new MapTimer("临界点", 0, 10));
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
                dlg.Size = new Size(340, 170);
                dlg.BackColor = C_PANEL; dlg.ForeColor = C_TEXT;
                dlg.MinimizeBox = false; dlg.MaximizeBox = false;
                int oldEarly = index >= 0 ? maps[index].EnterEarly : 10;
                var tb = new TextBox { Text = oldName, Left = 100, Top = 18, Width = 220, BackColor = C_BG, ForeColor = C_TEXT, BorderStyle = BorderStyle.FixedSingle };
                var num = new NumericUpDown { Minimum = 1, Maximum = 600, Value = oldMin > 0 ? oldMin : 30, Left = 100, Top = 48, Width = 100, BackColor = C_BG, ForeColor = C_TEXT };
                var numEarly = new NumericUpDown { Minimum = 1, Maximum = 60, Value = oldEarly, Left = 100, Top = 78, Width = 100, BackColor = C_BG, ForeColor = C_TEXT };
                dlg.Size = new Size(340, 200);
                dlg.Controls.Add(new Label { Text = "地图名：", Left = 16, Top = 21, AutoSize = true });
                dlg.Controls.Add(new Label { Text = "对局时长(分)：", Left = 16, Top = 51, AutoSize = true });
                dlg.Controls.Add(new Label { Text = "提前进场(分)：", Left = 16, Top = 81, AutoSize = true });
                dlg.Controls.Add(tb); dlg.Controls.Add(num); dlg.Controls.Add(numEarly);
                var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Left = 100, Top = 132, Width = 80 };
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 195, Top = 132, Width = 80 };
                dlg.Controls.Add(ok); dlg.Controls.Add(cancel);
                dlg.AcceptButton = ok; dlg.CancelButton = cancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string name = tb.Text.Trim();
                if (string.IsNullOrEmpty(name)) return;
                if (index >= 0) { maps[index].Name = name; maps[index].Minutes = (int)num.Value; maps[index].EnterEarly = (int)numEarly.Value; }
                else { maps.Add(new MapTimer(name, (int)num.Value, (int)numEarly.Value)); selected = maps.Count - 1; }
                SaveSettings();
            }
        }

        private void DeleteMap()
        {
            if (selected < 0 || selected >= maps.Count) return;
            if (MessageBox.Show("删除「" + maps[selected].Name + "」？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            tick.Stop(); running = false;
            maps.RemoveAt(selected); selected = maps.Count > 0 ? 0 : -1;
            SaveSettings(); ResetTimer();
        }

        private void StartTimer()
        {
            if (selected < 0 || selected >= maps.Count) { statusText = "请先选择地图"; Invalidate(); return; }
            if (maps[selected].Minutes <= 0) { statusText = "请先设置该地图的对局时长（点「改」）"; Invalidate(); return; }
            if (running && !paused) return;
            if (!running) { total = TimeSpan.FromMinutes(maps[selected].EnterAtMinutes); remaining = total; fired.Clear(); }
            running = true; paused = false; tick.Start();
            statusText = "计时中 · F4 大退到托盘，到点提醒";
        }

        private void PauseTimer()
        {
            if (!running) return;
            paused = !paused;
            if (paused) { tick.Stop(); statusText = "已暂停"; }
            else { tick.Start(); statusText = "计时中"; }
        }

        private void ResetTimer()
        {
            tick.Stop(); flashTimer.Stop(); running = false; paused = false; fired.Clear();
            total = selected >= 0 && selected < maps.Count ? TimeSpan.FromMinutes(maps[selected].EnterAtMinutes) : TimeSpan.FromMinutes(20);
            remaining = total; statusText = "就绪 · 双击地图开始倒计时";
        }

        private void Tick_Tick(object sender, EventArgs e)
        {
            if (paused) return;
            remaining = remaining.Subtract(TimeSpan.FromMilliseconds(tick.Interval));
            if (remaining <= TimeSpan.Zero) { remaining = TimeSpan.Zero; Finish(); return; }
            // 最后 3/2/1 分钟各提醒一次
            double leftMin = remaining.TotalMinutes;
            foreach (int rp in new[] { 3, 2, 1 })
                if (leftMin <= rp && leftMin > rp - 0.05 && !fired.Contains(rp))
                {
                    fired.Add(rp);
                    Notify("还有 " + rp + " 分钟进场", (selected >= 0 && selected < maps.Count ? maps[selected].Name : "地图") + " · 还有 " + rp + " 分钟进场！");
                }
        }

        private void Finish()
        {
            tick.Stop(); running = false; paused = false;
            statusText = "进场时间到 · 快进游戏！";
            todayCount++; SaveStats();
            Notify("进场时间到", (selected >= 0 && selected < maps.Count ? maps[selected].Name : "地图") + " · 现在进场，对局还剩 " + (selected >= 0 && selected < maps.Count ? maps[selected].EnterEarly : 10) + " 分钟！", true);
        }

        private void Notify(string title, string text, bool strong = false)
        {
            tray.ShowBalloonTip(strong ? 15000 : 8000, title, text, ToolTipIcon.Info);
            if (soundOn) try { SystemSounds.Asterisk.Play(); if (strong) for (int i = 0; i < 5; i++) { SystemSounds.Beep.Play(); System.Threading.Thread.Sleep(180); } } catch { }
            if (!Visible || WindowState == FormWindowState.Minimized) { flashCount = strong ? 12 : 6; flashTimer.Start(); }
            else if (strong) FlashWindow(Handle, true);
            statusText = text;
        }

        private void FlashTimer_Tick(object sender, EventArgs e)
        {
            FlashWindow(Handle, true);
            if (--flashCount <= 0) flashTimer.Stop();
        }

        private void DockToTray()
        {
            Hide();
            tray.ShowBalloonTip(3000, "已大退到托盘", "倒计时继续运行，到点提醒你", ToolTipIcon.Info);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; DockToTray(); }
            base.OnFormClosing(e);
        }

        private void LoadData()
        {
            try
            {
                if (File.Exists(SettingsFile))
                    foreach (var line in File.ReadAllLines(SettingsFile))
                    {
                        if (line.StartsWith("map=")) { var p = line.Substring(4).Split('|'); if (int.TryParse(p[1], out int m)) { int e = p.Length > 2 && int.TryParse(p[2], out int ev) ? ev : 10; maps.Add(new MapTimer(p[0], m, e)); } }
                        else if (line.StartsWith("top=")) topMost = line.Substring(4) == "1";
                        else if (line.StartsWith("sound=")) soundOn = line.Substring(6) == "1";
                    }
                if (maps.Count == 0) DefaultMaps();
                if (File.Exists(StatsFile))
                {
                    var p = File.ReadAllText(StatsFile).Split('|');
                    if (p.Length == 2 && p[0] == DateTime.Now.ToString("yyyy-MM-dd") && int.TryParse(p[1], out int c)) todayCount = c;
                }
            }
            catch { if (maps.Count == 0) DefaultMaps(); }
            TopMost = topMost;
        }

        private void SaveSettings()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                var lines = new List<string>();
                foreach (var m in maps) lines.Add("map=" + m.Name + "|" + m.Minutes + "|" + m.EnterEarly);
                lines.Add("top=" + (topMost ? "1" : "0"));
                lines.Add("sound=" + (soundOn ? "1" : "0"));
                File.WriteAllLines(SettingsFile, lines);
            }
            catch { }
        }

        private void SaveStats()
        {
            try
            {
                if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
                File.WriteAllText(StatsFile, DateTime.Now.ToString("yyyy-MM-dd") + "|" + todayCount);
            }
            catch { }
        }
    }
}
