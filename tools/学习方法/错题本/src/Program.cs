using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MistakeNotebook
{
    internal sealed class Mistake
    {
        public string Subject { get; set; }
        public string Question { get; set; }
        public string Answer { get; set; }
        public string WrongAnswer { get; set; }
        public string Reason { get; set; }
        public DateTime Date { get; set; }
        public bool Mastered { get; set; }
        public Mistake Clone() { return (Mistake)MemberwiseClone(); }
    }

    internal static class Program
    {
        public const string ToolName = "错题本";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(209, 103, 83);
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { }
            Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(43, 48, 57); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 92, BackColor = Color.FromArgb(253, 241, 237), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(235, 202, 192); Style(b); if (click != null) b.Click += click; return b;
        }
        public static Label Label(string text) { var l = new Label { Text = text, AutoSize = true, Margin = new Padding(4, 8, 6, 0) }; Style(l); return l; }
        public static string Clean(string s) { return (s ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " "); }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Mistake> records = new List<Mistake>();
        private readonly TextBox search = new TextBox();
        private readonly ComboBox subjectFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
        private readonly ComboBox stateFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox detail = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        private readonly Label stat = new Label { AutoSize = true };
        private List<Mistake> visible = new List<Mistake>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1120; Height = 740; MinimumSize = new Size(940, 610); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(250, 248, 247); Program.Style(this);
            Build(); LoadData(); RefreshFilters(); Filter();
        }

        private void Build()
        {
            Controls.Add(new Label { Text = "错题本", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "记录错误，也记录下一次答对的线索", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(120, 110, 107) });
            var bar = new FlowLayoutPanel { Location = new Point(24, 88), Width = 1072, Height = 42, WrapContents = false };
            bar.Controls.Add(Program.Label("搜索"));
            search.Width = 245; Program.Style(search); search.TextChanged += (s, e) => Filter(); bar.Controls.Add(search);
            bar.Controls.Add(Program.Label("科目"));
            subjectFilter.SelectedIndexChanged += (s, e) => Filter(); bar.Controls.Add(subjectFilter);
            bar.Controls.Add(Program.Label("掌握状态"));
            stateFilter.Items.AddRange(new object[] { "全部状态", "未掌握", "已掌握" }); stateFilter.SelectedIndex = 0; stateFilter.SelectedIndexChanged += (s, e) => Filter(); bar.Controls.Add(stateFilter);
            bar.Controls.Add(Program.Button("＋ 新增错题", (s, e) => EditRecord(null)));
            bar.Controls.Add(Program.Button("编辑", (s, e) => EditSelected()));
            bar.Controls.Add(Program.Button("随机重做", (s, e) => Redo()));
            Controls.Add(bar);

            grid.Location = new Point(24, 145); grid.Size = new Size(700, 500); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = true;
            grid.RowHeadersVisible = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false;
            grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.FixedSingle; grid.Columns.Add("Subject", "科目"); grid.Columns.Add("Question", "题目摘要"); grid.Columns.Add("Date", "日期"); grid.Columns.Add("Mastered", "状态");
            grid.Columns["Subject"].FillWeight = 14; grid.Columns["Question"].FillWeight = 52; grid.Columns["Date"].FillWeight = 17; grid.Columns["Mastered"].FillWeight = 17;
            Program.Style(grid); grid.SelectionChanged += (s, e) => ShowDetail();
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSelected(); };
            grid.CellFormatting += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == 3 && visible[e.RowIndex].Mastered) { e.CellStyle.BackColor = Color.FromArgb(230, 245, 235); e.CellStyle.ForeColor = Color.FromArgb(36, 125, 74); } };
            Controls.Add(grid);

            var right = new Panel { Location = new Point(740, 145), Size = new Size(356, 500), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            right.Controls.Add(new Label { Text = "题目详情", AutoSize = true, Location = new Point(14, 12), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            detail.Location = new Point(14, 45); detail.Size = new Size(326, 386); Program.Style(detail); right.Controls.Add(detail);
            var del = Program.Button("删除记录", (s, e) => DeleteSelected()); del.Location = new Point(14, 447); del.Width = 105; del.BackColor = Color.FromArgb(255, 240, 240); right.Controls.Add(del);
            var mastered = Program.Button("标记已掌握", (s, e) => ToggleMastered()); mastered.Location = new Point(130, 447); mastered.Width = 115; mastered.BackColor = Color.FromArgb(232, 246, 236); right.Controls.Add(mastered);
            var export = Program.Button("导出 CSV", (s, e) => ExportCsv()); export.Location = new Point(256, 447); right.Controls.Add(export);
            Controls.Add(right);
            stat.Location = new Point(24, 665); stat.Text = ""; Program.Style(stat); Controls.Add(stat);
        }

        private Mistake Selected()
        {
            if (grid.SelectedRows.Count == 0) return null;
            int i = grid.SelectedRows[0].Index;
            return i >= 0 && i < visible.Count ? visible[i] : null;
        }

        private void EditSelected() { var m = Selected(); if (m == null) { MessageBox.Show("请先在列表中选择一条错题。", Program.ToolName); return; } EditRecord(m.Clone()); }

        private void EditRecord(Mistake source)
        {
            bool isNew = source == null;
            if (source == null) source = new Mistake { Subject = subjectFilter.SelectedIndex > 0 ? subjectFilter.Text : "", Date = DateTime.Today };
            using (var f = new EditForm(source))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                if (isNew) records.Add(source); else { int i = records.IndexOf(Selected()); if (i >= 0) records[i] = source; }
                Save(); RefreshFilters(); Filter();
            }
        }

        private void DeleteSelected()
        {
            var m = Selected(); if (m == null) { MessageBox.Show("请先选择要删除的记录。", Program.ToolName); return; }
            if (MessageBox.Show("确定删除这条错题记录吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            records.Remove(m); Save(); RefreshFilters(); Filter();
        }

        private void ToggleMastered()
        {
            var m = Selected(); if (m == null) { MessageBox.Show("请先选择一条错题。", Program.ToolName); return; }
            m.Mastered = !m.Mastered; Save(); Filter(); ShowDetail();
        }

        private void Redo()
        {
            var pool = visible.Where(x => !x.Mastered).ToList();
            if (pool.Count == 0) { MessageBox.Show("当前筛选范围内没有未掌握的错题。", Program.ToolName); return; }
            var rnd = new Random(); var m = pool[rnd.Next(pool.Count)];
            using (var f = new RedoForm(m))
            {
                f.ShowDialog(this);
                if (f.Marked) { m.Mastered = true; Save(); Filter(); }
            }
        }

        private void RefreshFilters()
        {
            string old = subjectFilter.Text;
            subjectFilter.Items.Clear(); subjectFilter.Items.Add("全部科目");
            foreach (string s in records.Select(x => x.Subject).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x)) subjectFilter.Items.Add(s);
            subjectFilter.SelectedItem = subjectFilter.Items.Contains(old) ? old : "全部科目";
        }

        private void Filter()
        {
            if (stateFilter.SelectedIndex < 0) stateFilter.SelectedIndex = 0;
            string key = search.Text.Trim().ToLowerInvariant();
            visible = records.Where(x => (subjectFilter.Text == "全部科目" || x.Subject == subjectFilter.Text) && (stateFilter.SelectedIndex == 0 || x.Mastered == (stateFilter.SelectedIndex == 2)) && (key.Length == 0 || (x.Question + " " + x.Answer + " " + x.WrongAnswer + " " + x.Reason + " " + x.Subject).ToLowerInvariant().Contains(key))).OrderByDescending(x => x.Date).ToList();
            grid.Rows.Clear();
            foreach (var m in visible) grid.Rows.Add(m.Subject, Short(m.Question, 55), m.Date.ToString("yyyy-MM-dd"), m.Mastered ? "已掌握" : "未掌握");
            stat.Text = string.Format("显示 {0} 条 / 共 {1} 条　·　已掌握 {2} 条　·　未掌握 {3} 条", visible.Count, records.Count, records.Count(x => x.Mastered), records.Count(x => !x.Mastered));
            ShowDetail();
        }

        private string Short(string s, int n) { s = (s ?? "").Replace("\r", " ").Replace("\n", " "); return s.Length > n ? s.Substring(0, n) + "…" : s; }
        private void ShowDetail()
        {
            var m = Selected();
            detail.Text = m == null ? "选择左侧记录查看完整题目与解析。" : "科目：" + m.Subject + "\r\n日期：" + m.Date.ToString("yyyy-MM-dd") + "\r\n状态：" + (m.Mastered ? "已掌握" : "未掌握") + "\r\n\r\n【题目】\r\n" + m.Question + "\r\n\r\n【正确答案】\r\n" + m.Answer + "\r\n\r\n【我的错误答案】\r\n" + m.WrongAnswer + "\r\n\r\n【错误原因】\r\n" + m.Reason;
        }

        private string DataFile { get { return Path.Combine(Program.DataDir, "mistakes.csv"); } }
        private static string Csv(string s) { s = s ?? ""; return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
        private static string[] ReadCsv(string line)
        {
            var result = new List<string>(); var sb = new StringBuilder(); bool q = false;
            for (int i = 0; i < line.Length; i++) { char c = line[i]; if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { result.Add(sb.ToString()); sb.Clear(); } else sb.Append(c); }
            result.Add(sb.ToString()); return result.ToArray();
        }
        private void Save()
        {
            var sb = new StringBuilder();
            foreach (var m in records) sb.AppendLine(string.Join(",", Csv(m.Subject), Csv(m.Question), Csv(m.Answer), Csv(m.WrongAnswer), Csv(m.Reason), m.Date.ToString("yyyy-MM-dd"), m.Mastered ? "1" : "0"));
            File.WriteAllText(DataFile, sb.ToString(), new UTF8Encoding(true));
        }
        private static IEnumerable<string> ReadRecords(string path)
        {
            string text = File.ReadAllText(path, Encoding.UTF8); var sb = new StringBuilder(); bool quoted = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"') { sb.Append(c); if (quoted && i + 1 < text.Length && text[i + 1] == '"') { sb.Append(text[++i]); } else quoted = !quoted; }
                else if (!quoted && (c == '\r' || c == '\n')) { if (sb.Length > 0) yield return sb.ToString(); sb.Clear(); if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++; }
                else sb.Append(c);
            }
            if (sb.Length > 0) yield return sb.ToString();
        }
        private void LoadData()
        {
            if (!File.Exists(DataFile)) return;
            foreach (string line in ReadRecords(DataFile))
            {
                string[] p = ReadCsv(line); DateTime d;
                if (p.Length >= 7 && DateTime.TryParseExact(p[5], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) records.Add(new Mistake { Subject = p[0], Question = p[1], Answer = p[2], WrongAnswer = p[3], Reason = p[4], Date = d, Mastered = p[6] == "1" });
            }
        }
        private void ExportCsv()
        {
            if (visible.Count == 0) { MessageBox.Show("当前没有可导出的记录。", Program.ToolName); return; }
            using (var d = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "错题本_" + DateTime.Today.ToString("yyyyMMdd") + ".csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var sb = new StringBuilder("科目,题目,正确答案,我的错误答案,错误原因,日期,已掌握\r\n");
                foreach (var m in visible) sb.AppendLine(string.Join(",", Csv(m.Subject), Csv(m.Question), Csv(m.Answer), Csv(m.WrongAnswer), Csv(m.Reason), m.Date.ToString("yyyy-MM-dd"), m.Mastered ? "是" : "否"));
                File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); stat.Text = "已导出当前筛选结果：" + d.FileName;
            }
        }
    }

    internal sealed class EditForm : Form
    {
        private readonly ComboBox subject = new ComboBox { Width = 400 };
        private readonly TextBox question = new TextBox { Multiline = true, Width = 400, Height = 85 };
        private readonly TextBox answer = new TextBox { Multiline = true, Width = 400, Height = 65 };
        private readonly TextBox wrong = new TextBox { Multiline = true, Width = 400, Height = 55 };
        private readonly TextBox reason = new TextBox { Multiline = true, Width = 400, Height = 65 };
        private readonly DateTimePicker date = new DateTimePicker { Width = 150 };
        private readonly CheckBox mastered = new CheckBox { Text = "已经掌握" };
        public EditForm(Mistake m)
        {
            Text = "错题记录"; Width = 535; Height = 610; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            BackColor = Color.White; Program.Style(this);
            subject.Items.AddRange(new object[] { "数学", "语文", "英语", "物理", "化学", "生物", "历史", "地理", "政治", "计算机", "其他" }); subject.Text = m.Subject;
            question.Text = m.Question; answer.Text = m.Answer; wrong.Text = m.WrongAnswer; reason.Text = m.Reason; date.Value = m.Date; mastered.Checked = m.Mastered;
            int y = 18; Add("科目", subject, ref y); Add("题目", question, ref y); Add("正确答案", answer, ref y); Add("我的错误答案", wrong, ref y); Add("错误原因", reason, ref y); Add("记录日期", date, ref y);
            mastered.Location = new Point(95, y + 5); Controls.Add(mastered); y += 42;
            var ok = Program.Button("保存", (s, e) => Save(m)); ok.Location = new Point(265, y); ok.DialogResult = DialogResult.OK; Controls.Add(ok);
            var cancel = Program.Button("取消", (s, e) => { }); cancel.Location = new Point(370, y); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel);
            AcceptButton = ok; CancelButton = cancel;
        }
        private void Add(string label, Control input, ref int y)
        {
            var caption = Program.Label(label); caption.Location = new Point(25, y); Controls.Add(caption); input.Location = new Point(95, y - 5); Program.Style(input); Controls.Add(input); y += input.Height + 18;
        }
        private void Save(Mistake m)
        {
            if (string.IsNullOrWhiteSpace(question.Text) || string.IsNullOrWhiteSpace(answer.Text)) { MessageBox.Show("请填写题目和正确答案。", Program.ToolName); DialogResult = DialogResult.None; return; }
            m.Subject = string.IsNullOrWhiteSpace(subject.Text) ? "未分类" : subject.Text.Trim(); m.Question = question.Text.Trim(); m.Answer = answer.Text.Trim(); m.WrongAnswer = wrong.Text.Trim(); m.Reason = reason.Text.Trim(); m.Date = date.Value.Date; m.Mastered = mastered.Checked;
        }
    }

    internal sealed class RedoForm : Form
    {
        private readonly Label questionLabel = new Label();
        private readonly TextBox answerBox = new TextBox { Multiline = true, Height = 90 };
        private readonly Label answerLabel = new Label { Visible = false, AutoSize = false, Height = 125, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(244, 247, 252) };
        public bool Marked { get; private set; }
        public RedoForm(Mistake m)
        {
            Text = "随机重做"; Width = 590; Height = 510; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; BackColor = Color.White; Program.Style(this);
            Controls.Add(new Label { Text = "先独立作答，再查看答案", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold), ForeColor = Program.Accent });
            questionLabel.Text = "【" + m.Subject + "】" + m.Question; questionLabel.Location = new Point(24, 64); questionLabel.Size = new Size(530, 150); questionLabel.AutoSize = false; Controls.Add(questionLabel);
            answerBox.Location = new Point(24, 218); answerBox.Width = 530; Controls.Add(answerBox);
            var reveal = Program.Button("查看答案", (s, e) => { answerLabel.Text = "【正确答案】\r\n" + m.Answer + "\r\n\r\n【之前的错误】\r\n" + m.WrongAnswer + "\r\n\r\n【原因】\r\n" + m.Reason; answerLabel.Visible = true; }); reveal.Location = new Point(24, 318); reveal.Width = 110; Controls.Add(reveal);
            answerLabel.Location = new Point(150, 318); answerLabel.Width = 404; Controls.Add(answerLabel);
            var mark = Program.Button("这次会了", (s, e) => { Marked = true; Close(); }); mark.Location = new Point(354, 458); mark.Width = 110; mark.BackColor = Color.FromArgb(232, 246, 236); Controls.Add(mark);
            var close = Program.Button("暂不标记", (s, e) => Close()); close.Location = new Point(476, 458); Controls.Add(close); CancelButton = close;
        }
    }
}
