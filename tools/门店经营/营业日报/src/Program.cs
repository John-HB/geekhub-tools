using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace DailySales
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

    internal sealed class DayRecord
    {
        public string Id, Date;
        public decimal Revenue, Refund, Cost;
        public int Orders;
        public decimal Average { get { return Orders <= 0 ? 0 : Revenue / Orders; } }
        public decimal Gross { get { return Revenue - Refund - Cost; } }
        public decimal Margin { get { return Revenue == 0 ? 0 : Gross / Revenue * 100m; } }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<DayRecord> records = new List<DayRecord>();
        private readonly DataGridView grid = new DataGridView();
        private readonly DateTimePicker date = new DateTimePicker(), month = new DateTimePicker();
        private readonly TextBox revenue = new TextBox(), orders = new TextBox(), refund = new TextBox(), cost = new TextBox();
        private readonly Label error = new Label(), preview = new Label(), summary = new Label(), status = new Label();
        private readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "营业日报", "daily.csv");

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "营业日报"; Width = 1120; Height = 750; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "营业日报", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "客单价 = 营业额 ÷ 订单数；毛利 = 营业额 − 退款 − 成本；毛利率 = 毛利 ÷ 营业额。", AutoSize = true, Location = new Point(20, 50) };
            var g = new GroupBox { Text = "录入日报", Location = new Point(20, 86), Size = new Size(1060, 118) };
            Add(g, "日期", 18, 48, date, 140); Add(g, "营业额（元）", 174, 48, revenue, 130); Add(g, "订单数", 320, 48, orders, 100); Add(g, "退款（元）", 436, 48, refund, 120); Add(g, "成本（元）", 572, 48, cost, 120);
            var add = new Button { Text = "保存日报", Location = new Point(712, 45), Size = new Size(110, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var del = new Button { Text = "删除选中", Location = new Point(836, 45), Size = new Size(110, 32) }; g.Controls.Add(add); g.Controls.Add(del);
            preview.SetBounds(18, 88, 990, 23); preview.ForeColor = Color.FromArgb(0, 100, 70); g.Controls.Add(preview);
            var ml = new Label { Text = "汇总月份", Location = new Point(20, 225), AutoSize = true }; month.SetBounds(100, 219, 130, 28); month.Format = DateTimePickerFormat.Custom; month.CustomFormat = "yyyy-MM";
            var export = new Button { Text = "导出月报", Location = new Point(246, 217), Size = new Size(110, 32) };
            summary.SetBounds(380, 217, 700, 32); summary.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); summary.ForeColor = Color.FromArgb(0, 100, 70);
            error.SetBounds(20, 263, 1060, 28); error.ForeColor = Color.Red;
            grid.SetBounds(20, 303, 1060, 340); grid.AutoGenerateColumns = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.RowHeadersVisible = false;
            string[] h = { "日期", "营业额", "订单数", "客单价", "退款", "成本", "毛利", "毛利率" }, f = { "Date", "Revenue", "Orders", "Average", "Refund", "Cost", "Gross", "Margin" };
            int[] w = { 14, 13, 10, 13, 12, 12, 13, 13 }; for (int i = 0; i < h.Length; i++) grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = h[i], DataPropertyName = f[i], FillWeight = w[i] });
            status.SetBounds(20, 660, 1060, 25);
            Controls.AddRange(new Control[] { title, intro, g, ml, export, summary, error, grid, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            add.Click += delegate { SaveRecord(); }; del.Click += DeleteRecord; export.Click += Export; month.ValueChanged += delegate { Bind(); };
            revenue.TextChanged += delegate { Preview(); }; orders.TextChanged += delegate { Preview(); }; refund.TextChanged += delegate { Preview(); }; cost.TextChanged += delegate { Preview(); };
            Load += delegate { LoadRecords(); ApplyFont(); Bind(); Preview(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); }
        private void Add(Control parent, string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); parent.Controls.Add(l); parent.Controls.Add(box); }

        private void LoadRecords()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                if (!File.Exists(file)) return;
                foreach (var f in File.ReadAllLines(file).Skip(1).Select(Split)) if (f.Length >= 6) records.Add(new DayRecord { Id = f[0], Date = f[1], Revenue = decimal.Parse(f[2], CultureInfo.InvariantCulture), Orders = int.Parse(f[3]), Refund = decimal.Parse(f[4], CultureInfo.InvariantCulture), Cost = decimal.Parse(f[5], CultureInfo.InvariantCulture) });
            }
            catch (Exception ex) { error.Text = "读取失败：" + ex.Message; }
        }

        private void SaveAll()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)); var sb = new StringBuilder("编号,日期,营业额,订单数,退款,成本\r\n"); foreach (var r in records) sb.AppendLine(string.Join(",", Csv(r.Id), Csv(r.Date), N(r.Revenue), r.Orders, N(r.Refund), N(r.Cost))); File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
        }

        private void Preview()
        {
            decimal rev, refu, co; int ord;
            if (!decimal.TryParse(revenue.Text, out rev) || !int.TryParse(orders.Text, out ord) || !decimal.TryParse(refund.Text, out refu) || !decimal.TryParse(cost.Text, out co)) { preview.Text = "填写有效数字后显示毛利与毛利率。"; return; }
            decimal avg = ord > 0 ? rev / ord : 0, gross = rev - refu - co, margin = rev > 0 ? gross / rev * 100 : 0;
            preview.Text = string.Format("客单价 ￥{0:N2}　毛利 ￥{1:N2}　毛利率 {2:N2}%", avg, gross, margin);
        }

        private void SaveRecord()
        {
            string d = date.Value.ToString("yyyy-MM-dd"); decimal rev, refu, co; int ord;
            if (!decimal.TryParse(revenue.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out rev) || rev < 0 || rev > 1000000000) { error.Text = "营业额须为 0～1000000000 的数字。"; return; }
            if (!int.TryParse(orders.Text, out ord) || ord < 0 || ord > 100000000) { error.Text = "订单数须为 0～100000000 的整数。"; return; }
            if (ord == 0 && rev > 0) { error.Text = "营业额大于 0 时订单数必须大于 0。"; return; }
            if (!decimal.TryParse(refund.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out refu) || refu < 0 || refu > rev) { error.Text = "退款须为 0 到营业额之间的数字。"; return; }
            if (!decimal.TryParse(cost.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out co) || co < 0 || co > 1000000000) { error.Text = "成本须为 0～1000000000 的数字。"; return; }
            if (records.Any(x => x.Date == d)) { error.Text = "该日期已有日报，请删除原记录后再录入。"; return; }
            records.Add(new DayRecord { Id = Guid.NewGuid().ToString("N"), Date = d, Revenue = rev, Orders = ord, Refund = refu, Cost = co }); SaveAll(); error.Text = ""; status.Text = "日报已保存。"; Bind();
        }

        private void Bind()
        {
            string prefix = month.Value.ToString("yyyy-MM"); var list = records.Where(x => x.Date.StartsWith(prefix, StringComparison.Ordinal)).OrderByDescending(x => x.Date).ToList(); grid.DataSource = list;
            decimal rev = list.Sum(x => x.Revenue), refu = list.Sum(x => x.Refund), co = list.Sum(x => x.Cost), gross = rev - refu - co; int ord = list.Sum(x => x.Orders);
            summary.Text = string.Format("{0}：{1} 天　营业额 ￥{2:N2}　订单 {3}　毛利 ￥{4:N2}　毛利率 {5:N2}%", prefix, list.Count, rev, ord, gross, rev == 0 ? 0 : gross / rev * 100m);
        }

        private void DeleteRecord(object sender, EventArgs e)
        {
            var r = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as DayRecord; if (r == null) { error.Text = "请先选择要删除的日报。"; return; }
            if (MessageBox.Show("确定删除 " + r.Date + " 的营业日报吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            records.Remove(r); SaveAll(); Bind(); status.Text = "日报已删除。";
        }

        private void Export(object sender, EventArgs e)
        {
            string prefix = month.Value.ToString("yyyy-MM"); var list = records.Where(x => x.Date.StartsWith(prefix, StringComparison.Ordinal)).OrderBy(x => x.Date).ToList();
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "营业月报_" + prefix + ".csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder("日期,营业额,订单数,客单价,退款,成本,毛利,毛利率%\r\n"); foreach (var r in list) sb.AppendLine(string.Join(",", Csv(r.Date), N(r.Revenue), r.Orders, N(r.Average), N(r.Refund), N(r.Cost), N(r.Gross), r.Margin.ToString("0.00")));
                    decimal rev = list.Sum(x => x.Revenue), gross = rev - list.Sum(x => x.Refund) - list.Sum(x => x.Cost); sb.AppendLine(string.Join(",", "月汇总", N(rev), list.Sum(x => x.Orders), rev == 0 ? "0.00" : N(rev / list.Sum(x => x.Orders)), N(list.Sum(x => x.Refund)), N(list.Sum(x => x.Cost)), N(gross), rev == 0 ? "0.00" : (gross / rev * 100m).ToString("0.00")));
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "月报已导出。";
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
