using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MiniInventory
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

    internal sealed class Product
    {
        public string Id, Name, Category;
        public decimal Cost, Price;
        public int Stock, LowStock;
        public string Alert { get { return Stock <= LowStock ? "低库存" : "正常"; } }
    }
    internal sealed class Movement
    {
        public string Id, ProductId, Date, Type, Note;
        public int Quantity;
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Product> products = new List<Product>();
        private readonly List<Movement> movements = new List<Movement>();
        private readonly DataGridView productGrid = new DataGridView(), moveGrid = new DataGridView();
        private readonly TextBox productName = new TextBox(), category = new TextBox(), cost = new TextBox(), price = new TextBox(), stock = new TextBox(), low = new TextBox(), quantity = new TextBox(), note = new TextBox(), search = new TextBox();
        private readonly ComboBox moveType = new ComboBox(); private readonly DateTimePicker date = new DateTimePicker();
        private readonly Label error = new Label(), status = new Label(), stats = new Label();
        private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "商品进销存简版");
        private string productFile, movementFile;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            productFile = Path.Combine(folder, "products.csv"); movementFile = Path.Combine(folder, "movements.csv");
            Text = "商品进销存简版"; Width = 1180; Height = 820; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "商品进销存简版", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "入库增加库存、出库扣减库存；库存低于或等于预警值时红标提醒。", AutoSize = true, Location = new Point(20, 50) };
            var g1 = new GroupBox { Text = "新增商品", Location = new Point(20, 85), Size = new Size(1120, 112) };
            Add(g1, "商品名称", 16, 48, productName, 170); Add(g1, "分类", 198, 48, category, 120); Add(g1, "进货价", 330, 48, cost, 95); Add(g1, "售价", 437, 48, price, 95); Add(g1, "初始库存", 544, 48, stock, 90); Add(g1, "低库存阈值", 646, 48, low, 100);
            var add = new Button { Text = "添加商品", Location = new Point(768, 45), Size = new Size(105, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var del = new Button { Text = "删除选中商品", Location = new Point(886, 45), Size = new Size(125, 32) }; g1.Controls.Add(add); g1.Controls.Add(del);
            var g2 = new GroupBox { Text = "出入库（作用于选中的商品）", Location = new Point(20, 207), Size = new Size(1120, 92) };
            Add(g2, "类型", 16, 45, moveType, 100); Add(g2, "数量", 128, 45, quantity, 100); Add(g2, "日期", 240, 45, date, 130); Add(g2, "备注", 382, 45, note, 270);
            var apply = new Button { Text = "确认出入库", Location = new Point(674, 42), Size = new Size(120, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var delMove = new Button { Text = "撤销选中流水", Location = new Point(806, 42), Size = new Size(125, 32) }; g2.Controls.Add(apply); g2.Controls.Add(delMove);
            moveType.Items.AddRange(new object[] { "入库", "出库" }); moveType.SelectedIndex = 0;
            var pl = new Label { Text = "商品库存", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), Location = new Point(20, 310), AutoSize = true };
            search.SetBounds(112, 304, 220, 27); var export = new Button { Text = "导出库存与流水", Location = new Point(346, 302), Size = new Size(140, 32) };
            productGrid.SetBounds(20, 346, 690, 350); moveGrid.SetBounds(730, 346, 410, 350);
            SetupGrid(productGrid, new[] { "名称", "分类", "进价", "售价", "库存", "预警值", "状态" }, new[] { "Name", "Category", "Cost", "Price", "Stock", "LowStock", "Alert" }, new[] { 24, 16, 12, 12, 10, 12, 14 });
            SetupGrid(moveGrid, new[] { "商品", "日期", "类型", "数量", "备注" }, new[] { "ProductName", "Date", "Type", "Quantity", "Note" }, new[] { 25, 20, 14, 14, 27 });
            moveGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "编号", DataPropertyName = "Id", Visible = false });
            stats.SetBounds(20, 708, 720, 28); error.SetBounds(20, 742, 1120, 28); error.ForeColor = Color.Red; status.SetBounds(20, 780, 1120, 24);
            Controls.AddRange(new Control[] { title, intro, g1, g2, pl, productGrid, moveGrid, stats, error, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            productGrid.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e) { var row = productGrid.Rows[e.RowIndex]; var p = row.DataBoundItem as Product; if (p != null && p.Stock <= p.LowStock) { e.CellStyle.BackColor = Color.FromArgb(255, 230, 230); e.FormattingApplied = true; } };
            productGrid.SelectionChanged += delegate { RefreshMovements(); };
            add.Click += delegate { AddProduct(); }; del.Click += DeleteProduct; apply.Click += ApplyMovement; delMove.Click += UndoMovement;
            export.Click += Export; search.TextChanged += delegate { RefreshProducts(); };
            Load += delegate { LoadAll(); ApplyFont(); RefreshProducts(); RefreshMovements(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); }
        private void SetupGrid(DataGridView g, string[] headers, string[] fields, int[] weights)
        {
            g.AutoGenerateColumns = false; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; g.ReadOnly = true; g.AllowUserToAddRows = false; g.MultiSelect = false; g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.RowHeadersVisible = false;
            for (int i = 0; i < headers.Length; i++) g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = headers[i], DataPropertyName = fields[i], FillWeight = weights[i] });
            LayoutSafety.FillLastColumn(moveGrid);
        }

        private void LoadAll()
        {
            try
            {
                Directory.CreateDirectory(folder);
                if (File.Exists(productFile)) foreach (var f in File.ReadAllLines(productFile).Skip(1).Select(Split)) if (f.Length >= 7) products.Add(new Product { Id = f[0], Name = f[1], Category = f[2], Cost = decimal.Parse(f[3], CultureInfo.InvariantCulture), Price = decimal.Parse(f[4], CultureInfo.InvariantCulture), Stock = int.Parse(f[5]), LowStock = int.Parse(f[6]) });
                if (File.Exists(movementFile)) foreach (var f in File.ReadAllLines(movementFile).Skip(1).Select(Split)) if (f.Length >= 6) movements.Add(new Movement { Id = f[0], ProductId = f[1], Date = f[2], Type = f[3], Quantity = int.Parse(f[4]), Note = f[5] });
            }
            catch (Exception ex) { error.Text = "数据读取失败：" + ex.Message; }
        }

        private void SaveProducts()
        {
            Directory.CreateDirectory(folder); var sb = new StringBuilder("编号,名称,分类,进货价,售价,库存,低库存阈值\r\n"); foreach (var p in products) sb.AppendLine(string.Join(",", Csv(p.Id), Csv(p.Name), Csv(p.Category), N(p.Cost), N(p.Price), p.Stock, p.LowStock)); File.WriteAllText(productFile, sb.ToString(), Encoding.UTF8);
        }
        private void SaveMovements()
        {
            Directory.CreateDirectory(folder); var sb = new StringBuilder("编号,商品编号,日期,类型,数量,备注\r\n"); foreach (var m in movements) sb.AppendLine(string.Join(",", Csv(m.Id), Csv(m.ProductId), Csv(m.Date), Csv(m.Type), m.Quantity, Csv(m.Note))); File.WriteAllText(movementFile, sb.ToString(), Encoding.UTF8);
        }

        private void RefreshProducts()
        {
            string key = search.Text.Trim(); productGrid.DataSource = products.Where(x => (x.Name + " " + x.Category + " " + x.Alert).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            stats.Text = string.Format("商品 {0} 种　库存总量 {1}　低库存商品 {2} 种　库存货值 ￥{3:N2}", products.Count, products.Sum(x => x.Stock), products.Count(x => x.Stock <= x.LowStock), products.Sum(x => x.Cost * x.Stock));
        }

        private void RefreshMovements()
        {
            if (productGrid.CurrentRow == null) { moveGrid.DataSource = null; return; }
            var p = productGrid.CurrentRow.DataBoundItem as Product; if (p == null) return;
            moveGrid.DataSource = movements.Where(x => x.ProductId == p.Id).OrderByDescending(x => x.Date).Select(x => new { ProductName = p.Name, x.Date, x.Type, x.Quantity, x.Note, x.Id }).ToList();
        }

        private void AddProduct()
        {
            string n = productName.Text.Trim(), c = category.Text.Trim(); decimal co, pr; int st, lo;
            if (n.Length < 1 || n.Length > 60) { error.Text = "商品名称须为 1～60 个字符。"; return; }
            if (products.Any(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase) && x.Category.Equals(c, StringComparison.OrdinalIgnoreCase))) { error.Text = "相同分类下已存在该商品。"; return; }
            if (!decimal.TryParse(cost.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out co) || co < 0 || !decimal.TryParse(price.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out pr) || pr < 0) { error.Text = "进货价和售价须为大于或等于 0 的数字。"; return; }
            if (!int.TryParse(stock.Text, out st) || st < 0 || st > 100000000 || !int.TryParse(low.Text, out lo) || lo < 0 || lo > 100000000) { error.Text = "初始库存和低库存阈值须为 0～100000000 的整数。"; return; }
            products.Add(new Product { Id = Guid.NewGuid().ToString("N"), Name = n, Category = c, Cost = co, Price = pr, Stock = st, LowStock = lo }); SaveProducts(); error.Text = "";
            productName.Text = category.Text = cost.Text = price.Text = stock.Text = low.Text = ""; RefreshProducts();
        }

        private Product SelectedProduct() { return productGrid.CurrentRow == null ? null : productGrid.CurrentRow.DataBoundItem as Product; }

        private void ApplyMovement(object sender, EventArgs e)
        {
            var p = SelectedProduct(); int q;
            if (p == null) { error.Text = "请先选择要出入库的商品。"; return; }
            if (!int.TryParse(quantity.Text, out q) || q <= 0 || q > 100000000) { error.Text = "出入库数量须为 1～100000000 的整数。"; return; }
            int delta = moveType.SelectedIndex == 0 ? q : -q; if (p.Stock + delta < 0) { error.Text = "出库数量不能超过当前库存。"; return; }
            movements.Add(new Movement { Id = Guid.NewGuid().ToString("N"), ProductId = p.Id, Date = date.Value.ToString("yyyy-MM-dd"), Type = moveType.Text, Quantity = delta, Note = note.Text.Trim() });
            p.Stock += delta; SaveProducts(); SaveMovements(); error.Text = ""; quantity.Text = note.Text = ""; status.Text = "出入库已保存，库存已更新。"; RefreshProducts(); RefreshMovements();
        }

        private void DeleteProduct(object sender, EventArgs e)
        {
            var p = SelectedProduct(); if (p == null) { error.Text = "请先选择要删除的商品。"; return; }
            if (MessageBox.Show("确定删除商品“" + p.Name + "”及其全部出入库流水吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            products.Remove(p); movements.RemoveAll(x => x.ProductId == p.Id); SaveProducts(); SaveMovements(); RefreshProducts(); RefreshMovements(); status.Text = "商品已删除。";
        }

        private void UndoMovement(object sender, EventArgs e)
        {
            if (moveGrid.CurrentRow == null) { error.Text = "请先选择要撤销的流水。"; return; }
            string id = moveGrid.CurrentRow.Cells[5].Value as string; var m = movements.FirstOrDefault(x => x.Id == id); var p = m == null ? null : products.FirstOrDefault(x => x.Id == m.ProductId);
            if (m == null || p == null) return;
            if (MessageBox.Show("确定撤销这笔流水并恢复原库存吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            if (p.Stock - m.Quantity < 0) { error.Text = "撤销后库存会为负数，请先处理其他出库记录。"; return; }
            p.Stock -= m.Quantity; movements.Remove(m); SaveProducts(); SaveMovements(); RefreshProducts(); RefreshMovements(); status.Text = "流水已撤销，库存已恢复。";
        }

        private void Export(object sender, EventArgs e)
        {
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "商品进销存报表.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder("商品名称,分类,进货价,售价,当前库存,低库存阈值,状态\r\n"); foreach (var p in products) sb.AppendLine(string.Join(",", Csv(p.Name), Csv(p.Category), N(p.Cost), N(p.Price), p.Stock, p.LowStock, Csv(p.Alert)));
                    sb.AppendLine("\r\n出入库流水\r\n商品名称,日期,类型,数量,备注\r\n"); foreach (var m in movements) { var p = products.FirstOrDefault(x => x.Id == m.ProductId); if (p != null) sb.AppendLine(string.Join(",", Csv(p.Name), Csv(m.Date), Csv(m.Type), m.Quantity, Csv(m.Note))); }
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "报表已导出。";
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
