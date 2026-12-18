using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ReferenceFormatter
{
    internal sealed class ReferenceEntry
    {
        public string Type { get; set; }
        public string Authors { get; set; }
        public string Title { get; set; }
        public string Year { get; set; }
        public string Source { get; set; }
        public string Volume { get; set; }
        public string Issue { get; set; }
        public string Pages { get; set; }
        public string Publisher { get; set; }
        public string Place { get; set; }
        public string School { get; set; }
        public string Degree { get; set; }
        public string Url { get; set; }
        public string Access { get; set; }
        public ReferenceEntry Clone() { return (ReferenceEntry)MemberwiseClone(); }
    }

    internal static class Program
    {
        public const string ToolName = "论文参考文献格式";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(73, 111, 151);
        public static readonly string[] Types = { "期刊", "专著", "网页", "学位论文" };
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { } Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(38, 48, 58); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 104, BackColor = Color.FromArgb(232, 241, 248), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(195, 214, 230); Style(b); if (click != null) b.Click += click; return b;
        }
        public static Label Label(string text) { var l = new Label { Text = text, AutoSize = true, Margin = new Padding(3, 7, 5, 0) }; Style(l); return l; }
        public static string Csv(string s) { s = s ?? ""; return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
        public static string[] ParseCsv(string line)
        {
            var result = new List<string>(); var sb = new StringBuilder(); bool q = false;
            for (int i = 0; i < line.Length; i++) { char c = line[i]; if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { result.Add(sb.ToString()); sb.Clear(); } else sb.Append(c); }
            result.Add(sb.ToString()); return result.ToArray();
        }
        public static IEnumerable<string> ReadRecords(string path)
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
        private static string Clean(string s) { if (s == null) return ""; s = s.Trim(); return s.TrimEnd('.', '。', ',', '，', ';', '；'); }
        private static string Period(string s) { s = (s ?? "").Trim(); return s.Length == 0 || s.EndsWith(".") || s.EndsWith("。") ? s : s + "."; }
        private static string[] AuthorList(string s) { return (s ?? "").Split(new[] { ';', '；', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray(); }
        private static string Authors(string style, string s)
        {
            var a = AuthorList(s); if (a.Length == 0) return "";
            if (style == "MLA") return a.Length > 1 ? a[0] + ", et al" : a[0];
            if (style == "APA") return a.Length > 1 ? string.Join(", ", a.Take(a.Length - 1)) + ", & " + a[a.Length - 1] : a[0];
            return string.Join(", ", a);
        }
        public static string Format(ReferenceEntry r, string style, int number)
        {
            string authors = Authors(style, r.Authors), title = Clean(r.Title), year = Clean(r.Year), source = Clean(r.Source), vol = Clean(r.Volume), issue = Clean(r.Issue), pages = Clean(r.Pages);
            string publisher = Clean(r.Publisher), place = Clean(r.Place), school = Clean(r.School), degree = Clean(r.Degree), url = Clean(r.Url), access = Clean(r.Access);
            string authorPrefix = Period(authors); string lead = authors.Length == 0 ? "" : authorPrefix + " "; string result;
            if (style == "GB/T 7714")
            {
                string marker = "[" + number + "] "; if (r.Type == "期刊")
                {
                    string vi = vol.Length == 0 ? "" : ", " + vol + (issue.Length == 0 ? "" : "(" + issue + ")"); string pg = pages.Length == 0 ? "" : ": " + pages;
                    result = authorPrefix + " " + title + "[J]. " + source + ", " + year + vi + pg + ".";
                }
                else if (r.Type == "专著") result = authorPrefix + " " + title + "[M]. " + (place.Length == 0 ? "" : place + ": ") + publisher + ", " + year + (pages.Length == 0 ? "" : ": " + pages) + ".";
                else if (r.Type == "网页") result = authorPrefix + " " + title + "[EB/OL]. (" + year + ")" + (access.Length == 0 ? "" : "[" + access + "]") + ". " + url + ".";
                else result = authorPrefix + " " + title + "[D]. " + (place.Length == 0 ? "" : place + ": ") + school + ", " + year + ".";
                result = result.Replace("  ", " ").Trim();
                if (result.StartsWith(" ")) result = result.Substring(1);
                return marker + result;
            }
            if (style == "APA")
            {
                if (r.Type == "期刊")
                {
                    string vi = vol.Length == 0 ? "" : ", " + vol + (issue.Length == 0 ? "" : "(" + issue + ")"); string pg = pages.Length == 0 ? "" : ", " + pages;
                    result = lead + "(" + year + "). " + title + ". " + source + vi + pg + ".";
                }
                else if (r.Type == "专著") result = lead + "(" + year + "). " + title + ". " + publisher + ".";
                else if (r.Type == "网页") result = lead + "(" + year + "). " + title + ". " + source + ". " + url + (access.Length == 0 ? "" : " Accessed " + access) + ".";
                else result = lead + "(" + year + "). " + title + " [" + (degree.Length == 0 ? "Doctoral dissertation" : degree) + (school.Length == 0 ? "" : ", " + school) + "].";
                return result.Trim();
            }
            if (r.Type == "期刊")
            {
                string vi = vol.Length == 0 ? "" : ", vol. " + vol; string no = issue.Length == 0 ? "" : ", no. " + issue; string pg = pages.Length == 0 ? "" : ", pp. " + pages;
                result = lead + "“" + title + ".” " + source + vi + no + ", " + year + pg + ".";
            }
            else if (r.Type == "专著") result = lead + title + ". " + publisher + ", " + year + ".";
            else if (r.Type == "网页") result = lead + "“" + title + ".” " + source + ", " + year + ". " + url + (access.Length == 0 ? "" : ". Accessed " + access) + ".";
            else result = lead + title + ". " + year + ". " + school + ", " + (degree.Length == 0 ? "Doctoral dissertation" : degree) + ".";
            return result.Trim();
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<ReferenceEntry> entries = new List<ReferenceEntry>();
        private readonly ComboBox type = new ComboBox { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Dictionary<string, TextBox> fields = new Dictionary<string, TextBox>();
        private readonly TextBox gb = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        private readonly TextBox apa = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        private readonly TextBox mla = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        private readonly TabControl tabs = new TabControl();
        private readonly DataGridView grid = new DataGridView();
        private readonly Label stat = new Label { AutoSize = true };
        private ReferenceEntry editing;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1200; Height = 800; MinimumSize = new Size(1040, 680); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 250, 252); Program.Style(this); Build(); LoadData(); RefreshGrid();
        }
        private void Build()
        {
            Controls.Add(new Label { Text = "论文参考文献格式", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "填写一次文献字段，同时生成 GB/T 7714、APA 与 MLA 三种格式", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(104, 118, 130) });

            var input = new Panel { Location = new Point(24, 88), Size = new Size(760, 300), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            var typeBar = new FlowLayoutPanel { Location = new Point(15, 10), Width = 730, Height = 38, WrapContents = false };
            typeBar.Controls.Add(Program.Label("文献类型")); type.Items.AddRange(Program.Types.Cast<object>().ToArray()); type.SelectedIndex = 0; Program.Style(type); typeBar.Controls.Add(type);
            typeBar.Controls.Add(Program.Button("生成三种格式", (s, e) => Generate()));
            var clear = Program.Button("清空字段", (s, e) => ClearFields()); clear.Width = 95; typeBar.Controls.Add(clear);
            var tip = new Label { Text = "作者多位用 ; 分隔，网页访问日期建议 YYYY-MM-DD", AutoSize = true, Margin = new Padding(10, 9, 0, 0), ForeColor = Color.FromArgb(112, 126, 138) }; typeBar.Controls.Add(tip); input.Controls.Add(typeBar);
            var table = new TableLayoutPanel { Location = new Point(15, 53), Width = 730, Height = 235, ColumnCount = 2, RowCount = 7, AutoSize = false };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < 7; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            AddField(table, 0, 0, "Authors", "作者"); AddField(table, 0, 1, "Title", "题名");
            AddField(table, 1, 0, "Year", "年份"); AddField(table, 1, 1, "Source", "期刊名 / 网站名");
            AddField(table, 2, 0, "Volume", "卷"); AddField(table, 2, 1, "Issue", "期");
            AddField(table, 3, 0, "Pages", "页码"); AddField(table, 3, 1, "Publisher", "出版社");
            AddField(table, 4, 0, "Place", "出版地"); AddField(table, 4, 1, "School", "学校");
            AddField(table, 5, 0, "Degree", "学位类型"); AddField(table, 5, 1, "Url", "URL");
            AddField(table, 6, 0, "Access", "访问日期"); input.Controls.Add(table); Controls.Add(input);

            var output = new Panel { Location = new Point(24, 404), Size = new Size(760, 350), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            tabs.Location = new Point(15, 12); tabs.Size = new Size(730, 295); tabs.Font = Program.UiFont;
            tabs.TabPages.Add("GB/T 7714"); tabs.TabPages.Add("APA"); tabs.TabPages.Add("MLA"); Program.Style(gb); Program.Style(apa); Program.Style(mla); gb.Margin = new Padding(8); apa.Margin = new Padding(8); mla.Margin = new Padding(8);
            tabs.TabPages[0].Controls.Add(gb); tabs.TabPages[1].Controls.Add(apa); tabs.TabPages[2].Controls.Add(mla); output.Controls.Add(tabs);
            var copy = Program.Button("复制当前格式", (s, e) => CopyCurrent()); copy.Location = new Point(15, 315); copy.Width = 125; output.Controls.Add(copy); Controls.Add(output);

            var batch = new Panel { Location = new Point(800, 88), Size = new Size(376, 666), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            batch.Controls.Add(new Label { Text = "批量条目", AutoSize = true, Location = new Point(15, 12), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            grid.Location = new Point(15, 43); grid.Size = new Size(346, 300); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.ReadOnly = true; grid.RowHeadersVisible = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add("Type", "类型"); grid.Columns.Add("Title", "题名"); grid.Columns.Add("Year", "年份"); grid.Columns["Type"].FillWeight = 20; grid.Columns["Title"].FillWeight = 58; grid.Columns["Year"].FillWeight = 22; Program.Style(grid); batch.Controls.Add(grid);
            LayoutSafety.FillLastColumn(grid);
            var add = Program.Button("加入 / 更新", (s, e) => AddOrUpdate()); add.Location = new Point(15, 355); add.Width = 120; batch.Controls.Add(add);
            var load = Program.Button("加载选中", (s, e) => LoadSelected()); load.Location = new Point(145, 355); load.Width = 100; batch.Controls.Add(load);
            var del = Program.Button("删除", (s, e) => DeleteSelected()); del.Location = new Point(255, 355); del.Width = 85; batch.Controls.Add(del);
            stat.Location = new Point(15, 402); Program.Style(stat); batch.Controls.Add(stat);
            var copyAll = Program.Button("复制全部格式", (s, e) => CopyAll()); copyAll.Location = new Point(15, 438); copyAll.Width = 125; batch.Controls.Add(copyAll);
            var export = Program.Button("导出 TXT", (s, e) => Export()); export.Location = new Point(150, 438); export.Width = 105; batch.Controls.Add(export);
            var exportCsv = Program.Button("导出 CSV", (s, e) => ExportCsv()); exportCsv.Location = new Point(265, 438); exportCsv.Width = 95; batch.Controls.Add(exportCsv);
            var help = new Label { Text = "GB/T 7714 自动按批量顺序编号。\nAPA / MLA 为常用著录样式，投稿前请再核对目标期刊或学校要求。", AutoSize = false, Location = new Point(15, 490), Size = new Size(340, 70), ForeColor = Color.FromArgb(115, 128, 139) }; batch.Controls.Add(help); Controls.Add(batch);
        }
        private void AddField(TableLayoutPanel table, int row, int col, string key, string label)
        {
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) }; var l = new Label { Text = label, AutoSize = true, Width = 82, Margin = new Padding(3, 8, 3, 0) }; Program.Style(l); panel.Controls.Add(l);
            var t = new TextBox { Width = 245, Height = 25 }; Program.Style(t); panel.Controls.Add(t); fields[key] = t; table.Controls.Add(panel, col, row);
        }
        private ReferenceEntry ReadFields()
        {
            return new ReferenceEntry { Type = type.Text, Authors = fields["Authors"].Text.Trim(), Title = fields["Title"].Text.Trim(), Year = fields["Year"].Text.Trim(), Source = fields["Source"].Text.Trim(), Volume = fields["Volume"].Text.Trim(), Issue = fields["Issue"].Text.Trim(), Pages = fields["Pages"].Text.Trim(), Publisher = fields["Publisher"].Text.Trim(), Place = fields["Place"].Text.Trim(), School = fields["School"].Text.Trim(), Degree = fields["Degree"].Text.Trim(), Url = fields["Url"].Text.Trim(), Access = fields["Access"].Text.Trim() };
        }
        private void SetFields(ReferenceEntry r)
        {
            type.SelectedItem = r.Type; fields["Authors"].Text = r.Authors; fields["Title"].Text = r.Title; fields["Year"].Text = r.Year; fields["Source"].Text = r.Source; fields["Volume"].Text = r.Volume; fields["Issue"].Text = r.Issue; fields["Pages"].Text = r.Pages; fields["Publisher"].Text = r.Publisher; fields["Place"].Text = r.Place; fields["School"].Text = r.School; fields["Degree"].Text = r.Degree; fields["Url"].Text = r.Url; fields["Access"].Text = r.Access;
        }
        private void Generate()
        {
            var r = ReadFields(); if (string.IsNullOrWhiteSpace(r.Title)) { MessageBox.Show("请至少填写文献题名。", Program.ToolName); fields["Title"].Focus(); return; }
            gb.Text = Program.Format(r, "GB/T 7714", 1); apa.Text = Program.Format(r, "APA", 1); mla.Text = Program.Format(r, "MLA", 1);
        }
        private void AddOrUpdate()
        {
            var r = ReadFields(); if (string.IsNullOrWhiteSpace(r.Title)) { MessageBox.Show("请至少填写文献题名。", Program.ToolName); return; }
            if (editing == null) entries.Add(r); else { int i = entries.IndexOf(editing); if (i >= 0) entries[i] = r; editing = null; }
            SaveData(); RefreshGrid(); Generate(); stat.Text = "已保存 " + entries.Count + " 条文献";
        }
        private void LoadSelected()
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("请先选择一条文献。", Program.ToolName); return; }
            editing = entries[grid.SelectedRows[0].Index]; SetFields(editing); Generate();
        }
        private void DeleteSelected()
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("请先选择一条文献。", Program.ToolName); return; } var r = entries[grid.SelectedRows[0].Index];
            if (MessageBox.Show("确定删除文献“" + r.Title + "”吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            entries.Remove(r); if (editing == r) editing = null; SaveData(); RefreshGrid();
        }
        private void ClearFields() { SetFields(new ReferenceEntry { Type = type.Text }); editing = null; gb.Clear(); apa.Clear(); mla.Clear(); }
        private void RefreshGrid() { grid.Rows.Clear(); foreach (var r in entries) grid.Rows.Add(r.Type, r.Title, r.Year); stat.Text = "共 " + entries.Count + " 条文献"; }
        private string CurrentText() { return tabs.SelectedIndex == 0 ? gb.Text : tabs.SelectedIndex == 1 ? apa.Text : mla.Text; }
        private void CopyCurrent() { if (CurrentText().Length == 0) { MessageBox.Show("请先生成参考文献格式。", Program.ToolName); return; } Clipboard.SetText(CurrentText()); stat.Text = "已复制当前格式"; }
        private string AllFormats()
        {
            var sb = new StringBuilder(); string[] styles = { "GB/T 7714", "APA", "MLA" }; for (int s = 0; s < styles.Length; s++) { sb.AppendLine("【" + styles[s] + "】"); for (int i = 0; i < entries.Count; i++) sb.AppendLine(Program.Format(entries[i], styles[s], i + 1)); sb.AppendLine(); } return sb.ToString();
        }
        private void CopyAll() { if (entries.Count == 0) { MessageBox.Show("批量列表为空。", Program.ToolName); return; } Clipboard.SetText(AllFormats()); stat.Text = "已复制全部三种格式"; }
        private void Export()
        {
            if (entries.Count == 0) { MessageBox.Show("批量列表为空。", Program.ToolName); return; }
            using (var d = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "参考文献_" + DateTime.Today.ToString("yyyyMMdd") + ".txt" }) if (d.ShowDialog(this) == DialogResult.OK) { File.WriteAllText(d.FileName, AllFormats(), new UTF8Encoding(true)); stat.Text = "已导出：" + d.FileName; }
        }
        private void ExportCsv()
        {
            if (entries.Count == 0) { MessageBox.Show("批量列表为空。", Program.ToolName); return; }
            using (var d = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "参考文献条目_" + DateTime.Today.ToString("yyyyMMdd") + ".csv" }) if (d.ShowDialog(this) == DialogResult.OK)
                {
                    var sb = new StringBuilder("类型,作者,题名,年份,来源,卷,期,页码,出版社,出版地,学校,学位,URL,访问日期\r\n"); foreach (var r in entries) sb.AppendLine(string.Join(",", Program.Csv(r.Type), Program.Csv(r.Authors), Program.Csv(r.Title), Program.Csv(r.Year), Program.Csv(r.Source), Program.Csv(r.Volume), Program.Csv(r.Issue), Program.Csv(r.Pages), Program.Csv(r.Publisher), Program.Csv(r.Place), Program.Csv(r.School), Program.Csv(r.Degree), Program.Csv(r.Url), Program.Csv(r.Access))); File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); stat.Text = "已导出 CSV";
                }
        }
        private string DataFile { get { return Path.Combine(Program.DataDir, "references.csv"); } }
        private void SaveData()
        {
            var sb = new StringBuilder(); foreach (var r in entries) sb.AppendLine(string.Join(",", Program.Csv(r.Type), Program.Csv(r.Authors), Program.Csv(r.Title), Program.Csv(r.Year), Program.Csv(r.Source), Program.Csv(r.Volume), Program.Csv(r.Issue), Program.Csv(r.Pages), Program.Csv(r.Publisher), Program.Csv(r.Place), Program.Csv(r.School), Program.Csv(r.Degree), Program.Csv(r.Url), Program.Csv(r.Access))); File.WriteAllText(DataFile, sb.ToString(), new UTF8Encoding(true));
        }
        private void LoadData()
        {
            if (!File.Exists(DataFile)) return; foreach (string line in Program.ReadRecords(DataFile))
            {
                string[] p = Program.ParseCsv(line); if (p.Length < 14) continue; entries.Add(new ReferenceEntry { Type = p[0], Authors = p[1], Title = p[2], Year = p[3], Source = p[4], Volume = p[5], Issue = p[6], Pages = p[7], Publisher = p[8], Place = p[9], School = p[10], Degree = p[11], Url = p[12], Access = p[13] });
            }
        }
    }
}
