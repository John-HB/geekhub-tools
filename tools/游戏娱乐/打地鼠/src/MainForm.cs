using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace WhackMole
{
    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; }
    }

    public class Mole
    {
        public bool Visible;
        public int HideTick; // Environment.TickCount 时刻，到点自动缩回
    }

    public class Floater
    {
        public string Text;
        public float X, Y;
        public int Age;
        public Color Color;
    }

    public class MainForm : Form
    {
        private readonly Mole[] _moles = new Mole[9];
        private readonly List<Floater> _floaters = new List<Floater>();
        private readonly Random _rnd = new Random();
        private bool _playing;
        private int _score, _best;
        private int _endTick, _nextSpawnTick;
        private int _stayMs = 800, _spawnMs = 650; // 地鼠停留 / 弹出间隔
        private DbPanel _board;
        private ComboBox _cmbDiff;
        private Label _lblScore, _lblTime, _lblBest;
        private Timer _gameTimer, _animTimer;
        private static readonly int[,] DiffParam = { { 1200, 900 }, { 800, 650 }, { 500, 420 } };

        private static string BestPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "打地鼠");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "best.txt");
            }
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "打地鼠";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(640, 740);
            MinimumSize = new Size(580, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadBest();
            for (int i = 0; i < 9; i++) _moles[i] = new Mole();
            UpdateLabels();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 104 };
            var lblDiff = new Label { Text = "难度:", AutoSize = true, Location = new Point(16, 20) };
            _cmbDiff = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(58, 16), Width = 92 };
            _cmbDiff.Items.AddRange(new object[] { "简单", "普通", "困难" });
            _cmbDiff.SelectedIndex = 1;
            var btnStart = new Button { Text = "开始游戏", Location = new Point(170, 14), Size = new Size(110, 36) };
            btnStart.Click += OnStart;
            _lblScore = new Label { Text = "得分：0", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), AutoSize = true, Location = new Point(310, 18) };
            _lblTime = new Label { Text = "剩余：-- 秒", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), AutoSize = true, Location = new Point(310, 56), ForeColor = Color.Firebrick };
            _lblBest = new Label { Text = "最高分：0", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), AutoSize = true, Location = new Point(460, 18), ForeColor = Color.Goldenrod };
            var lblRule = new Label { Text = "命中 +10 分；点空地 -5 分（防乱点）；30 秒一局。", AutoSize = true, Location = new Point(170, 58), ForeColor = Color.Gray };
            top.Controls.AddRange(new Control[] { lblDiff, _cmbDiff, btnStart, _lblScore, _lblTime, _lblBest, lblRule });

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            var lblHint = new Label { Dock = DockStyle.Fill, Text = "地鼠自己缩回不算 Miss；点空白处会被扣分，看准了再下手！", TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray };
            bottom.Controls.Add(lblHint);

            _board = new DbPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(150, 205, 130), Cursor = Cursors.Hand };
            _board.Paint += BoardPaint;
            _board.MouseClick += BoardClick;
            _board.Resize += (s, e) => _board.Invalidate();

            Controls.Add(_board);
            Controls.Add(bottom);
            Controls.Add(top);

            // 逻辑时钟：生成、缩回、倒计时
            _gameTimer = new Timer { Interval = 50 };
            _gameTimer.Tick += GameTick;
            // 动画时钟：飘字
            _animTimer = new Timer { Interval = 33 };
            _animTimer.Tick += AnimTick;
            _animTimer.Start();
        }

        private void LoadBest()
        {
            try
            {
                if (File.Exists(BestPath))
                {
                    int v;
                    if (int.TryParse(File.ReadAllText(BestPath).Trim(), out v)) _best = Math.Max(0, v);
                }
            }
            catch { /* 最高分损坏时归零 */ }
        }

        private void SaveBest()
        {
            try { File.WriteAllText(BestPath, _best.ToString()); }
            catch { /* 最高分保存失败不影响游戏 */ }
        }

        private void UpdateLabels()
        {
            _lblScore.Text = "得分：" + _score;
            _lblBest.Text = "最高分：" + _best;
        }

        private void OnStart(object sender, EventArgs e)
        {
            int idx = Math.Max(0, Math.Min(2, _cmbDiff.SelectedIndex));
            _stayMs = DiffParam[idx, 0];   // 停留时间随难度递减
            _spawnMs = DiffParam[idx, 1];
            _score = 0;
            foreach (var m in _moles) m.Visible = false;
            _floaters.Clear();
            _playing = true;
            _nextSpawnTick = Environment.TickCount + 400;
            _endTick = Environment.TickCount + 30000; // 30 秒一局
            UpdateLabels();
            _gameTimer.Start();
            _board.Invalidate();
        }

        private void GameTick(object sender, EventArgs e)
        {
            if (!_playing) return;
            int now = Environment.TickCount;

            // 倒计时
            int left = (_endTick - now + 999) / 1000;
            _lblTime.Text = "剩余：" + Math.Max(0, left) + " 秒";
            if (left <= 0) { EndGame(); return; }

            // 生成地鼠
            if (now >= _nextSpawnTick)
            {
                var free = new List<int>();
                for (int i = 0; i < 9; i++)
                    if (!_moles[i].Visible) free.Add(i);
                if (free.Count > 0)
                {
                    int i = free[_rnd.Next(free.Count)];
                    _moles[i].Visible = true;
                    _moles[i].HideTick = now + _stayMs;
                }
                _nextSpawnTick = now + _spawnMs;
            }

            // 到点缩回（Miss 不扣分）
            for (int i = 0; i < 9; i++)
                if (_moles[i].Visible && now >= _moles[i].HideTick)
                    _moles[i].Visible = false;

            _board.Invalidate();
        }

        private void AnimTick(object sender, EventArgs e)
        {
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.Y -= 1.8f;
                f.Age++;
                if (f.Age > 30) _floaters.RemoveAt(i);
            }
            if (_floaters.Count > 0 || _playing) _board.Invalidate();
        }

        private void EndGame()
        {
            _playing = false;
            _gameTimer.Stop();
            foreach (var m in _moles) m.Visible = false;
            bool newRecord = _score > _best;
            if (newRecord) { _best = _score; SaveBest(); }
            UpdateLabels();
            _board.Invalidate();
            string msg = "时间到！本局得分：" + _score + "\n最高分：" + _best;
            if (newRecord) msg += "\n🏆 新纪录！";
            msg += "\n\n再来一局吗？";
            if (MessageBox.Show(msg, "本局结束", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                OnStart(null, null);
        }

        // 命中判定用的一组几何参数（与绘制一致）
        private void LayoutMetrics(out int cw, out int ch, out int holeRx, out int holeRy, out int bodyRx, out int bodyRy)
        {
            cw = _board.Width / 3;
            ch = _board.Height / 3;
            holeRx = Math.Min(76, cw / 3);
            holeRy = Math.Max(18, holeRx / 3);
            bodyRx = Math.Max(24, (int)(holeRx * 0.58));
            bodyRy = Math.Max(30, (int)(holeRx * 0.68));
        }

        private void BoardClick(object sender, MouseEventArgs e)
        {
            if (!_playing) return;
            int cw, ch, holeRx, holeRy, bodyRx, bodyRy;
            LayoutMetrics(out cw, out ch, out holeRx, out holeRy, out bodyRx, out bodyRy);
            int col = e.X / cw, row = e.Y / ch;
            if (col < 0 || col > 2 || row < 0 || row > 2) return;
            int idx = row * 3 + col;
            int hx = cw * col + cw / 2;
            int hy = ch * row + (int)(ch * 0.62);
            var mole = _moles[idx];
            if (mole.Visible)
            {
                double dx = (e.X - hx) / (double)bodyRx;
                double dy = (e.Y - (hy - bodyRy)) / (double)bodyRy; // 地鼠身体中心在洞口上方
                if (dx * dx + dy * dy <= 1.3)
                {
                    _score += 10;
                    mole.Visible = false;
                    AddFloater("+10", e.X, e.Y - 14, Color.FromArgb(20, 90, 20));
                    try { SystemSounds.Asterisk.Play(); }
                    catch { /* 无声设备忽略 */ }
                    UpdateLabels();
                    _board.Invalidate();
                    return;
                }
            }
            // 点空地（没打中地鼠）扣 5 分，防止乱点刷屏
            _score = Math.Max(0, _score - 5);
            AddFloater("-5", e.X, e.Y - 10, Color.FromArgb(170, 30, 30));
            try { SystemSounds.Hand.Play(); }
            catch { /* 无声设备忽略 */ }
            UpdateLabels();
            _board.Invalidate();
        }

        private void AddFloater(string text, float x, float y, Color color)
        {
            _floaters.Add(new Floater { Text = text, X = x, Y = y, Age = 0, Color = color });
        }

        private void BoardPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(_board.BackColor);
            int cw, ch, holeRx, holeRy, bodyRx, bodyRy;
            LayoutMetrics(out cw, out ch, out holeRx, out holeRy, out bodyRx, out bodyRy);

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    int hx = cw * c + cw / 2;
                    int hy = ch * r + (int)(ch * 0.62);
                    var mole = _moles[idx];

                    // 地鼠画在洞口后面（先画地鼠再画洞口前缘）
                    if (mole.Visible) DrawMole(g, hx, hy - bodyRy + 6, bodyRx, bodyRy);

                    // 洞口
                    using (var holeBrush = new SolidBrush(Color.FromArgb(96, 60, 36)))
                        g.FillEllipse(holeBrush, hx - holeRx, hy - holeRy, holeRx * 2, holeRy * 2);
                    using (var rimPen = new Pen(Color.FromArgb(120, 80, 48), 3))
                        g.DrawEllipse(rimPen, hx - holeRx, hy - holeRy, holeRx * 2, holeRy * 2);

                    // 洞口前缘遮住地鼠下半身
                    using (var front = new SolidBrush(Color.FromArgb(96, 60, 36)))
                        g.FillPie(front, hx - holeRx, hy - holeRy, holeRx * 2, holeRy * 2, 0, 180);
                }
            }

            // 飘字
            foreach (var f in _floaters)
            {
                int alpha = 255 - f.Age * 255 / 30;
                if (alpha <= 0) continue;
                using (var font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold))
                using (var br = new SolidBrush(Color.FromArgb(alpha, f.Color)))
                    g.DrawString(f.Text, font, br, f.X, f.Y, new StringFormat { Alignment = StringAlignment.Center });
            }

            if (!_playing)
            {
                using (var f = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold))
                using (var bg = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                {
                    var rect = new RectangleF(0, _board.Height / 2f - 60, _board.Width, 70);
                    g.FillRectangle(bg, 0, _board.Height / 2f - 62, _board.Width, 74);
                    g.DrawString("选择难度后点\"开始游戏\"", f, Brushes.White, rect, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                }
            }
        }

        private static void DrawMole(Graphics g, int cx, int cy, int rx, int ry)
        {
            // 耳朵
            using (var earBrush = new SolidBrush(Color.FromArgb(120, 78, 48)))
            {
                g.FillEllipse(earBrush, cx - rx * 0.72f, cy - ry * 0.92f, rx * 0.44f, ry * 0.44f);
                g.FillEllipse(earBrush, cx + rx * 0.28f, cy - ry * 0.92f, rx * 0.44f, ry * 0.44f);
            }
            // 身体
            using (var body = new LinearGradientBrush(
                new RectangleF(cx - rx, cy - ry, rx * 2, ry * 2),
                Color.FromArgb(146, 100, 66), Color.FromArgb(104, 66, 40), 80f))
                g.FillEllipse(body, cx - rx, cy - ry, rx * 2, ry * 2);
            using (var rim = new Pen(Color.FromArgb(80, 50, 28), 3))
                g.DrawEllipse(rim, cx - rx, cy - ry, rx * 2, ry * 2);
            // 眼睛
            using (var eye = new SolidBrush(Color.White))
            {
                g.FillEllipse(eye, cx - rx * 0.42f, cy - ry * 0.36f, rx * 0.26f, ry * 0.22f);
                g.FillEllipse(eye, cx + rx * 0.16f, cy - ry * 0.36f, rx * 0.26f, ry * 0.22f);
            }
            using (var pupil = new SolidBrush(Color.Black))
            {
                g.FillEllipse(pupil, cx - rx * 0.33f, cy - ry * 0.32f, rx * 0.12f, ry * 0.14f);
                g.FillEllipse(pupil, cx + rx * 0.25f, cy - ry * 0.32f, rx * 0.12f, ry * 0.14f);
            }
            // 鼻子
            using (var nose = new SolidBrush(Color.FromArgb(226, 140, 130)))
                g.FillEllipse(nose, cx - rx * 0.12f, cy - ry * 0.05f, rx * 0.24f, ry * 0.18f);
            // 嘴
            using (var mouth = new Pen(Color.FromArgb(80, 50, 28), 2.5f))
                g.DrawArc(mouth, cx - rx * 0.2f, cy + ry * 0.12f, rx * 0.4f, ry * 0.3f, 0, 180);
        }
    }
}
