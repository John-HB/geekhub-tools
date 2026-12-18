using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace StoreSchedule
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

    internal sealed class Employee
    {
        public string Id, Name;
        public Employee(string id, string name) { Id = id; Name = name; }
        public override string ToString() { return Name; }
    }

    internal sealed class ShiftRow
    {
        public string EmployeeId;
        public  string Employee { get; set; }
        public string[] Days = new string[7];
        public string Day1 { get { return Days[0]; } set { Days[0] = value; } }
        public string Day2 { get { return Days[1]; } set { Days[1] = value; } }
        public string Day3 { get { return Days[2]; } set { Days[2] = value; } }
        public string Day4 { get { return Days[3]; } set { Days[3] = value; } }
        public string Day5 { get { return Days[4]; } set { Days[4] = value; } }
        public string Day6 { get { return Days[5]; } set { Days[5] = value; } }
        public string Day7 { get { return Days[6]; } set { Days[6] = value; } }
        public double Hours { get { return Days.Sum(x => x == "休班" || string.IsNullOrEmpty(x) ? 0 : 8); } }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Employee> employees = new List<Employee>();
        private readonly List<ShiftRow> weekRows = new List<ShiftRow>();
        private readonly DataGridView grid = new DataGridView(), stats = new DataGridView();
        private readonly TextBox name = new TextBox();
        private readonly DateTimePicker week = new DateTimePicker();
        private readonly ListBox employeeList = new ListBox();
        private readonly Label error = new Label(), status = new Label(), summary = new Label();
        private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "门店排班表");
        private readonly string employeeFile, scheduleFile;
        private bool loading;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            employeeFile = Path.Combine(folder, "employees.csv"); scheduleFile = Path.Combine(folder, "schedules.csv");
            Text = "门店排班表"; Width = 1120; Height = 760; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "门店排班表", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "早班 / 中班 / 晚班按每班 8 小时统计，休班为 0 小时；数据自动保存在本机。", AutoSize = true, Location = new Point(20, 50) };
            var nl = new Label { Text = "员工姓名", Location = new Point(20, 84), AutoSize = true }; name.SetBounds(20, 104, 220, 28);
            var add = new Button { Text = "添加员工", Location = new Point(252, 102), Size = new Size(100, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var remove = new Button { Text = "删除选中", Location = new Point(364, 102), Size = new Size(100, 32) };
            var wl = new Label { Text = "选择周（周一至周日）", Location = new Point(500, 84), AutoSize = true }; week.SetBounds(500, 104, 190, 28); week.Format = DateTimePickerFormat.Custom; week.CustomFormat = "yyyy-MM-dd";
            var save = new Button { Text = "保存排班", Location = new Point(706, 102), Size = new Size(110, 32) };
            var export = new Button { Text = "导出报表", Location = new Point(828, 102), Size = new Size(110, 32) };
            error.SetBounds(20, 144, 1040, 26); error.ForeColor = Color.Red;
            grid.SetBounds(20, 184, 750, 400); grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false; grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            var shiftColumn = new DataGridViewComboBoxColumn { HeaderText = "班次", FillWeight = 40 };
            shiftColumn.Items.AddRange(new object[] { "早班", "中班", "晚班", "休班" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "员工", ReadOnly = true, FillWeight = 18 });
            grid.Columns.Add(shiftColumn);
            var sl = new Label { Text = "员工列表", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), Location = new Point(20, 595), AutoSize = true };
            employeeList.SetBounds(20, 622, 340, 90);
            stats.SetBounds(790, 184, 310, 400); stats.AutoGenerateColumns = false; stats.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; stats.ReadOnly = true; stats.AllowUserToAddRows = false; stats.RowHeadersVisible = false;
            stats.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "员工", DataPropertyName = "Employee", FillWeight = 60 });
            stats.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "工时", DataPropertyName = "Hours", FillWeight = 40 });
            summary.SetBounds(790, 595, 310, 30); summary.ForeColor = Color.FromArgb(0, 100, 70);
            status.SetBounds(20, 723, 1080, 24); status.ForeColor = Color.FromArgb(70, 70, 70);
            Controls.AddRange(new Control[] { title, intro, error, grid, stats, sl, employeeList, summary, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            add.Click += delegate { AddEmployee(); }; remove.Click += delegate { RemoveEmployee(); }; employeeList.SelectedIndexChanged += delegate { SelectEmployee(); };
            save.Click += delegate { SaveWeek(); }; export.Click += Export; week.ValueChanged += delegate { if (!loading) LoadWeek(); };
            grid.CurrentCellDirtyStateChanged += delegate { if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            grid.CellValueChanged += delegate { if (!loading && grid.CurrentRow != null) UpdateStats(); };
            Load += delegate { LoadAll(); ApplyFont(); BuildTable(); LoadWeek(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); }

        private void LoadAll()
        {
            try
            {
                Directory.CreateDirectory(folder);
                if (File.Exists(employeeFile)) foreach (var f in File.ReadAllLines(employeeFile).Skip(1).Select(Split)) if (f.Length >= 2) employees.Add(new Employee(f[0], f[1]));
                employeeList.Items.Clear(); foreach (var e in employees) employeeList.Items.Add(e);
            }
            catch (Exception ex) { error.Text = "员工数据读取失败：" + ex.Message; }
        }

        private void BuildTable()
        {
            grid.DataSource = null; grid.Columns.Clear();
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "员工", DataPropertyName = "Employee", ReadOnly = true, FillWeight = 18 });
            string[] names = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            for (int i = 0; i < 7; i++)
            {
                var c = new DataGridViewComboBoxColumn { HeaderText = names[i], DataPropertyName = "Day" + (i + 1), FillWeight = 12 };
                c.Items.AddRange(new object[] { "早班", "中班", "晚班", "休班" }); grid.Columns.Add(c);
            LayoutSafety.FillLastColumn(stats);
            LayoutSafety.FillLastColumn(grid);
            }
            grid.DataSource = weekRows;
        }

        private void AddEmployee()
        {
            string n = name.Text.Trim();
            if (n.Length < 1 || n.Length > 30) { error.Text = "员工姓名须为 1～30 个字符。"; return; }
            if (employees.Any(x => x.Name.Equals(n, StringComparison.OrdinalIgnoreCase))) { error.Text = "已存在同名员工，请使用可区分的姓名。"; return; }
            var e = new Employee(Guid.NewGuid().ToString("N"), n); employees.Add(e); SaveEmployees(); name.Text = ""; error.Text = "";
            employeeList.Items.Add(e); RebuildWeekTable();
        }

        private void SaveEmployees()
        {
            Directory.CreateDirectory(folder); var sb = new StringBuilder("编号,姓名\r\n"); foreach (var e in employees) sb.AppendLine(Csv(e.Id) + "," + Csv(e.Name)); File.WriteAllText(employeeFile, sb.ToString(), Encoding.UTF8);
        }

        private void RemoveEmployee()
        {
            var e = employeeList.SelectedItem as Employee;
            if (e == null) { error.Text = "请先在员工列表中选择要删除的员工。"; return; }
            if (MessageBox.Show("确定删除员工“" + e.Name + "”及其排班记录吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            employees.Remove(e); employeeList.Items.Remove(e); SaveEmployees();
            try { RemoveSchedules(e.Id); } catch (Exception ex) { error.Text = "员工已删除，但排班清理失败：" + ex.Message; }
            RebuildWeekTable(); status.Text = "员工已删除。";
        }

        private void RemoveSchedules(string id)
        {
            if (!File.Exists(scheduleFile)) return;
            var lines = File.ReadAllLines(scheduleFile).Where(l => { var f = Split(l); return f.Length == 0 || f[0] != id; }).ToArray();
            File.WriteAllLines(scheduleFile, lines, Encoding.UTF8);
        }

        private void SelectEmployee()
        {
            var e = employeeList.SelectedItem as Employee;
            if (e == null) return;
            for (int i = 0; i < grid.Rows.Count; i++) if (grid.Rows[i].Cells[0].Value as string == e.Name) { grid.CurrentCell = grid.Rows[i].Cells[1]; break; }
        }

        private string WeekStart() { DateTime d = week.Value.Date; return d.AddDays(-(((int)d.DayOfWeek + 6) % 7)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }

        private void LoadWeek()
        {
            weekRows.Clear(); BuildTable(); loading = true;
            try
            {
                string key = WeekStart(); var saved = new Dictionary<string, string[]>();
                if (File.Exists(scheduleFile)) foreach (var line in File.ReadAllLines(scheduleFile).Skip(1))
                {
                    var f = Split(line); if (f.Length >= 9 && f[1] == key) saved[f[0]] = f.Skip(2).Take(7).ToArray();
                }
                foreach (var e in employees)
                {
                    var r = new ShiftRow { Employee = e.Name, EmployeeId = e.Id }; string[] days;
                    if (saved.TryGetValue(e.Id, out days)) r.Days = days;
                    else for (int i = 0; i < 7; i++) r.Days[i] = "休班";
                    weekRows.Add(r);
                }
            }
            finally { loading = false; }
            grid.DataSource = null; grid.DataSource = weekRows;
            status.Text = "当前周：" + WeekStart() + " 至 " + DateTime.Parse(WeekStart()).AddDays(6).ToString("yyyy-MM-dd"); UpdateStats();
        }

        private void RebuildWeekTable()
        {
            if (grid.Columns.Count > 0) LoadWeek();
        }

        private List<ShiftRow> Collect()
        {
            var result = new List<ShiftRow>();
            foreach (var item in weekRows)
            {
                var employee = employees.FirstOrDefault(x => x.Name == item.Employee);
                if (employee == null) throw new InvalidDataException("员工列表与排班不一致，请重新打开工具。");
                item.EmployeeId = employee.Id;
                for (int i = 0; i < 7; i++) { string s = item.Days[i]; if (s != "早班" && s != "中班" && s != "晚班" && s != "休班") throw new InvalidDataException("存在无效班次，请重新选择。"); }
                result.Add(item);
            }
            return result;
        }

        private void UpdateStats()
        {
            try
            {
                var rows = Collect(); stats.DataSource = rows.Select(x => new { Employee = x.Employee, Hours = x.Hours }).ToList();
                summary.Text = "总工时：" + rows.Sum(x => x.Hours).ToString("0.0") + " 小时";
            }
            catch { }
        }

        private void SaveWeek()
        {
            try
            {
                var rows = Collect(); string key = WeekStart(); var keep = new List<string>();
                if (File.Exists(scheduleFile)) keep.AddRange(File.ReadAllLines(scheduleFile).Skip(1).Where(l => { var f = Split(l); return f.Length < 2 || f[1] != key; }));
                foreach (var r in rows) keep.Add(string.Join(",", new[] { Csv(r.EmployeeId), key }.Concat(r.Days.Select(Csv))));
                Directory.CreateDirectory(folder); File.WriteAllText(scheduleFile, "员工编号,周起始日期,周一,周二,周三,周四,周五,周六,周日\r\n" + string.Join("\r\n", keep.ToArray()) + "\r\n", Encoding.UTF8);
                error.Text = ""; status.Text = "排班已保存。";
            }
            catch (Exception ex) { error.Text = "保存失败：" + ex.Message; }
        }

        private void Export(object sender, EventArgs e)
        {
            try
            {
                var rows = Collect(); if (rows.Count == 0) { error.Text = "没有可导出的排班记录。"; return; }
                using (var d = new SaveFileDialog { Filter = "CSV 报表 (*.csv)|*.csv", FileName = "门店排班_" + WeekStart() + ".csv" })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    var sb = new StringBuilder("周起始日期,员工,周一,周二,周三,周四,周五,周六,周日,周工时\r\n");
                    foreach (var r in rows) sb.AppendLine(string.Join(",", new[] { Csv(WeekStart()), Csv(r.Employee) }.Concat(r.Days.Select(Csv)).Concat(new[] { r.Hours.ToString("0.0") })));
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "报表已导出：" + d.FileName;
                }
            }
            catch (Exception ex) { error.Text = "导出失败：" + ex.Message; }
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
