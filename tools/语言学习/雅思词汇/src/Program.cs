using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace VocabularyTool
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
            MessageBox.Show("操作未完成：\r\n" + (ex == null ? "未知错误" : ex.Message), VocabularyData.ToolName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class WordItem
    {
        public string Word;
        public string Phonetic;
        public string Meaning;
        public string Group;
        public bool Imported;
    }

    internal sealed class MainForm : Form
    {
        private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", VocabularyData.ToolName);
        private readonly List<WordItem> builtIn = VocabularyData.Items();
        private readonly SortedDictionary<string, WordItem> imported = new SortedDictionary<string, WordItem>(StringComparer.OrdinalIgnoreCase);
        private readonly SortedDictionary<string, string> states = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> hidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly ListView list = new ListView();
        private readonly TextBox search = new TextBox();
        private readonly ComboBox group = new ComboBox();
        private readonly ComboBox status = new ComboBox();
        private readonly TextBox detail = new TextBox();
        private readonly Label stats = new Label();
        private WordItem selected;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = VocabularyData.ToolName + " · GeekHub";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1180, 780);
            MinimumSize = new Size(920, 640);
 BackColor = Color.FromArgb(246, 248, 251);
            LoadLocalData();
            BuildUi();
            RefreshGroups();
            Shown += (s, e) => RefreshList();
        }

        private void BuildUi()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Color.FromArgb(25, 43, 72), Padding = new Padding(20, 11, 20, 10) };
            var title = new Label { Text = VocabularyData.ToolName, AutoSize = true, Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Color.White, Location = new Point(20, 9) };
            var subtitle = new Label { Text = "核心高频词子集 · 可导入完整词库 · 生词与掌握状态自动保存在本机", AutoSize = true, ForeColor = Color.FromArgb(194, 213, 235), Location = new Point(21, 46) };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            var tools = new Panel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 12, 16, 8) };
            search.SetBounds(16, 14, 330, 27);
            search.Text = "搜索单词、音标或释义…";
            search.ForeColor = Color.Gray;
            search.TextChanged += (s, e) => RefreshList();
            search.GotFocus += (s, e) => { if (search.Text == "搜索单词、音标或释义…") { search.Clear(); search.ForeColor = SystemColors.WindowText; } };
            search.LostFocus += (s, e) => { if (search.Text.Length == 0) { search.Text = "搜索单词、音标或释义…"; search.ForeColor = Color.Gray; } };

            group.DropDownStyle = ComboBoxStyle.DropDownList;
            group.SetBounds(358, 14, 160, 27);
            group.SelectedIndexChanged += (s, e) => RefreshList();
            status.DropDownStyle = ComboBoxStyle.DropDownList;
            status.SetBounds(530, 14, 130, 27);
            status.Items.AddRange(new object[] { "全部状态", "生词", "已掌握", "未标记" });
            status.SelectedIndex = 0;
            status.SelectedIndexChanged += (s, e) => RefreshList();

            var clear = ActionButton("清空搜索", 672, 14, 92);
            clear.Click += (s, e) => { search.Clear(); search.Focus(); };
            var import = ActionButton("导入词库", 776, 14, 98);
            import.Click += ImportWords;
            var restore = ActionButton("恢复内置", 886, 14, 92);
            restore.Click += (s, e) => RestoreBuiltIn();
            tools.Controls.AddRange(new Control[] { search, group, status, clear, import, restore });

            var body = new SafeSplitContainer { Dock = DockStyle.Fill, Panel1MinSize = 480, Panel2MinSize = 330, BackColor = Color.FromArgb(226, 232, 240) };
            SplitterSafety.Set(body, 740);
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.GridLines = false;
            list.Columns.Add("单词", 140);
            list.Columns.Add("音标", 180);
            list.Columns.Add("释义", 320);
            list.Columns.Add("状态", 90);
            LayoutSafety.FillLastColumn(list);
            list.SelectedIndexChanged += (s, e) => ShowSelected();
            list.DoubleClick += (s, e) => Copy(selected == null ? "" : selected.Word, "单词已复制");
            body.Panel1.Controls.Add(list);

            var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            detail.Dock = DockStyle.Top;
            detail.Height = 545;
            detail.Multiline = true;
            detail.ReadOnly = true;
            detail.ScrollBars = ScrollBars.Vertical;
            detail.BorderStyle = BorderStyle.None;
            detail.Font = new Font("Microsoft YaHei UI", 10F);
            detail.Padding = new Padding(14);
            var actions = new Panel { Dock = DockStyle.Bottom, Height = 130, Padding = new Padding(12) };
            var unknown = ActionButton("标为生词", 12, 8, 104);
            unknown.Click += (s, e) => SetStatus("生词");
            var mastered = ActionButton("标为已掌握", 124, 8, 112);
            mastered.Click += (s, e) => SetStatus("已掌握");
            var unmark = ActionButton("清除标记", 244, 8, 104);
            unmark.Click += (s, e) => SetStatus("");
            var copy = ActionButton("复制详情", 12, 46, 104);
            copy.Click += (s, e) => Copy(DetailText(selected), "词条详情已复制");
            var delete = ActionButton("删除词条", 124, 46, 112);
            delete.Click += (s, e) => DeleteSelected();
            var hint = new Label { Text = "双击单词可快速复制；删除与恢复操作均需确认。", AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Location = new Point(13, 91) };
            actions.Controls.AddRange(new Control[] { unknown, mastered, unmark, copy, delete, hint });
            right.Controls.Add(actions);
            right.Controls.Add(detail);
            body.Panel2.Controls.Add(right);

            stats.Dock = DockStyle.Bottom;
            stats.Height = 28;
            stats.TextAlign = ContentAlignment.MiddleLeft;
            stats.Padding = new Padding(18, 0, 0, 0);
            stats.BackColor = Color.White;
            stats.ForeColor = Color.FromArgb(71, 85, 105);
            Controls.Add(body);
            Controls.Add(tools);
            Controls.Add(header);
            Controls.Add(stats);
        }

        private Button ActionButton(string text, int x, int y, int width)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(225, 234, 245), ForeColor = Color.FromArgb(30, 64, 110), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private string StateOf(string word)
        {
            string value;
            return states.TryGetValue(word, out value) ? value : "";
        }

        private List<WordItem> AllVisibleWords()
        {
            SortedDictionary<string, WordItem> map = new SortedDictionary<string, WordItem>(StringComparer.OrdinalIgnoreCase);
            foreach (WordItem w in builtIn)
            {
                if (!hidden.Contains(w.Word)) map[w.Word] = new WordItem { Word = w.Word, Phonetic = w.Phonetic, Meaning = w.Meaning, Group = w.Group, Imported = false };
            }
            foreach (KeyValuePair<string, WordItem> pair in imported)
            {
                WordItem w = pair.Value;
                if (hidden.Contains(w.Word)) continue;
                WordItem clone = new WordItem { Word = w.Word, Phonetic = w.Phonetic, Meaning = w.Meaning, Group = w.Group, Imported = true };
                if (!String.IsNullOrEmpty(w.Group) && w.Group != "导入") clone.Group = w.Group;
                else
                {
                    foreach (WordItem b in builtIn) if (String.Equals(b.Word, w.Word, StringComparison.OrdinalIgnoreCase)) { clone.Group = b.Group; break; }
                }
                map[w.Word] = clone;
            }
            List<WordItem> result = new List<WordItem>();
            foreach (WordItem w in map.Values) result.Add(w);
            return result;
        }

        private void RefreshGroups()
        {
            string old = group.SelectedIndex > 0 ? group.Text : "全部分组";
            group.Items.Clear();
            group.Items.Add("全部分组");
            List<string> names = new List<string>();
            foreach (WordItem w in AllVisibleWords()) if (!names.Contains(w.Group)) names.Add(w.Group);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string n in names) if (n.Length > 0) group.Items.Add(n);
            int index = group.Items.IndexOf(old);
            group.SelectedIndex = index >= 0 ? index : 0;
        }

        private void RefreshList()
        {
            if (group.Items.Count == 0) return;
            string keyword = search.Text.Trim();
            if (keyword == "搜索单词、音标或释义…") keyword = "";
            string currentGroup = group.SelectedIndex <= 0 ? "全部分组" : group.Text;
            string currentState = status.SelectedIndex <= 0 ? "全部状态" : status.Text;
            List<WordItem> all = AllVisibleWords();
            List<WordItem> result = all.FindAll(delegate(WordItem w)
            {
                bool okGroup = currentGroup == "全部分组" || w.Group == currentGroup;
                bool okSearch = keyword.Length == 0 || w.Word.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    w.Phonetic.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 || w.Meaning.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
                string st = StateOf(w.Word);
                bool okState = currentState == "全部状态" || (currentState == "未标记" ? st.Length == 0 : st == currentState);
                return okGroup && okSearch && okState;
            });
            list.BeginUpdate();
            list.Items.Clear();
            foreach (WordItem w in result)
            {
                string st = StateOf(w.Word);
                ListViewItem row = new ListViewItem(w.Word);
                row.SubItems.Add(w.Phonetic);
                row.SubItems.Add(w.Meaning);
                row.SubItems.Add(st.Length == 0 ? "未标记" : st);
                if (st == "已掌握") row.ForeColor = Color.FromArgb(22, 101, 52);
                else if (st == "生词") row.ForeColor = Color.FromArgb(185, 28, 28);
                row.Tag = w;
                list.Items.Add(row);
            }
            list.EndUpdate();
            int masteredCount = 0, unknownCount = 0;
            foreach (WordItem w in all) { string st = StateOf(w.Word); if (st == "已掌握") masteredCount++; else if (st == "生词") unknownCount++; }
            stats.Text = "内置 " + builtIn.Count + " 词 · 导入 " + imported.Count + " 词 · 显示 " + result.Count + " 词　|　已掌握 " + masteredCount + " · 生词 " + unknownCount;
            if (list.Items.Count > 0) list.Items[0].Selected = true;
            else { selected = null; detail.Text = "没有匹配的词条。\r\n\r\n可调整搜索词、分组或学习状态筛选。"; }
        }

        private void ShowSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            selected = list.SelectedItems[0].Tag as WordItem;
            detail.Text = DetailText(selected);
        }

        private string DetailText(WordItem w)
        {
            if (w == null) return "请选择一个词条。";
            string st = StateOf(w.Word);
            return "【" + w.Word + "】\r\n" + w.Phonetic + "\r\n\r\n释义\r\n" + w.Meaning +
                "\r\n\r\n分组：" + w.Group + "\r\n来源：" + (w.Imported ? "导入词库" : "内置核心词") +
                "\r\n状态：" + (st.Length == 0 ? "未标记" : st);
        }

        private void SetStatus(string value)
        {
            if (selected == null) { MessageBox.Show("请先选择一个词条。", VocabularyData.ToolName); return; }
            if (value.Length == 0) states.Remove(selected.Word); else states[selected.Word] = value;
            SaveStates();
            RefreshList();
            SelectWord(selected.Word);
        }

        private void SelectWord(string word)
        {
            foreach (ListViewItem row in list.Items)
            {
                WordItem w = row.Tag as WordItem;
                if (w != null && String.Equals(w.Word, word, StringComparison.OrdinalIgnoreCase)) { row.Selected = true; row.EnsureVisible(); break; }
            }
        }

        private void DeleteSelected()
        {
            if (selected == null) { MessageBox.Show("请先选择一个词条。", VocabularyData.ToolName); return; }
            if (MessageBox.Show("确定删除词条 “" + selected.Word + "” 吗？\r\n内置词会被隐藏，导入词会从本地词库移除。", VocabularyData.ToolName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            string word = selected.Word;
            imported.Remove(word);
            hidden.Add(word);
            states.Remove(word);
            SaveImported();
            SaveHidden();
            SaveStates();
            RefreshGroups();
            RefreshList();
        }

        private void RestoreBuiltIn()
        {
            if (MessageBox.Show("确定恢复内置核心词库吗？\r\n这将清除导入词条、删除记录和全部学习标记，且无法撤销。", VocabularyData.ToolName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            imported.Clear();
            hidden.Clear();
            states.Clear();
            try
            {
                foreach (string file in new string[] { "imported.csv", "hidden.csv", "state.csv" })
                {
                    string p = Path.Combine(dataDir, file);
                    if (File.Exists(p)) File.Delete(p);
                }
            }
            catch (Exception ex) { MessageBox.Show("清理本地数据失败：" + ex.Message, VocabularyData.ToolName, MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
            RefreshGroups();
            RefreshList();
        }

        private void ImportWords(object sender, EventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "词库文件 (*.csv;*.txt)|*.csv;*.txt|所有文件 (*.*)|*.*";
            dialog.Title = "导入完整词库";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                string text = ReadAutoEncoded(dialog.FileName);
                List<string[]> valid = new List<string[]>();
                int invalid = 0;
                bool first = true;
                foreach (string rawLine in text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string line = rawLine.Trim('\uFEFF');
                    if (line.Trim().Length == 0) continue;
                    List<string> fields = ParseRecord(line);
                    if (first)
                    {
                        first = false;
                        if (fields.Count >= 3 && (fields[0].Trim().ToLowerInvariant() == "word" || fields[0].Trim() == "单词")) continue;
                    }
                    if (fields.Count < 3 || fields[0].Trim().Length == 0 || fields[2].Trim().Length == 0) { invalid++; continue; }
                    string word = fields[0].Trim();
                    string meaning = fields.Count == 3 ? fields[2].Trim() : String.Join(",", fields.GetRange(2, fields.Count - 2).ToArray()).Trim();
                    valid.Add(new string[] { word, fields[1].Trim(), meaning });
                }
                if (valid.Count == 0) { MessageBox.Show("没有找到有效词条。\r\n每行格式：word,phonetic,meaning 或 word<Tab>phonetic<Tab>meaning", VocabularyData.ToolName); return; }
                foreach (string[] rec in valid)
                {
                    string groupName = "导入";
                    foreach (WordItem b in builtIn) if (String.Equals(b.Word, rec[0], StringComparison.OrdinalIgnoreCase)) { groupName = b.Group; break; }
                    imported[rec[0]] = new WordItem { Word = rec[0], Phonetic = rec[1], Meaning = rec[2], Group = groupName, Imported = true };
                    hidden.Remove(rec[0]);
                }
                SaveImported();
                RefreshGroups();
                RefreshList();
                string note = invalid > 0 ? "\r\n跳过无效行：" + invalid : "";
                MessageBox.Show("导入完成：有效 " + valid.Count + " 条。\r\n重复单词已按单词更新，学习标记会保留。" + note, VocabularyData.ToolName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, VocabularyData.ToolName, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private static string ReadAutoEncoded(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return new UTF8Encoding(false, true).GetString(bytes, 3, bytes.Length - 3);
            try { return new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException) { return Encoding.GetEncoding(936).GetString(bytes); }
        }

        private static List<string> ParseRecord(string line)
        {
            if (line.IndexOf('\t') >= 0) return new List<string>(line.Split(new char[] { '\t' }, StringSplitOptions.None));
            List<string> fields = new List<string>();
            StringBuilder field = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (c == ',' && !quoted) { fields.Add(field.ToString()); field.Length = 0; }
                else field.Append(c);
            }
            fields.Add(field.ToString());
            return fields;
        }

        private void LoadLocalData()
        {
            try
            {
                Directory.CreateDirectory(dataDir);
                if (File.Exists(Path.Combine(dataDir, "imported.csv")))
                    foreach (string[] r in ReadCsv(Path.Combine(dataDir, "imported.csv")))
                        if (r.Length >= 3) imported[r[0]] = new WordItem { Word = r[0], Phonetic = r[1], Meaning = r[2], Group = r.Length > 3 ? r[3] : "导入", Imported = true };
                if (File.Exists(Path.Combine(dataDir, "state.csv")))
                    foreach (string[] r in ReadCsv(Path.Combine(dataDir, "state.csv")))
                        if (r.Length >= 2 && (r[1] == "生词" || r[1] == "已掌握")) states[r[0]] = r[1];
                if (File.Exists(Path.Combine(dataDir, "hidden.csv")))
                    foreach (string[] r in ReadCsv(Path.Combine(dataDir, "hidden.csv"))) if (r.Length > 0 && r[0].Length > 0) hidden.Add(r[0]);
            }
            catch (Exception ex) { MessageBox.Show("本地学习数据读取失败：" + ex.Message, VocabularyData.ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private static List<string[]> ReadCsv(string path)
        {
            List<string[]> rows = new List<string[]>();
            bool firstRecord = true;
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                if (line.Trim().Length == 0) continue;
                List<string> fields = ParseRecord(line);
                if (firstRecord && fields.Count > 0 && fields[0].Trim().ToLowerInvariant() == "word") { firstRecord = false; continue; }
                firstRecord = false;
                if (fields.Count > 0 && fields[0].Length > 0) rows.Add(fields.ToArray());
            }
            return rows;
        }

        private void SaveImported()
        {
            StringBuilder sb = new StringBuilder("word,phonetic,meaning,group\r\n");
            foreach (WordItem w in imported.Values) sb.Append(Escape(w.Word)).Append(',').Append(Escape(w.Phonetic)).Append(',').Append(Escape(w.Meaning)).Append(',').Append(Escape(w.Group)).Append("\r\n");
            File.WriteAllText(Path.Combine(dataDir, "imported.csv"), sb.ToString(), new UTF8Encoding(false));
        }

        private void SaveStates()
        {
            StringBuilder sb = new StringBuilder("word,status\r\n");
            foreach (KeyValuePair<string, string> p in states) sb.Append(Escape(p.Key)).Append(',').Append(p.Value).Append("\r\n");
            File.WriteAllText(Path.Combine(dataDir, "state.csv"), sb.ToString(), new UTF8Encoding(false));
        }

        private void SaveHidden()
        {
            StringBuilder sb = new StringBuilder("word\r\n");
            foreach (string w in hidden) sb.Append(Escape(w)).Append("\r\n");
            File.WriteAllText(Path.Combine(dataDir, "hidden.csv"), sb.ToString(), new UTF8Encoding(false));
        }

        private static string Escape(string value)
        {
            if (value == null) return "";
            if (value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\r') >= 0 || value.IndexOf('\n') >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        private void Copy(string text, string message)
        {
            if (String.IsNullOrWhiteSpace(text)) { MessageBox.Show("请先选择一个词条。", VocabularyData.ToolName); return; }
            try { Clipboard.SetText(text); stats.Text = message; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, VocabularyData.ToolName); }
        }
    }
}
