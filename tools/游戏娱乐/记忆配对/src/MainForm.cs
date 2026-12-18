using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MemoryMatch
{
    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; }
    }

    public class Card
    {
        public int PairId;
        public string Symbol;
        public int State; // 0 背面 1 正面 2 已配对
    }

    public class MainForm : Form
    {
        private static readonly string[] FruitSet = { "🍎", "🍊", "🍋", "🍉", "🍇", "🍓", "🍑", "🥝", "🍍", "🥭", "🍌", "🍒" };
        private static readonly string[] AnimalSet = { "🐶", "🐱", "🐼", "🦁", "🐯", "🐰", "🐻", "🐨", "🐵", "🐸", "🦊", "🐷" };

        private readonly Random _rnd = new Random();
        private Card[,] _cards;
        private int _rows = 4, _cols = 4;
        private Card _first, _second;
        private int _moves, _score, _elapsed, _matched;
        private bool _waiting;        // 等待翻回
        private bool _busy;           // 动画锁
        private DbPanel _panel;
        private ComboBox _cmbDiff, _cmbTheme;
        private Label _lblMoves, _lblTime, _lblScore, _lblBest;
        private Timer _gameTimer, _flipTimer;
        // 布局缓存
        private int _ox, _oy, _cellW, _cellH, _gap = 8;

        private static string BestPath(int pairs)
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "记忆配对");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "best_" + pairs + ".txt");
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "记忆配对";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(620, 720);
            MinimumSize = new Size(560, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            NewGame();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 118 };
            var lblDiff = new Label { Text = "难度:", AutoSize = true, Location = new Point(16, 18) };
            _cmbDiff = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(58, 14), Width = 90 };
            _cmbDiff.Items.AddRange(new object[] { "4 × 4", "4 × 5" });
            _cmbDiff.SelectedIndex = 0;
            var lblTheme = new Label { Text = "主题:", AutoSize = true, Location = new Point(170, 18) };
            _cmbTheme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(212, 14), Width = 90 };
            _cmbTheme.Items.AddRange(new object[] { "水果", "动物", "混合" });
            _cmbTheme.SelectedIndex = 2;
            var btnNew = new Button { Text = "重新开始", Location = new Point(330, 12), Size = new Size(120, 34) };
            btnNew.Click += (s, e) => NewGame();
            _lblMoves = new Label { Text = "步数：0", AutoSize = true, Location = new Point(16, 70), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            _lblTime = new Label { Text = "用时：0 秒", AutoSize = true, Location = new Point(140, 70), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            _lblScore = new Label { Text = "得分：0", AutoSize = true, Location = new Point(270, 70), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            _lblBest = new Label { Text = "最佳：--", AutoSize = true, Location = new Point(400, 70), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.Goldenrod };
            top.Controls.AddRange(new Control[] { lblDiff, _cmbDiff, lblTheme, _cmbTheme, btnNew, _lblMoves, _lblTime, _lblScore, _lblBest });
            _cmbDiff.SelectedIndexChanged += (s, e) => NewGame();
            _cmbTheme.SelectedIndexChanged += (s, e) => NewGame();

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 46 };
            var lblHint = new Label { Dock = DockStyle.Fill, Text = "点击翻牌，两张相同即配对成功 +10 分，不同 0.8 秒后翻回。", TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray };
            bottom.Controls.Add(lblHint);

            _panel = new DbPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(244, 246, 250), Padding = new Padding(4) };
            _panel.Paint += BoardPaint;
            _panel.MouseClick += BoardClick;
            _panel.Resize += (s, e) => _panel.Invalidate();

            Controls.Add(_panel);
            Controls.Add(bottom);
            Controls.Add(top);

            _gameTimer = new Timer { Interval = 1000 };
            _gameTimer.Tick += (s, e) =>
            {
                _elapsed++;
                _lblTime.Text = "用时：" + _elapsed + " 秒";
            };
            _flipTimer = new Timer { Interval = 800 };
            _flipTimer.Tick += FlipBack;
        }

        private void NewGame()
        {
            int pairs = _cmbDiff.SelectedIndex == 1 ? 10 : 8;
            _rows = pairs == 10 ? 5 : 4;
            _cols = 4;
            // 选牌面
            string[] pool;
            if (_cmbTheme.SelectedIndex == 0) pool = FruitSet;
            else if (_cmbTheme.SelectedIndex == 1) pool = AnimalSet;
            else pool = FruitSet.Concat(AnimalSet).OrderBy(x => _rnd.Next()).ToArray();
            var symbols = pool.OrderBy(x => _rnd.Next()).Take(pairs).ToArray();

            var list = new List<Card>();
            for (int i = 0; i < pairs; i++)
            {
                list.Add(new Card { PairId = i, Symbol = symbols[i], State = 0 });
                list.Add(new Card { PairId = i, Symbol = symbols[i], State = 0 });
            }
            list = list.OrderBy(x => _rnd.Next()).ToList();
            _cards = new Card[_rows, _cols];
            for (int i = 0; i < list.Count; i++)
                _cards[i / _cols, i % _cols] = list[i];

            _moves = 0; _score = 0; _elapsed = 0; _matched = 0;
            _first = _second = null;
            _waiting = false; _busy = false;
            _lblMoves.Text = "步数：0";
            _lblTime.Text = "用时：0 秒";
            _lblScore.Text = "得分：0";
            ShowBest();
            _gameTimer.Start();
            _panel.Invalidate();
        }

        private void ShowBest()
        {
            try
            {
                int pairs = _rows == 5 ? 10 : 8;
                if (File.Exists(BestPath(pairs)))
                {
                    var parts = File.ReadAllText(BestPath(pairs)).Split('|');
                    int steps, secs;
                    if (parts.Length >= 2 && int.TryParse(parts[0], out steps) && int.TryParse(parts[1], out secs))
                        _lblBest.Text = "最佳：" + steps + " 步 / " + secs + " 秒";
                    else _lblBest.Text = "最佳：--";
                }
                else _lblBest.Text = "最佳：--";
            }
            catch { _lblBest.Text = "最佳：--"; }
        }

        private void FlipBack(object sender, EventArgs e)
        {
            _flipTimer.Stop();
            if (_first != null) _first.State = 0;
            if (_second != null) _second.State = 0;
            _first = _second = null;
            _waiting = false;
            _busy = false;
            _panel.Invalidate();
        }

        private void BoardClick(object sender, MouseEventArgs e)
        {
            if (_busy || _waiting) return; // 等待翻回时忽略点击
            int c = (e.X - _ox - _gap) / (_cellW + _gap);
            int r = (e.Y - _oy - _gap) / (_cellH + _gap);
            if (r < 0 || c < 0 || r >= _rows || c >= _cols) return;
            var card = _cards[r, c];
            if (card.State != 0) return;

            card.State = 1;
            if (_first == null)
            {
                _first = card;
            }
            else
            {
                _second = card;
                _moves++;
                _lblMoves.Text = "步数：" + _moves;
                if (_first.PairId == _second.PairId)
                {
                    // 配对成功
                    _first.State = 2;
                    _second.State = 2;
                    _matched++;
                    _score += 10;
                    _lblScore.Text = "得分：" + _score;
                    _first = _second = null;
                    _panel.Invalidate();
                    if (_matched == (_rows * _cols) / 2)
                    {
                        _gameTimer.Stop();
                        OnWin();
                    }
                }
                else
                {
                    _waiting = true;
                    _flipTimer.Start(); // 800ms 后翻回
                }
            }
            _panel.Invalidate();
        }

        private void OnWin()
        {
            int pairs = _rows == 5 ? 10 : 8;
            string msg = "全部配对成功！\n步数：" + _moves + "    用时：" + _elapsed + " 秒    得分：" + _score;
            // 最佳纪录：步数少优先，其次用时短
            try
            {
                string path = BestPath(pairs);
                int bestSteps = int.MaxValue, bestSecs = int.MaxValue;
                if (File.Exists(path))
                {
                    var parts = File.ReadAllText(path).Split('|');
                    int s, t;
                    if (parts.Length >= 2 && int.TryParse(parts[0], out s) && int.TryParse(parts[1], out t))
                    {
                        bestSteps = s;
                        bestSecs = t;
                    }
                }
                if (_moves < bestSteps || (_moves == bestSteps && _elapsed < bestSecs))
                {
                    File.WriteAllText(path, _moves + "|" + _elapsed);
                    msg += "\n\n🏆 新纪录！已保存。";
                }
            }
            catch { /* 纪录保存失败不影响结算 */ }
            MessageBox.Show(msg, "胜利！", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ShowBest();
        }

        private void BoardPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(_panel.BackColor);
            if (_cards == null) return;
            int pad = 16;
            int w = _panel.Width - pad * 2, h = _panel.Height - pad * 2;
            _cellW = (w - _gap * (_cols - 1)) / _cols;
            _cellH = (h - _gap * (_rows - 1)) / _rows;
            if (_cellW < 20 || _cellH < 20) return;
            _ox = pad;
            _oy = pad + (h - (_cellH * _rows + _gap * (_rows - 1))) / 2;

            float emojiFont = Math.Max(10f, Math.Min(_cellW, _cellH) * 0.52f);
            using (var fEmoji = new Font("Segoe UI Emoji", emojiFont, GraphicsUnit.Pixel))
            using (var fBack = new Font("Microsoft YaHei UI", Math.Max(10f, _cellH * 0.34f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int r = 0; r < _rows; r++)
                {
                    for (int c = 0; c < _cols; c++)
                    {
                        var card = _cards[r, c];
                        int x = _ox + c * (_cellW + _gap), y = _oy + r * (_cellH + _gap);
                        var rect = new Rectangle(x, y, _cellW, _cellH);
                        Color bg;
                        Brush textBrush;
                        if (card.State == 2)
                        {
                            bg = Color.FromArgb(200, 235, 205); // 已配对
                            textBrush = Brushes.SeaGreen;
                        }
                        else if (card.State == 1)
                        {
                            bg = Color.White;
                            textBrush = Brushes.Black;
                        }
                        else
                        {
                            bg = Color.FromArgb(85, 110, 200); // 背面
                            textBrush = Brushes.White;
                        }
                        using (var brush = new SolidBrush(bg))
                        using (var path = RoundRect(rect, 8))
                        {
                            g.FillPath(brush, path);
                            g.DrawPath(card.State == 2 ? Pens.SeaGreen : Pens.White, path);
                        }
                        g.DrawString(card.State == 0 ? "？" : card.Symbol,
                            card.State == 0 ? fBack : fEmoji, textBrush, rect, sf);
                    }
                }
            }
        }

        private static GraphicsPath RoundRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
