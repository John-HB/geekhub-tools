using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Game2048
{
    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; }
    }

    public class MainForm : Form
    {
        private readonly int[,] _board = new int[4, 4];
        private int _score;
        private int _best;
        private bool _won;          // 已达成 2048 并选择继续
        private bool _gameOver;
        private readonly Random _rnd = new Random();
        private DbPanel _panel;
        private Label _lblScore, _lblBest;

        private static readonly Dictionary<int, Color> Colors = new Dictionary<int, Color>
        {
            { 2,    Color.FromArgb(238, 228, 218) },
            { 4,    Color.FromArgb(237, 227, 216) },
            { 8,    Color.FromArgb(242, 177, 121) },
            { 16,   Color.FromArgb(245, 149, 99) },
            { 32,   Color.FromArgb(246, 124, 95) },
            { 64,   Color.FromArgb(246, 94, 59) },
            { 128,  Color.FromArgb(237, 207, 114) },
            { 256,  Color.FromArgb(237, 204, 97) },
            { 512,  Color.FromArgb(237, 200, 80) },
            { 1024, Color.FromArgb(237, 197, 63) },
            { 2048, Color.FromArgb(237, 194, 46) }
        };

        private static string BestPath
        {
            get
            {
                string dir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "2048小游戏");
                System.IO.Directory.CreateDirectory(dir);
                return System.IO.Path.Combine(dir, "best.txt");
            }
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "2048小游戏";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(540, 760);
            MinimumSize = new Size(540, 760);
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            KeyDown += OnKey;
            BuildUi();
            LoadBest();
            NewGame();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 92 };
            var lblTitle = new Label
            {
                Text = "2048",
                Font = new Font("Microsoft YaHei UI", 22F, FontStyle.Bold),
                ForeColor = Color.FromArgb(119, 110, 101),
                AutoSize = true,
                Location = new Point(16, 18)
            };
            _lblScore = new Label { Text = "分数\n0", Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), AutoSize = false, Size = new Size(96, 62), Location = new Point(180, 16), BackColor = Color.FromArgb(187, 173, 160), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter };
            _lblBest = new Label { Text = "最高分\n0", Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), AutoSize = false, Size = new Size(96, 62), Location = new Point(284, 16), BackColor = Color.FromArgb(187, 173, 160), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter };
            var btnNew = new Button { Text = "新游戏", Location = new Point(396, 24), Size = new Size(110, 46), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnNew.Click += (s, e) => NewGame();
            top.Controls.AddRange(new Control[] { lblTitle, _lblScore, _lblBest, btnNew });

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 60 };
            var lblHint = new Label
            {
                Text = "方向键 或 WASD 移动，相同数字相邻合并，凑出 2048！",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(119, 110, 101)
            };
            bottom.Controls.Add(lblHint);

            _panel = new DbPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(187, 173, 160), Padding = new Padding(4) };
            _panel.Paint += BoardPaint;

            Controls.Add(_panel);
            Controls.Add(bottom);
            Controls.Add(top);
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

        private void NewGame()
        {
            Array.Clear(_board, 0, _board.Length);
            _score = 0;
            _won = false;
            _gameOver = false;
            Spawn();
            Spawn();
            UpdateLabels();
            _panel.Invalidate();
        }

        private void UpdateLabels()
        {
            _lblScore.Text = "分数\n" + _score;
            _lblBest.Text = "最高分\n" + _best;
        }

        // ---------- 游戏逻辑 ----------
        private void Spawn()
        {
            var empty = new List<Point>();
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    if (_board[r, c] == 0) empty.Add(new Point(r, c));
            if (empty.Count == 0) return;
            var p = empty[_rnd.Next(empty.Count)];
            _board[p.X, p.Y] = _rnd.Next(10) < 9 ? 2 : 4; // 90% 出 2
        }

        private static int[] MergeLine(int[] line, ref int score)
        {
            var nums = line.Where(v => v != 0).ToList();
            var res = new List<int>();
            for (int i = 0; i < nums.Count; i++)
            {
                if (i + 1 < nums.Count && nums[i] == nums[i + 1])
                {
                    res.Add(nums[i] * 2);
                    score += nums[i] * 2;
                    i++;
                }
                else res.Add(nums[i]);
            }
            while (res.Count < 4) res.Add(0);
            return res.ToArray();
        }

        // 命名避开基类 Control.Move
        private bool ApplyMove(int dir) // 0左 1右 2上 3下
        {
            bool moved = false;
            for (int i = 0; i < 4; i++)
            {
                int[] line = new int[4];
                for (int j = 0; j < 4; j++)
                {
                    switch (dir)
                    {
                        case 0: line[j] = _board[i, j]; break;
                        case 1: line[j] = _board[i, 3 - j]; break;
                        case 2: line[j] = _board[j, i]; break;
                        case 3: line[j] = _board[3 - j, i]; break;
                    }
                }
                var merged = MergeLine(line, ref _score);
                for (int j = 0; j < 4; j++)
                {
                    int r, c;
                    switch (dir)
                    {
                        case 0: r = i; c = j; break;
                        case 1: r = i; c = 3 - j; break;
                        case 2: r = j; c = i; break;
                        default: r = 3 - j; c = i; break;
                    }
                    if (_board[r, c] != merged[j]) moved = true;
                    _board[r, c] = merged[j];
                }
            }
            return moved;
        }

        private bool CanMove()
        {
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                {
                    if (_board[r, c] == 0) return true;
                    if (c < 3 && _board[r, c] == _board[r, c + 1]) return true;
                    if (r < 3 && _board[r, c] == _board[r + 1, c]) return true;
                }
            return false;
        }

        private bool HasValue(int v)
        {
            return _board.Cast<int>().Any(x => x == v);
        }

        private void OnKey(object sender, KeyEventArgs e)
        {
            int dir;
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.A: dir = 0; break;
                case Keys.Right: case Keys.D: dir = 1; break;
                case Keys.Up: case Keys.W: dir = 2; break;
                case Keys.Down: case Keys.S: dir = 3; break;
                default: return;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
            if (_gameOver) return;
            if (!ApplyMove(dir)) return;
            Spawn();
            if (_score > _best)
            {
                _best = _score;
                SaveBest();
            }
            UpdateLabels();
            _panel.Invalidate();

            if (!_won && HasValue(2048))
            {
                _won = true;
                var r = MessageBox.Show("🎉 达成 2048！要继续挑战更高分吗？\n（选\"否\"将开始新游戏）", "胜利！",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (r == DialogResult.No) NewGame();
                return;
            }
            if (!CanMove())
            {
                _gameOver = true;
                var r = MessageBox.Show("游戏结束！本局得分：" + _score + "（最高分：" + _best + "）\n要开始新的一局吗？", "游戏结束",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (r == DialogResult.Yes) NewGame();
            }
        }

        // ---------- 绘制 ----------
        private void BoardPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int size = Math.Min(_panel.Width, _panel.Height);
            int gap = 8;
            int cell = (size - gap * 5) / 4;
            int ox = (_panel.Width - (cell * 4 + gap * 5)) / 2;
            int oy = (_panel.Height - (cell * 4 + gap * 5)) / 2;

            using (var emptyBrush = new SolidBrush(Color.FromArgb(205, 193, 180)))
            {
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++)
                        FillRoundRect(g, emptyBrush, ox + gap + c * (cell + gap), oy + gap + r * (cell + gap), cell, cell, 8);
            }

            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int v = _board[r, c];
                    if (v == 0) continue;
                    int x = ox + gap + c * (cell + gap), y = oy + gap + r * (cell + gap);
                    Color bg;
                    if (!Colors.TryGetValue(v, out bg)) bg = Color.FromArgb(60, 58, 50);
                    bool dark = v >= 8;
                    using (var brush = new SolidBrush(bg))
                        FillRoundRect(g, brush, x, y, cell, cell, 8);
                    float fs = v >= 1024 ? cell * 0.24f : v >= 128 ? cell * 0.30f : cell * 0.36f;
                    using (var f = new Font("Microsoft YaHei UI", fs, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString(v.ToString(), f, dark ? Brushes.White : new SolidBrush(Color.FromArgb(119, 110, 101)),
                            new RectangleF(x, y, cell, cell), sf);
                }
            }
        }

        private static void FillRoundRect(Graphics g, Brush brush, int x, int y, int w, int h, int radius)
        {
            using (var path = new GraphicsPath())
            {
                int d = radius * 2;
                path.AddArc(x, y, d, d, 180, 90);
                path.AddArc(x + w - d, y, d, d, 270, 90);
                path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                path.AddArc(x, y + h - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }
    }
}
