using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GoalBreakdown
{
    internal sealed class StageTask
    {
        public string Phase { get; set; }
        public string Task { get; set; }
        public DateTime Due { get; set; }
        public bool Done { get; set; }
    }

    internal static class Program
    {
        public const string ToolName = "学习目标拆解";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(204, 132, 64);
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { } Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(61, 48, 37); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 104, BackColor = Color.FromArgb(253, 242, 229), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(235, 211, 181); Style(b); if (click != null) b.Click += click; return b;
        }
        public static Label Label(string text) { var l = new Label { Text = text, AutoSize = true, Margin = new Padding(4, 8, 6, 0) }; Style(l); return l; }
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
        private readonly TextBox goal = new TextBox { Width = 330 };
        private readonly DateTimePicker deadline = new DateTimePicker { Width = 140 };
        private readonly NumericUpDown weeks = new NumericUpDown { Minimum = 3, Maximum = 104, Value = 8, Width = 70 };
        private readonly DataGridView grid = new DataGridView();
        private readonly Label info = new Label { AutoSize = false, Height = 55 };
        private readonly Label progressLabel = new Label { AutoSize = true };
        private readonly ProgressBar progress = new ProgressBar { Width = 360, Height = 20 };
        private List<StageTask> tasks = new List<StageTask>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1100; Height = 730; MinimumSize = new Size(940, 610); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(252, 249, 245); Program.Style(this); Build(); LoadData(); RefreshGrid();
        }
        private void Build()
        {
            Controls.Add(new Label { Text = "学习目标拆解", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "把一个大目标，拆成基础、进阶、冲刺三个阶段", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(132, 115, 95) });
            var setup = new Panel { Location = new Point(24, 88), Size = new Size(1052, 102), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            var row1 = new FlowLayoutPanel { Location = new Point(15, 12), Width = 1020, Height = 38, WrapContents = false };
            row1.Controls.Add(Program.Label("大目标")); Program.Style(goal); row1.Controls.Add(goal);
            row1.Controls.Add(Program.Label("截止日")); Program.Style(deadline); deadline.Value = DateTime.Today.AddDays(56); row1.Controls.Add(deadline);
            row1.Controls.Add(Program.Label("总周数")); Program.Style(weeks); row1.Controls.Add(weeks);
            row1.Controls.Add(Program.Button("自动拆解", (s, e) => Generate())); setup.Controls.Add(row1);
            var row2 = new FlowLayoutPanel { Location = new Point(15, 57), Width = 1020, Height = 34, WrapContents = false };
            row2.Controls.Add(Program.Button("编辑任务", (s, e) => EditSelected())); row2.Controls.Add(Program.Button("新增任务", (s, e) => AddTask())); row2.Controls.Add(Program.Button("删除任务", (s, e) => DeleteSelected()));
            var hint = new Label { Text = "阶段比例约为基础 40%、进阶 40%、冲刺 20%；任务可继续修改。", AutoSize = true, Margin = new Padding(16, 9, 0, 0), ForeColor = Color.FromArgb(135, 119, 102) }; row2.Controls.Add(hint); setup.Controls.Add(row2); Controls.Add(setup);

            var panel = new Panel { Location = new Point(24, 208), Size = new Size(1052, 460), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            info.Location = new Point(15, 14); info.Width = 1020; Program.Style(info); panel.Controls.Add(info);
            progressLabel.Location = new Point(15, 78); Program.Style(progressLabel); progressLabel.ForeColor = Program.Accent; panel.Controls.Add(progressLabel); progress.Location = new Point(95, 77); panel.Controls.Add(progress);
            grid.Location = new Point(15, 112); grid.Size = new Size(1020, 300); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = false; grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.BackgroundColor = Color.White;
            var check = new DataGridViewCheckBoxColumn { Name = "Done", HeaderText = "完成", Width = 65, ReadOnly = false }; grid.ReadOnly = true; grid.Columns.Add(check);
            grid.Columns.Add("Phase", "阶段"); grid.Columns.Add("Task", "阶段任务"); grid.Columns.Add("Due", "截止日"); grid.Columns.Add("State", "状态");
            LayoutSafety.FillLastColumn(grid);
            grid.Columns["Phase"].FillWeight = 16; grid.Columns["Task"].FillWeight = 47; grid.Columns["Due"].FillWeight = 18; grid.Columns["State"].FillWeight = 14; grid.Columns["Done"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            Program.Style(grid); grid.CellContentClick += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == 0) { grid.EndEdit(); var t = (StageTask)grid.Rows[e.RowIndex].Tag; t.Done = Convert.ToBoolean(grid.Rows[e.RowIndex].Cells[0].Value); SaveTasks(); RefreshGrid(); } };
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex != 0) EditSelected(); };
            grid.CellFormatting += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == 4) { var t = (StageTask)grid.Rows[e.RowIndex].Tag; if (t.Done) { e.CellStyle.BackColor = Color.FromArgb(232, 246, 234); e.CellStyle.ForeColor = Color.FromArgb(35, 125, 74); } else if (t.Due < DateTime.Today) { e.CellStyle.BackColor = Color.FromArgb(255, 236, 236); e.CellStyle.ForeColor = Color.FromArgb(184, 65, 65); } } }; panel.Controls.Add(grid);
            var export = Program.Button("导出任务文本", (s, e) => Export()); export.Location = new Point(15, 420); panel.Controls.Add(export); Controls.Add(panel);
        }
        private void Generate()
        {
            if (string.IsNullOrWhiteSpace(goal.Text)) { MessageBox.Show("请填写大目标。", Program.ToolName); goal.Focus(); return; }
            int w = (int)weeks.Value; if (deadline.Value.Date < DateTime.Today.AddDays(2)) { MessageBox.Show("截止日至少需要从今天起 3 天，以便形成三个阶段。", Program.ToolName); return; }
            if (tasks.Count > 0 && MessageBox.Show("重新拆解会覆盖当前阶段任务，确定继续吗？", "确认重新拆解", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int baseWeeks = Math.Max(1, (int)Math.Round(w * 0.4)); int sprintWeeks = Math.Max(1, (int)Math.Round(w * 0.2)); int advWeeks = w - baseWeeks - sprintWeeks; if (advWeeks < 1) { baseWeeks--; advWeeks++; }
            DateTime start = DateTime.Today, end = deadline.Value.Date; int totalDays = (end - start).Days + 1;
            int d1 = Math.Max(1, totalDays * baseWeeks / w); int d2 = Math.Max(1, totalDays * advWeeks / w); if (d1 + d2 >= totalDays) { d1 = Math.Max(1, totalDays / 3); d2 = Math.Max(1, totalDays / 3); }
            var ranges = new[] { Tuple.Create(start, start.AddDays(d1 - 1)), Tuple.Create(start.AddDays(d1), start.AddDays(d1 + d2 - 1)), Tuple.Create(start.AddDays(d1 + d2), end) };
            string[] phases = { "基础阶段", "进阶阶段", "冲刺阶段" };
            string[][] templates = { new[] { "明确目标范围与评价标准", "收集资料并梳理核心概念", "完成基础练习与笔记整理" }, new[] { "按专题系统练习", "进行综合应用与模拟", "整理错题并补足薄弱点" }, new[] { "限时综合训练", "回顾错题与知识框架", "完成最终复盘与成果整理" } };
            tasks.Clear();
            for (int p = 0; p < 3; p++) for (int i = 0; i < 3; i++) { int days = (ranges[p].Item2 - ranges[p].Item1).Days + 1; int offset = Math.Min(days - 1, (i + 1) * days / 3 - 1); tasks.Add(new StageTask { Phase = phases[p], Task = templates[p][i], Due = ranges[p].Item1.AddDays(Math.Max(0, offset)), Done = false }); }
            SaveSettings(); SaveTasks(); RefreshGrid();
        }
        private StageTask Selected() { return grid.SelectedRows.Count == 0 ? null : grid.SelectedRows[0].Tag as StageTask; }
        private void EditSelected() { var t = Selected(); if (t == null) { MessageBox.Show("请先选择一条阶段任务。", Program.ToolName); return; } using (var f = new EditForm(t)) if (f.ShowDialog(this) == DialogResult.OK) { SaveTasks(); RefreshGrid(); } }
        private void AddTask() { var t = new StageTask { Phase = "基础阶段", Due = DateTime.Today.AddDays(7) }; using (var f = new EditForm(t)) if (f.ShowDialog(this) == DialogResult.OK) { tasks.Add(t); SaveTasks(); RefreshGrid(); } }
        private void DeleteSelected()
        {
            var t = Selected(); if (t == null) { MessageBox.Show("请先选择一条阶段任务。", Program.ToolName); return; }
            if (MessageBox.Show("确定删除任务“" + t.Task + "”吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; tasks.Remove(t); SaveTasks(); RefreshGrid();
        }
        private void RefreshGrid()
        {
            grid.Rows.Clear(); foreach (var t in tasks) grid.Rows.Add(t.Done, t.Phase, t.Task, t.Due.ToString("yyyy-MM-dd"), t.Done ? "已完成" : t.Due < DateTime.Today ? "已逾期" : "进行中"); grid.ClearSelection();
            int done = tasks.Count(t => t.Done); int percent = tasks.Count == 0 ? 0 : done * 100 / tasks.Count; progress.Value = percent; progressLabel.Text = "总进度 " + percent + "%（" + done + "/" + tasks.Count + "）";
            info.Text = tasks.Count == 0 ? "尚未生成任务。填写大目标、截止日和总周数后，点击“自动拆解”。" : "目标：" + goal.Text + "\r\n截止日：" + deadline.Value.ToString("yyyy-MM-dd") + "　计划周期：" + weeks.Value + " 周　阶段：" + tasks.Select(t => t.Phase).Distinct().Count() + " 个";
        }
        private void Export()
        {
            if (tasks.Count == 0) { MessageBox.Show("当前没有可导出的任务。", Program.ToolName); return; }
            using (var d = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "学习目标拆解_" + DateTime.Today.ToString("yyyyMMdd") + ".txt" }) if (d.ShowDialog(this) == DialogResult.OK)
                {
                    var sb = new StringBuilder("学习目标：" + goal.Text + "\r\n截止日：" + deadline.Value.ToString("yyyy-MM-dd") + "\r\n\r\n"); string phase = "";
                    foreach (var t in tasks) { if (t.Phase != phase) { phase = t.Phase; sb.AppendLine("【" + phase + "】"); } sb.AppendLine((t.Done ? "[x] " : "[ ] ") + t.Task + "　截止：" + t.Due.ToString("yyyy-MM-dd")); }
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
                }
        }
        private string SettingsFile { get { return Path.Combine(Program.DataDir, "goal.txt"); } }
        private string TasksFile { get { return Path.Combine(Program.DataDir, "stage_tasks.csv"); } }
        private void SaveSettings() { File.WriteAllText(SettingsFile, goal.Text.Trim() + "\r\n" + deadline.Value.ToString("yyyy-MM-dd") + "\r\n" + weeks.Value, new UTF8Encoding(true)); }
        private void SaveTasks() { var sb = new StringBuilder(); foreach (var t in tasks) sb.AppendLine(string.Join(",", Program.Csv(t.Phase), Program.Csv(t.Task), t.Due.ToString("yyyy-MM-dd"), t.Done ? "1" : "0")); File.WriteAllText(TasksFile, sb.ToString(), new UTF8Encoding(true)); SaveSettings(); }
        private void LoadData()
        {
            if (File.Exists(SettingsFile)) { string[] s = File.ReadAllLines(SettingsFile, Encoding.UTF8); if (s.Length >= 1) goal.Text = s[0]; if (s.Length >= 2) { DateTime d; if (DateTime.TryParseExact(s[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) deadline.Value = d; } if (s.Length >= 3) { int w; if (int.TryParse(s[2], out w) && w >= 3 && w <= 104) weeks.Value = w; } }
            if (File.Exists(TasksFile)) foreach (string line in File.ReadAllLines(TasksFile, Encoding.UTF8)) { string[] p = Program.ParseCsv(line); DateTime d; if (p.Length >= 4 && DateTime.TryParseExact(p[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) tasks.Add(new StageTask { Phase = p[0], Task = p[1], Due = d, Done = p[3] == "1" }); }
        }
    }

    internal sealed class EditForm : Form
    {
        private readonly ComboBox phase = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox task = new TextBox { Width = 360 };
        private readonly DateTimePicker due = new DateTimePicker { Width = 160 };
        public EditForm(StageTask t)
        {
            Text = "阶段任务"; Width = 530; Height = 255; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White; Program.Style(this);
            phase.Items.AddRange(new object[] { "基础阶段", "进阶阶段", "冲刺阶段" }); phase.Text = t.Phase; task.Text = t.Task; due.Value = t.Due;
            Add("阶段", phase, 25); Add("任务", task, 70); Add("截止日", due, 115);
            var ok = Program.Button("保存", (s, e) => Save(t)); ok.Location = new Point(265, 180); ok.DialogResult = DialogResult.OK; Controls.Add(ok);
            var cancel = Program.Button("取消", (s, e) => { }); cancel.Location = new Point(380, 180); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        }
        private void Add(string label, Control c, int y) { var l = Program.Label(label); l.Location = new Point(24, y + 5); Controls.Add(l); c.Location = new Point(95, y); Controls.Add(c); }
        private void Save(StageTask t) { if (string.IsNullOrWhiteSpace(task.Text)) { MessageBox.Show("请填写任务内容。", Program.ToolName); DialogResult = DialogResult.None; return; } t.Phase = phase.Text; t.Task = task.Text.Trim(); t.Due = due.Value.Date; }
    }
}
