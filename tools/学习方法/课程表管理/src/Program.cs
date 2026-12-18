using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace CourseSchedule
{
    internal sealed class Course
    {
        public string Name { get; set; }
        public string Room { get; set; }
    }

    internal static class Program
    {
        public const string ToolName = "课程表管理";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(88, 117, 181);
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { } Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(42, 49, 63); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 100, BackColor = Color.FromArgb(233, 239, 252), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(198, 211, 242); Style(b); if (click != null) b.Click += click; return b;
        }
        public static string DayName(int day) { string[] n = { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" }; return day >= 0 && day < n.Length ? n[day] : ""; }
        public static string Csv(string s) { s = s ?? ""; return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
        public static string[] ParseCsv(string line)
        {
            var result = new List<string>(); var sb = new StringBuilder(); bool q = false;
            for (int i = 0; i < line.Length; i++) { char c = line[i]; if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { result.Add(sb.ToString()); sb.Clear(); } else sb.Append(c); }
            result.Add(sb.ToString()); return result.ToArray();
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Dictionary<string, Course> courses = new Dictionary<string, Course>();
        private readonly DataGridView grid = new DataGridView();
        private readonly NumericUpDown periodCount = new NumericUpDown { Minimum = 1, Maximum = 16, Value = 8, Width = 65 };
        private readonly Label nowLabel = new Label { AutoSize = true };
        private int periods = 8;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1080; Height = 720; MinimumSize = new Size(950, 610); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 249, 253); Program.Style(this); Build(); LoadData(); BuildGrid();
        }
        private void Build()
        {
            Controls.Add(new Label { Text = "课程表管理", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "一周课程一目了然，今天要上什么不再翻找群消息", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(105, 116, 138) });
            var bar = new FlowLayoutPanel { Location = new Point(24, 88), Width = 1032, Height = 44, WrapContents = false };
            bar.Controls.Add(Program.Button("编辑课程", (s, e) => EditSelected()));
            bar.Controls.Add(Program.Button("清空选中", (s, e) => ClearSelected()));
            bar.Controls.Add(Program.Button("复制今日课表", (s, e) => CopyToday()));
            bar.Controls.Add(new Label { Text = "每天节次", AutoSize = true, Margin = new Padding(20, 9, 6, 0) });
            Program.Style(periodCount); bar.Controls.Add(periodCount);
            bar.Controls.Add(Program.Button("应用节次", (s, e) => ApplyPeriods()));
            nowLabel.Text = "今天是 " + DateTime.Now.ToString("M月d日") + " " + Program.DayName((int)DateTime.Today.DayOfWeek); nowLabel.Margin = new Padding(15, 9, 0, 0); Program.Style(nowLabel); nowLabel.ForeColor = Program.Accent; bar.Controls.Add(nowLabel); Controls.Add(bar);
            var hint = new Label { Text = "双击课程格可编辑课程名和教室；蓝色为今天，绿色为今日有课。", AutoSize = true, Location = new Point(24, 137), ForeColor = Color.FromArgb(115, 126, 147) }; Controls.Add(hint);
            grid.Location = new Point(24, 164); grid.Size = new Size(1032, 500); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = true; grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.CellSelect; grid.MultiSelect = false; grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.FixedSingle; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            grid.ColumnHeadersDefaultCellStyle.Font = Program.UiFont; grid.DefaultCellStyle.Font = Program.UiFont; grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter; grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex >= 1) EditSelected(); }; Controls.Add(grid);
        }
        private string Key(int day, int period) { return day + "|" + period; }
        private void BuildGrid()
        {
            grid.Columns.Clear(); grid.Rows.Clear();
            var c0 = new DataGridViewTextBoxColumn { Name = "Day", HeaderText = "星期", Width = 76, Frozen = true, SortMode = DataGridViewColumnSortMode.NotSortable }; grid.Columns.Add(c0);
            for (int p = 1; p <= periods; p++) { var c = new DataGridViewTextBoxColumn { Name = "P" + p, HeaderText = "第 " + p + " 节", Width = 116, SortMode = DataGridViewColumnSortMode.NotSortable }; grid.Columns.Add(c); }
            for (int i = 0; i < 7; i++)
            {
                int day = i == 6 ? 0 : i + 1; int row = grid.Rows.Add(Program.DayName(day)); grid.Rows[row].Height = 62; grid.Rows[row].Tag = day;
                for (int p = 1; p <= periods; p++) { Course c; grid.Rows[row].Cells[p].Value = courses.TryGetValue(Key(day, p), out c) && c != null ? (c.Name + (string.IsNullOrWhiteSpace(c.Room) ? "" : "\n@" + c.Room)) : ""; }
            }
            ApplyHighlights();
        }
        private void ApplyHighlights()
        {
            int today = (int)DateTime.Today.DayOfWeek;
            foreach (DataGridViewRow row in grid.Rows)
            {
                int day = row.Tag == null ? -1 : (int)row.Tag;
                for (int c = 0; c < row.Cells.Count; c++)
                {
                    row.Cells[c].Style.BackColor = day == today ? Color.FromArgb(225, 236, 253) : Color.White;
                    row.Cells[c].Style.ForeColor = Color.FromArgb(42, 49, 63); row.Cells[c].Style.Font = day == today ? new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) : Program.UiFont;
                }
                if (day == today) for (int p = 1; p <= periods; p++) if (!string.IsNullOrEmpty(Convert.ToString(row.Cells[p].Value))) { row.Cells[p].Style.BackColor = Color.FromArgb(222, 243, 230); row.Cells[p].Style.ForeColor = Color.FromArgb(33, 110, 69); }
            }
        }
        private Tuple<int, int> SelectedCell()
        {
            if (grid.SelectedCells.Count == 0 || grid.SelectedCells[0].RowIndex < 0 || grid.SelectedCells[0].ColumnIndex < 1) return null;
            var cell = grid.SelectedCells[0]; int day = (int)grid.Rows[cell.RowIndex].Tag; return Tuple.Create(day, cell.ColumnIndex);
        }
        private void EditSelected()
        {
            var pos = SelectedCell(); if (pos == null) { MessageBox.Show("请先选择一个课程格。", Program.ToolName); return; }
            Course old; courses.TryGetValue(Key(pos.Item1, pos.Item2), out old); old = old == null ? new Course() : new Course { Name = old.Name, Room = old.Room };
            using (var f = new EditForm(Program.DayName(pos.Item1) + " · 第 " + pos.Item2 + " 节", old)) if (f.ShowDialog(this) == DialogResult.OK)
                {
                    if (string.IsNullOrWhiteSpace(old.Name)) courses.Remove(Key(pos.Item1, pos.Item2)); else courses[Key(pos.Item1, pos.Item2)] = old;
                    grid.Rows[pos.Item1 == 0 ? 6 : pos.Item1 - 1].Cells[pos.Item2].Value = string.IsNullOrWhiteSpace(old.Name) ? "" : old.Name + (string.IsNullOrWhiteSpace(old.Room) ? "" : "\n@" + old.Room);
                    SaveData(); ApplyHighlights();
                }
        }
        private void ClearSelected()
        {
            var pos = SelectedCell(); if (pos == null) { MessageBox.Show("请先选择一个课程格。", Program.ToolName); return; }
            if (!courses.ContainsKey(Key(pos.Item1, pos.Item2))) { MessageBox.Show("该课程格已经是空的。", Program.ToolName); return; }
            if (MessageBox.Show("确定清空“" + Program.DayName(pos.Item1) + "第 " + pos.Item2 + " 节”的课程吗？", "确认清空", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            courses.Remove(Key(pos.Item1, pos.Item2)); grid.Rows[pos.Item1 == 0 ? 6 : pos.Item1 - 1].Cells[pos.Item2].Value = ""; SaveData(); ApplyHighlights();
        }
        private void ApplyPeriods()
        {
            int n = (int)periodCount.Value;
            if (n < periods) { int removed = courses.Count(x => int.Parse(x.Key.Split('|')[1]) > n); if (removed > 0 && MessageBox.Show("减少节次会删除第 " + (n + 1) + " 节之后的 " + removed + " 条课程，确定继续吗？", "确认调整", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { periodCount.Value = periods; return; } }
            if (n < periods) { var keys = courses.Keys.Where(k => int.Parse(k.Split('|')[1]) > n).ToList(); foreach (var k in keys) courses.Remove(k); }
            periods = n; BuildGrid(); SaveData();
        }
        private void CopyToday()
        {
            int today = (int)DateTime.Today.DayOfWeek; var sb = new StringBuilder(); sb.AppendLine(DateTime.Today.ToString("yyyy-MM-dd") + " " + Program.DayName(today) + "课表");
            int count = 0; for (int p = 1; p <= periods; p++) { Course c; if (courses.TryGetValue(Key(today, p), out c)) { sb.AppendLine("第 " + p + " 节　" + c.Name + (string.IsNullOrWhiteSpace(c.Room) ? "" : "　@" + c.Room)); count++; } }
            if (count == 0) sb.AppendLine("今天没有课程。"); Clipboard.SetText(sb.ToString()); nowLabel.Text = "已复制今日课表（" + count + " 节）";
        }
        private string DataFile { get { return Path.Combine(Program.DataDir, "courses.csv"); } }
        private string SettingsFile { get { return Path.Combine(Program.DataDir, "settings.txt"); } }
        private void SaveData()
        {
            var sb = new StringBuilder(); foreach (var kv in courses.OrderBy(x => int.Parse(x.Key.Split('|')[0])).ThenBy(x => int.Parse(x.Key.Split('|')[1]))) { string[] p = kv.Key.Split('|'); sb.AppendLine(p[0] + "," + p[1] + "," + Program.Csv(kv.Value.Name) + "," + Program.Csv(kv.Value.Room)); }
            File.WriteAllText(DataFile, sb.ToString(), new UTF8Encoding(true)); File.WriteAllText(SettingsFile, periods.ToString(), new UTF8Encoding(true));
        }
        private void LoadData()
        {
            if (File.Exists(SettingsFile)) { int n; if (int.TryParse(File.ReadAllText(SettingsFile, Encoding.UTF8).Trim(), out n) && n >= 1 && n <= 16) { periods = n; periodCount.Value = n; } }
            if (File.Exists(DataFile)) foreach (string line in File.ReadAllLines(DataFile, Encoding.UTF8))
                { string[] p = Program.ParseCsv(line); int d, n; if (p.Length >= 4 && int.TryParse(p[0], out d) && int.TryParse(p[1], out n) && d >= 0 && d <= 6 && n >= 1 && !string.IsNullOrWhiteSpace(p[2])) courses[Key(d, n)] = new Course { Name = p[2], Room = p[3] }; }
        }
    }

    internal sealed class EditForm : Form
    {
        private readonly TextBox name = new TextBox { Width = 390 };
        private readonly TextBox room = new TextBox { Width = 390 };
        public EditForm(string title, Course c)
        {
            Text = title; Width = 520; Height = 250; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White; Program.Style(this);
            name.Text = c.Name; room.Text = c.Room;
            var l1 = ProgramLabel("课程名"); l1.Location = new Point(24, 28); Controls.Add(l1); name.Location = new Point(95, 23); Controls.Add(name);
            var l2 = ProgramLabel("教室"); l2.Location = new Point(24, 73); Controls.Add(l2); room.Location = new Point(95, 68); Controls.Add(room);
            var hint = new Label { Text = "课程名留空并保存可清空该格。", AutoSize = true, Location = new Point(95, 105), ForeColor = Color.FromArgb(120, 130, 145) }; Controls.Add(hint);
            var ok = Program.Button("保存", (s, e) => { c.Name = name.Text.Trim(); c.Room = room.Text.Trim(); }); ok.Location = new Point(265, 165); ok.DialogResult = DialogResult.OK; Controls.Add(ok);
            var cancel = Program.Button("取消", (s, e) => { }); cancel.Location = new Point(375, 165); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        }
        private static Label ProgramLabel(string text) { var l = new Label { Text = text, AutoSize = true }; Program.Style(l); return l; }
    }
}
