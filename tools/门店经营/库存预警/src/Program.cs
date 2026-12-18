using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace StockAlert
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

    internal sealed class StockItem
    {
        public string Name;
        public int Current, Safety, LeadDays, Suggested;
        public string Status { get { return Current < Safety ? "需补货" : Current == Safety ? "到预警线" : "正常"; } }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<StockItem> items = new List<StockItem>();
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox itemName = new TextBox(), current = new TextBox(), safety = new TextBox(), lead = new TextBox();
        private readonly Label error = new Label(), status = new Label(), summary = new Label();
        private readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "库存预警", "stock.csv");

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "库存预警"; Width = 980; Height = 720; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "库存预警", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "低于安全库存红标提醒；建议补货量 = max(0, 2 × 安全库存 − 当前库存)。", AutoSize = true, Location = new Point(20, 50) };
            var g = new GroupBox { Text = "录入 / 修改库存", Location = new Point(20, 86), Size = new Size(920, 120) };
            Add(g, "商品名称", 18, 48, itemName, 220); Add(g, "当前库存", 254, 48, current, 110); Add(g, "安全库存", 380, 48, safety, 110); Add(g, "补货周期（天）", 506, 48, lead, 120);
            var add = new Button { Text = "添加商品", Location = new Point(650, 45), Size = new Size(105, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var update = new Button { Text = "更新选中", Location = new Point(768, 45), Size = new Size(105, 32) }; g.Controls.Add(add); g.Controls.Add(update);
            var load = new Button { Text = "读取 CSV", Location = new Point(20, 222), Size = new Size(110, 32) };
            var del = new Button { Text = "删除选中", Location = new Point(142, 222), Size = new Size(110, 32) };
            var export = new Button { Text = "导出库存表", Location = new Point(264, 222), Size = new Size(120, 32) };
            summary.SetBounds(410, 226, 530, 28); summary.ForeColor = Color.FromArgb(0, 100, 70);
            error.SetBounds(20, 268, 920, 28); error.ForeColor = Color.Red;
            grid.SetBounds(20, 307, 920, 310); grid.AutoGenerateColumns = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.RowHeadersVisible = false;
            string[] h = { "商品名称", "当前库存", "安全库存", "补货周期(天)", "建议补货量", "状态" }, f = { "Name", "Current", "Safety", "LeadDays", "Suggested", "Status" }; int[] w = { 27, 14, 14, 16, 16, 13 };
            for (int i = 0; i < h.Length; i++) grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = h[i], DataPropertyName = f[i], FillWeight = w[i] });
            status.SetBounds(20, 632, 920, 25);
            Controls.AddRange(new Control[] { title, intro, g, grid, error, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            add.Click += delegate { AddOrUpdate(false); }; update.Click += delegate { AddOrUpdate(true); }; del.Click += Delete; load.Click += LoadCsv; export.Click += Export;
            grid.SelectionChanged += delegate { FillSelected(); };
            grid.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e) { var row = grid.Rows[e.RowIndex]; var x = row.DataBoundItem as StockItem; if (x != null && x.Current < x.Safety) { e.CellStyle.BackColor = Color.FromArgb(255, 225, 225); e.FormattingApplied = true; } };
            Load += delegate { LoadData(); ApplyFont(); Bind(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); }
        private void Add(Control parent, string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); parent.Controls.Add(l); parent.Controls.Add(box); }

        private void LoadData()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)); if (!File.Exists(file)) return;
                foreach (var f in File.ReadAllLines(file).Skip(1).Select(Split)) if (f.Length >= 4) items.Add(new StockItem { Name = f[0], Current = int.Parse(f[1]), Safety = int.Parse(f[2]), LeadDays = int.Parse(f[3]) });
            }
            catch (Exception ex) { error.Text = "读取失败：" + ex.Message; }
        }

        private void SaveData()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)); var sb = new StringBuilder("商品名称,当前库存,安全库存,补货周期\r\n"); foreach (var x in items) sb.AppendLine(string.Join(",", Csv(x.Name), x.Current, x.Safety, x.LeadDays)); File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
        }

        private void Bind()
        {
            grid.DataSource = null; foreach (var x in items) x.Suggested = Math.Max(0, x.Safety * 2 - x.Current); grid.DataSource = items.ToList();
            summary.Text = string.Format("商品 {0} 种　低于安全库存 {1} 种　建议补货总量 {2}", items.Count, items.Count(x => x.Current < x.Safety), items.Sum(x => x.Suggested));
        }

        private void AddOrUpdate(bool update)
        {
            string n = itemName.Text.Trim(); int c, s, l;
            if (n.Length < 1 || n.Length > 60) { error.Text = "商品名称须为 1～60 个字符。"; return; }
            if (!int.TryParse(current.Text, out c) || c < 0 || c > 100000000 || !int.TryParse(safety.Text, out s) || s <= 0 || s > 100000000) { error.Text = "当前库存须为 0～100000000，安全库存须为 1～100000000 的整数。"; return; }
            if (!int.TryParse(lead.Text, out l) || l < 0 || l > 3650) { error.Text = "补货周期须为 0～3650 天的整数。"; return; }
            var existing = items.FirstOrDefault(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase));
            if (update)
            {
                var selected = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as StockItem;
                if (selected == null) { error.Text = "请先选择要更新的商品。"; return; }
                if (existing != null && existing != selected) { error.Text = "已存在同名商品。"; return; }
                selected.Name = n; selected.Current = c; selected.Safety = s; selected.LeadDays = l;
            }
            else
            {
                if (existing != null) { error.Text = "已存在同名商品，请使用更新功能。"; return; }
                items.Add(new StockItem { Name = n, Current = c, Safety = s, LeadDays = l });
            }
            SaveData(); Bind(); error.Text = ""; itemName.Text = current.Text = safety.Text = lead.Text = ""; status.Text = "库存数据已保存。";
        }

        private void FillSelected()
        {
            var x = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as StockItem;
            if (x == null) return; itemName.Text = x.Name; current.Text = x.Current.ToString(); safety.Text = x.Safety.ToString(); lead.Text = x.LeadDays.ToString();
        }

        private void Delete(object sender, EventArgs e)
        {
            var x = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as StockItem; if (x == null) { error.Text = "请先选择要删除的商品。"; return; }
            if (MessageBox.Show("确定删除商品“" + x.Name + "”的库存记录吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            items.Remove(x); SaveData(); Bind(); error.Text = ""; status.Text = "记录已删除。";
        }

        private void LoadCsv(object sender, EventArgs e)
        {
            using (var d = new OpenFileDialog { Filter = "CSV 文件 (*.csv)|*.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var imported = new List<StockItem>(); int lineNo = 1;
                    foreach (var line in File.ReadAllLines(d.FileName))
                    {
                        lineNo++; if (lineNo == 2 && line.Replace(" ", "").StartsWith("商品名称")) continue; if (string.IsNullOrWhiteSpace(line)) continue;
                        var f = Split(line); int c, s, l;
                        if (f.Length < 4 || string.IsNullOrWhiteSpace(f[0]) || !int.TryParse(f[1], out c) || c < 0 || !int.TryParse(f[2], out s) || s <= 0 || !int.TryParse(f[3], out l) || l < 0) throw new InvalidDataException("第 " + lineNo + " 行格式或数值无效。");
                        imported.Add(new StockItem { Name = f[0].Trim(), Current = c, Safety = s, LeadDays = l });
                    }
                    if (imported.Count == 0) throw new InvalidDataException("文件中没有可导入的数据。");
                    if (MessageBox.Show("导入将替换当前库存表，共 " + imported.Count + " 条。是否继续？", "导入确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                    items.Clear(); items.AddRange(imported); SaveData(); Bind(); error.Text = ""; status.Text = "CSV 导入完成。";
                }
                catch (Exception ex) { error.Text = "导入失败：" + ex.Message; }
            }
        }

        private void Export(object sender, EventArgs e)
        {
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "库存预警表.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder("商品名称,当前库存,安全库存,补货周期,建议补货量,状态\r\n"); foreach (var x in items) sb.AppendLine(string.Join(",", Csv(x.Name), x.Current, x.Safety, x.LeadDays, x.Suggested, Csv(x.Status)));
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "库存表已导出。";
                }
                catch (Exception ex) { error.Text = "导出失败：" + ex.Message; }
            }
        }

        private static string Csv(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
        private static string[] Split(string s)
        {
            var list = new List<string>(); var b = new StringBuilder(); bool q = false;
            for (int i = 0; i < s.Length; i++) { char c = s[i]; if (c == '"') { if (q && i + 1 < s.Length && s[i + 1] == '"') { b.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { list.Add(b.ToString()); b.Clear(); } else b.Append(c); }
            list.Add(b.ToString()); return list.ToArray();
        }
    }
}
