using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace FuelCompare
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }
        private static void ShowError(Exception ex)
        {
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "油费对比", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class Car
    {
        public  string Name { get; set; }
        public  double Consumption { get; set; }
        public  double Price { get; set; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly DataGridView grid = new DataGridView();
        private readonly NumericUpDown mileage = new NumericUpDown();
        private readonly TextBox newName = new TextBox();
        private readonly NumericUpDown newConsumption = new NumericUpDown();
        private readonly NumericUpDown newPrice = new NumericUpDown();
        private readonly Label error = new Label();
        private readonly ListView results = new ListView();
        private readonly string dataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "油费对比", "cars.csv");
        private bool loading;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "油费对比"; ClientSize = new Size(900, 650);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(760, 560);
            BackColor = Color.FromArgb(247, 249, 252);

            var title = new Label { Text = "油费对比", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "按统一年行驶里程估算，费用从低到高排序。数据保存在本机。", AutoSize = true, Location = new Point(25, 53), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);

            var annual = new Label { Text = "每年行驶里程（km）", AutoSize = true, Location = new Point(25, 91) };
            mileage.Location = new Point(170, 86); mileage.Width = 135; mileage.Minimum = 1; mileage.Maximum = 1000000; mileage.Value = 15000; mileage.Increment = 1000;
            Controls.Add(annual); Controls.Add(mileage);
            var calc = MakeButton("计算并排序", 325, 84, 125, 34); calc.Click += (s, e) => Compare();
            var save = MakeButton("保存车辆", 462, 84, 115, 34); save.Click += SaveGrid;
            var restore = MakeButton("恢复示例", 589, 84, 115, 34); restore.Click += RestoreSamples;
            var delete = MakeButton("删除选中", 716, 84, 115, 34); delete.Click += DeleteSelected;

            var addGroup = new GroupBox { Text = "添加车型", Location = new Point(25, 134), Size = new Size(850, 70), Font = uiFont };
            addGroup.Controls.Add(new Label { Text = "名称", Location = new Point(14, 30), AutoSize = true });
            newName.Location = new Point(52, 25); newName.Width = 160; addGroup.Controls.Add(newName);
            addGroup.Controls.Add(new Label { Text = "百公里油耗（L）", Location = new Point(228, 30), AutoSize = true });
            newConsumption.Location = new Point(338, 25); newConsumption.Width = 90; newConsumption.DecimalPlaces = 2; newConsumption.Minimum = 0.1M; newConsumption.Maximum = 100; newConsumption.Value = 7; addGroup.Controls.Add(newConsumption);
            addGroup.Controls.Add(new Label { Text = "油价（元/L）", Location = new Point(447, 30), AutoSize = true });
            newPrice.Location = new Point(534, 25); newPrice.Width = 90; newPrice.DecimalPlaces = 2; newPrice.Minimum = 0.1M; newPrice.Maximum = 1000; newPrice.Value = 7.8M; addGroup.Controls.Add(newPrice);
            var add = MakeButton("添加", 650, 23, 85, 31); addGroup.Controls.Add(add); add.Click += AddCar;
            var addNameHint = new Label { Text = "名称会用于结果对比", Location = new Point(744, 30), AutoSize = true, ForeColor = Color.Gray }; addGroup.Controls.Add(addNameHint);
            Controls.Add(addGroup);

            grid.Location = new Point(25, 218); grid.Size = new Size(850, 210); grid.Font = uiFont;
            grid.AutoGenerateColumns = false; grid.AllowUserToAddRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "车型名称", DataPropertyName = "Name", Width = 340 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "百公里油耗（L）", DataPropertyName = "Consumption", Width = 220 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "油价（元/L）", DataPropertyName = "Price", Width = 220 });
            Controls.Add(grid);
            grid.CellEndEdit += GridCellEndEdit;

            results.Location = new Point(25, 444); results.Size = new Size(850, 155); results.Font = uiFont;
            results.View = View.Details; results.FullRowSelect = true; results.GridLines = true;
            results.Columns.Add("排名", 60); results.Columns.Add("车型", 250); results.Columns.Add("百公里油耗", 130); results.Columns.Add("油价", 110); results.Columns.Add("年油费（元）", 160); results.Columns.Add("每月油费（元）", 160);
            LayoutSafety.FillLastColumn(results);
            LayoutSafety.FillLastColumn(grid);
            Controls.Add(results);

            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(27, 420); Controls.Add(error);
            LoadData();
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System };
            Controls.Add(b); return b;
        }

        private void LoadData()
        {
            loading = true;
            var cars = ReadData();
            if (cars.Count == 0) cars = Samples();
            grid.Rows.Clear();
            foreach (var c in cars) grid.Rows.Add(c.Name, c.Consumption.ToString("0.##"), c.Price.ToString("0.##"));
            loading = false;
        }

        private static List<Car> Samples()
        {
            return new List<Car> {
                new Car { Name = "示例：紧凑型轿车", Consumption = 6.5, Price = 7.80 },
                new Car { Name = "示例：中型 SUV", Consumption = 8.8, Price = 7.80 },
                new Car { Name = "示例：混合动力轿车", Consumption = 4.3, Price = 7.80 }
            };
        }

        private void RestoreSamples(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, "确定用示例车型替换当前列表吗？", "恢复示例", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            LoadData(); error.Text = "已恢复示例；点击“保存车辆”写入本机。";
        }

        private List<Car> ReadGrid(bool showError)
        {
            var list = new List<Car>(); error.Text = "";
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                var row = grid.Rows[i];
                string name = Convert.ToString(row.Cells[0].Value).Trim();
                double cons, price;
                bool okCons = double.TryParse(Convert.ToString(row.Cells[1].Value), NumberStyles.Float, CultureInfo.InvariantCulture, out cons) && cons > 0 && cons <= 100;
                bool okPrice = double.TryParse(Convert.ToString(row.Cells[2].Value), NumberStyles.Float, CultureInfo.InvariantCulture, out price) && price > 0 && price <= 1000;
                row.Cells[0].Style.ForeColor = name.Length == 0 ? Color.Red : Color.Black;
                row.Cells[1].Style.ForeColor = okCons ? Color.Black : Color.Red;
                row.Cells[2].Style.ForeColor = okPrice ? Color.Black : Color.Red;
                if (name.Length == 0 || !okCons || !okPrice)
                {
                    if (showError) error.Text = "第 " + (i + 1) + " 行：请填写名称，并输入有效的正数油耗与油价。";
                    return null;
                }
                list.Add(new Car { Name = name, Consumption = cons, Price = price });
            }
            if (list.Count == 0) { if (showError) error.Text = "请至少添加一个车型。"; return null; }
            return list;
        }

        private void AddCar(object sender, EventArgs e)
        {
            string name = newName.Text.Trim();
            if (name.Length == 0 || newConsumption.Value <= 0 || newPrice.Value <= 0)
            {
                error.Text = "请填写车型名称，并确保油耗、油价大于 0。";
                newName.BackColor = name.Length == 0 ? Color.MistyRose : Color.White;
                return;
            }
            grid.Rows.Add(name, newConsumption.Value, newPrice.Value); newName.Clear(); newName.BackColor = Color.White; error.Text = "";
        }

        private void GridCellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (loading || e.RowIndex < 0) return;
            var cars = ReadGrid(false);
            if (cars != null) WriteData(cars);
        }

        private void DeleteSelected(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { error.Text = "请先选中要删除的车型行。"; return; }
            if (MessageBox.Show(this, "确定删除选中的 " + grid.SelectedRows.Count + " 条车型记录吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (DataGridViewRow row in grid.SelectedRows) if (!row.IsNewRow) grid.Rows.Remove(row);
            var cars = ReadGrid(false); if (cars != null) WriteData(cars);
            error.Text = "";
        }

        private void SaveGrid(object sender, EventArgs e)
        {
            var cars = ReadGrid(true); if (cars == null) return;
            WriteData(cars); error.ForeColor = Color.DarkGreen; error.Text = "已保存 " + cars.Count + " 个车型。";
        }

        private void Compare()
        {
            var cars = ReadGrid(true); if (cars == null) return;
            if (mileage.Value <= 0) { error.Text = "每年行驶里程必须大于 0。"; return; }
            double km = (double)mileage.Value;
            var sorted = cars.Select(c => new { Car = c, Year = km / 100.0 * c.Consumption * c.Price }).OrderBy(x => x.Year).ToList();
            results.BeginUpdate(); results.Items.Clear();
            for (int i = 0; i < sorted.Count; i++)
            {
                var x = sorted[i];
                var row = new ListViewItem((i + 1).ToString());
                row.SubItems.AddRange(new[] { x.Car.Name, x.Car.Consumption.ToString("0.##"), x.Car.Price.ToString("0.##"), x.Year.ToString("N2"), (x.Year / 12.0).ToString("N2") });
                row.Tag = x; results.Items.Add(row);
            }
            results.EndUpdate();
            error.ForeColor = Color.DarkGreen;
            double saving = sorted.Count > 1 ? sorted[sorted.Count - 1].Year - sorted[0].Year : 0;
            error.Text = string.Format(CultureInfo.InvariantCulture, "按每年 {0:N0} km 计算，最低年油费 {1:N2} 元；{2}", km, sorted[0].Year,
                sorted.Count > 1 ? "最高与最低相差 " + saving.ToString("N2") + " 元。" : "仅有一个车型。");
        }

        private List<Car> ReadData()
        {
            var cars = new List<Car>();
            try
            {
                if (!File.Exists(dataPath)) return cars;
                foreach (var line in File.ReadAllLines(dataPath, Encoding.UTF8))
                {
                    if (line.Length == 0) continue;
                    var fields = ParseCsv(line); double c, p;
                    if (fields.Length >= 3 && double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out c) && double.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out p))
                        cars.Add(new Car { Name = fields[0], Consumption = c, Price = p });
                }
            }
            catch (Exception ex) { error.Text = "读取保存的数据失败：" + ex.Message; }
            return cars;
        }

        private void WriteData(List<Car> cars)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dataPath));
                var sb = new StringBuilder();
                foreach (var c in cars) sb.Append(Escape(c.Name)).Append(',').Append(c.Consumption.ToString(CultureInfo.InvariantCulture)).Append(',').Append(c.Price.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                File.WriteAllText(dataPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "保存失败：" + ex.Message; }
        }

        private static string Escape(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
        private static string[] ParseCsv(string line)
        {
            var result = new List<string>(); var sb = new StringBuilder(); bool quote = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"') { if (quote && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else quote = !quote; }
                else if (c == ',' && !quote) { result.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            result.Add(sb.ToString()); return result.ToArray();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            var cars = ReadGrid(false); if (cars != null) WriteData(cars);
            uiFont.Dispose(); base.OnFormClosing(e);
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
