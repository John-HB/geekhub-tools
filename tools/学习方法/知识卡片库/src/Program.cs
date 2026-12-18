using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Flashcards
{
    internal sealed class Card
    {
        public string Front { get; set; }
        public string Back { get; set; }
        public string Tags { get; set; }
        public bool Known { get; set; }
        public Card Clone() { return (Card)MemberwiseClone(); }
    }

    internal static class Program
    {
        public const string ToolName = "知识卡片库";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(132, 98, 176);
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { } Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(48, 41, 58); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 96, BackColor = Color.FromArgb(243, 237, 251), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(216, 200, 235); Style(b); if (click != null) b.Click += click; return b;
        }
        public static Label Label(string text) { var l = new Label { Text = text, AutoSize = true, Margin = new Padding(4, 8, 6, 0) }; Style(l); return l; }
        public static string[] Tags(string s) { return (s ?? "").Split(new[] { ',', '，', ' ', ';', '；', '#' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToArray(); }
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
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Card> cards = new List<Card>();
        private readonly TextBox search = new TextBox { Width = 210 };
        private readonly ComboBox tagFilter = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox stateFilter = new ComboBox { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ListBox list = new ListBox { IntegralHeight = false };
        private readonly TextBox front = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        private readonly TextBox back = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        private readonly Label cardInfo = new Label { AutoSize = true };
        private readonly Label stat = new Label { AutoSize = true };
        private readonly Button knowButton = Program.Button("✓ 会了", null);
        private readonly Button unknownButton = Program.Button("× 不会", null);
        private List<Card> visible = new List<Card>();
        private Card current;
        private bool revealed;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1100; Height = 730; MinimumSize = new Size(940, 620); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(250, 248, 252); Program.Style(this); Build(); LoadData(); RefreshFilters(); Filter();
        }
        private void Build()
        {
            Controls.Add(new Label { Text = "知识卡片库", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "先回忆，再翻面；主动提取让记忆更牢固", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(122, 110, 134) });
            var bar = new FlowLayoutPanel { Location = new Point(24, 88), Width = 1052, Height = 42, WrapContents = false };
            bar.Controls.Add(Program.Label("搜索")); Program.Style(search); search.TextChanged += (s, e) => Filter(); bar.Controls.Add(search);
            bar.Controls.Add(Program.Label("分类")); tagFilter.SelectedIndexChanged += (s, e) => Filter(); bar.Controls.Add(tagFilter);
            bar.Controls.Add(Program.Label("状态")); stateFilter.Items.AddRange(new object[] { "全部卡片", "待复习", "已会" }); stateFilter.SelectedIndex = 0; stateFilter.SelectedIndexChanged += (s, e) => Filter(); bar.Controls.Add(stateFilter);
            bar.Controls.Add(Program.Button("＋ 新建卡片", (s, e) => Edit(null))); bar.Controls.Add(Program.Button("编辑", (s, e) => EditSelected())); bar.Controls.Add(Program.Button("删除", (s, e) => DeleteSelected())); Controls.Add(bar);

            var left = new Panel { Location = new Point(24, 144), Size = new Size(390, 520), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            left.Controls.Add(new Label { Text = "卡片列表", AutoSize = true, Location = new Point(15, 12), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            list.Location = new Point(15, 43); list.Size = new Size(360, 410); list.HorizontalScrollbar = true; Program.Style(list); list.SelectedIndexChanged += (s, e) => { if (list.SelectedIndex >= 0) SelectCard(visible[list.SelectedIndex]); }; left.Controls.Add(list);
            stat.Location = new Point(15, 470); Program.Style(stat); left.Controls.Add(stat); Controls.Add(left);

            var right = new Panel { Location = new Point(430, 144), Size = new Size(646, 520), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            right.Controls.Add(new Label { Text = "抽卡练习", AutoSize = true, Location = new Point(18, 13), Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Program.Accent });
            cardInfo.Location = new Point(500, 17); Program.Style(cardInfo); right.Controls.Add(cardInfo);
            right.Controls.Add(new Label { Text = "正面 · 问题 / 概念", AutoSize = true, Location = new Point(18, 49), ForeColor = Color.FromArgb(110, 99, 121) });
            front.Location = new Point(18, 72); front.Size = new Size(610, 118); front.Font = new Font("Microsoft YaHei UI", 13F); front.BackColor = Color.FromArgb(248, 245, 252); front.BorderStyle = BorderStyle.FixedSingle; right.Controls.Add(front);
            var reveal = Program.Button("显示背面", (s, e) => Reveal()); reveal.Location = new Point(18, 204); reveal.Width = 120; right.Controls.Add(reveal);
            right.Controls.Add(new Label { Text = "背面 · 答案 / 解释", AutoSize = true, Location = new Point(18, 247), ForeColor = Color.FromArgb(110, 99, 121) });
            back.Location = new Point(18, 270); back.Size = new Size(610, 118); back.Font = new Font("Microsoft YaHei UI", 11F); back.BackColor = Color.FromArgb(245, 249, 246); back.BorderStyle = BorderStyle.FixedSingle; right.Controls.Add(back);
            var random = Program.Button("随机抽卡", (s, e) => RandomCard()); random.Location = new Point(18, 410); random.Width = 120; right.Controls.Add(random);
            knowButton.Location = new Point(335, 466); knowButton.Width = 115; knowButton.BackColor = Color.FromArgb(229, 246, 234); knowButton.Click += (s, e) => Mark(true); right.Controls.Add(knowButton);
            unknownButton.Location = new Point(465, 466); unknownButton.Width = 115; unknownButton.BackColor = Color.FromArgb(255, 236, 236); unknownButton.Click += (s, e) => Mark(false); right.Controls.Add(unknownButton);
            var copy = Program.Button("复制卡片", (s, e) => CopyCurrent()); copy.Location = new Point(18, 466); right.Controls.Add(copy); Controls.Add(right);
            SetRevealed(false);
        }
        private void RefreshFilters()
        {
            string old = tagFilter.Text; tagFilter.Items.Clear(); tagFilter.Items.Add("全部分类"); foreach (string t in cards.SelectMany(c => Program.Tags(c.Tags)).Distinct().OrderBy(x => x)) tagFilter.Items.Add(t); tagFilter.SelectedItem = tagFilter.Items.Contains(old) ? old : "全部分类";
        }
        private void Filter()
        {
            if (tagFilter.SelectedIndex < 0) tagFilter.SelectedIndex = 0; if (stateFilter.SelectedIndex < 0) stateFilter.SelectedIndex = 0;
            string key = search.Text.Trim().ToLowerInvariant();
            visible = cards.Where(c => (tagFilter.Text == "全部分类" || Program.Tags(c.Tags).Contains(tagFilter.Text)) && (stateFilter.SelectedIndex == 0 || c.Known == (stateFilter.SelectedIndex == 2)) && (key.Length == 0 || (c.Front + " " + c.Back + " " + c.Tags).ToLowerInvariant().Contains(key))).ToList();
            list.Items.Clear(); foreach (var c in visible) list.Items.Add((c.Known ? "✓ " : "○ ") + Short(c.Front, 28) + "　[" + c.Tags + "]");
            stat.Text = "显示 " + visible.Count + " / 共 " + cards.Count + " 张 · 已会 " + cards.Count(c => c.Known) + " 张";
            if (visible.Count > 0) SelectCard(visible[0]); else SelectCard(null);
        }
        private string Short(string s, int n) { s = (s ?? "").Replace("\r", " ").Replace("\n", " "); return s.Length > n ? s.Substring(0, n) + "…" : s; }
        private void SelectCard(Card c) { current = c; front.Text = c == null ? "暂无卡片，请先新建或调整筛选条件。" : c.Front; back.Text = c == null ? "" : "点击“显示背面”查看答案"; cardInfo.Text = c == null ? "" : (c.Known ? "状态：已会" : "状态：待复习") + "　分类：" + c.Tags; SetRevealed(false); }
        private void SetRevealed(bool value) { revealed = value; if (!value && current != null) { back.Text = "点击“显示背面”查看答案"; back.ForeColor = Color.FromArgb(150, 157, 154); } else if (value) back.ForeColor = Color.FromArgb(42, 58, 47); knowButton.Enabled = value; unknownButton.Enabled = value; }
        private void Reveal() { if (current == null) return; SetRevealed(true); back.Text = current.Back; back.Focus(); }
        private void RandomCard()
        {
            if (visible.Count == 0) { MessageBox.Show("当前筛选范围内没有卡片。", Program.ToolName); return; }
            var rnd = new Random(); int i = rnd.Next(visible.Count); if (visible.Count > 1 && visible[i] == current) i = (i + 1 + rnd.Next(visible.Count - 1)) % visible.Count; list.SelectedIndex = i; SelectCard(visible[i]);
        }
        private void Mark(bool known)
        {
            if (current == null || !revealed) return; current.Known = known; SaveData(); cardInfo.Text = (known ? "状态：已会" : "状态：待复习") + "　分类：" + current.Tags;
            int i = visible.IndexOf(current); if (i >= 0) list.Items[i] = (known ? "✓ " : "○ ") + Short(current.Front, 28) + "　[" + current.Tags + "]";
            stat.Text = "显示 " + visible.Count + " / 共 " + cards.Count + " 张 · 已会 " + cards.Count(c => c.Known) + " 张";
        }
        private void EditSelected()
        {
            if (list.SelectedIndex < 0) { MessageBox.Show("请先选择一张卡片。", Program.ToolName); return; } var old = visible[list.SelectedIndex]; Edit(old.Clone());
        }
        private void Edit(Card c)
        {
            bool add = c == null; if (c == null) c = new Card();
            using (var f = new EditForm(c)) if (f.ShowDialog(this) == DialogResult.OK) { if (add) cards.Add(c); else { int i = cards.IndexOf(visible[list.SelectedIndex]); if (i >= 0) cards[i] = c; } SaveData(); RefreshFilters(); Filter(); }
        }
        private void DeleteSelected()
        {
            if (list.SelectedIndex < 0) { MessageBox.Show("请先选择一张卡片。", Program.ToolName); return; } var c = visible[list.SelectedIndex];
            if (MessageBox.Show("确定删除卡片“" + Short(c.Front, 30) + "”吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            cards.Remove(c); SaveData(); RefreshFilters(); Filter();
        }
        private void CopyCurrent() { if (current == null) { MessageBox.Show("当前没有可复制的卡片。", Program.ToolName); return; } Clipboard.SetText("【正面】\r\n" + current.Front + "\r\n\r\n【背面】\r\n" + current.Back + "\r\n\r\n【标签】" + current.Tags); }
        private string DataFile { get { return Path.Combine(Program.DataDir, "cards.csv"); } }
        private void SaveData() { var sb = new StringBuilder(); foreach (var c in cards) sb.AppendLine(string.Join(",", Program.Csv(c.Front), Program.Csv(c.Back), Program.Csv(c.Tags), c.Known ? "1" : "0")); File.WriteAllText(DataFile, sb.ToString(), new UTF8Encoding(true)); }
        private void LoadData() { if (!File.Exists(DataFile)) return; foreach (string line in Program.ReadRecords(DataFile)) { string[] p = Program.ParseCsv(line); if (p.Length >= 4) cards.Add(new Card { Front = p[0], Back = p[1], Tags = p[2], Known = p[3] == "1" }); } }
    }

    internal sealed class EditForm : Form
    {
        private readonly TextBox front = new TextBox { Multiline = true, Width = 430, Height = 105 };
        private readonly TextBox back = new TextBox { Multiline = true, Width = 430, Height = 130 };
        private readonly TextBox tags = new TextBox { Width = 430 };
        public EditForm(Card c)
        {
            Text = "知识卡片"; Width = 565; Height = 440; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White; Program.Style(this);
            front.Text = c.Front; back.Text = c.Back; tags.Text = c.Tags;
            Add("正面", front, 20); Add("背面", back, 152); Add("标签", tags, 310);
            var hint = new Label { Text = "多个分类用逗号分隔，如：英语, 高频词", AutoSize = true, Location = new Point(95, 354), ForeColor = Color.FromArgb(120, 110, 133) }; Controls.Add(hint);
            var ok = Program.Button("保存", (s, e) => Save(c)); ok.Location = new Point(295, 385); ok.DialogResult = DialogResult.OK; Controls.Add(ok);
            var cancel = Program.Button("取消", (s, e) => { }); cancel.Location = new Point(400, 385); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        }
        private void Add(string label, Control c, int y) { var l = Program.Label(label); l.Location = new Point(25, y + 5); Controls.Add(l); c.Location = new Point(95, y); Program.Style(c); Controls.Add(c); }
        private void Save(Card c) { if (string.IsNullOrWhiteSpace(front.Text) || string.IsNullOrWhiteSpace(back.Text)) { MessageBox.Show("请填写卡片正面和背面。", Program.ToolName); DialogResult = DialogResult.None; return; } c.Front = front.Text.Trim(); c.Back = back.Text.Trim(); c.Tags = tags.Text.Trim(); }
    }
}
