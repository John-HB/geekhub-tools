using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace StudyTimeStats
{
    internal sealed class Session
    {
        public string Subject { get; set; }
        public int Seconds { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string Length { get { return TimeSpan.FromSeconds(Seconds).ToString(@"hh\:mm\:ss"); } }
    }

    internal static class Program
    {
        public const string ToolName = "学习时长统计";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(84, 119, 197);
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { } Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(38, 48, 66); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 96, BackColor = Color.FromArgb(234, 241, 255), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(197, 211, 245); Style(b); if (click != null) b.Click += click; return b;
        }
        public static Label Label(string text) { var l = new Label { Text = text, AutoSize = true, Margin = new Padding(4, 8, 6, 0) }; Style(l); return l; }
        public static string Duration(int seconds) { var t = TimeSpan.FromSeconds(seconds); return t.Days > 0 ? t.Days + "天 " + t.Hours + ":" + t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00") : t.ToString(@"hh\:mm\:ss"); }
        public static string[] ParseCsv(string line)
        {
            var result = new List<string>(); var sb = new StringBuilder(); bool q = false;
            for (int i = 0; i < line.Length; i++) { char c = line[i]; if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { result.Add(sb.ToString()); sb.Clear(); } else sb.Append(c); }
            result.Add(sb.ToString()); return result.ToArray();
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Session> sessions = new List<Session>();
        private readonly List<string> subjects = new List<string>();
        private readonly TextBox txtSubject = new TextBox { Width = 180 };
        private readonly Button startButton = Program.Button("开始计时", null);
        private readonly Button pauseButton = Program.Button("暂停", null);
        private readonly Button endButton = Program.Button("结束并保存", null);
        private readonly Label clock = new Label { Text = "00:00:00", AutoSize = true, Font = new Font("Microsoft YaHei UI", 28F, FontStyle.Bold), ForeColor = Program.Accent };
        private readonly Label timerState = new Label { Text = "尚未开始", AutoSize = true };
        private readonly DataGridView grid = new DataGridView();
        private readonly Label stats = new Label { AutoSize = false, Height = 105 };
        private readonly DateTimePicker anchor = new DateTimePicker { Width = 130 };
        private readonly Button dayMode = Program.Button("近 7 天", null);
        private readonly Button weekMode = Program.Button("近 8 周", null);
        private readonly ChartPanel chart = new ChartPanel();
        private readonly System.Windows.Forms.Timer uiTimer = new System.Windows.Forms.Timer { Interval = 250 };
        private readonly Stopwatch stopwatch = new Stopwatch();
        private DateTime sessionStart;
        private string sessionSubject;
        private bool running, paused;
        private bool chartWeek;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1120; Height = 760; MinimumSize = new Size(960, 650); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 249, 253); Program.Style(this); Build(); LoadData(); RefreshGrid(); RefreshStats();
            uiTimer.Tick += (s, e) => UpdateClock(); uiTimer.Start();
            FormClosing += MainForm_FormClosing;
        }

        private void Build()
        {
            Controls.Add(new Label { Text = "学习时长统计", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "专注每一段学习，用数据看见积累", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(103, 114, 136) });
            var timerPanel = new Panel { Location = new Point(24, 88), Size = new Size(1072, 102), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            var bar = new FlowLayoutPanel { Location = new Point(16, 14), Width = 610, Height = 74, WrapContents = false };
            bar.Controls.Add(Program.Label("学习科目")); Program.Style(txtSubject); bar.Controls.Add(txtSubject);
            var add = Program.Button("添加科目", (s, e) => AddSubject()); add.Width = 90; bar.Controls.Add(add);
            startButton.Click += (s, e) => StartTimer(); bar.Controls.Add(startButton);
            pauseButton.Click += (s, e) => PauseTimer(); bar.Controls.Add(pauseButton);
            endButton.Click += (s, e) => EndTimer(); bar.Controls.Add(endButton);
            timerPanel.Controls.Add(bar); clock.Location = new Point(690, 22); timerPanel.Controls.Add(clock); timerState.Location = new Point(694, 66); Program.Style(timerState); timerPanel.Controls.Add(timerState); Controls.Add(timerPanel);

            var sessionPanel = new Panel { Location = new Point(24, 208), Size = new Size(650, 500), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            sessionPanel.Controls.Add(new Label { Text = "会话记录", AutoSize = true, Location = new Point(15, 12), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            grid.Location = new Point(15, 43); grid.Size = new Size(620, 390); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = true; grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.BackgroundColor = Color.White;
            grid.Columns.Add("Subject", "科目"); grid.Columns.Add("Length", "时长"); grid.Columns.Add("Date", "日期"); grid.Columns.Add("Start", "开始时间"); grid.Columns.Add("End", "结束时间");
            LayoutSafety.FillLastColumn(grid);
            grid.Columns["Subject"].FillWeight = 22; grid.Columns["Length"].FillWeight = 17; grid.Columns["Date"].FillWeight = 17; grid.Columns["Start"].FillWeight = 22; grid.Columns["End"].FillWeight = 22;
            Program.Style(grid); sessionPanel.Controls.Add(grid);
            var del = Program.Button("删除选中", (s, e) => DeleteSelected()); del.Location = new Point(15, 448); del.Width = 105; sessionPanel.Controls.Add(del);
            var export = Program.Button("导出 CSV", (s, e) => Export()); export.Location = new Point(132, 448); sessionPanel.Controls.Add(export);
            Controls.Add(sessionPanel);

            var right = new Panel { Location = new Point(690, 208), Size = new Size(406, 500), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            right.Controls.Add(new Label { Text = "学习统计", AutoSize = true, Location = new Point(15, 12), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            stats.Location = new Point(15, 43); stats.Width = 376; Program.Style(stats); right.Controls.Add(stats);
            var chartBar = new FlowLayoutPanel { Location = new Point(15, 151), Width = 376, Height = 40, WrapContents = false };
            anchor.Format = DateTimePickerFormat.Short; anchor.Value = DateTime.Today; Program.Style(anchor); anchor.ValueChanged += (s, e) => RefreshStats(); chartBar.Controls.Add(anchor);
            dayMode.Click += (s, e) => { chartWeek = false; RefreshStats(); }; weekMode.Click += (s, e) => { chartWeek = true; RefreshStats(); }; chartBar.Controls.Add(dayMode); chartBar.Controls.Add(weekMode); right.Controls.Add(chartBar);
            chart.Location = new Point(15, 194); chart.Size = new Size(376, 290); chart.BorderStyle = BorderStyle.FixedSingle; right.Controls.Add(chart); Controls.Add(right);
        }

        private void AddSubject()
        {
            string s = txtSubject.Text.Trim(); if (s.Length == 0) { MessageBox.Show("请输入学习科目。", Program.ToolName); return; }
            if (!subjects.Contains(s)) subjects.Add(s); txtSubject.Text = s; SaveSubjects();
        }
        private string CurrentSubject()
        {
            string s = txtSubject.Text.Trim(); if (s.Length == 0) throw new ArgumentException("请先输入或选择学习科目。"); return s;
        }
        private void StartTimer(object sender, EventArgs e) { StartTimer(); }
        private void StartTimer()
        {
            try
            {
                if (!running && !paused) { sessionSubject = CurrentSubject(); sessionStart = DateTime.Now; }
                else if (sessionSubject.Length == 0) sessionSubject = CurrentSubject();
                running = true; paused = false; stopwatch.Start(); timerState.Text = "正在专注：" + sessionSubject; startButton.Enabled = false; pauseButton.Enabled = true; endButton.Enabled = true;
            }
            catch (Exception ex) { Program.ShowError(ex); }
        }
        private void PauseTimer(object sender, EventArgs e) { PauseTimer(); }
        private void PauseTimer()
        {
            if (!running) return; stopwatch.Stop(); running = false; paused = true; timerState.Text = "已暂停，可点击开始继续"; startButton.Enabled = true; pauseButton.Enabled = false; UpdateClock();
        }
        private void EndTimer(object sender, EventArgs e) { EndTimer(); }
        private bool EndTimer()
        {
            if (!running && !paused) { timerState.Text = "当前没有进行中的计时"; return true; }
            stopwatch.Stop(); int seconds = Math.Max(0, (int)Math.Round(stopwatch.Elapsed.TotalSeconds));
            if (seconds > 0)
            {
                string subject = string.IsNullOrWhiteSpace(sessionSubject) ? "未分类" : sessionSubject;
                sessions.Add(new Session { Subject = subject, Seconds = seconds, Start = sessionStart, End = DateTime.Now }); SaveData(); RefreshGrid(); RefreshStats(); timerState.Text = "已保存本次学习记录";
            }
            else timerState.Text = "本次不足 1 秒，未保存";
            running = false; paused = false; stopwatch.Reset(); sessionStart = default(DateTime); sessionSubject = ""; startButton.Enabled = true; pauseButton.Enabled = false; endButton.Enabled = false; UpdateClock(); return true;
        }
        private void UpdateClock()
        {
            int seconds = running ? (int)Math.Floor(stopwatch.Elapsed.TotalSeconds) : (int)Math.Round(stopwatch.Elapsed.TotalSeconds); clock.Text = Program.Duration(seconds);
        }
        private void RefreshGrid()
        {
            grid.Rows.Clear(); foreach (var s in sessions.OrderByDescending(x => x.Start)) grid.Rows.Add(s.Subject, s.Length, s.Start.ToString("yyyy-MM-dd"), s.Start.ToString("HH:mm:ss"), s.End.ToString("HH:mm:ss"));
        }
        private void DeleteSelected()
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("请先选择一条会话记录。", Program.ToolName); return; }
            var ordered = sessions.OrderByDescending(x => x.Start).ToList(); var s = ordered[grid.SelectedRows[0].Index];
            if (MessageBox.Show("确定删除“" + s.Subject + "”的本次学习记录吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            sessions.Remove(s); SaveData(); RefreshGrid(); RefreshStats();
        }
        private void RefreshStats()
        {
            DateTime date = anchor.Value.Date; DateTime weekStart = date.AddDays(-((int)date.DayOfWeek + 6) % 7);
            int today = sessions.Where(x => x.Start.Date == DateTime.Today).Sum(x => x.Seconds);
            int thisWeek = sessions.Where(x => x.Start.Date >= weekStart && x.Start.Date <= weekStart.AddDays(6)).Sum(x => x.Seconds);
            int selectedDay = sessions.Where(x => x.Start.Date == date).Sum(x => x.Seconds);
            int selectedWeek = sessions.Where(x => x.Start.Date >= weekStart && x.Start.Date <= weekStart.AddDays(6)).Sum(x => x.Seconds);
            string best = sessions.GroupBy(x => x.Subject).OrderByDescending(g => g.Sum(y => y.Seconds)).Select(g => g.Key + "（" + Program.Duration(g.Sum(y => y.Seconds)) + "）").FirstOrDefault() ?? "暂无";
            stats.Text = "今日：" + Program.Duration(today) + "　本周：" + Program.Duration(thisWeek) + "\r\n选中日期：" + Program.Duration(selectedDay) + "　所在周：" + Program.Duration(selectedWeek) + "\r\n累计：" + Program.Duration(sessions.Sum(x => x.Seconds)) + "　共 " + sessions.Count + " 次学习\r\n学习最多：" + best;
            var values = new List<ChartValue>();
            if (!chartWeek)
            {
                for (int i = 6; i >= 0; i--) { DateTime d = date.AddDays(-i); values.Add(new ChartValue { Label = d.Month + "/" + d.Day, Value = sessions.Where(x => x.Start.Date == d).Sum(x => x.Seconds), Highlight = d == DateTime.Today }); }
                chart.Title = "选中日期前 7 天（小时）"; dayMode.BackColor = Color.FromArgb(211, 226, 255); weekMode.BackColor = Color.FromArgb(234, 241, 255);
            }
            else
            {
                for (int i = 7; i >= 0; i--) { DateTime w = weekStart.AddDays(-7 * i); values.Add(new ChartValue { Label = (w.Month + "/" + w.Day), Value = sessions.Where(x => x.Start.Date >= w && x.Start.Date < w.AddDays(7)).Sum(x => x.Seconds), Highlight = w == weekStart }); }
                chart.Title = "所在周及前 7 周（小时）"; dayMode.BackColor = Color.FromArgb(234, 241, 255); weekMode.BackColor = Color.FromArgb(211, 226, 255);
            }
            chart.Values = values; chart.Invalidate();
        }
        private string SubjectsFile { get { return Path.Combine(Program.DataDir, "subjects.txt"); } }
        private string DataFile { get { return Path.Combine(Program.DataDir, "sessions.csv"); } }
        private void SaveSubjects() { File.WriteAllLines(SubjectsFile, subjects, new UTF8Encoding(true)); }
        private static string Csv(string s) { s = s ?? ""; return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
        private void SaveData()
        {
            var sb = new StringBuilder(); foreach (var s in sessions) sb.AppendLine(string.Join(",", Csv(s.Subject), s.Seconds, s.Start.ToString("yyyy-MM-dd HH:mm:ss"), s.End.ToString("yyyy-MM-dd HH:mm:ss"))); File.WriteAllText(DataFile, sb.ToString(), new UTF8Encoding(true)); SaveSubjects();
        }
        private void LoadData()
        {
            if (File.Exists(SubjectsFile)) subjects.AddRange(File.ReadAllLines(SubjectsFile, Encoding.UTF8).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct());
            if (subjects.Count > 0) txtSubject.Text = subjects[0];
            if (!File.Exists(DataFile)) return;
            foreach (string line in File.ReadAllLines(DataFile, Encoding.UTF8))
            {
                string[] p = Program.ParseCsv(line); int sec; DateTime st, en;
                if (p.Length >= 4 && int.TryParse(p[1], out sec) && DateTime.TryParseExact(p[2], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out st) && DateTime.TryParseExact(p[3], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out en)) sessions.Add(new Session { Subject = p[0], Seconds = sec, Start = st, End = en });
            }
        }
        private void Export()
        {
            if (sessions.Count == 0) { MessageBox.Show("当前没有会话记录。", Program.ToolName); return; }
            using (var d = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "学习时长_" + DateTime.Today.ToString("yyyyMMdd") + ".csv" }) if (d.ShowDialog(this) == DialogResult.OK)
                {
                    var sb = new StringBuilder("科目,时长秒,日期,开始时间,结束时间\r\n"); foreach (var s in sessions) sb.AppendLine(string.Join(",", Csv(s.Subject), s.Seconds, s.Start.ToString("yyyy-MM-dd"), s.Start.ToString("HH:mm:ss"), s.End.ToString("HH:mm:ss"))); File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
                }
        }
        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!running && !paused) return;
            var result = MessageBox.Show("当前计时尚未保存。是否结束并保存后退出？\n选择“否”可取消关闭。", Program.ToolName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (result == DialogResult.Cancel) { e.Cancel = true; return; }
            if (result == DialogResult.Yes) EndTimer(); else { stopwatch.Stop(); running = false; paused = false; stopwatch.Reset(); }
        }
    }

    internal sealed class ChartValue { public string Label { get; set; } public int Value { get; set; } public bool Highlight { get; set; } }
    internal sealed class ChartPanel : Panel
    {
        public string Title { get; set; }
        public List<ChartValue> Values { get; set; } = new List<ChartValue>();
        public ChartPanel() { DoubleBuffered = true; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); BackColor = Color.White; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(BackColor);
            g.DrawString(Title ?? "学习时长", new Font("Microsoft YaHei UI", 9F, FontStyle.Bold), Brushes.DimGray, 12, 10);
            if (Values == null || Values.Count == 0) { g.DrawString("暂无统计数据", new Font("Microsoft YaHei UI", 9F), Brushes.Gray, 130, 130); return; }
            int left = 42, top = 42, right = Width - 16, bottom = Height - 45; int plotH = Math.Max(10, bottom - top); int plotW = Math.Max(10, right - left);
            double max = Math.Max(1, Values.Max(v => v.Value / 3600.0)); max = Math.Ceiling(max * 2) / 2;
            using (var gridPen = new Pen(Color.FromArgb(232, 236, 244))) using (var axisPen = new Pen(Color.FromArgb(178, 188, 209)))
            {
                for (int i = 0; i <= 4; i++) { int y = bottom - plotH * i / 4; g.DrawLine(gridPen, left, y, right, y); g.DrawString((max * i / 4).ToString("0.#"), new Font("Microsoft YaHei UI", 8F), Brushes.Gray, 4, y - 8); }
                g.DrawLine(axisPen, left, top, left, bottom); g.DrawLine(axisPen, left, bottom, right, bottom);
            }
            float step = plotW / Values.Count; float barW = Math.Min(30, step * 0.55F);
            using (var font = new Font("Microsoft YaHei UI", 8F)) for (int i = 0; i < Values.Count; i++)
                {
                    var v = Values[i]; float h = plotH * (float)(v.Value / 3600.0 / max); float x = left + step * i + (step - barW) / 2; float y = bottom - h;
                    var c1 = v.Highlight ? Color.FromArgb(74, 119, 214) : Color.FromArgb(147, 177, 235); var c2 = v.Highlight ? Color.FromArgb(54, 94, 183) : Color.FromArgb(111, 149, 221);
                    if (h > 0) using (var brush = new LinearGradientBrush(new RectangleF(x, y, barW, h), c1, c2, 90F)) g.FillRectangle(brush, x, y, barW, h); else g.DrawLine(Pens.LightGray, x, bottom - 1, x + barW, bottom - 1);
                    g.DrawString(v.Label, font, Brushes.Gray, x - 8, bottom + 7);
                    if (v.Value > 0) g.DrawString((v.Value / 3600.0).ToString("0.#") + "h", font, Brushes.DimGray, x - 5, Math.Max(top, y - 17));
                }
        }
    }
}
