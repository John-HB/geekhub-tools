using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GrammarGuide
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
            MessageBox.Show("操作未完成：\r\n" + (ex == null ? "未知错误" : ex.Message), RuleData.ToolName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class GrammarRule
    {
        public string Group;
        public string Title;
        public string Explanation;
        public string Example;
    }

    internal sealed class MainForm : Form
    {
        private readonly List<GrammarRule> all = RuleData.Items();
        private readonly ListView list = new ListView();
        private readonly TextBox search = new TextBox();
        private readonly ComboBox group = new ComboBox();
        private readonly TextBox detail = new TextBox();
        private readonly Label stats = new Label();
        private GrammarRule selected;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = RuleData.ToolName + " · GeekHub";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1140, 740);
            MinimumSize = new Size(880, 580);
 BackColor = Color.FromArgb(246, 248, 251);
            BuildUi();
            Shown += (s, e) => RefreshList();
        }

        private void BuildUi()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(25, 43, 72), Padding = new Padding(20, 12, 20, 10) };
            var title = new Label { Text = RuleData.ToolName, AutoSize = true, Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Color.White, Location = new Point(20, 10) };
            var subtitle = new Label { Text = "规则、说明与例句速查 · 覆盖时态、从句、非谓语、虚拟语气与倒装", AutoSize = true, ForeColor = Color.FromArgb(194, 213, 235), Location = new Point(21, 45) };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            var tools = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(16, 11, 16, 8) };
            search.SetBounds(16, 13, 370, 27);
            search.Text = "搜索语法名称、规则或例句…";
            search.ForeColor = Color.Gray;
            search.TextChanged += (s, e) => RefreshList();
            search.GotFocus += (s, e) => { if (search.Text == "搜索语法名称、规则或例句…") { search.Clear(); search.ForeColor = SystemColors.WindowText; } };
            search.LostFocus += (s, e) => { if (search.Text.Length == 0) { search.Text = "搜索语法名称、规则或例句…"; search.ForeColor = Color.Gray; } };

            group.DropDownStyle = ComboBoxStyle.DropDownList;
            group.SetBounds(398, 13, 165, 27);
            group.Items.Add("全部分类");
            List<string> groups = new List<string>();
            foreach (GrammarRule r in all) if (!groups.Contains(r.Group)) groups.Add(r.Group);
            foreach (string g in groups) group.Items.Add(g);
            group.SelectedIndex = 0;
            group.SelectedIndexChanged += (s, e) => RefreshList();
            var clear = Button("清空搜索", 575, 13, 92);
            clear.Click += (s, e) => { search.Clear(); search.Focus(); };
            var copy = Button("复制规则与例句", 679, 13, 130);
            copy.Click += (s, e) => Copy(DetailText(selected), "语法说明与例句已复制");
            tools.Controls.AddRange(new Control[] { search, group, clear, copy });

            var body = new SafeSplitContainer { Dock = DockStyle.Fill, Panel1MinSize = 430, Panel2MinSize = 310, BackColor = Color.FromArgb(226, 232, 240) };
            SplitterSafety.Set(body, 700);
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.GridLines = false;
            list.Columns.Add("语法点", 175);
            list.Columns.Add("分类", 100);
            list.Columns.Add("规则摘要", 415);
            LayoutSafety.FillLastColumn(list);
            list.SelectedIndexChanged += (s, e) => ShowSelected();
            list.DoubleClick += (s, e) => Copy(DetailText(selected), "语法说明与例句已复制");
            body.Panel1.Controls.Add(list);

            detail.Dock = DockStyle.Fill;
            detail.Multiline = true;
            detail.ReadOnly = true;
            detail.ScrollBars = ScrollBars.Vertical;
            detail.BackColor = Color.White;
            detail.BorderStyle = BorderStyle.None;
            detail.Font = new Font("Microsoft YaHei UI", 10F);
            detail.Padding = new Padding(12);
            body.Panel2.Controls.Add(detail);

            stats.Dock = DockStyle.Bottom;
            stats.Height = 27;
            stats.TextAlign = ContentAlignment.MiddleLeft;
            stats.Padding = new Padding(18, 0, 0, 0);
            stats.BackColor = Color.White;
            stats.ForeColor = Color.FromArgb(71, 85, 105);
            Controls.Add(body);
            Controls.Add(tools);
            Controls.Add(header);
            Controls.Add(stats);
        }

        private Button Button(string text, int x, int y, int width)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 28), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(225, 234, 245), ForeColor = Color.FromArgb(30, 64, 110), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void RefreshList()
        {
            string keyword = search.Text.Trim();
            if (keyword == "搜索语法名称、规则或例句…") keyword = "";
            string currentGroup = group.SelectedIndex <= 0 ? "全部分类" : group.Text;
            List<GrammarRule> result = all.FindAll(delegate(GrammarRule r)
            {
                bool groupOk = currentGroup == "全部分类" || r.Group == currentGroup;
                bool searchOk = keyword.Length == 0 || r.Title.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    r.Explanation.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 || r.Example.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
                return groupOk && searchOk;
            });
            list.BeginUpdate();
            list.Items.Clear();
            foreach (GrammarRule r in result)
            {
                ListViewItem row = new ListViewItem(r.Title);
                row.SubItems.Add(r.Group);
                row.SubItems.Add(r.Explanation.Length > 90 ? r.Explanation.Substring(0, 90) + "…" : r.Explanation);
                row.Tag = r;
                list.Items.Add(row);
            }
            list.EndUpdate();
            stats.Text = "共 " + all.Count + " 条规则 · 当前显示 " + result.Count + " 条　|　双击复制规则与例句";
            if (list.Items.Count > 0) list.Items[0].Selected = true;
            else { selected = null; detail.Text = "没有匹配的语法规则。\r\n\r\n请尝试其他关键词或切换分类。"; }
        }

        private void ShowSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            selected = list.SelectedItems[0].Tag as GrammarRule;
            detail.Text = DetailText(selected);
        }

        private string DetailText(GrammarRule r)
        {
            if (r == null) return "请选择一条语法规则。";
            return "【" + r.Title + "】\r\n分类：" + r.Group + "\r\n\r\n规则说明\r\n" + r.Explanation + "\r\n\r\n例句\r\n" + r.Example;
        }

        private void Copy(string text, string message)
        {
            if (String.IsNullOrWhiteSpace(text)) { MessageBox.Show("请先选择一条语法规则。", RuleData.ToolName); return; }
            try { Clipboard.SetText(text); stats.Text = message; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, RuleData.ToolName); }
        }
    }
}
