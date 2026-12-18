using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace SnippetLibrary
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine + (ex == null ? "未知错误" : ex.Message),
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public class Snippet
    {
        public string Title = "";
        public string Lang = "";
        public string Code = "";
    }

    public class MainForm : Form
    {
        private readonly List<Snippet> _snippets = new List<Snippet>();
        private ListBox lb;
        private TextBox txtSearch, txtTitle, txtCode;
        private ComboBox cmbLang, cmbLangFilter;
        private Label lblStatus;
        private int _editingIndex = -1;
        private bool _refreshing;

        private static readonly string[] LangPresets = new string[]
        {
            "C#", "C/C++", "Java", "Python", "JavaScript", "TypeScript", "Go", "Rust",
            "SQL", "Shell", "HTML", "CSS", "JSON", "YAML", "Markdown", "其他"
        };

        private static string DataDir
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "代码片段库");
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                return p;
            }
        }

        private static string DataFile
        {
            get { return Path.Combine(DataDir, "snippets.txt"); }
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "代码片段库";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterScreen;

            var lblSearch = new Label();
            lblSearch.Text = "搜索：";
            lblSearch.SetBounds(14, 20, 46, 24);
            lblSearch.Parent = this;
            txtSearch = new TextBox();
            txtSearch.SetBounds(60, 16, 240, 26);
            txtSearch.Parent = this;
            txtSearch.TextChanged += (s, e) => RefreshList();

            var lblFilter = new Label();
            lblFilter.Text = "语言：";
            lblFilter.SetBounds(320, 20, 46, 24);
            lblFilter.Parent = this;
            cmbLangFilter = new ComboBox();
            cmbLangFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLangFilter.SetBounds(366, 16, 150, 26);
            cmbLangFilter.Parent = this;
            cmbLangFilter.Items.Add("全部语言");
            foreach (string l in LangPresets) cmbLangFilter.Items.Add(l);
            cmbLangFilter.SelectedIndex = 0;
            cmbLangFilter.SelectedIndexChanged += (s, e) => RefreshList();

            // 左侧列表
            lb = new ListBox();
            lb.SetBounds(14, 50, 260, 480);
            lb.HorizontalScrollbar = true;
            lb.Parent = this;
            lb.SelectedIndexChanged += OnSelect;
            lb.DoubleClick += (s, e) => CopySelected();

            // 右侧编辑区
            var grpEdit = new GroupBox();
            grpEdit.Text = "片段编辑";
            grpEdit.SetBounds(286, 50, 580, 480);
            grpEdit.Parent = this;

            var lblTitle = new Label();
            lblTitle.Text = "标题：";
            lblTitle.SetBounds(16, 30, 46, 24);
            lblTitle.Parent = grpEdit;
            txtTitle = new TextBox();
            txtTitle.SetBounds(62, 26, 280, 26);
            txtTitle.Parent = grpEdit;

            var lblLang = new Label();
            lblLang.Text = "语言：";
            lblLang.SetBounds(360, 30, 46, 24);
            lblLang.Parent = grpEdit;
            cmbLang = new ComboBox();
            cmbLang.DropDownStyle = ComboBoxStyle.DropDown;
            foreach (string l in LangPresets) cmbLang.Items.Add(l);
            cmbLang.SetBounds(406, 26, 150, 26);
            cmbLang.Parent = grpEdit;

            var lblCode = new Label();
            lblCode.Text = "代码：";
            lblCode.SetBounds(16, 62, 46, 24);
            lblCode.Parent = grpEdit;
            txtCode = new TextBox();
            txtCode.Multiline = true;
            txtCode.AcceptsTab = true;
            txtCode.ScrollBars = ScrollBars.Both;
            txtCode.WordWrap = false;
            txtCode.Font = new Font("Consolas", 9.5F);
            txtCode.SetBounds(16, 86, 540, 300);
            txtCode.Parent = grpEdit;

            var btnSave = new Button();
            btnSave.Text = "保存片段";
            btnSave.SetBounds(16, 396, 100, 32);
            btnSave.Parent = grpEdit;
            btnSave.Click += OnSave;

            var btnNew = new Button();
            btnNew.Text = "新建";
            btnNew.SetBounds(126, 396, 80, 32);
            btnNew.Parent = grpEdit;
            btnNew.Click += (s, e) => ClearEditor();

            var btnDelete = new Button();
            btnDelete.Text = "删除";
            btnDelete.BackColor = Color.FromArgb(250, 220, 220);
            btnDelete.SetBounds(216, 396, 80, 32);
            btnDelete.Parent = grpEdit;
            btnDelete.Click += OnDelete;

            var btnCopy = new Button();
            btnCopy.Text = "复制代码";
            btnCopy.SetBounds(306, 396, 100, 32);
            btnCopy.Parent = grpEdit;
            btnCopy.Click += (s, e) => CopySelected();

            var btnExport = new Button();
            btnExport.Text = "导出 txt";
            btnExport.SetBounds(416, 396, 84, 32);
            btnExport.Parent = grpEdit;
            btnExport.Click += OnExport;

            var btnImport = new Button();
            btnImport.Text = "导入 txt";
            btnImport.SetBounds(508, 396, 84, 32);
            btnImport.Parent = grpEdit;
            btnImport.Click += OnImport;

            lblStatus = new Label();
            lblStatus.SetBounds(14, 540, 850, 60);
            lblStatus.ForeColor = Color.DimGray;
            lblStatus.Text = "";
            lblStatus.Parent = this;

            Load += (s, e) => { LoadFile(); RefreshList(); };
        }

        // ---------- 持久化（自定义分隔格式） ----------
        private void LoadFile()
        {
            _snippets.Clear();
            if (!File.Exists(DataFile)) return;
            string[] lines;
            try { lines = File.ReadAllLines(DataFile, Encoding.UTF8); }
            catch { return; }
            int i = 0;
            while (i < lines.Length)
            {
                if (lines[i] != "<<<SNIPPET>>>") { i++; continue; }
                i++;
                if (i >= lines.Length) break;
                string[] head = lines[i].Split('\t');
                var sn = new Snippet();
                sn.Title = head.Length > 0 ? head[0] : "";
                sn.Lang = head.Length > 1 ? head[1] : "";
                i++;
                var code = new StringBuilder();
                bool first = true;
                while (i < lines.Length && lines[i] != "<<<END>>>")
                {
                    if (!first) code.Append('\n');
                    code.Append(lines[i]);
                    first = false;
                    i++;
                }
                sn.Code = code.ToString();
                _snippets.Add(sn);
                i++;
            }
        }

        private void SaveFile()
        {
            var sb = new StringBuilder();
            foreach (Snippet sn in _snippets)
            {
                sb.Append("<<<SNIPPET>>>\n");
                sb.Append((sn.Title ?? "").Replace('\t', ' ')).Append('\t').Append((sn.Lang ?? "").Replace('\t', ' ')).Append('\n');
                sb.Append(sn.Code ?? "").Append('\n');
                sb.Append("<<<END>>>\n");
            }
            File.WriteAllText(DataFile, sb.ToString(), Encoding.UTF8);
        }

        private List<Snippet> Filtered()
        {
            string kw = txtSearch.Text.Trim().ToLowerInvariant();
            string lang = cmbLangFilter.SelectedIndex > 0 ? cmbLangFilter.SelectedItem.ToString() : null;
            var result = new List<Snippet>();
            foreach (Snippet sn in _snippets)
            {
                if (lang != null && sn.Lang != lang) continue;
                if (kw.Length > 0)
                {
                    bool hit = (sn.Title != null && sn.Title.ToLowerInvariant().Contains(kw))
                            || (sn.Lang != null && sn.Lang.ToLowerInvariant().Contains(kw))
                            || (sn.Code != null && sn.Code.ToLowerInvariant().Contains(kw));
                    if (!hit) continue;
                }
                result.Add(sn);
            }
            return result;
        }

        private static string Display(Snippet sn)
        {
            string t = sn.Title == null || sn.Title.Length == 0 ? "(无标题)" : sn.Title;
            return t + (sn.Lang != null && sn.Lang.Length > 0 ? "  [" + sn.Lang + "]" : "");
        }

        private void RefreshList()
        {
            _refreshing = true;
            List<Snippet> list = Filtered();
            lb.BeginUpdate();
            lb.Items.Clear();
            foreach (Snippet sn in list) lb.Items.Add(sn);
            lb.EndUpdate();
            _refreshing = false;
            lblStatus.Text = "共 " + _snippets.Count + " 个片段，当前显示 " + list.Count + " 个（双击列表项复制代码）";
        }

        private void OnSelect(object sender, EventArgs e)
        {
            if (_refreshing) return;
            if (lb.SelectedIndex < 0) return;
            Snippet sn = lb.SelectedItem as Snippet;
            if (sn == null) return;
            txtTitle.Text = sn.Title;
            cmbLang.Text = sn.Lang;
            txtCode.Text = sn.Code;
            _editingIndex = _snippets.IndexOf(sn);
        }

        private void ClearEditor()
        {
            _editingIndex = -1;
            txtTitle.Text = "";
            cmbLang.Text = "";
            txtCode.Text = "";
            txtTitle.Focus();
        }

        private void OnSave(object sender, EventArgs e)
        {
            string title = txtTitle.Text.Trim();
            if (title.Length == 0)
            {
                MessageBox.Show("请填写片段标题", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Snippet sn;
            if (_editingIndex >= 0 && _editingIndex < _snippets.Count)
            {
                sn = _snippets[_editingIndex];
            }
            else
            {
                sn = new Snippet();
                _snippets.Add(sn);
                _editingIndex = _snippets.Count - 1;
            }
            sn.Title = title;
            sn.Lang = cmbLang.Text.Trim();
            sn.Code = txtCode.Text;
            try
            {
                SaveFile();
                RefreshList();
                lblStatus.Text = "已保存：" + title + "（共 " + _snippets.Count + " 个片段）";
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDelete(object sender, EventArgs e)
        {
            if (_editingIndex < 0 || _editingIndex >= _snippets.Count)
            {
                MessageBox.Show("请先在左侧列表选中要删除的片段", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Snippet sn = _snippets[_editingIndex];
            DialogResult dr = MessageBox.Show("确定删除片段「" + sn.Title + "」吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            _snippets.RemoveAt(_editingIndex);
            ClearEditor();
            SaveFile();
            RefreshList();
        }

        private void CopySelected()
        {
            Snippet sn = null;
            if (lb.SelectedIndex >= 0) sn = lb.SelectedItem as Snippet;
            if (sn == null && _editingIndex >= 0 && _editingIndex < _snippets.Count) sn = _snippets[_editingIndex];
            if (sn == null)
            {
                MessageBox.Show("请先选中一个片段", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Clipboard.SetText(sn.Code ?? "");
                lblStatus.Text = "已复制「" + sn.Title + "」的代码到剪贴板";
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnImport(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "导入片段文件";
                dlg.Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string[] lines = File.ReadAllLines(dlg.FileName, Encoding.UTF8);
                    int added = 0;
                    int i = 0;
                    while (i < lines.Length)
                    {
                        if (lines[i] != "<<<SNIPPET>>>") { i++; continue; }
                        i++;
                        if (i >= lines.Length) break;
                        string[] head = lines[i].Split('\t');
                        var sn = new Snippet();
                        sn.Title = head.Length > 0 ? head[0] : "";
                        sn.Lang = head.Length > 1 ? head[1] : "";
                        i++;
                        var code = new StringBuilder();
                        bool first = true;
                        while (i < lines.Length && lines[i] != "<<<END>>>")
                        {
                            if (!first) code.Append('\n');
                            code.Append(lines[i]);
                            first = false;
                            i++;
                        }
                        sn.Code = code.ToString();
                        bool dup = false;
                        foreach (Snippet old in _snippets)
                            if (old.Title == sn.Title && old.Lang == sn.Lang && old.Code == sn.Code) { dup = true; break; }
                        if (!dup) { _snippets.Add(sn); added++; }
                        i++;
                    }
                    SaveFile();
                    RefreshList();
                    lblStatus.Text = "导入完成：新增 " + added + " 个片段（重复的已自动跳过）";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnExport(object sender, EventArgs e)
        {
            if (_snippets.Count == 0)
            {
                MessageBox.Show("当前没有可导出的片段", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "导出片段";
                dlg.Filter = "文本文件 (*.txt)|*.txt";
                dlg.FileName = "代码片段库导出_" + DateTime.Now.ToString("yyyyMMdd") + ".txt";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    foreach (Snippet sn in _snippets)
                    {
                        sb.Append("<<<SNIPPET>>>\n");
                        sb.Append((sn.Title ?? "").Replace('\t', ' ')).Append('\t').Append((sn.Lang ?? "").Replace('\t', ' ')).Append('\n');
                        sb.Append(sn.Code ?? "").Append('\n');
                        sb.Append("<<<END>>>\n");
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    lblStatus.Text = "已导出 " + _snippets.Count + " 个片段到：" + dlg.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
