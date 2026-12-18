using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace FarmProfit
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("操作失败：" + e.Exception.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + ((Exception)e.ExceptionObject).Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal sealed class Batch
    {
        public string Id, Date, Variety, Unit;
        public decimal Quantity, Seed, Feed, Medicine, Labor, Other, SalePrice;
        public decimal TotalCost { get { return Seed + Feed + Medicine + Labor + Other; } }
        public decimal Revenue { get { return Quantity * SalePrice; } }
        public decimal Profit { get { return Revenue - TotalCost; } }
        public decimal BreakEven { get { return Quantity == 0 ? 0 : TotalCost / Quantity; } }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Batch> batches = new List<Batch>();
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox variety = new TextBox(), quantity = new TextBox(), seed = new TextBox(), feed = new TextBox(), medicine = new TextBox(), labor = new TextBox(), other = new TextBox(), salePrice = new TextBox();
        private readonly ComboBox unit = new ComboBox(); private readonly DateTimePicker date = new DateTimePicker();
        private readonly Label error = new Label(), status = new Label(), total = new Label(), revenue = new Label(), profit = new Label(), breakEven = new Label();
        private readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "养殖收益核算", "records.csv");

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "养殖收益核算"; Width = 1150; Height = 800; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "养殖收益核算", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "成本项均填写本批次总金额；预计售价按每只、每尾、每公斤或每亩填写。", AutoSize = true, Location = new Point(20, 50) };
            var g = new GroupBox { Text = "录入一批养殖收益", Location = new Point(20, 86), Size = new Size(1090, 204) };
            Add(g, "品种", 18, 47, variety, 160); Add(g, "数量", 194, 47, quantity, 110); Add(g, "单位", 320, 47, unit, 90); Add(g, "预计售价（元/单位）", 426, 47, salePrice, 150); Add(g, "日期", 592, 47, date, 140);
            Add(g, "苗种成本", 18, 113, seed, 140); Add(g, "饲料成本", 174, 113, feed, 140); Add(g, "药费", 330, 113, medicine, 140); Add(g, "人工", 486, 113, labor, 140); Add(g, "其他", 642, 113, other, 140);
            unit.Items.AddRange(new object[] { "只", "尾", "公斤", "亩" }); unit.SelectedIndex = 0;
            total.SetBounds(18, 158, 240, 28); revenue.SetBounds(272, 158, 240, 28); profit.SetBounds(526, 158, 240, 28); breakEven.SetBounds(780, 158, 260, 28); g.Controls.AddRange(new Control[] { total, revenue, profit, breakEven });
            var save = new Button { Text = "保存并计算", Location = new Point(20, 305), Size = new Size(130, 34), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var del = new Button { Text = "删除选中", Location = new Point(164, 305), Size = new Size(120, 34) };
            var export = new Button { Text = "导出核算表", Location = new Point(298, 305), Size = new Size(130, 34) };
            error.SetBounds(20, 352, 1090, 30); error.ForeColor = Color.Red;
            grid.SetBounds(20, 394, 1090, 300); grid.AutoGenerateColumns = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.RowHeadersVisible = false;
            string[] h = { "日期", "品种", "数量", "单位", "总成本", "预计收入", "预计利润", "保本价", "利润率" }, f = { "Date", "Variety", "Quantity", "Unit", "TotalCost", "Revenue", "Profit", "BreakEven", "ProfitRate" }; int[] w = { 13, 16, 10, 8, 14, 14, 14, 12, 12 };
            for (int i = 0; i < h.Length; i++) grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = h[i], DataPropertyName = f[i], FillWeight = w[i] });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "编号", DataPropertyName = "Id", Visible = false });
            LayoutSafety.FillLastColumn(grid);
            status.SetBounds(20, 710, 1090, 25);
            Controls.AddRange(new Control[] { title, intro, g, grid, error, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            save.Click += delegate { SaveBatch(); }; del.Click += Delete; export.Click += Export;
            foreach (var box in new Control[] { quantity, seed, feed, medicine, labor, other, salePrice }) box.TextChanged += delegate { Preview(); };
            grid.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e) { var row = grid.Rows[e.RowIndex]; if (row.DataBoundItem != null) { object value = row.DataBoundItem.GetType().GetProperty("Profit").GetValue(row.DataBoundItem, null); if (value is decimal && (decimal)value < 0) { e.CellStyle.BackColor = Color.FromArgb(255, 225, 225); e.FormattingApplied = true; } } };
            Load += delegate { LoadRecords(); ApplyFont(); Bind(); Preview(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); }
        private void Add(Control parent, string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); parent.Controls.Add(l); parent.Controls.Add(box); }

        private void LoadRecords()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)); if (!File.Exists(file)) return;
                foreach (var f in File.ReadAllLines(file).Skip(1).Select(Split)) if (f.Length >= 11) batches.Add(new Batch { Id = f[0], Date = f[1], Variety = f[2], Unit = f[3], Quantity = decimal.Parse(f[4], CultureInfo.InvariantCulture), Seed = decimal.Parse(f[5], CultureInfo.InvariantCulture), Feed = decimal.Parse(f[6], CultureInfo.InvariantCulture), Medicine = decimal.Parse(f[7], CultureInfo.InvariantCulture), Labor = decimal.Parse(f[8], CultureInfo.InvariantCulture), Other = decimal.Parse(f[9], CultureInfo.InvariantCulture), SalePrice = decimal.Parse(f[10], CultureInfo.InvariantCulture) });
            }
            catch (Exception ex) { error.Text = "读取失败：" + ex.Message; }
        }

        private void SaveAll()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)); var sb = new StringBuilder("编号,日期,品种,单位,数量,苗种成本,饲料成本,药费,人工,其他,预计售价\r\n"); foreach (var b in batches) sb.AppendLine(string.Join(",", Csv(b.Id), Csv(b.Date), Csv(b.Variety), Csv(b.Unit), b.Quantity.ToString("0.00", CultureInfo.InvariantCulture), N(b.Seed), N(b.Feed), N(b.Medicine), N(b.Labor), N(b.Other), N(b.SalePrice))); File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
        }

        private void Preview()
        {
            decimal q, s, fe, med, lab, oth, price;
            if (!decimal.TryParse(quantity.Text, out q) || !decimal.TryParse(seed.Text, out s) || !decimal.TryParse(feed.Text, out fe) || !decimal.TryParse(medicine.Text, out med) || !decimal.TryParse(labor.Text, out lab) || !decimal.TryParse(other.Text, out oth) || !decimal.TryParse(salePrice.Text, out price)) { total.Text = revenue.Text = profit.Text = breakEven.Text = ""; return; }
            decimal c = s + fe + med + lab + oth, r = q * price, p = r - c; total.Text = "总成本：￥" + c.ToString("N2"); revenue.Text = "预计收入：￥" + r.ToString("N2"); profit.Text = "预计利润：￥" + p.ToString("N2"); breakEven.Text = "保本价：￥" + (q == 0 ? 0 : c / q).ToString("N2") + " / " + unit.Text; profit.ForeColor = p < 0 ? Color.Red : Color.FromArgb(0, 100, 70);
        }

        private void SaveBatch()
        {
            string n = variety.Text.Trim(); decimal q, s, fe, med, lab, oth, price;
            if (n.Length < 1 || n.Length > 40) { error.Text = "品种名称须为 1～40 个字符。"; return; }
            if (!decimal.TryParse(quantity.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out q) || q <= 0 || q > 1000000000) { error.Text = "数量须为大于 0 且不超过 1000000000 的数字。"; return; }
            decimal[] values; string[] names = { "苗种成本", "饲料成本", "药费", "人工", "其他", "预计售价" };
            if (!decimal.TryParse(seed.Text, out s) || !decimal.TryParse(feed.Text, out fe) || !decimal.TryParse(medicine.Text, out med) || !decimal.TryParse(labor.Text, out lab) || !decimal.TryParse(other.Text, out oth) || !decimal.TryParse(salePrice.Text, out price)) { error.Text = "成本与售价必须全部填写为数字。"; return; }
            values = new[] { s, fe, med, lab, oth, price }; for (int i = 0; i < values.Length; i++) if (values[i] < 0 || values[i] > 1000000000000m) { error.Text = names[i] + "须为 0～1 万亿的数字。"; return; }
            batches.Add(new Batch { Id = Guid.NewGuid().ToString("N"), Date = date.Value.ToString("yyyy-MM-dd"), Variety = n, Unit = unit.Text, Quantity = q, Seed = s, Feed = fe, Medicine = med, Labor = lab, Other = oth, SalePrice = price });
            SaveAll(); error.Text = ""; status.Text = "收益核算已保存。"; Bind(); Preview();
        }

        private void Bind() { grid.DataSource = batches.OrderByDescending(x => x.Date).Select(x => new { x.Id, x.Date, x.Variety, x.Quantity, x.Unit, x.TotalCost, x.Revenue, x.Profit, x.BreakEven, ProfitRate = x.Revenue == 0 ? 0 : x.Profit / x.Revenue * 100m }).ToList(); }

        private void Delete(object sender, EventArgs e)
        {
            var row = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem; if (row == null) { error.Text = "请先选择要删除的核算记录。"; return; }
            string id = grid.CurrentRow.Cells[9].Value as string; var b = batches.FirstOrDefault(x => x.Id == id);
            if (b == null || MessageBox.Show("确定删除 " + b.Date + " 的“" + b.Variety + "”核算记录吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            batches.Remove(b); SaveAll(); Bind(); status.Text = "记录已删除。";
        }

        private void Export(object sender, EventArgs e)
        {
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "养殖收益核算表.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder("日期,品种,数量,单位,苗种成本,饲料成本,药费,人工,其他,总成本,预计售价,预计收入,预计利润,保本价,利润率%\r\n"); foreach (var b in batches) sb.AppendLine(string.Join(",", Csv(b.Date), Csv(b.Variety), b.Quantity.ToString("0.00"), Csv(b.Unit), N(b.Seed), N(b.Feed), N(b.Medicine), N(b.Labor), N(b.Other), N(b.TotalCost), N(b.SalePrice), N(b.Revenue), N(b.Profit), N(b.BreakEven), (b.Revenue == 0 ? 0 : b.Profit / b.Revenue * 100m).ToString("0.00")));
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "核算表已导出。";
                }
                catch (Exception ex) { error.Text = "导出失败：" + ex.Message; }
            }
        }

        private static string N(decimal v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        private static string Csv(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
        private static string[] Split(string s)
        {
            var list = new List<string>(); var b = new StringBuilder(); bool q = false;
            for (int i = 0; i < s.Length; i++) { char c = s[i]; if (c == '"') { if (q && i + 1 < s.Length && s[i + 1] == '"') { b.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { list.Add(b.ToString()); b.Clear(); } else b.Append(c); }
            list.Add(b.ToString()); return list.ToArray();
        }
    }
}
