using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace WheelLottery
{
    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; }
    }

    public class MainForm : Form
    {
        private static readonly Color[] Palette =
        {
            Color.FromArgb(255, 107, 107), Color.FromArgb(255, 165, 84), Color.FromArgb(255, 218, 121),
            Color.FromArgb(126, 214, 143), Color.FromArgb(90, 190, 205), Color.FromArgb(84, 145, 224),
            Color.FromArgb(155, 120, 214), Color.FromArgb(235, 120, 187),
            Color.FromArgb(255, 141, 141), Color.FromArgb(255, 190, 110), Color.FromArgb(140, 205, 160),
            Color.FromArgb(120, 170, 230)
        };

        private readonly List<string> _options = new List<string>();
        private readonly List<string> _history = new List<string>();
        private DbPanel _wheel;
        private TextBox _txtOptions;
        private ListBox _lstHistory;
        private Button _btnStart, _btnStop;
        private Timer _timer;
        private float _rot;     // 转盘角度
        private float _vel;     // 角速度 度/tick
        private int _state;     // 0 静止 1 加速 2 匀速 3 减速
        private int _winner = -1;
        private readonly Random _rnd = new Random();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "转盘抽奖";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(960, 660);
            MinimumSize = new Size(860, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadOptions();
            LoadHistory();
            _wheel.Invalidate();
        }

        private static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "转盘抽奖");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string OptionsPath { get { return Path.Combine(DataDir, "options.txt"); } }
        private static string HistoryPath { get { return Path.Combine(DataDir, "history.txt"); } }

        private void BuildUi()
        {
            _wheel = new DbPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 248, 244) };
            _wheel.Paint += WheelPaint;
            _wheel.Resize += (s, e) => _wheel.Invalidate();

            var right = new Panel { Dock = DockStyle.Right, Width = 330 };

            var gbOptions = new GroupBox { Dock = DockStyle.Top, Height = 220, Text = "选项管理（每行一项，2-24 项）" };
            _txtOptions = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(12, 24),
                Size = new Size(304, 130),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            var btnApply = new Button { Text = "应用选项", Location = new Point(12, 162), Size = new Size(140, 34), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            btnApply.Click += OnApplyOptions;
            var lblOpt = new Label { Text = "示例：一等奖 / 二等奖 / 谢谢参与", AutoSize = true, ForeColor = Color.Gray, Location = new Point(160, 172), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            gbOptions.Controls.AddRange(new Control[] { _txtOptions, btnApply, lblOpt });

            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(10, 10, 6, 6), WrapContents = false };
            _btnStart = new Button { Text = "开 始", Size = new Size(148, 40) };
            _btnStart.Click += OnStart;
            _btnStop = new Button { Text = "停 止", Size = new Size(148, 40), Enabled = false };
            _btnStop.Click += OnStop;
            btnPanel.Controls.Add(_btnStart);
            btnPanel.Controls.Add(_btnStop);

            var gbHistory = new GroupBox { Dock = DockStyle.Fill, Text = "中奖记录" };
            _lstHistory = new ListBox
            {
                Location = new Point(12, 24),
                Size = new Size(304, 180),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            var btnRemoveWinner = new Button { Text = "移除已中奖选项", Location = new Point(12, 216), Size = new Size(200, 34), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            btnRemoveWinner.Click += OnRemoveWinner;
            var btnClearHis = new Button { Text = "清空记录", Location = new Point(224, 216), Size = new Size(92, 34), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnClearHis.Click += (s, e) =>
            {
                if (_history.Count == 0) return;
                if (MessageBox.Show("确定清空全部中奖记录吗？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    _history.Clear();
                    SaveHistory();
                    RefreshHistory();
                }
            };
            gbHistory.Controls.AddRange(new Control[] { _lstHistory, btnRemoveWinner, btnClearHis });

            right.Controls.Add(gbHistory);
            right.Controls.Add(btnPanel);
            right.Controls.Add(gbOptions);

            Controls.Add(_wheel);
            Controls.Add(right);

            _timer = new Timer { Interval = 20 };
            _timer.Tick += TimerTick;
        }

        private void OnApplyOptions(object sender, EventArgs e)
        {
            if (_state != 0) { MessageBox.Show("转盘转动中，请先停止。", "提示"); return; }
            var list = _txtOptions.Lines
                .Select(x => x.Trim())
                .Where(x => x.Length > 0)
                .Distinct()
                .ToList();
            if (list.Count < 2) { MessageBox.Show("至少需要 2 个选项。", "提示"); return; }
            if (list.Count > 24) { MessageBox.Show("最多支持 24 个选项，请精简后重试。", "提示"); return; }
            _options.Clear();
            _options.AddRange(list);
            _winner = -1;
            SaveOptions();
            _wheel.Invalidate();
        }

        private void OnStart(object sender, EventArgs e)
        {
            if (_state != 0) return;
            if (_options.Count < 2) { MessageBox.Show("请先在右侧填入 2-24 个选项并点\"应用选项\"。", "提示"); return; }
            _winner = -1;
            _state = 1;
            _vel = 0.5f;
            _btnStart.Enabled = false;
            _btnStop.Enabled = true;
            _timer.Start();
        }

        private void OnStop(object sender, EventArgs e)
        {
            if (_state == 1 || _state == 2) _state = 3; // 进入减速，随机角度自然停下
        }

        private void TimerTick(object sender, EventArgs e)
        {
            if (_state == 1)
            {
                _vel += 1.1f; // 加速
                if (_vel >= 22 + (float)_rnd.NextDouble() * 6) _state = 2;
            }
            else if (_state == 3)
            {
                _vel *= 0.962f; // 减速缓动
                if (_vel < 0.18f)
                {
                    _vel = 0;
                    _state = 0;
                    _timer.Stop();
                    StopAndAnnounce();
                }
            }
            _rot += _vel;
            if (_rot > 360000f) _rot -= 360000f;
            _wheel.Invalidate();
        }

        private void StopAndAnnounce()
        {
            double sweep = 360.0 / _options.Count;
            double rel = ((270.0 - _rot) % 360 + 360) % 360; // 指针固定在顶部 270°
            _winner = (int)(rel / sweep) % _options.Count;
            string name = _options[_winner];
            _history.Add(DateTime.Now.ToString("MM-dd HH:mm") + "  " + name);
            SaveHistory();
            RefreshHistory();
            _btnStart.Enabled = true;
            _btnStop.Enabled = false;
            _wheel.Invalidate();
            MessageBox.Show("🎉 恭喜中奖：" + name + "！", "抽奖结果");
        }

        private void OnRemoveWinner(object sender, EventArgs e)
        {
            if (_winner < 0 || _winner >= _options.Count)
            {
                MessageBox.Show("还没有中奖项可移除。", "提示");
                return;
            }
            if (_state != 0) return;
            var name = _options[_winner];
            if (MessageBox.Show("确定把\"" + name + "\"从选项中移除吗？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _options.RemoveAt(_winner);
            _winner = -1;
            _txtOptions.Lines = _options.ToArray();
            SaveOptions();
            _wheel.Invalidate();
        }

        private void RefreshHistory()
        {
            _lstHistory.BeginUpdate();
            _lstHistory.Items.Clear();
            foreach (var h in _history.AsEnumerable().Reverse())
                _lstHistory.Items.Add(h);
            _lstHistory.EndUpdate();
        }

        private void SaveOptions()
        {
            try { File.WriteAllText(OptionsPath, string.Join("\n", _options), Encoding.UTF8); }
            catch { /* 选项保存失败不影响抽奖 */ }
        }

        private void LoadOptions()
        {
            try
            {
                if (!File.Exists(OptionsPath)) return;
                _options.Clear();
                _options.AddRange(File.ReadAllLines(OptionsPath).Select(x => x.Trim()).Where(x => x.Length > 0).Take(24));
            }
            catch { /* 选项文件损坏时忽略 */ }
            _txtOptions.Lines = _options.ToArray();
        }

        private void SaveHistory()
        {
            try
            {
                while (_history.Count > 100) _history.RemoveAt(0);
                File.WriteAllText(HistoryPath, string.Join("\n", _history), Encoding.UTF8);
            }
            catch { /* 历史保存失败不影响抽奖 */ }
        }

        private void LoadHistory()
        {
            try
            {
                if (File.Exists(HistoryPath))
                    _history.AddRange(File.ReadAllLines(HistoryPath).Where(x => !string.IsNullOrWhiteSpace(x)));
            }
            catch { /* 历史损坏时忽略 */ }
            RefreshHistory();
        }

        private void WheelPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int count = _options.Count;
            float cx = _wheel.Width / 2f, cy = _wheel.Height / 2f;
            float r = Math.Min(cx, cy) - 16;
            if (count < 2 || r < 30)
            {
                using (var f = new Font("Microsoft YaHei UI", 11F))
                    g.DrawString("在右侧填入 2-24 个选项后点\"应用选项\"", f, Brushes.Gray, cx - 140, cy - 10);
                return;
            }
            float sweep = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float start = _rot + i * sweep;
                using (var brush = new SolidBrush(Palette[i % Palette.Length]))
                    g.FillPie(brush, cx - r, cy - r, r * 2, r * 2, start, sweep);
                if (i == _winner)
                    g.DrawPie(new Pen(Color.Gold, 5), cx - r, cy - r, r * 2, r * 2, start, sweep); // 中奖项高亮
            }
            // 文字沿半径排布
            float fontSize = count > 16 ? 9f : count > 8 ? 11f : 13f;
            using (var f = new Font("Microsoft YaHei UI", fontSize, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < count; i++)
                {
                    float mid = _rot + i * sweep + sweep / 2f;
                    float norm = mid % 360f;
                    bool flip = norm > 90f && norm < 270f;
                    g.ResetTransform();
                    g.TranslateTransform(cx, cy);
                    g.RotateTransform(mid);
                    if (flip) g.RotateTransform(180);
                    string name = _options[i].Length > 8 ? _options[i].Substring(0, 8) : _options[i];
                    g.DrawString(name, f, Brushes.White, flip ? -(r * 0.55f) : r * 0.55f, 0, sf);
                }
            }
            g.ResetTransform();
            // 外圈与顶部指针
            g.DrawEllipse(new Pen(Color.SaddleBrown, 6), cx - r, cy - r, r * 2, r * 2);
            var pts = new[] { new PointF(cx - 12, cy - r - 4), new PointF(cx + 12, cy - r - 4), new PointF(cx, cy - r + 20) };
            g.FillPolygon(Brushes.Gold, pts);
            g.DrawPolygon(Pens.SaddleBrown, pts);
            g.FillEllipse(Brushes.SaddleBrown, cx - 16, cy - 16, 32, 32);
        }
    }
}
