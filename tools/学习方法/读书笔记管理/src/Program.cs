using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ReadingNotes
{
    internal sealed class Note
    {
        public string Book { get; set; }
        public string Author { get; set; }
        public string Page { get; set; }
        public string Excerpt { get; set; }
        public string Thought { get; set; }
        public string Tags { get; set; }
        public DateTime Date { get; set; }
        public Note Clone() { return (Note)MemberwiseClone(); }
    }

    internal static class Program
    {
        public const string ToolName = "读书笔记管理";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(75, 138, 106);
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
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(40, 52, 46); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 94, BackColor = Color.FromArgb(234, 246, 238), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(194, 224, 204); Style(b); if (click != null) b.Click += click; return b;
        }
        public static Label Label(string text) { var l = new Label { Text = text, AutoSize = true, Margin = new Padding(4, 8, 6, 0) }; Style(l); return l; }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Note> notes = new List<Note>();
        private readonly TextBox search = new TextBox();
        private readonly ComboBox bookFilter = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox tagFilter = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DataGridView grid = new DataGridView();
        private readonly RichTextBox preview = new RichTextBox { ReadOnly = true, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill };
        private readonly Label stat = new Label { AutoSize = true };
        private List<Note> visible = new List<Note>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1120; Height = 730; MinimumSize = new Size(940, 600); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 250, 248); Program.Style(this);
            Build(); LoadData(); RefreshFilters(); Filter();
        }

        private void Build()
        {
            Controls.Add(new Label { Text = "读书笔记管理", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "把读过的句子，变成自己的思考", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(107, 121, 113) });
            var bar = new FlowLayoutPanel { Location = new Point(24, 88), Width = 1072, Height = 42, WrapContents = false };
            bar.Controls.Add(Program.Label("搜索")); search.Width = 220; Program.Style(search); search.TextChanged += (s, e) => Filter(); bar.Controls.Add(search);
            bar.Controls.Add(Program.Label("书名")); bookFilter.SelectedIndexChanged += (s, e) => Filter(); bar.Controls.Add(bookFilter);
            bar.Controls.Add(Program.Label("标签")); tagFilter.SelectedIndexChanged += (s, e) => Filter(); bar.Controls.Add(tagFilter);
            bar.Controls.Add(Program.Button("＋ 新增笔记", (s, e) => Edit(null))); bar.Controls.Add(Program.Button("编辑", (s, e) => EditSelected())); bar.Controls.Add(Program.Button("复制笔记", (s, e) => Copy()));
            Controls.Add(bar);

            grid.Location = new Point(24, 144); grid.Size = new Size(655, 510); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = true;
            grid.RowHeadersVisible = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.FixedSingle;
            grid.Columns.Add("Book", "书名"); grid.Columns.Add("Page", "页码"); grid.Columns.Add("Excerpt", "摘录摘要"); grid.Columns.Add("Tags", "标签"); grid.Columns.Add("Date", "日期");
            LayoutSafety.FillLastColumn(grid);
            grid.Columns["Book"].FillWeight = 21; grid.Columns["Page"].FillWeight = 10; grid.Columns["Excerpt"].FillWeight = 37; grid.Columns["Tags"].FillWeight = 18; grid.Columns["Date"].FillWeight = 14;
            Program.Style(grid); grid.SelectionChanged += (s, e) => Preview(); grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSelected(); }; Controls.Add(grid);

            var right = new Panel { Location = new Point(695, 144), Size = new Size(401, 510), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            right.Controls.Add(new Label { Text = "笔记预览", AutoSize = true, Location = new Point(15, 13), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            preview.Location = new Point(15, 45); preview.Size = new Size(370, 365); Program.Style(preview); right.Controls.Add(preview);
            var delete = Program.Button("删除", (s, e) => DeleteSelected()); delete.Location = new Point(15, 428); delete.Width = 80; right.Controls.Add(delete);
            var txt = Program.Button("导出 TXT", (s, e) => Export(false)); txt.Location = new Point(105, 428); txt.Width = 105; right.Controls.Add(txt);
            var csv = Program.Button("导出 CSV", (s, e) => Export(true)); csv.Location = new Point(220, 428); right.Controls.Add(csv);
            var copyAll = Program.Button("复制全部", (s, e) => CopyVisible()); copyAll.Location = new Point(15, 472); right.Controls.Add(copyAll);
            Controls.Add(right); stat.Location = new Point(24, 671); Program.Style(stat); Controls.Add(stat);
        }

        private Note Selected() { int i = grid.SelectedRows.Count == 0 ? -1 : grid.SelectedRows[0].Index; return i >= 0 && i < visible.Count ? visible[i] : null; }
        private void EditSelected() { var n = Selected(); if (n == null) { MessageBox.Show("请先选择一条笔记。", Program.ToolName); return; } Edit(n.Clone()); }
        private void Edit(Note n)
        {
            bool add = n == null; if (n == null) n = new Note { Date = DateTime.Today };
            using (var f = new EditForm(n)) if (f.ShowDialog(this) == DialogResult.OK) { if (add) notes.Add(n); else { int i = notes.IndexOf(Selected()); if (i >= 0) notes[i] = n; } Save(); RefreshFilters(); Filter(); }
        }
        private void DeleteSelected()
        {
            var n = Selected(); if (n == null) { MessageBox.Show("请先选择要删除的笔记。", Program.ToolName); return; }
            if (MessageBox.Show("确定删除《" + n.Book + "》的这条笔记吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            notes.Remove(n); Save(); RefreshFilters(); Filter();
        }
        private void Copy() { var n = Selected(); if (n == null) { MessageBox.Show("请先选择一条笔记。", Program.ToolName); return; } Clipboard.SetText(FormatNote(n)); stat.Text = "已复制当前笔记"; }
        private void CopyVisible() { if (visible.Count == 0) { MessageBox.Show("当前没有可复制的笔记。", Program.ToolName); return; } Clipboard.SetText(string.Join("\r\n\r\n----------------------------------------\r\n\r\n", visible.Select(FormatNote))); stat.Text = "已复制当前筛选的全部笔记"; }
        private string FormatNote(Note n)
        {
            return "《" + n.Book + "》" + (n.Author.Length == 0 ? "" : "　作者：" + n.Author) + "\r\n页码：" + n.Page + "　日期：" + n.Date.ToString("yyyy-MM-dd") + "\r\n标签：" + n.Tags + "\r\n\r\n【摘录】\r\n" + n.Excerpt + "\r\n\r\n【感想】\r\n" + n.Thought;
        }
        private void Preview()
        {
            var n = Selected(); preview.Text = n == null ? "选择左侧笔记，在这里阅读完整内容。" : FormatNote(n);
        }
        private void RefreshFilters()
        {
            string oldBook = bookFilter.Text, oldTag = tagFilter.Text;
            bookFilter.Items.Clear(); bookFilter.Items.Add("全部书名");
            foreach (string s in notes.Select(n => n.Book).Distinct().OrderBy(x => x)) bookFilter.Items.Add(s);
            bookFilter.SelectedItem = bookFilter.Items.Contains(oldBook) ? oldBook : "全部书名";
            tagFilter.Items.Clear(); tagFilter.Items.Add("全部标签");
            foreach (string s in notes.SelectMany(n => SplitTags(n.Tags)).Distinct().OrderBy(x => x)) tagFilter.Items.Add(s);
            tagFilter.SelectedItem = tagFilter.Items.Contains(oldTag) ? oldTag : "全部标签";
        }
        private static IEnumerable<string> SplitTags(string s) { return (s ?? "").Split(new[] { ',', '，', ' ', ';', '；', '#', '#' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(); }
        private void Filter()
        {
            if (bookFilter.Items.Count == 0 || tagFilter.Items.Count == 0) return;
            if (bookFilter.SelectedIndex < 0) bookFilter.SelectedIndex = 0;
            if (tagFilter.SelectedIndex < 0) tagFilter.SelectedIndex = 0;
            string key = search.Text.Trim().ToLowerInvariant();
            visible = notes.Where(n => (bookFilter.Text == "全部书名" || n.Book == bookFilter.Text) && (tagFilter.Text == "全部标签" || SplitTags(n.Tags).Contains(tagFilter.Text)) && (key.Length == 0 || (n.Book + " " + n.Author + " " + n.Excerpt + " " + n.Thought + " " + n.Tags).ToLowerInvariant().Contains(key))).OrderByDescending(n => n.Date).ThenBy(n => n.Book).ToList();
            grid.Rows.Clear();
            foreach (var n in visible) grid.Rows.Add(n.Book, n.Page, Short(n.Excerpt, 36), n.Tags, n.Date.ToString("yyyy-MM-dd"));
            stat.Text = "显示 " + visible.Count + " 条 / 共 " + notes.Count + " 条笔记 · 涉及 " + notes.Select(n => n.Book).Distinct().Count() + " 本书"; Preview();
        }
        private string Short(string s, int len) { s = (s ?? "").Replace("\r", " ").Replace("\n", " "); return s.Length > len ? s.Substring(0, len) + "…" : s; }
        private string DataFile { get { return Path.Combine(Program.DataDir, "reading_notes.csv"); } }
        private static string Csv(string s) { s = s ?? ""; return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
        private static string[] ReadCsv(string line)
        {
            var result = new List<string>(); var sb = new StringBuilder(); bool q = false;
            for (int i = 0; i < line.Length; i++) { char c = line[i]; if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { result.Add(sb.ToString()); sb.Clear(); } else sb.Append(c); }
            result.Add(sb.ToString()); return result.ToArray();
        }
        private void Save() { var sb = new StringBuilder(); foreach (var n in notes) sb.AppendLine(string.Join(",", Csv(n.Book), Csv(n.Author), Csv(n.Page), Csv(n.Excerpt), Csv(n.Thought), Csv(n.Tags), n.Date.ToString("yyyy-MM-dd"))); File.WriteAllText(DataFile, sb.ToString(), new UTF8Encoding(true)); }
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
                if (p.Length >= 7 && DateTime.TryParseExact(p[6], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) notes.Add(new Note { Book = p[0], Author = p[1], Page = p[2], Excerpt = p[3], Thought = p[4], Tags = p[5], Date = d });
            }
        }
        private void Export(bool csv)
        {
            if (visible.Count == 0) { MessageBox.Show("当前没有可导出的笔记。", Program.ToolName); return; }
            using (var d = new SaveFileDialog { Filter = csv ? "CSV 文件|*.csv" : "文本文件|*.txt", FileName = "读书笔记_" + DateTime.Today.ToString("yyyyMMdd") + (csv ? ".csv" : ".txt") })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string content;
                if (csv) { var sb = new StringBuilder("书名,作者,页码,摘录,感想,标签,日期\r\n"); foreach (var n in visible) sb.AppendLine(string.Join(",", Csv(n.Book), Csv(n.Author), Csv(n.Page), Csv(n.Excerpt), Csv(n.Thought), Csv(n.Tags), n.Date.ToString("yyyy-MM-dd"))); content = sb.ToString(); }
                else content = string.Join("\r\n\r\n========================================\r\n\r\n", visible.Select(FormatNote));
                File.WriteAllText(d.FileName, content, new UTF8Encoding(true)); stat.Text = "已导出当前筛选结果：" + d.FileName;
            }
        }
    }

    internal sealed class EditForm : Form
    {
        private readonly TextBox book = new TextBox { Width = 430 };
        private readonly TextBox author = new TextBox { Width = 430 };
        private readonly TextBox page = new TextBox { Width = 430 };
        private readonly TextBox excerpt = new TextBox { Multiline = true, Width = 430, Height = 100 };
        private readonly TextBox thought = new TextBox { Multiline = true, Width = 430, Height = 110 };
        private readonly TextBox tags = new TextBox { Width = 430 };
        private readonly DateTimePicker date = new DateTimePicker { Width = 160 };
        public EditForm(Note n)
        {
            Text = "读书笔记"; Width = 565; Height = 650; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White; Program.Style(this);
            book.Text = n.Book; author.Text = n.Author; page.Text = n.Page; excerpt.Text = n.Excerpt; thought.Text = n.Thought; tags.Text = n.Tags; date.Value = n.Date;
            int y = 18; Add("书名", book, ref y); Add("作者", author, ref y); Add("页码", page, ref y); Add("摘录", excerpt, ref y); Add("感想", thought, ref y); Add("标签", tags, ref y); Add("日期", date, ref y);
            var hint = new Label { Text = "标签可用逗号分隔，如：方法论, 心理学, 待重读", AutoSize = true, Location = new Point(98, y - 12), ForeColor = Color.FromArgb(120, 132, 125) }; Controls.Add(hint); y += 30;
            var ok = Program.Button("保存", (s, e) => Save(n)); ok.Location = new Point(295, y); ok.DialogResult = DialogResult.OK; Controls.Add(ok);
            var cancel = Program.Button("取消", (s, e) => { }); cancel.Location = new Point(400, y); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        }
        private void Add(string label, Control input, ref int y) { var caption = Program.Label(label); caption.Location = new Point(25, y); Controls.Add(caption); input.Location = new Point(95, y - 5); Program.Style(input); Controls.Add(input); y += input.Height + 16; }
        private void Save(Note n) { if (string.IsNullOrWhiteSpace(book.Text)) { MessageBox.Show("请填写书名。", Program.ToolName); DialogResult = DialogResult.None; return; } n.Book = book.Text.Trim(); n.Author = author.Text.Trim(); n.Page = page.Text.Trim(); n.Excerpt = excerpt.Text.Trim(); n.Thought = thought.Text.Trim(); n.Tags = tags.Text.Trim(); n.Date = date.Value.Date; }
    }
}
