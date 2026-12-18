using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PurchaseCompare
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

    internal sealed class BuyItem
    {
        public string Id, Name;
        public int Quantity;
    }
    internal sealed class Quote
    {
        public string ItemId, Supplier;
        public decimal UnitPrice, Freight;
        public int Minimum;
    }
    internal sealed class SupplierTotal
    {
        public string Supplier;
        public decimal Total;
        public bool Complete;
    }

    internal sealed class MainForm : Form
    {
        private readonly List<BuyItem> items = new List<BuyItem>();
        private readonly List<Quote> quotes = new List<Quote>();
        private readonly DataGridView itemGrid = new DataGridView(), quoteGrid = new DataGridView();
        private readonly TextBox itemName = new TextBox(), quantity = new TextBox(), unitPrice = new TextBox(), minimum = new TextBox(), freight = new TextBox();
        private readonly ComboBox supplier = new ComboBox();
        private readonly Label error = new Label(), status = new Label(), recommendation = new Label();
        private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "采购比价单");
        private string itemFile, quoteFile;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            itemFile = Path.Combine(folder, "items.csv"); quoteFile = Path.Combine(folder, "quotes.csv");
            Text = "采购比价单"; Width = 1120; Height = 770; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "采购比价单", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "每家供应商分别比较：max(采购量, 起订量) × 单价 + 单次运费；缺报价的供应商不参与推荐。", AutoSize = true, Location = new Point(20, 50) };
            var g1 = new GroupBox { Text = "采购商品", Location = new Point(20, 86), Size = new Size(1060, 100) };
            Add(g1, "商品名称", 18, 47, itemName, 250); Add(g1, "采购数量", 284, 47, quantity, 120);
            var add = new Button { Text = "添加商品", Location = new Point(424, 44), Size = new Size(110, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var del = new Button { Text = "删除选中商品", Location = new Point(548, 44), Size = new Size(130, 32) }; g1.Controls.Add(add); g1.Controls.Add(del);
            var g2 = new GroupBox { Text = "录入 / 更新供应商报价（作用于选中商品）", Location = new Point(20, 197), Size = new Size(1060, 100) };
            Add(g2, "供应商", 18, 47, supplier, 110); Add(g2, "单价", 144, 47, unitPrice, 110); Add(g2, "起订量", 270, 47, minimum, 110); Add(g2, "运费", 396, 47, freight, 110);
            var save = new Button { Text = "保存报价", Location = new Point(526, 44), Size = new Size(110, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var delQuote = new Button { Text = "删除选中报价", Location = new Point(650, 44), Size = new Size(130, 32) }; g2.Controls.Add(save); g2.Controls.Add(delQuote);
            supplier.Items.AddRange(new object[] { "供应商A", "供应商B", "供应商C" }); supplier.SelectedIndex = 0;
            var il = new Label { Text = "商品列表", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), Location = new Point(20, 307), AutoSize = true };
            itemGrid.SetBounds(20, 340, 300, 270); quoteGrid.SetBounds(340, 340, 740, 270);
            SetupGrid(itemGrid, new[] { "商品", "采购量" }, new[] { "Name", "Quantity" }, new[] { 65, 35 });
            SetupGrid(quoteGrid, new[] { "商品", "供应商", "单价", "起订量", "运费", "采购金额" }, new[] { "ItemName", "Supplier", "UnitPrice", "Minimum", "Freight", "Subtotal" }, new[] { 22, 15, 13, 12, 12, 16 });
            var calc = new Button { Text = "计算最低总成本", Location = new Point(20, 622), Size = new Size(160, 34), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var export = new Button { Text = "导出明细", Location = new Point(194, 622), Size = new Size(120, 34) };
            recommendation.SetBounds(334, 622, 746, 34); recommendation.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); recommendation.ForeColor = Color.FromArgb(0, 100, 70);
            error.SetBounds(20, 668, 1060, 28); error.ForeColor = Color.Red; status.SetBounds(20, 708, 1060, 24);
            Controls.AddRange(new Control[] { title, intro, g1, g2, il, itemGrid, quoteGrid, error, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            add.Click += delegate { AddItem(); }; del.Click += DeleteItem; save.Click += SaveQuote; delQuote.Click += DeleteQuote; calc.Click += delegate { Calculate(); }; export.Click += Export;
            itemGrid.SelectionChanged += delegate { RefreshQuotes(); }; quoteGrid.SelectionChanged += delegate { FillQuote(); };
            Load += delegate { LoadAll(); ApplyFont(); RefreshItems(); RefreshQuotes(); Calculate(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); }
        private void SetupGrid(DataGridView g, string[] headers, string[] fields, int[] weights)
        {
            g.AutoGenerateColumns = false; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; g.ReadOnly = true; g.AllowUserToAddRows = false; g.MultiSelect = false; g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.RowHeadersVisible = false;
            for (int i = 0; i < headers.Length; i++) g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = headers[i], DataPropertyName = fields[i], FillWeight = weights[i] });
        }

        private void LoadAll()
        {
            try
            {
                Directory.CreateDirectory(folder);
                if (File.Exists(itemFile)) foreach (var f in File.ReadAllLines(itemFile).Skip(1).Select(Split)) if (f.Length >= 3) items.Add(new BuyItem { Id = f[0], Name = f[1], Quantity = int.Parse(f[2]) });
                if (File.Exists(quoteFile)) foreach (var f in File.ReadAllLines(quoteFile).Skip(1).Select(Split)) if (f.Length >= 5) quotes.Add(new Quote { ItemId = f[0], Supplier = f[1], UnitPrice = decimal.Parse(f[2], CultureInfo.InvariantCulture), Minimum = int.Parse(f[3]), Freight = decimal.Parse(f[4], CultureInfo.InvariantCulture) });
            }
            catch (Exception ex) { error.Text = "读取失败：" + ex.Message; }
        }

        private void SaveItems()
        {
            Directory.CreateDirectory(folder); var sb = new StringBuilder("编号,商品名称,采购数量\r\n"); foreach (var x in items) sb.AppendLine(string.Join(",", Csv(x.Id), Csv(x.Name), x.Quantity)); File.WriteAllText(itemFile, sb.ToString(), Encoding.UTF8);
        }
        private void SaveQuotes()
        {
            Directory.CreateDirectory(folder); var sb = new StringBuilder("商品编号,供应商,单价,起订量,运费\r\n"); foreach (var x in quotes) sb.AppendLine(string.Join(",", Csv(x.ItemId), Csv(x.Supplier), N(x.UnitPrice), x.Minimum, N(x.Freight))); File.WriteAllText(quoteFile, sb.ToString(), Encoding.UTF8);
        }

        private void RefreshItems() { itemGrid.DataSource = items.ToList(); RefreshQuotes(); }
        private BuyItem SelectedItem() { return itemGrid.CurrentRow == null ? null : itemGrid.CurrentRow.DataBoundItem as BuyItem; }
        private decimal Subtotal(BuyItem i, Quote q) { return Math.Max(i.Quantity, q.Minimum) * q.UnitPrice + q.Freight; }

        private void RefreshQuotes()
        {
            var i = SelectedItem();
            quoteGrid.DataSource = i == null ? null : quotes.Where(x => x.ItemId == i.Id).Select(x => new { ItemName = i.Name, x.Supplier, x.UnitPrice, x.Minimum, x.Freight, Subtotal = Subtotal(i, x), ItemId = x.ItemId }).ToList();
        }

        private void AddItem()
        {
            string n = itemName.Text.Trim(); int q;
            if (n.Length < 1 || n.Length > 60) { error.Text = "商品名称须为 1～60 个字符。"; return; }
            if (!int.TryParse(quantity.Text, out q) || q <= 0 || q > 100000000) { error.Text = "采购数量须为 1～100000000 的整数。"; return; }
            if (items.Any(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase))) { error.Text = "商品名称不能重复。"; return; }
            items.Add(new BuyItem { Id = Guid.NewGuid().ToString("N"), Name = n, Quantity = q }); SaveItems(); itemName.Text = quantity.Text = ""; error.Text = ""; RefreshItems(); Calculate();
        }

        private void DeleteItem(object sender, EventArgs e)
        {
            var i = SelectedItem(); if (i == null) { error.Text = "请先选择要删除的商品。"; return; }
            if (MessageBox.Show("确定删除商品“" + i.Name + "”及其供应商报价吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            items.Remove(i); quotes.RemoveAll(x => x.ItemId == i.Id); SaveItems(); SaveQuotes(); RefreshItems(); Calculate(); status.Text = "商品及报价已删除。";
        }

        private void SaveQuote(object sender, EventArgs e)
        {
            var i = SelectedItem(); decimal p, f; int m;
            if (i == null) { error.Text = "请先选择采购商品。"; return; }
            if (!decimal.TryParse(unitPrice.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out p) || p < 0 || p > 1000000000) { error.Text = "单价须为 0～1000000000 的数字。"; return; }
            if (!int.TryParse(minimum.Text, out m) || m <= 0 || m > 100000000) { error.Text = "起订量须为 1～100000000 的整数。"; return; }
            if (!decimal.TryParse(freight.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out f) || f < 0 || f > 1000000000) { error.Text = "运费须为 0～1000000000 的数字。"; return; }
            var q = quotes.FirstOrDefault(x => x.ItemId == i.Id && x.Supplier == supplier.Text);
            if (q == null) quotes.Add(new Quote { ItemId = i.Id, Supplier = supplier.Text, UnitPrice = p, Minimum = m, Freight = f }); else { q.UnitPrice = p; q.Minimum = m; q.Freight = f; }
            SaveQuotes(); error.Text = ""; status.Text = "报价已保存。"; RefreshQuotes(); Calculate();
        }

        private void DeleteQuote(object sender, EventArgs e)
        {
            if (quoteGrid.CurrentRow == null) { error.Text = "请先选择要删除的报价。"; return; }
            string name = quoteGrid.CurrentRow.Cells[0].Value as string, sup = quoteGrid.CurrentRow.Cells[1].Value as string; var i = items.FirstOrDefault(x => x.Name == name); var q = i == null ? null : quotes.FirstOrDefault(x => x.ItemId == i.Id && x.Supplier == sup);
            if (q == null || MessageBox.Show("确定删除“" + name + "”的“" + sup + "”报价吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            quotes.Remove(q); SaveQuotes(); RefreshQuotes(); Calculate(); status.Text = "报价已删除。";
        }

        private void FillQuote()
        {
            if (quoteGrid.CurrentRow == null) return;
            supplier.Text = quoteGrid.CurrentRow.Cells[1].Value as string; unitPrice.Text = quoteGrid.CurrentRow.Cells[2].Value.ToString(); minimum.Text = quoteGrid.CurrentRow.Cells[3].Value.ToString(); freight.Text = quoteGrid.CurrentRow.Cells[4].Value.ToString();
        }

        private void Calculate()
        {
            var totals = new List<SupplierTotal>();
            for (int s = 0; s < 3; s++)
            {
                string name = "供应商" + (char)('A' + s); bool complete = items.Count > 0; decimal total = 0;
                foreach (var i in items) { var q = quotes.FirstOrDefault(x => x.ItemId == i.Id && x.Supplier == name); if (q == null) { complete = false; break; } total += Subtotal(i, q); }
                totals.Add(new SupplierTotal { Supplier = name, Total = total, Complete = complete });
            }
            var valid = totals.Where(x => x.Complete).OrderBy(x => x.Total).ToList();
            if (valid.Count == 0) recommendation.Text = "暂无完整报价。请为每件商品补齐至少一家供应商 A/B/C 的报价。";
            else
            {
                var best = valid[0]; recommendation.Text = string.Format("推荐：{0}　最低总成本 ￥{1:N2}　", best.Supplier, best.Total) + string.Join("　", totals.Select(x => x.Supplier + (x.Complete ? " ￥" + x.Total.ToString("N2") : " 报价不全")));
            }
        }

        private void Export(object sender, EventArgs e)
        {
            Calculate();
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "采购比价明细.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder("商品,采购量,供应商,单价,起订量,运费,采购金额\r\n"); foreach (var i in items) foreach (var q in quotes.Where(x => x.ItemId == i.Id)) sb.AppendLine(string.Join(",", Csv(i.Name), i.Quantity, Csv(q.Supplier), N(q.UnitPrice), q.Minimum, N(q.Freight), N(Subtotal(i, q))));
                    sb.AppendLine("\r\n" + recommendation.Text); File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "采购比价明细已导出。";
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
        private static void Add(Control parent, string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); parent.Controls.Add(l); parent.Controls.Add(box); }
    }
}
