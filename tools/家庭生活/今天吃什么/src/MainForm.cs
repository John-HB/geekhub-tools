using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace WhatToEat
{
    public class Dish
    {
        public string Name;
        public string Cat;
        public int Level; // 想吃难度 1-5
    }

    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; } // 自绘防闪烁
    }

    public class MainForm : Form
    {
        private static readonly string[] Cats = { "荤菜", "素菜", "汤", "主食" };
        private static readonly Color[] WheelColors =
        {
            Color.FromArgb(255, 224, 178), Color.FromArgb(255, 205, 210),
            Color.FromArgb(200, 230, 201), Color.FromArgb(187, 222, 251),
            Color.FromArgb(255, 245, 178), Color.FromArgb(225, 190, 231),
            Color.FromArgb(255, 224, 204), Color.FromArgb(178, 235, 242)
        };

        // 内置常见菜：名称|分类|想吃难度
        private static readonly string[] BuiltIn =
        {
            "红烧肉|荤菜|3", "宫保鸡丁|荤菜|4", "鱼香肉丝|荤菜|3", "糖醋排骨|荤菜|4", "可乐鸡翅|荤菜|5",
            "回锅肉|荤菜|3", "辣子鸡|荤菜|4", "土豆烧牛肉|荤菜|4", "红烧鱼|荤菜|3", "清蒸鲈鱼|荤菜|3",
            "白灼虾|荤菜|4", "油焖大虾|荤菜|5", "咖喱鸡肉|荤菜|4", "京酱肉丝|荤菜|3", "啤酒鸭|荤菜|3",
            "铁板牛柳|荤菜|4", "蒜蓉粉丝蒸扇贝|荤菜|4",
            "麻婆豆腐|素菜|4", "干煸四季豆|素菜|3", "地三鲜|素菜|4", "醋溜白菜|素菜|2", "蒜蓉西兰花|素菜|3",
            "清炒时蔬|素菜|2", "番茄炒蛋|素菜|5", "凉拌黄瓜|素菜|2", "蒜蓉油麦菜|素菜|3", "香菇青菜|素菜|3",
            "酸辣土豆丝|素菜|3", "红烧茄子|素菜|4", "蚂蚁上树|素菜|3", "拍黄瓜|素菜|2",
            "番茄蛋汤|汤|4", "紫菜蛋花汤|汤|3", "冬瓜排骨汤|汤|3", "玉米排骨汤|汤|4", "酸辣汤|汤|3",
            "萝卜丝鲫鱼汤|汤|3", "莲藕排骨汤|汤|3", "青菜豆腐汤|汤|2", "蘑菇鸡汤|汤|3", "海带排骨汤|汤|3",
            "白米饭|主食|2", "蛋炒饭|主食|5", "扬州炒饭|主食|4", "葱油拌面|主食|4", "炸酱面|主食|3",
            "红烧牛肉面|主食|4", "水饺|主食|4", "蒸馒头|主食|2", "手擀面|主食|3"
        };

        private readonly List<Dish> _dishes = new List<Dish>();
        private readonly List<string> _history = new List<string>(); // 最近 10 次："时间|荤+素+汤"
        private ListView _lv;
        private TextBox _txtName;
        private ComboBox _cmbCat, _cmbLevel;
        private ListBox _lstHistory;
        private Label _lblMeat, _lblVeg, _lblSoup, _lblWheelResult;
        private DbPanel _wheel;
        private Timer _spinTimer;
        private float _rot;     // 转盘角度（度）
        private float _vel;     // 角速度 度/tick
        private bool _spinning;
        private int _winner = -1;
        private readonly Random _rnd = new Random();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "今天吃什么";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(1020, 680);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadDishes();
            LoadHistory();
            RefreshList();
        }

        private static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "今天吃什么");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string DishesPath { get { return Path.Combine(DataDir, "dishes.txt"); } }
        private static string HistoryPath { get { return Path.Combine(DataDir, "history.txt"); } }

        private void BuildUi()
        {
            // 左侧菜品库
            var left = new GroupBox { Dock = DockStyle.Left, Width = 430, Text = "菜品库" };
            _lv = new ListView
            {
                View = View.Details, FullRowSelect = true, MultiSelect = true, GridLines = true,
                Location = new Point(12, 24), Size = new Size(404, 380),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _lv.Columns.Add("菜名", 200);
            _lv.Columns.Add("分类", 90);
            _lv.Columns.Add("想吃难度", 100);

            var input = new Panel { Location = new Point(12, 412), Size = new Size(404, 64), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _txtName = new TextBox { Location = new Point(0, 6), Width = 160 };
            _cmbCat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(168, 6), Width = 90 };
            _cmbCat.Items.AddRange(Cats);
            _cmbCat.SelectedIndex = 0;
            _cmbLevel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(266, 6), Width = 66 };
            for (int i = 1; i <= 5; i++) _cmbLevel.Items.Add(i + " 星");
            _cmbLevel.SelectedIndex = 2;
            var btnAdd = new Button { Text = "添加", Location = new Point(340, 5), Width = 62, Height = 26 };
            btnAdd.Click += OnAddDish;
            var btnDel = new Button { Text = "删除选中", Location = new Point(0, 36), Width = 96, Height = 26 };
            btnDel.Click += OnDeleteDish;
            var btnImport = new Button { Text = "导入菜谱(txt)", Location = new Point(104, 36), Width = 130, Height = 26 };
            btnImport.Click += OnImport;
            var lblHint = new Label { Text = "格式：菜名|分类|难度", Location = new Point(244, 41), AutoSize = true, ForeColor = Color.Gray };
            input.Controls.AddRange(new Control[] { _txtName, _cmbCat, _cmbLevel, btnAdd, btnDel, btnImport, lblHint });
            _txtName.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) OnAddDish(null, null); };

            left.Controls.Add(_lv);
            left.Controls.Add(input);

            // 右侧：推荐
            var right = new Panel { Dock = DockStyle.Fill };

            var gbRec = new GroupBox { Dock = DockStyle.Top, Height = 150, Text = "随机推荐（1 荤 1 素 1 汤）" };
            _lblMeat = new Label { Text = "荤菜：—", Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 34), ForeColor = Color.FromArgb(190, 80, 60) };
            _lblVeg = new Label { Text = "素菜：—", Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), AutoSize = true, Location = new Point(220, 34), ForeColor = Color.FromArgb(80, 140, 70) };
            _lblSoup = new Label { Text = "汤：—", Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), AutoSize = true, Location = new Point(430, 34), ForeColor = Color.FromArgb(70, 100, 160) };
            var btnRec = new Button { Text = "随机推荐", Location = new Point(20, 86), Width = 140, Height = 40 };
            btnRec.Click += (s, e) => Recommend(false);
            var btnAgain = new Button { Text = "换一批（重抽）", Location = new Point(180, 86), Width = 150, Height = 40 };
            btnAgain.Click += (s, e) => Recommend(true);
            gbRec.Controls.AddRange(new Control[] { _lblMeat, _lblVeg, _lblSoup, btnRec, btnAgain });

            var gbWheel = new GroupBox { Dock = DockStyle.Fill, Text = "转盘模式（从全部菜品中随机选一个）" };
            _wheel = new DbPanel { Location = new Point(12, 26), Size = new Size(300, 300), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
            _wheel.Paint += WheelPaint;
            _wheel.Resize += (s, e) => _wheel.Invalidate();
            _lblWheelResult = new Label { Text = "还没转动转盘", AutoSize = true, Location = new Point(330, 40), Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            var btnSpin = new Button { Text = "开始转动", Location = new Point(330, 90), Size = new Size(120, 44), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnSpin.Click += OnSpin;
            gbWheel.Controls.AddRange(new Control[] { _wheel, _lblWheelResult, btnSpin });

            var gbHistory = new GroupBox { Dock = DockStyle.Bottom, Height = 130, Text = "历史记录（最近 10 次，避免重复推荐）" };
            _lstHistory = new ListBox { Location = new Point(12, 24), Size = new Size(560, 90), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
            gbHistory.Controls.Add(_lstHistory);

            right.Controls.Add(gbWheel);
            right.Controls.Add(gbHistory);
            right.Controls.Add(gbRec);

            Controls.Add(right);
            Controls.Add(left);

            _spinTimer = new Timer { Interval = 30 };
            _spinTimer.Tick += SpinTick;
        }

        // ---------- 数据 ----------
        private void LoadDishes()
        {
            try
            {
                _dishes.Clear();
                if (File.Exists(DishesPath))
                {
                    foreach (var line in File.ReadAllLines(DishesPath))
                    {
                        var p = line.Split('|');
                        if (p.Length < 3 || string.IsNullOrWhiteSpace(p[0])) continue;
                        int lv;
                        int.TryParse(p[2], out lv);
                        if (lv < 1 || lv > 5) lv = 3;
                        _dishes.Add(new Dish { Name = p[0].Trim(), Cat = p[1].Trim(), Level = lv });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取菜品库失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            if (_dishes.Count == 0)
            {
                // 首次运行用内置菜谱落盘，方便用户自行编辑
                foreach (var s in BuiltIn)
                {
                    var p = s.Split('|');
                    int lv;
                    int.TryParse(p[2], out lv);
                    _dishes.Add(new Dish { Name = p[0], Cat = p[1], Level = lv });
                }
                SaveDishes();
            }
        }

        private void SaveDishes()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var d in _dishes)
                    sb.Append(d.Name).Append('|').Append(d.Cat).Append('|').Append(d.Level).AppendLine();
                File.WriteAllText(DishesPath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存菜品库失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveHistory()
        {
            try
            {
                File.WriteAllText(HistoryPath, string.Join("\n", _history), Encoding.UTF8);
            }
            catch { /* 历史保存失败不影响主功能 */ }
        }

        private void LoadHistory()
        {
            try
            {
                _history.Clear();
                if (File.Exists(HistoryPath))
                    _history.AddRange(File.ReadAllLines(HistoryPath).Where(x => !string.IsNullOrWhiteSpace(x)));
                while (_history.Count > 10) _history.RemoveAt(0);
            }
            catch { /* 历史损坏时忽略 */ }
            RefreshHistory();
        }

        // ---------- 菜品管理 ----------
        private void OnAddDish(object sender, EventArgs e)
        {
            string name = _txtName.Text.Trim();
            if (name.Length == 0) { MessageBox.Show("请输入菜名。", "提示"); return; }
            if (_dishes.Any(d => d.Name == name)) { MessageBox.Show("菜名已存在：" + name, "提示"); return; }
            int lv;
            int.TryParse((_cmbLevel.Text ?? "").Split(' ')[0], out lv);
            _dishes.Add(new Dish { Name = name, Cat = _cmbCat.Text, Level = lv == 0 ? 3 : lv });
            _txtName.Text = "";
            SaveDishes();
            RefreshList();
        }

        private void OnDeleteDish(object sender, EventArgs e)
        {
            if (_lv.SelectedItems.Count == 0) { MessageBox.Show("请先选中要删除的菜品。", "提示"); return; }
            var r = MessageBox.Show("确定删除选中的 " + _lv.SelectedItems.Count + " 个菜品吗？", "删除确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
            foreach (ListViewItem it in _lv.SelectedItems)
            {
                var d = it.Tag as Dish;
                if (d != null) _dishes.RemoveAll(x => x == d);
            }
            SaveDishes();
            RefreshList();
        }

        private void OnImport(object sender, EventArgs e)
        {
            try
            {
                using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt", Title = "导入菜谱（每行：菜名|分类|难度）" })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    int added = 0;
                    foreach (var line in File.ReadAllLines(dlg.FileName, Encoding.UTF8))
                    {
                        var p = line.Split('|');
                        if (p.Length < 1 || string.IsNullOrWhiteSpace(p[0])) continue;
                        string cat = p.Length > 1 && Cats.Contains(p[1].Trim()) ? p[1].Trim() : "荤菜";
                        int lv;
                        int.TryParse(p.Length > 2 ? p[2] : "3", out lv);
                        if (lv < 1 || lv > 5) lv = 3;
                        string name = p[0].Trim();
                        if (_dishes.Any(d => d.Name == name)) continue;
                        _dishes.Add(new Dish { Name = name, Cat = cat, Level = lv });
                        added++;
                    }
                    SaveDishes();
                    RefreshList();
                    MessageBox.Show("导入完成，新增 " + added + " 个菜品。", "导入完成");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("导入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshList()
        {
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (var d in _dishes)
            {
                var item = new ListViewItem(d.Name) { Tag = d };
                item.SubItems.Add(d.Cat);
                item.SubItems.Add(new string('★', d.Level));
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();
        }

        private void RefreshHistory()
        {
            _lstHistory.BeginUpdate();
            _lstHistory.Items.Clear();
            foreach (var h in _history.AsEnumerable().Reverse())
                _lstHistory.Items.Add(h);
            _lstHistory.EndUpdate();
        }

        // ---------- 随机推荐 ----------
        private void Recommend(bool reroll)
        {
            var used = new HashSet<string>();
            foreach (var h in _history)
            {
                int idx = h.IndexOf('|');
                if (idx < 0) continue;
                foreach (var n in h.Substring(idx + 1).Split('+'))
                    used.Add(n.Trim());
            }
            string meat = Pick("荤菜", used), veg = Pick("素菜", used), soup = Pick("汤", used);
            _lblMeat.Text = "荤菜：" + meat;
            _lblVeg.Text = "素菜：" + veg;
            _lblSoup.Text = "汤：" + soup;
            string ts = DateTime.Now.ToString("MM-dd HH:mm");
            string combo = ts + "|" + meat + "+" + veg + "+" + soup;
            _history.Add(combo);
            while (_history.Count > 10) _history.RemoveAt(0);
            SaveHistory();
            RefreshHistory();
        }

        private string Pick(string cat, HashSet<string> used)
        {
            var all = _dishes.Where(d => d.Cat == cat).ToList();
            if (all.Count == 0) return "（" + cat + "库为空）";
            var pool = all.Where(d => !used.Contains(d.Name)).ToList();
            if (pool.Count == 0) pool = all; // 避免重复后不够用时放开限制
            return pool[_rnd.Next(pool.Count)].Name;
        }

        // ---------- 转盘 ----------
        private void OnSpin(object sender, EventArgs e)
        {
            if (_spinning) return;
            if (_dishes.Count < 2) { MessageBox.Show("至少需要 2 个菜品才能转动转盘。", "提示"); return; }
            _winner = -1;
            _spinning = true;
            _vel = 14 + (float)(_rnd.NextDouble() * 8); // 随机初速
            _spinTimer.Start();
        }

        private void SpinTick(object sender, EventArgs e)
        {
            _rot += _vel;
            _vel *= 0.972f; // 减速缓动
            if (_vel < 0.25f)
            {
                _spinTimer.Stop();
                _spinning = false;
                int count = _dishes.Count;
                double sweep = 360.0 / count;
                double rel = ((270.0 - _rot) % 360 + 360) % 360; // 指针在顶部 270°
                _winner = (int)(rel / sweep) % count;
                _lblWheelResult.Text = "选中：" + _dishes[_winner].Name;
                _wheel.Invalidate();
                MessageBox.Show("今晚就吃：" + _dishes[_winner].Name + "！", "转盘结果");
            }
            _wheel.Invalidate();
        }

        private void WheelPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int count = _dishes.Count;
            if (count == 0) return;
            float cx = _wheel.Width / 2f, cy = _wheel.Height / 2f;
            float r = Math.Min(cx, cy) - 6;
            if (r < 20) return;
            float sweep = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float start = _rot + i * sweep;
                g.FillPie(new SolidBrush(WheelColors[i % WheelColors.Length]), cx - r, cy - r, r * 2, r * 2, start, sweep);
                g.DrawPie(Pens.White, cx - r, cy - r, r * 2, r * 2, start, sweep);
                if (i == _winner)
                    g.DrawPie(new Pen(Color.Goldenrod, 4), cx - r, cy - r, r * 2, r * 2, start, sweep);
            }
            // 沿半径排布的文字
            string nameFont = count > 24 ? "Microsoft YaHei UI" : "Microsoft YaHei UI";
            float fontSize = count > 30 ? 6.5f : count > 18 ? 8f : 10f;
            using (var f = new Font(nameFont, fontSize))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < count; i++)
                {
                    float mid = _rot + i * sweep + sweep / 2f;
                    bool flip = (mid % 360) > 90 && (mid % 360) < 270;
                    g.ResetTransform();
                    g.TranslateTransform(cx, cy);
                    g.RotateTransform(mid);
                    if (flip) g.RotateTransform(180);
                    string name = _dishes[i].Name;
                    if (name.Length > 6) name = name.Substring(0, 6);
                    g.DrawString(name, f, Brushes.Black, flip ? -(r * 0.55f) : r * 0.55f, 0, sf);
                }
            }
            g.ResetTransform();
            // 顶部指针
            var pts = new[] { new PointF(cx - 10, cy - r - 2), new PointF(cx + 10, cy - r - 2), new PointF(cx, cy - r + 16) };
            g.FillPolygon(Brushes.Firebrick, pts);
            g.FillEllipse(Brushes.SaddleBrown, cx - 14, cy - 14, 28, 28);
        }
    }
}
