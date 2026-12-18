using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace FeedCost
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

    internal sealed class Ingredient
    {
        public  string Name { get; set; }
        public decimal Percent, Price;
    }

    internal sealed class MainForm : Form
    {
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox ingredientName = new TextBox(), percent = new TextBox(), price = new TextBox(), processing = new TextBox();
        private readonly Label error = new Label(), ratio = new Label(), cost = new Label(), status = new Label();
        private readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "饲料成本估算", "recipe.csv");

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "饲料成本估算"; Width = 950; Height = 720; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "饲料成本估算", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "每吨成本 = Σ(比例% × 1000kg × 单价/kg) + 加工费；配方比例合计必须为 100%。", AutoSize = true, Location = new Point(20, 50) };
            var g = new GroupBox { Text = "添加原料", Location = new Point(20, 86), Size = new Size(890, 100) };
            Add(g, "原料名称", 18, 47, ingredientName, 220); Add(g, "比例（%）", 254, 47, percent, 110); Add(g, "单价（元/kg）", 380, 47, price, 130);
            var add = new Button { Text = "添加原料", Location = new Point(530, 44), Size = new Size(110, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var remove = new Button { Text = "删除选中", Location = new Point(654, 44), Size = new Size(110, 32) }; g.Controls.Add(add); g.Controls.Add(remove);
            grid.SetBounds(20, 202, 590, 330); grid.AutoGenerateColumns = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.AllowUserToAddRows = false; grid.RowHeadersVisible = false;
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "原料名称", DataPropertyName = "Name", FillWeight = 45 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "比例（%）", DataPropertyName = "Percent", FillWeight = 25 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "单价（元/kg）", DataPropertyName = "Price", FillWeight = 30 });
            LayoutSafety.FillLastColumn(grid);
            var calc = new Button { Text = "计算并保存", Location = new Point(20, 548), Size = new Size(130, 34), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var load = new Button { Text = "读取已存配方", Location = new Point(164, 548), Size = new Size(140, 34) };
            var export = new Button { Text = "导出配方", Location = new Point(318, 548), Size = new Size(120, 34) };
            var pl = new Label { Text = "加工费（元/吨）", Location = new Point(630, 410), AutoSize = true }; processing.SetBounds(630, 434, 140, 27); processing.Text = "0";
            ratio.SetBounds(630, 248, 280, 35); ratio.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            cost.SetBounds(630, 300, 280, 70); cost.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold); cost.ForeColor = Color.FromArgb(0, 100, 70);
            error.SetBounds(20, 596, 890, 42); error.ForeColor = Color.Red; status.SetBounds(20, 650, 890, 25);
            Controls.AddRange(new Control[] { title, intro, g, grid, calc, load, export, pl, ratio, cost, error, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            ratio.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold); cost.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
            grid.CellEndEdit += delegate { ShowSummary(); }; add.Click += delegate { AddIngredient(); }; remove.Click += DeleteIngredient;
            calc.Click += delegate { SaveRecipe(); }; load.Click += delegate { LoadRecipe(false); }; export.Click += Export;
            Load += delegate { LoadRecipe(true); ApplyFont(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); ratio.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold); cost.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold); }
        private void Add(Control parent, string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); parent.Controls.Add(l); parent.Controls.Add(box); }

        private void AddIngredient()
        {
            string n = ingredientName.Text.Trim(); decimal p, priceValue;
            if (n.Length < 1 || n.Length > 40) { error.Text = "原料名称须为 1～40 个字符。"; return; }
            if (!decimal.TryParse(percent.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out p) || p <= 0 || p > 100) { error.Text = "比例须为大于 0 且不超过 100 的数字。"; return; }
            if (!decimal.TryParse(price.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out priceValue) || priceValue < 0 || priceValue > 1000000) { error.Text = "单价须为 0～1000000 的数字。"; return; }
            grid.Rows.Add(n, p.ToString("0.00"), priceValue.ToString("0.00")); ingredientName.Text = percent.Text = price.Text = ""; error.Text = ""; ShowSummary();
        }

        private bool Collect(out List<Ingredient> list, out decimal fee)
        {
            list = new List<Ingredient>(); error.Text = "";
            if (!decimal.TryParse(processing.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out fee) || fee < 0 || fee > 1000000) { error.Text = "加工费须为 0～1000000 的数字。"; return false; }
            if (grid.Rows.Count == 0) { error.Text = "请至少添加一种原料。"; return false; }
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                string n = grid.Rows[i].Cells[0].Value as string; decimal p, priceValue;
                if (string.IsNullOrWhiteSpace(n)) { error.Text = "第 " + (i + 1) + " 行原料名称不能为空。"; return false; }
                if (!decimal.TryParse(grid.Rows[i].Cells[1].Value as string, NumberStyles.Any, CultureInfo.InvariantCulture, out p) || p <= 0 || p > 100) { error.Text = "第 " + (i + 1) + " 行比例须为大于 0 且不超过 100 的数字。"; return false; }
                if (!decimal.TryParse(grid.Rows[i].Cells[2].Value as string, NumberStyles.Any, CultureInfo.InvariantCulture, out priceValue) || priceValue < 0 || priceValue > 1000000) { error.Text = "第 " + (i + 1) + " 行单价无效。"; return false; }
                list.Add(new Ingredient { Name = n.Trim(), Percent = p, Price = priceValue });
            }
            return true;
        }

        private void ShowSummary()
        {
            List<Ingredient> list; decimal fee;
            if (!Collect(out list, out fee)) { ratio.Text = ""; cost.Text = ""; return; }
            decimal sum = list.Sum(x => x.Percent); ratio.Text = string.Format("比例合计：{0:N2}%{1}", sum, Math.Abs(sum - 100m) <= 0.001m ? "（校验通过）" : "（必须为 100%）");
            ratio.ForeColor = Math.Abs(sum - 100m) <= 0.001m ? Color.FromArgb(0, 100, 70) : Color.Red;
            decimal total = list.Sum(x => x.Percent / 100m * 1000m * x.Price) + fee; cost.Text = "每吨成本：￥" + total.ToString("N2");
            error.Text = Math.Abs(sum - 100m) <= 0.001m ? "" : "配方比例合计不是 100%，请调整后再保存或导出。";
        }

        private void SaveRecipe()
        {
            List<Ingredient> list; decimal fee;
            if (!Collect(out list, out fee)) return;
            decimal sum = list.Sum(x => x.Percent); if (Math.Abs(sum - 100m) > 0.001m) { error.Text = "配方比例合计为 " + sum + "%，必须等于 100% 才能保存。"; return; }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)); var sb = new StringBuilder("原料名称,比例%,单价元每kg\r\n"); foreach (var x in list) sb.AppendLine(string.Join(",", Csv(x.Name), x.Percent.ToString("0.00", CultureInfo.InvariantCulture), x.Price.ToString("0.00", CultureInfo.InvariantCulture))); sb.AppendLine("加工费,," + fee.ToString("0.00", CultureInfo.InvariantCulture));
                File.WriteAllText(file, sb.ToString(), Encoding.UTF8); error.Text = ""; status.Text = "比例校验通过，配方已保存。"; ShowSummary();
            }
            catch (Exception ex) { error.Text = "保存失败：" + ex.Message; }
        }

        private void LoadRecipe(bool silent)
        {
            try
            {
                grid.Rows.Clear(); if (File.Exists(file)) foreach (var line in File.ReadAllLines(file).Skip(1)) { var f = Split(line); if (f.Length < 3 || string.IsNullOrWhiteSpace(line)) continue; if (f[0] == "加工费") { processing.Text = f[2]; continue; } grid.Rows.Add(f[0], f[1], f[2]); }
                if (grid.Rows.Count == 0 && !silent) { grid.Rows.Add("玉米", "60.00", "2.60"); grid.Rows.Add("豆粕", "20.00", "3.80"); grid.Rows.Add("麦麸", "15.00", "2.10"); grid.Rows.Add("预混料", "5.00", "4.50"); }
                error.Text = ""; ShowSummary(); if (!silent) status.Text = "已读取本机保存的配方。";
            }
            catch (Exception ex) { error.Text = "读取失败：" + ex.Message; }
        }

        private void DeleteIngredient(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null) { error.Text = "请先选择要删除的原料。"; return; }
            string n = grid.CurrentRow.Cells[0].Value as string;
            if (MessageBox.Show("确定删除原料“" + n + "”吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            grid.Rows.Remove(grid.CurrentRow); ShowSummary();
        }

        private void Export(object sender, EventArgs e)
        {
            List<Ingredient> list; decimal fee; if (!Collect(out list, out fee)) return;
            if (Math.Abs(list.Sum(x => x.Percent) - 100m) > 0.001m) { error.Text = "比例合计必须为 100% 才能导出。"; return; }
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "饲料配方成本.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder("原料名称,比例%,单价元每kg,吨成本元\r\n"); foreach (var x in list) sb.AppendLine(string.Join(",", Csv(x.Name), x.Percent.ToString("0.00"), x.Price.ToString("0.00"), (x.Percent / 100m * 1000m * x.Price).ToString("0.00")));
                    decimal total = list.Sum(x => x.Percent / 100m * 1000m * x.Price) + fee; sb.AppendLine(string.Join(",", "加工费", "", fee.ToString("0.00"), fee.ToString("0.00"))); sb.AppendLine("合计,100.00,," + total.ToString("0.00")); File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "配方已导出。";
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
