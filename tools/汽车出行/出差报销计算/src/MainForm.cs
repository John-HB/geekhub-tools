using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace TravelExpense
{
    public class ExpenseItem
    {
        public DateTime Date;
        public string Type;
        public decimal Amount;
        public string Note;
    }

    public class MainForm : Form
    {
        private static readonly string[] Types = { "交通-飞机", "交通-高铁", "打车", "住宿", "餐补", "其他" };

        private readonly List<ExpenseItem> _items = new List<ExpenseItem>();
        private DateTimePicker _dtpDate;
        private ComboBox _cmbType;
        private NumericUpDown _numAmount;
        private TextBox _txtNote;
        private ListView _lv;
        private NumericUpDown _numMeal, _numIntercity;
        private CheckBox _chkMealOn, _chkIntercityOn;
        private Label _lblDays, _lblSubsidy, _lblTotal;
        private readonly Label[] _lblSub = new Label[Types.Length];

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "出差报销计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(1060, 660);
            MinimumSize = new Size(940, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadSettings();
            LoadCsv();
            RefreshAll();
        }

        private static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "出差报销计算");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string CsvPath { get { return Path.Combine(DataDir, "entries.csv"); } }
        private static string SettingsPath { get { return Path.Combine(DataDir, "settings.txt"); } }

        private void BuildUi()
        {
            // 顶部录入区
            var top = new GroupBox { Text = "添加行程条目", Dock = DockStyle.Top, Height = 84 };
            var lblDate = new Label { Text = "日期:", AutoSize = true, Location = new Point(14, 38) };
            _dtpDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(58, 34), Width = 110 };
            var lblType = new Label { Text = "类型:", AutoSize = true, Location = new Point(186, 38) };
            _cmbType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(230, 34), Width = 118 };
            _cmbType.Items.AddRange(Types);
            _cmbType.SelectedIndex = 0;
            var lblAmt = new Label { Text = "金额(元):", AutoSize = true, Location = new Point(366, 38) };
            _numAmount = new NumericUpDown { Location = new Point(438, 34), Width = 100, Maximum = 1000000, DecimalPlaces = 2 };
            var lblNote = new Label { Text = "备注:", AutoSize = true, Location = new Point(556, 38) };
            _txtNote = new TextBox { Location = new Point(600, 34), Width = 300 };
            _txtNote.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) OnAdd(null, null); };
            var btnAdd = new Button { Text = "添加条目", Location = new Point(912, 30), Width = 100, Height = 32 };
            btnAdd.Click += OnAdd;
            top.Controls.AddRange(new Control[] { lblDate, _dtpDate, lblType, _cmbType, lblAmt, _numAmount, lblNote, _txtNote, btnAdd });

            // 右侧：补贴设置 + 分类小计 + 按钮
            var right = new Panel { Dock = DockStyle.Right, Width = 396 };

            var gbSubsidy = new GroupBox { Text = "补贴规则（按行程天数计算）", Dock = DockStyle.Top, Height = 168 };
            _lblDays = new Label { Text = "行程天数：-", AutoSize = true, Location = new Point(16, 30) };
            _chkMealOn = new CheckBox { Text = "启用每日餐补", AutoSize = true, Location = new Point(16, 58), Checked = true };
            _numMeal = new NumericUpDown { Location = new Point(230, 56), Width = 90, Maximum = 10000, DecimalPlaces = 0, Value = 100 };
            var lblMeal = new Label { Text = "元/天", AutoSize = true, Location = new Point(324, 60) };
            _chkIntercityOn = new CheckBox { Text = "启用城际交通按天补贴", AutoSize = true, Location = new Point(16, 88), Checked = true };
            _numIntercity = new NumericUpDown { Location = new Point(230, 86), Width = 90, Maximum = 10000, DecimalPlaces = 0, Value = 50 };
            var lblInter = new Label { Text = "元/天", AutoSize = true, Location = new Point(324, 90) };
            var lblRule = new Label
            {
                Text = "城际补贴条件：存在飞机/高铁条目时，按行程总天数 × 每日补贴计。",
                AutoSize = true,
                Location = new Point(16, 122),
                ForeColor = Color.Gray
            };
            _numMeal.ValueChanged += (s, e) => RefreshSummary();
            _numIntercity.ValueChanged += (s, e) => RefreshSummary();
            _chkMealOn.CheckedChanged += (s, e) => RefreshSummary();
            _chkIntercityOn.CheckedChanged += (s, e) => RefreshSummary();
            gbSubsidy.Controls.AddRange(new Control[] { _lblDays, _chkMealOn, _numMeal, lblMeal, _chkIntercityOn, _numIntercity, lblInter, lblRule });

            var gbSummary = new GroupBox { Text = "分类小计", Dock = DockStyle.Fill };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10, 12, 6, 6), WrapContents = false };
            for (int i = 0; i < Types.Length; i++)
            {
                _lblSub[i] = new Label { Text = Types[i] + "：¥ 0.00", AutoSize = true, Margin = new Padding(2, 3, 2, 3) };
                flow.Controls.Add(_lblSub[i]);
            }
            _lblSubsidy = new Label { Text = "补贴合计：¥ 0.00", AutoSize = true, ForeColor = Color.DarkCyan, Margin = new Padding(2, 8, 2, 3) };
            flow.Controls.Add(_lblSubsidy);
            _lblTotal = new Label { Text = "报销总计：¥ 0.00", AutoSize = true, Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(200, 60, 30) };
            flow.Controls.Add(_lblTotal);
            gbSummary.Controls.Add(flow);

            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 110, FlowDirection = FlowDirection.TopDown, Padding = new Padding(8, 8, 8, 8), WrapContents = false };
            var btnDel = new Button { Text = "删除选中条目", Width = 360, Height = 30 };
            btnDel.Click += OnDelete;
            var btnClear = new Button { Text = "清空全部条目", Width = 360, Height = 30 };
            btnClear.Click += OnClear;
            var btnExport = new Button { Text = "导出报销单 CSV（含分类汇总）", Width = 360, Height = 30 };
            btnExport.Click += OnExport;
            btnPanel.Controls.AddRange(new Control[] { btnDel, btnClear, btnExport });

            right.Controls.Add(gbSummary);
            right.Controls.Add(btnPanel);
            right.Controls.Add(gbSubsidy);

            // 左侧条目列表
            _lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = true, GridLines = true, HideSelection = false };
            _lv.Columns.Add("日期", 100);
            _lv.Columns.Add("类型", 110);
            _lv.Columns.Add("金额(元)", 100, HorizontalAlignment.Right);
            _lv.Columns.Add("备注", 320);

            Controls.Add(_lv);
            Controls.Add(right);
            Controls.Add(top);
        }

        private void OnAdd(object sender, EventArgs e)
        {
            try
            {
                if (_numAmount.Value <= 0)
                {
                    MessageBox.Show("金额必须大于 0。", "输入有误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var item = new ExpenseItem
                {
                    Date = _dtpDate.Value.Date,
                    Type = _cmbType.Text,
                    Amount = _numAmount.Value,
                    Note = _txtNote.Text.Trim()
                };
                _items.Add(item);
                SaveCsv();
                RefreshAll();
                _txtNote.Text = "";
            }
            catch (Exception ex)
            {
                MessageBox.Show("添加失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDelete(object sender, EventArgs e)
        {
            if (_lv.SelectedItems.Count == 0) { MessageBox.Show("请先选中要删除的条目。", "提示"); return; }
            var r = MessageBox.Show("确定删除选中的 " + _lv.SelectedItems.Count + " 条条目吗？", "删除确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
            foreach (ListViewItem it in _lv.SelectedItems)
            {
                var rec = it.Tag as ExpenseItem;
                if (rec != null) _items.Remove(rec);
            }
            SaveCsv();
            RefreshAll();
        }

        private void OnClear(object sender, EventArgs e)
        {
            if (_items.Count == 0) return;
            var r = MessageBox.Show("确定清空全部 " + _items.Count + " 条条目吗？此操作不可恢复。", "清空确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
            _items.Clear();
            SaveCsv();
            RefreshAll();
        }

        private void OnExport(object sender, EventArgs e)
        {
            try
            {
                if (_items.Count == 0) { MessageBox.Show("暂无条目可导出。", "提示"); return; }
                using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "出差报销单.csv" })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    var sb = new StringBuilder();
                    sb.AppendLine("出差报销单");
                    DateTime min = _items.Min(x => x.Date), max = _items.Max(x => x.Date);
                    sb.AppendLine("行程日期," + min.ToString("yyyy-MM-dd") + " 至 " + max.ToString("yyyy-MM-dd"));
                    sb.AppendLine();
                    sb.AppendLine("日期,类型,金额(元),备注");
                    foreach (var it in _items.OrderBy(x => x.Date))
                        sb.Append(it.Date.ToString("yyyy-MM-dd")).Append(',')
                          .Append(it.Type).Append(',')
                          .Append(it.Amount.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                          .Append(Esc(it.Note)).AppendLine();
                    sb.AppendLine();
                    sb.AppendLine("分类小计,,,");
                    decimal entryTotal = 0;
                    for (int i = 0; i < Types.Length; i++)
                    {
                        decimal sum = _items.Where(x => x.Type == Types[i]).Sum(x => x.Amount);
                        entryTotal += sum;
                        sb.Append(Types[i]).Append(",,")
                          .Append(sum.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine();
                    }
                    sb.Append("条目合计,,,").Append(entryTotal.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine();
                    sb.AppendLine();
                    int days = (int)(max - min).TotalDays + 1;
                    decimal meal = _chkMealOn.Checked ? days * _numMeal.Value : 0;
                    bool hasIntercity = _items.Any(x => x.Type == "交通-飞机" || x.Type == "交通-高铁");
                    decimal intercity = (_chkIntercityOn.Checked && hasIntercity) ? days * _numIntercity.Value : 0;
                    sb.AppendLine("补贴,,");
                    sb.Append("餐补（" + days + " 天 × " + _numMeal.Value.ToString("0") + " 元）,,")
                      .Append(meal.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine();
                    sb.Append("城际交通补贴（" + days + " 天 × " + _numIntercity.Value.ToString("0") + " 元）,,")
                      .Append(intercity.ToString("0.00", CultureInfo.InvariantCulture)).AppendLine();
                    sb.AppendLine();
                    sb.Append("报销总计,,,").Append((entryTotal + meal + intercity).ToString("0.00", CultureInfo.InvariantCulture)).AppendLine();
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("报销单已导出到：\n" + dlg.FileName, "导出成功");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private void RefreshAll()
        {
            RefreshList();
            RefreshSummary();
        }

        private void RefreshList()
        {
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (var it in _items.OrderBy(x => x.Date))
            {
                var item = new ListViewItem(it.Date.ToString("yyyy-MM-dd")) { Tag = it };
                item.SubItems.Add(it.Type);
                item.SubItems.Add(it.Amount.ToString("0.00"));
                item.SubItems.Add(it.Note);
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();
        }

        private void RefreshSummary()
        {
            decimal entryTotal = 0;
            for (int i = 0; i < Types.Length; i++)
            {
                decimal sum = _items.Where(x => x.Type == Types[i]).Sum(x => x.Amount);
                entryTotal += sum;
                _lblSub[i].Text = Types[i] + "：¥ " + sum.ToString("0.00");
            }

            int days = 0;
            string range = "";
            if (_items.Count > 0)
            {
                DateTime min = _items.Min(x => x.Date), max = _items.Max(x => x.Date);
                days = (int)(max - min).TotalDays + 1;
                range = "（" + min.ToString("MM-dd") + " ~ " + max.ToString("MM-dd") + "）";
            }
            _lblDays.Text = "行程天数：自动计算 " + days + " 天 " + range;

            decimal meal = (_chkMealOn.Checked && days > 0) ? days * _numMeal.Value : 0;
            bool hasIntercity = _items.Any(x => x.Type == "交通-飞机" || x.Type == "交通-高铁");
            decimal intercity = (_chkIntercityOn.Checked && hasIntercity && days > 0) ? days * _numIntercity.Value : 0;
            _lblSubsidy.Text = "补贴合计：餐补 ¥ " + meal.ToString("0.00") + " + 城际交通 ¥ " + intercity.ToString("0.00");

            decimal total = entryTotal + meal + intercity;
            _lblTotal.Text = "报销总计：¥ " + total.ToString("0.00");
        }

        private void SaveCsv()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("日期,类型,金额,备注");
                foreach (var it in _items)
                    sb.Append(it.Date.ToString("yyyy-MM-dd")).Append(',')
                      .Append(it.Type).Append(',')
                      .Append(it.Amount.ToString(CultureInfo.InvariantCulture)).Append(',')
                      .Append(Esc(it.Note)).AppendLine();
                File.WriteAllText(CsvPath, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadCsv()
        {
            try
            {
                _items.Clear();
                if (!File.Exists(CsvPath)) return;
                var lines = File.ReadAllLines(CsvPath);
                for (int i = 1; i < lines.Length; i++)
                {
                    var p = SplitCsvLine(lines[i]);
                    if (p.Length < 3) continue;
                    DateTime d;
                    decimal amt;
                    if (!DateTime.TryParse(p[0], out d)) continue;
                    if (!decimal.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out amt)) continue;
                    _items.Add(new ExpenseItem
                    {
                        Date = d.Date,
                        Type = p[1],
                        Amount = amt,
                        Note = p.Length > 3 ? p[3] : ""
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取历史数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveSettings()
        {
            try
            {
                File.WriteAllText(SettingsPath,
                    "meal=" + _numMeal.Value.ToString(CultureInfo.InvariantCulture) + "\n" +
                    "mealOn=" + (_chkMealOn.Checked ? "1" : "0") + "\n" +
                    "intercity=" + _numIntercity.Value.ToString(CultureInfo.InvariantCulture) + "\n" +
                    "intercityOn=" + (_chkIntercityOn.Checked ? "1" : "0"), Encoding.UTF8);
            }
            catch { /* 设置保存失败不影响主功能 */ }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                foreach (var line in File.ReadAllLines(SettingsPath))
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim();
                    string v = line.Substring(idx + 1).Trim();
                    decimal num;
                    if (k == "meal" && decimal.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out num)) _numMeal.Value = Math.Min(_numMeal.Maximum, Math.Max(0, num));
                    if (k == "intercity" && decimal.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out num)) _numIntercity.Value = Math.Min(_numIntercity.Maximum, Math.Max(0, num));
                    if (k == "mealOn") _chkMealOn.Checked = v == "1";
                    if (k == "intercityOn") _chkIntercityOn.Checked = v == "1";
                }
            }
            catch { /* 设置损坏时使用默认值 */ }
        }

        // 极简 CSV 解析：支持带引号字段
        private static string[] SplitCsvLine(string line)
        {
            var result = new List<string>();
            var cur = new StringBuilder();
            bool inQuote = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuote)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQuote = false;
                    }
                    else cur.Append(c);
                }
                else if (c == '"') inQuote = true;
                else if (c == ',') { result.Add(cur.ToString()); cur.Length = 0; }
                else cur.Append(c);
            }
            result.Add(cur.ToString());
            return result.ToArray();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            SaveSettings();
        }
    }
}
