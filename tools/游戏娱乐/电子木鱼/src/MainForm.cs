using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows.Forms;

namespace WoodenFish
{
    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; }
    }

    public class Floater
    {
        public string Text;
        public float X, Y;
        public int Age;
        public Color Color;
        public float Size;
    }

    public class MainForm : Form
    {
        private static readonly string[] Quotes =
        {
            "心诚则灵，心不诚也灵",
            "电子功德也是功德",
            "一敲一静心，两敲两静心",
            "敲的是木鱼，攒的是福气",
            "功德 +1，烦恼 -1",
            "互联网丛林规则：敲就完了",
            "今日宜敲木鱼",
            "别人卷业绩，我卷功德"
        };

        private readonly List<Floater> _floaters = new List<Floater>();
        private readonly List<int> _clickTicks = new List<int>(); // 连击检测
        private int _comboShownTick = -10000;
        private long _total, _today;
        private DateTime _todayDate = DateTime.Today;
        private DbPanel _fish;
        private Label _lblTotal, _lblToday, _lblQuote;
        private Timer _animTimer;
        private readonly Random _rnd = new Random();

        private static string StatsPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "电子木鱼");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "stats.txt");
            }
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "电子木鱼 · 功德 +1";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(620, 720);
            MinimumSize = new Size(560, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadStats();
            UpdateLabels();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 64 };
            _lblTotal = new Label { Text = "累计功德：0", Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), AutoSize = true, Location = new Point(24, 18), ForeColor = Color.FromArgb(150, 100, 50) };
            _lblToday = new Label { Text = "今日功德：0", Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), AutoSize = true, Location = new Point(340, 18), ForeColor = Color.FromArgb(190, 130, 60) };
            top.Controls.AddRange(new Control[] { _lblTotal, _lblToday });

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 108 };
            _lblQuote = new Label
            {
                Dock = DockStyle.Top,
                Text = "点点点，功德自在其中",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft YaHei UI", 10F),
                ForeColor = Color.Gray,
                Height = 34
            };
            var row = new Panel { Dock = DockStyle.Fill };
            var btnReset = new Button { Text = "重置功德", Size = new Size(120, 34), Location = new Point(240, 12) };
            btnReset.Click += OnReset;
            var lblHint = new Label { Text = "点击木鱼积累功德；手速够快会触发彩蛋。", AutoSize = true, Location = new Point(160, 54), ForeColor = Color.DarkGray };
            row.Controls.AddRange(new Control[] { btnReset, lblHint });
            bottom.Controls.Add(row);
            bottom.Controls.Add(_lblQuote);

            _fish = new DbPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 244, 235), Cursor = Cursors.Hand };
            _fish.Paint += FishPaint;
            _fish.MouseClick += FishClick;
            _fish.Resize += (s, e) => _fish.Invalidate();

            Controls.Add(_fish);
            Controls.Add(bottom);
            Controls.Add(top);

            _animTimer = new Timer { Interval = 33 };
            _animTimer.Tick += AnimTick;
            _animTimer.Start();
        }

        // ---------- 数据 ----------
        private void LoadStats()
        {
            try
            {
                if (!File.Exists(StatsPath)) return;
                foreach (var line in File.ReadAllLines(StatsPath))
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim(), v = line.Substring(idx + 1).Trim();
                    long n;
                    if (k == "total" && long.TryParse(v, out n)) _total = Math.Max(0, n);
                    if (k == "today" && long.TryParse(v, out n)) _today = Math.Max(0, n);
                    if (k == "date")
                    {
                        DateTime d;
                        if (DateTime.TryParse(v, out d)) _todayDate = d.Date;
                    }
                }
                if (_todayDate != DateTime.Today) _today = 0; // 跨天重置今日
                _todayDate = DateTime.Today;
            }
            catch { /* 数据损坏时从头计 */ }
        }

        private void SaveStats()
        {
            try
            {
                File.WriteAllText(StatsPath,
                    "total=" + _total + "\ntoday=" + _today + "\ndate=" + _todayDate.ToString("yyyy-MM-dd"));
            }
            catch { /* 统计保存失败不影响敲击 */ }
        }

        private void OnReset(object sender, EventArgs e)
        {
            var r = MessageBox.Show("确定重置全部功德吗？累计与今日都会清零，此操作不可恢复。",
                "重置确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
            _total = 0;
            _today = 0;
            SaveStats();
            UpdateLabels();
            AddFloater("功德清零，重新修行", _fish.Width / 2f, _fish.Height / 2f - 80, Color.Gray, 13F);
        }

        private void UpdateLabels()
        {
            _lblTotal.Text = "累计功德：" + _total;
            _lblToday.Text = "今日功德：" + _today;
        }

        // ---------- 敲击 ----------
        private void FishClick(object sender, MouseEventArgs e)
        {
            float cx = _fish.Width / 2f, cy = _fish.Height / 2f;
            float rx = Math.Min(170, _fish.Width * 0.38f), ry = Math.Min(130, _fish.Height * 0.3f);
            double dx = (e.X - cx) / rx, dy = (e.Y - cy) / ry;
            if (dx * dx + dy * dy > 1.0) return; // 只有点在木鱼上才算

            _total++;
            _today++;
            SaveStats();
            UpdateLabels();
            try { SystemSounds.Beep.Play(); }
            catch { /* 无声设备忽略 */ }

            AddFloater("功德 +1", e.X, e.Y - 10, Color.FromArgb(200, 90, 40), 14F);
            if (_total % 100 == 0)
            {
                AddFloater("🎉 达成 " + _total + " 功德", cx, cy - ry - 40, Color.Goldenrod, 16F);
                _lblQuote.Text = "百功德纪念：\"" + Quotes[_rnd.Next(Quotes.Length)] + "\"";
            }

            // 连击检测：2 秒内 >=8 次触发彩蛋
            int now = Environment.TickCount;
            _clickTicks.Add(now);
            _clickTicks.RemoveAll(t => now - t > 2000);
            if (_clickTicks.Count >= 8 && now - _comboShownTick > 2000)
            {
                _comboShownTick = now;
                AddFloater("手速惊人！连击 × " + _clickTicks.Count, cx, cy - ry - 70, Color.Firebrick, 17F);
                _lblQuote.Text = "手速惊人！这份功德含金量极高。";
            }
        }

        private void AddFloater(string text, float x, float y, Color color, float size)
        {
            // 随机横向偏移，避免飘字重叠
            _floaters.Add(new Floater
            {
                Text = text,
                X = Math.Max(30, Math.Min(_fish.Width - 30, x + (_rnd.Next(-40, 41)))),
                Y = y,
                Age = 0,
                Color = color,
                Size = size
            });
        }

        private void AnimTick(object sender, EventArgs e)
        {
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.Y -= 2.4f; // 上浮
                f.Age++;
                if (f.Age > 40) _floaters.RemoveAt(i); // 约 1.3 秒后消失
            }
            _fish.Invalidate();
        }

        // ---------- 绘制 ----------
        private void FishPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(_fish.BackColor);
            float cx = _fish.Width / 2f, cy = _fish.Height / 2f;
            float rx = Math.Min(170, _fish.Width * 0.38f), ry = Math.Min(130, _fish.Height * 0.3f);

            // 底座
            using (var baseBrush = new SolidBrush(Color.FromArgb(225, 210, 190)))
                g.FillEllipse(baseBrush, cx - rx * 1.15f, cy + ry * 0.7f, rx * 2.3f, ry * 0.5f);

            // 鱼身
            using (var body = new LinearGradientBrush(
                new RectangleF(cx - rx, cy - ry, rx * 2, ry * 2),
                Color.FromArgb(200, 138, 88), Color.FromArgb(146, 92, 55), 55f))
                g.FillEllipse(body, cx - rx, cy - ry, rx * 2, ry * 2);
            using (var rim = new Pen(Color.FromArgb(110, 66, 38), 5))
                g.DrawEllipse(rim, cx - rx, cy - ry, rx * 2, ry * 2);

            // 高光
            using (var hi = new SolidBrush(Color.FromArgb(70, 255, 240, 220)))
                g.FillEllipse(hi, cx - rx * 0.62f, cy - ry * 0.72f, rx * 0.7f, ry * 0.55f);

            // 音槽（木鱼经典的缝隙）
            using (var slit = new Pen(Color.FromArgb(96, 56, 30), 7))
            {
                slit.StartCap = LineCap.Round;
                slit.EndCap = LineCap.Round;
                g.DrawArc(slit, cx - rx * 0.45f, cy - ry * 0.5f, rx * 0.9f, ry * 0.9f, 20, 140);
            }

            // 顶部文字
            using (var f = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold))
                g.DrawString("敲 我 积 功 德", f, Brushes.SaddleBrown,
                    new RectangleF(0, cy - ry - 56, _fish.Width, 40),
                    new StringFormat { Alignment = StringAlignment.Center });

            // 飘字动画
            foreach (var fl in _floaters)
            {
                int alpha = 255 - fl.Age * 255 / 40;
                if (alpha <= 0) continue;
                using (var f = new Font("Microsoft YaHei UI", fl.Size, FontStyle.Bold))
                using (var br = new SolidBrush(Color.FromArgb(alpha, fl.Color)))
                    g.DrawString(fl.Text, f, br, fl.X, fl.Y,
                        new StringFormat { Alignment = StringAlignment.Center });
            }
        }
    }
}
