using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace StudyPlanCheckIn
{
    internal sealed class Plan
    {
        public string Id { get; set; }
        public string Task { get; set; }
        public string Frequency { get; set; }
        public DateTime? Deadline { get; set; }
        public DateTime Created { get; set; }
        public Plan Clone() { return (Plan)MemberwiseClone(); }
    }

    internal static class Program
    {
        public const string ToolName = "学习计划打卡";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(76, 145, 105);
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { } Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(39, 53, 45); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 96, BackColor = Color.FromArgb(233, 246, 237), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(194, 223, 203); Style(b); if (click != null) b.Click += click; return b;
        }
        public static Label Label(string text) { var l = new Label { Text = text, AutoSize = true, Margin = new Padding(4, 8, 6, 0) }; Style(l); return l; }
        public static DateTime WeekStart(DateTime d) { return d.Date.AddDays(-((int)d.DayOfWeek + 6) % 7); }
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
        private readonly List<Plan> plans = new List<Plan>();
        private readonly List<CheckIn> checkIns = new List<CheckIn>();
        private readonly DataGridView grid = new DataGridView();
        private readonly Label summary = new Label { AutoSize = false, Height = 105 };
        private readonly CalendarPanel calendar = new CalendarPanel();
        private readonly Label selectedInfo = new Label { AutoSize = false, Height = 60 };
        private List<Plan> visible = new List<Plan>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1100; Height = 730; MinimumSize = new Size(940, 620); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 250, 248); Program.Style(this); Build(); LoadData(); RefreshAll();
        }
        private void Build()
        {
            Controls.Add(new Label { Text = "学习计划打卡", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "把大计划变成今天可以完成的小行动", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(107, 122, 113) });
            var bar = new FlowLayoutPanel { Location = new Point(24, 88), Width = 1052, Height = 42, WrapContents = false };
            bar.Controls.Add(Program.Button("＋ 新建计划", (s, e) => Edit(null)));
            bar.Controls.Add(Program.Button("编辑计划", (s, e) => EditSelected()));
            bar.Controls.Add(Program.Button("今日打卡", (s, e) => ToggleSelected()));
            bar.Controls.Add(Program.Button("删除计划", (s, e) => DeleteSelected()));
            var hint = new Label { Text = "双击计划也可打卡 / 取消打卡", AutoSize = true, Margin = new Padding(20, 9, 0, 0), ForeColor = Color.FromArgb(115, 130, 121) }; bar.Controls.Add(hint); Controls.Add(bar);

            var left = new Panel { Location = new Point(24, 144), Size = new Size(660, 520), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            left.Controls.Add(new Label { Text = "计划列表", AutoSize = true, Location = new Point(15, 12), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            grid.Location = new Point(15, 43); grid.Size = new Size(630, 410); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = true; grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.BackgroundColor = Color.White;
            grid.Columns.Add("Task", "任务"); grid.Columns.Add("Frequency", "频率"); grid.Columns.Add("Deadline", "截止日"); grid.Columns.Add("Today", "今日"); grid.Columns.Add("Streak", "连续"); grid.Columns.Add("Rate", "完成率");
            LayoutSafety.FillLastColumn(grid);
            grid.Columns["Task"].FillWeight = 35; grid.Columns["Frequency"].FillWeight = 13; grid.Columns["Deadline"].FillWeight = 15; grid.Columns["Today"].FillWeight = 13; grid.Columns["Streak"].FillWeight = 11; grid.Columns["Rate"].FillWeight = 13;
            Program.Style(grid); grid.SelectionChanged += (s, e) => ShowSelected(); grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ToggleSelected(); };
            grid.CellFormatting += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == 3 && visible[e.RowIndex] != null && IsDone(visible[e.RowIndex], DateTime.Today)) { e.CellStyle.BackColor = Color.FromArgb(228, 245, 234); e.CellStyle.ForeColor = Color.FromArgb(35, 125, 74); } }; left.Controls.Add(grid);
            selectedInfo.Location = new Point(15, 465); selectedInfo.Width = 630; Program.Style(selectedInfo); left.Controls.Add(selectedInfo); Controls.Add(left);

            var right = new Panel { Location = new Point(700, 144), Size = new Size(376, 520), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            right.Controls.Add(new Label { Text = "打卡概览", AutoSize = true, Location = new Point(15, 12), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            summary.Location = new Point(15, 43); summary.Width = 346; Program.Style(summary); right.Controls.Add(summary);
            calendar.Plans = plans; calendar.CheckIns = checkIns; calendar.Location = new Point(15, 157); calendar.Size = new Size(346, 300); calendar.BorderStyle = BorderStyle.FixedSingle; right.Controls.Add(calendar);
            var legend = new Label { Text = "绿色：全部完成　橙色：部分完成　蓝色边框：今天", AutoSize = true, Location = new Point(15, 471), ForeColor = Color.FromArgb(110, 125, 116) }; right.Controls.Add(legend); Controls.Add(right);
        }
        private Plan Selected() { int i = grid.SelectedRows.Count == 0 ? -1 : grid.SelectedRows[0].Index; return i >= 0 && i < visible.Count ? visible[i] : null; }
        private void EditSelected() { var p = Selected(); if (p == null) { MessageBox.Show("请先选择一个计划。", Program.ToolName); return; } Edit(p.Clone()); }
        private void Edit(Plan p)
        {
            bool add = p == null; if (p == null) p = new Plan { Created = DateTime.Today };
            using (var f = new EditForm(p)) if (f.ShowDialog(this) == DialogResult.OK)
                {
                    if (add) { p.Id = Guid.NewGuid().ToString("N"); plans.Add(p); } else { int i = plans.FindIndex(x => x.Id == Selected().Id); if (i >= 0) plans[i] = p; }
                    SaveData(); RefreshAll();
                }
        }
        private void DeleteSelected()
        {
            var p = Selected(); if (p == null) { MessageBox.Show("请先选择一个计划。", Program.ToolName); return; }
            if (MessageBox.Show("确定删除计划“" + p.Task + "”及其全部打卡记录吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            plans.Remove(p); checkIns.RemoveAll(x => x.PlanId == p.Id); SaveData(); RefreshAll();
        }
        private void ToggleSelected()
        {
            var p = Selected(); if (p == null) { MessageBox.Show("请先选择一个计划。", Program.ToolName); return; }
            if (!IsDue(p, DateTime.Today)) { MessageBox.Show("该计划今天无需打卡，或尚未开始 / 已过截止日。", Program.ToolName); return; }
            var record = checkIns.FirstOrDefault(x => x.PlanId == p.Id && x.Date == DateTime.Today);
            if (record != null) { if (MessageBox.Show("确定取消今天的打卡吗？", "取消打卡", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; checkIns.Remove(record); }
            else checkIns.Add(new CheckIn { PlanId = p.Id, Date = DateTime.Today });
            SaveData(); RefreshAll();
        }
        private bool IsActive(Plan p, DateTime d) { return d >= p.Created.Date && (!p.Deadline.HasValue || d <= p.Deadline.Value.Date); }
        private bool IsDue(Plan p, DateTime d)
        {
            if (!IsActive(p, d)) return false;
            if (p.Frequency == "每周") return (d - p.Created.Date).Days % 7 == 0;
            return true;
        }
        private bool IsDone(Plan p, DateTime d) { return checkIns.Any(x => x.PlanId == p.Id && x.Date == d); }
        private int Streak(Plan p)
        {
            DateTime cursor = IsDue(p, DateTime.Today) && IsDone(p, DateTime.Today) ? DateTime.Today : IsDue(p, DateTime.Today) ? DateTime.Today.AddDays(-1) : DateTime.Today;
            if (p.Frequency == "每周") cursor = Program.WeekStart(IsDone(p, cursor) ? cursor : cursor.AddDays(-7));
            int count = 0;
            while (cursor >= p.Created.Date && count < 10000) { if (!IsDue(p, cursor) || !IsDone(p, cursor)) break; count++; cursor = p.Frequency == "每周" ? cursor.AddDays(-7) : cursor.AddDays(-1); }
            return count;
        }
        private double Rate(Plan p)
        {
            int due = 0, done = 0; DateTime end = DateTime.Today; if (p.Deadline.HasValue && p.Deadline.Value < end) end = p.Deadline.Value.Date;
            for (DateTime d = p.Created.Date; d <= end && due < 10000; d = d.AddDays(1)) if (IsDue(p, d)) { due++; if (IsDone(p, d)) done++; }
            return due == 0 ? 0 : done * 100.0 / due;
        }
        private void RefreshAll()
        {
            visible = plans.OrderBy(x => x.Deadline ?? DateTime.MaxValue).ThenBy(x => x.Task).ToList(); grid.Rows.Clear();
            foreach (var p in visible) grid.Rows.Add(p.Task, p.Frequency, p.Deadline.HasValue ? p.Deadline.Value.ToString("yyyy-MM-dd") : "长期", IsDue(p, DateTime.Today) ? (IsDone(p, DateTime.Today) ? "✓ 已打卡" : "待打卡") : "今天无需", Streak(p) + (p.Frequency == "每周" ? " 周" : " 天"), Rate(p).ToString("0") + "%");
            var todayPlans = plans.Where(p => IsDue(p, DateTime.Today)).ToList(); int done = todayPlans.Count(p => IsDone(p, DateTime.Today)); int totalDue = 0, totalDone = 0;
            foreach (var p in plans) { DateTime end = DateTime.Today; if (p.Deadline.HasValue && p.Deadline.Value < end) end = p.Deadline.Value.Date; for (DateTime d = p.Created.Date; d <= end; d = d.AddDays(1)) if (IsDue(p, d)) { totalDue++; if (IsDone(p, d)) totalDone++; } }
            int dailyStreak = plans.Where(x => x.Frequency == "每日").Select(Streak).DefaultIfEmpty(0).Max(); int weeklyStreak = plans.Where(x => x.Frequency == "每周").Select(Streak).DefaultIfEmpty(0).Max();
            summary.Text = "今日完成：" + done + " / " + todayPlans.Count + "\r\n总体完成率：" + (totalDue == 0 ? 0 : totalDone * 100.0 / totalDue).ToString("0.0") + "%（" + totalDone + "/" + totalDue + "）\r\n累计打卡：" + checkIns.Count + " 次　有效计划：" + plans.Count + " 个\r\n最长连续：每日 " + dailyStreak + " 天 · 每周 " + weeklyStreak + " 周";
            calendar.Plans = plans; calendar.CheckIns = checkIns; calendar.Invalidate(); ShowSelected();
        }
        private void ShowSelected()
        {
            var p = Selected();
            selectedInfo.Text = p == null ? "选择计划查看说明；双击可直接完成 / 取消今日打卡。" : "创建日期：" + p.Created.ToString("yyyy-MM-dd") + "　规则：" + (p.Frequency == "每日" ? "每天打卡" : "每周与创建日相同的星期打卡") + "\r\n" + (p.Deadline.HasValue && p.Deadline.Value < DateTime.Today ? "该计划已过截止日，不再计入今日待办。" : "今日状态：" + (IsDue(p, DateTime.Today) ? (IsDone(p, DateTime.Today) ? "已完成" : "待完成") : "无需打卡"));
        }
        private string PlansFile { get { return Path.Combine(Program.DataDir, "plans.csv"); } }
        private string ChecksFile { get { return Path.Combine(Program.DataDir, "checkins.csv"); } }
        private void SaveData()
        {
            var sb = new StringBuilder(); foreach (var p in plans) sb.AppendLine(string.Join(",", Program.Csv(p.Id), Program.Csv(p.Task), Program.Csv(p.Frequency), p.Deadline.HasValue ? p.Deadline.Value.ToString("yyyy-MM-dd") : "", p.Created.ToString("yyyy-MM-dd"))); File.WriteAllText(PlansFile, sb.ToString(), new UTF8Encoding(true));
            sb.Clear(); foreach (var c in checkIns) sb.AppendLine(c.PlanId + "," + c.Date.ToString("yyyy-MM-dd")); File.WriteAllText(ChecksFile, sb.ToString(), new UTF8Encoding(true));
        }
        private void LoadData()
        {
            if (File.Exists(PlansFile)) foreach (string line in File.ReadAllLines(PlansFile, Encoding.UTF8))
                {
                    string[] p = Program.ParseCsv(line); DateTime deadlineValue; DateTime created;
                    if (p.Length >= 5 && DateTime.TryParseExact(p[4], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out created)) plans.Add(new Plan { Id = p[0], Task = p[1], Frequency = p[2] == "每周" ? "每周" : "每日", Deadline = (!string.IsNullOrEmpty(p[3]) && DateTime.TryParseExact(p[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out deadlineValue)) ? deadlineValue : (DateTime?)null, Created = created });
                }
            if (File.Exists(ChecksFile)) foreach (string line in File.ReadAllLines(ChecksFile, Encoding.UTF8))
                { string[] p = Program.ParseCsv(line); DateTime d; if (p.Length >= 2 && DateTime.TryParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) checkIns.Add(new CheckIn { PlanId = p[0], Date = d }); }
        }
    }

    internal sealed class CheckIn { public string PlanId { get; set; } public DateTime Date { get; set; } }

    internal sealed class EditForm : Form
    {
        private readonly TextBox task = new TextBox { Width = 420 };
        private readonly ComboBox frequency = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox hasDeadline = new CheckBox { Text = "设置截止日", AutoSize = true };
        private readonly DateTimePicker deadline = new DateTimePicker { Width = 160 };
        public EditForm(Plan p)
        {
            Text = "学习计划"; Width = 540; Height = 285; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White; Program.Style(this);
            task.Text = p.Task; frequency.Items.AddRange(new object[] { "每日", "每周" }); frequency.SelectedItem = p.Frequency == "每周" ? "每周" : "每日"; hasDeadline.Checked = p.Deadline.HasValue; deadline.Value = p.Deadline ?? DateTime.Today.AddMonths(1); deadline.Enabled = hasDeadline.Checked; hasDeadline.CheckedChanged += (s, e) => deadline.Enabled = hasDeadline.Checked;
            var l1 = Program.Label("任务"); l1.Location = new Point(25, 25); Controls.Add(l1); task.Location = new Point(95, 20); Controls.Add(task);
            var l2 = Program.Label("频率"); l2.Location = new Point(25, 70); Controls.Add(l2); frequency.Location = new Point(95, 65); Controls.Add(frequency);
            hasDeadline.Location = new Point(95, 112); Controls.Add(hasDeadline); deadline.Location = new Point(210, 107); Controls.Add(deadline);
            var ok = Program.Button("保存", (s, e) => Save(p)); ok.Location = new Point(275, 195); ok.DialogResult = DialogResult.OK; Controls.Add(ok);
            var cancel = Program.Button("取消", (s, e) => { }); cancel.Location = new Point(382, 195); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        }
        private void Save(Plan p) { if (string.IsNullOrWhiteSpace(task.Text)) { MessageBox.Show("请填写计划任务。", Program.ToolName); DialogResult = DialogResult.None; return; } p.Task = task.Text.Trim(); p.Frequency = frequency.Text; p.Deadline = hasDeadline.Checked ? deadline.Value.Date : (DateTime?)null; }
    }

    internal sealed class CalendarPanel : Panel
    {
        public List<Plan> Plans { get; set; } = new List<Plan>(); public List<CheckIn> CheckIns { get; set; } = new List<CheckIn>();
        public CalendarPanel() { DoubleBuffered = true; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); BackColor = Color.White; }
        private bool Due(Plan p, DateTime d) { return d >= p.Created.Date && (!p.Deadline.HasValue || d <= p.Deadline.Value.Date) && (p.Frequency == "每日" || (d - p.Created.Date).Days % 7 == 0); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(BackColor);
            using (var titleFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)) using (var font = new Font("Microsoft YaHei UI", 8F)) using (var small = new Font("Microsoft YaHei UI", 7F))
            {
                DateTime end = DateTime.Today; DateTime start = end.AddDays(-27); int offset = ((int)start.DayOfWeek + 6) % 7; start = start.AddDays(-offset); int rows = (offset + 28 + 6) / 7;
                g.DrawString("近期 28 天", titleFont, Brushes.DimGray, 10, 8); string[] names = { "一", "二", "三", "四", "五", "六", "日" }; float cw = (Width - 16) / 7F; float top = 33; float ch = (Height - 42) / rows;
                for (int i = 0; i < 7; i++) g.DrawString(names[i], small, Brushes.Gray, 12 + cw * i + cw / 2 - 4, 24);
                for (int i = 0; i < offset + 28; i++)
                {
                    DateTime d = start.AddDays(i); int due = Plans.Count(p => Due(p, d)); int done = CheckIns.Count(c => c.Date == d && Plans.Any(p => p.Id == c.PlanId && Due(p, d)));
                    var r = new Rectangle((int)(8 + cw * (i % 7)), (int)(top + ch * (i / 7)), (int)cw - 2, (int)ch - 2);
                    Color fill = due == 0 ? Color.FromArgb(247, 249, 248) : done == due ? Color.FromArgb(223, 243, 228) : done > 0 ? Color.FromArgb(255, 239, 208) : Color.FromArgb(238, 242, 247);
                    using (var b = new SolidBrush(fill)) g.FillRectangle(b, r); using (var pen = new Pen(d == DateTime.Today ? Color.FromArgb(68, 128, 96) : Color.FromArgb(226, 232, 229))) g.DrawRectangle(pen, r);
                    g.DrawString(d.Day.ToString(), font, Brushes.DimGray, r.Left + 4, r.Top + 3); if (due > 0) g.DrawString(done + "/" + due, small, d == DateTime.Today ? Brushes.SeaGreen : Brushes.Gray, r.Left + 4, r.Top + ch - 17);
                }
            }
        }
    }
}
