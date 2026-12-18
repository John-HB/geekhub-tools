using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SensitiveCheck
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    // Trie 词库匹配
    internal class Trie
    {
        class Node { public Dictionary<char, Node> Next = new Dictionary<char, Node>(); public bool End; }
        readonly Node _root = new Node();
        public int Count { get; private set; }

        public void Add(string word)
        {
            word = word.Trim().ToLowerInvariant();
            if (word.Length == 0) return;
            var node = _root;
            foreach (char c in word)
            {
                if (!node.Next.ContainsKey(c)) node.Next[c] = new Node();
                node = node.Next[c];
            }
            if (!node.End) { node.End = true; Count++; }
        }

        public void Clear() { _root.Next.Clear(); _root.End = false; Count = 0; }

        // 返回 (词, 位置) 列表
        public List<Tuple<string, int>> Scan(string text, bool ignoreCase)
        {
            var results = new List<Tuple<string, int>>();
            string t = ignoreCase ? text.ToLowerInvariant() : text;
            for (int i = 0; i < t.Length; i++)
            {
                var node = _root;
                int j = i;
                string last = null;
                int lastEnd = -1;
                while (j < t.Length && node.Next.ContainsKey(t[j]))
                {
                    node = node.Next[t[j]];
                    j++;
                    if (node.End) { last = t.Substring(i, j - i); lastEnd = j; }
                }
                if (last != null)
                {
                    results.Add(Tuple.Create(ignoreCase ? last : text.Substring(i, lastEnd - i), i));
                }
            }
            return results;
        }
    }

    internal class MainForm : Form
    {
        readonly string _wordFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "敏感词检查", "words.txt");
        TextBox _txtText, _txtWords;
        RichTextBox _rtf;
        ListView _lv;
        CheckBox _chkIgnoreCase;
        Trie _trie = new Trie();

        static readonly string[] BuiltinWords = { "示例词一", "示例词二", "测试敏感词", "禁用词", "违禁", "敏感内容", "内部资料", "机密", "样品词汇", "占位词", "演示词库", "待删除", "临时词", "草稿词", "占位内容", "测试词库", "示例条目", "示范词", "假词库", "默认词" };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "敏感词检查";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1000, 640);

            var left = new Panel { Dock = DockStyle.Left, Width = 270, Padding = new Padding(8) };
            var lblWords = new Label { Dock = DockStyle.Top, Height = 22, Text = "敏感词库（一行一词）：" };
            _txtWords = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 9.5F) };
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 66, FlowDirection = FlowDirection.LeftToRight };
            _chkIgnoreCase = new CheckBox { Text = "忽略大小写", AutoSize = true, Checked = true, Padding = new Padding(2, 6, 0, 0), Width = 120 };
            var btnImport = new Button { Text = "导入词库", Width = 70, Height = 26 };
            var btnExport = new Button { Text = "导出词库", Width = 70, Height = 26 };
            var btnReload = new Button { Text = "重建词库", Width = 70, Height = 26 };
            bottom.Controls.AddRange(new Control[] { _chkIgnoreCase, btnImport, btnExport, btnReload });
            left.Controls.Add(_txtWords);
            left.Controls.Add(lblWords);
            left.Controls.Add(bottom);
            bottom.BringToFront();

            var split = new SplitContainer { Dock = DockStyle.Fill };
            _txtText = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 10F), Text = "这里输入待检查的正文。\r\n本段包含示例词一与测试敏感词，用于演示高亮效果。" };
            var btnScan = new Button { Text = "开始检查", Dock = DockStyle.Top, Height = 36, BackColor = Color.FromArgb(220, 80, 60), ForeColor = Color.White, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            _rtf = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White, Font = new Font("Consolas", 10F) };
            var lblMid = new Label { Dock = DockStyle.Top, Height = 22, Text = "检查结果高亮：", ForeColor = Color.Gray };
            split.Panel1.Controls.Add(_txtText);
            split.Panel1.Controls.Add(btnScan);
            split.Panel1.Controls.Add(lblMid);
            btnScan.BringToFront();
            lblMid.BringToFront();
            _lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
            _lv.Columns.Add("敏感词", 120);
            _lv.Columns.Add("次数", 60);
            _lv.Columns.Add("首次位置", 80);
            var btnReport = new Button { Text = "导出检查报告", Dock = DockStyle.Top, Height = 30 };
            split.Panel2.Controls.Add(_lv);
            split.Panel2.Controls.Add(btnReport);
            btnReport.BringToFront();

            Controls.Add(split);
            Controls.Add(left);

            btnScan.Click += (s, e) => Scan();
            btnImport.Click += (s, e) => Import();
            btnExport.Click += (s, e) => ExportWords();
            btnReload.Click += (s, e) => { SaveWords(); BuildTrie(); MessageBox.Show("词库已保存并重建：" + _trie.Count + " 个词", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information); };
            btnReport.Click += (s, e) => Report();
            _lv.DoubleClick += (s, e) => { if (_lv.SelectedItems.Count > 0) { Clipboard.SetText(_lv.SelectedItems[0].Text); MessageBox.Show("已复制", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); } };

            LoadWords();
            BuildTrie();
        }

        void LoadWords()
        {
            try
            {
                if (File.Exists(_wordFile)) { _txtWords.Text = File.ReadAllText(_wordFile, new UTF8Encoding(false)); return; }
            }
            catch { }
            _txtWords.Text = string.Join("\r\n", BuiltinWords);
        }

        void SaveWords()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_wordFile));
                File.WriteAllText(_wordFile, _txtWords.Text, new UTF8Encoding(false));
            }
            catch (Exception ex) { MessageBox.Show("保存词库失败：" + ex.Message, "错误"); }
        }

        void BuildTrie()
        {
            _trie.Clear();
            foreach (var line in _txtWords.Lines)
                if (!string.IsNullOrWhiteSpace(line)) _trie.Add(line);
        }

        void Import()
        {
            using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt|全部|*.*" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var bytes = File.ReadAllBytes(dlg.FileName);
                    try { _txtWords.Text = new UTF8Encoding(false, true).GetString(bytes); }
                    catch { _txtWords.Text = Encoding.GetEncoding("GB18030").GetString(bytes); }
                    BuildTrie();
                }
                catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "错误"); }
            }
        }

        void ExportWords()
        {
            using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "敏感词库.txt" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try { File.WriteAllText(dlg.FileName, _txtWords.Text, new UTF8Encoding(false)); MessageBox.Show("已导出", "完成"); }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
            }
        }

        List<Tuple<string, int>> _hits = new List<Tuple<string, int>>();

        void Scan()
        {
            BuildTrie();
            if (_trie.Count == 0) { MessageBox.Show("词库为空，请先添加敏感词。", "提示"); return; }
            _hits = _trie.Scan(_txtText.Text, _chkIgnoreCase.Checked);

            // 高亮（按命中位置直接着色）
            _rtf.Clear();
            _rtf.Text = _txtText.Text;
            foreach (var hit in _hits.OrderBy(h => h.Item2))
            {
                _rtf.Select(hit.Item2, hit.Item1.Length);
                _rtf.SelectionBackColor = Color.FromArgb(255, 160, 150);
            }
            _rtf.SelectionStart = 0;

            // 统计
            _lv.Items.Clear();
            foreach (var g in _hits.GroupBy(h => h.Item1).OrderByDescending(g => g.Count()))
            {
                var item = new ListViewItem(g.Key);
                item.SubItems.Add(g.Count().ToString());
                item.SubItems.Add(g.First().Item2.ToString());
                _lv.Items.Add(item);
            }
            if (_hits.Count == 0)
            {
                var item = new ListViewItem("（未发现命中）");
                item.ForeColor = Color.SeaGreen;
                _lv.Items.Add(item);
            }
        }

        void Report()
        {
            if (_hits.Count == 0) { MessageBox.Show("请先执行检查。", "提示"); return; }
            using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "敏感词检查报告.txt" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("敏感词检查报告");
                    sb.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    sb.AppendLine("词库规模：" + _trie.Count + "  命中总数：" + _hits.Count);
                    sb.AppendLine();
                    foreach (var g in _hits.GroupBy(h => h.Item1).OrderByDescending(g => g.Count()))
                    {
                        sb.AppendLine("【" + g.Key + "】命中 " + g.Count() + " 次，位置：" + string.Join(", ", g.Select(h => h.Item2).Take(20)));
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(false));
                    MessageBox.Show("已导出：" + dlg.FileName, "完成");
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
            }
        }
    }
}
