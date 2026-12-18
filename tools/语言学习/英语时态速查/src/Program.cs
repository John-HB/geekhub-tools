using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TenseGuide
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
            MessageBox.Show("操作未完成：\r\n" + (ex == null ? "未知错误" : ex.Message), TenseData.ToolName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class TenseItem
    {
        public string Group;
        public string Name;
        public string Structure;
        public string Markers;
        public string Example;
    }

    internal sealed class MainForm : Form
    {
        private readonly List<TenseItem> all = TenseData.Items();
        private readonly ListView list = new ListView();
        private readonly ComboBox group = new ComboBox();
        private readonly TextBox search = new TextBox();
        private readonly TextBox detail = new TextBox();
        private readonly Label stats = new Label();
        private TenseItem selected;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = TenseData.ToolName + " · GeekHub";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1180, 760);
            MinimumSize = new Size(900, 600);
 BackColor = Color.FromArgb(246, 248, 251);
            BuildUi();
            Shown += (s, e) => RefreshList();
        }

        private void BuildUi()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Color.FromArgb(25, 43, 72), Padding = new Padding(20, 11, 20, 10) };
            var title = new Label { Text = TenseData.ToolName, AutoSize = true, Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Color.White, Location = new Point(20, 9) };
            var subtitle = new Label { Text = "16 种英语时态一览 · 结构、时间标志与例句", AutoSize = true, ForeColor = Color.FromArgb(194, 213, 235), Location = new Point(21, 46) };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            var tools = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(16, 12, 16, 8) };
            group.DropDownStyle = ComboBoxStyle.DropDownList;
            group.SetBounds(16, 14, 170, 27);
            group.Items.Add("全部时态");
            group.Items.Add("现在时");
            group.Items.Add("过去时");
            group.Items.Add("将来时");
            group.Items.Add("过去将来时");
            group.SelectedIndex = 0;
            group.SelectedIndexChanged += (s, e) => RefreshList();
            search.SetBounds(198, 14, 370, 27);
            search.Text = "搜索时态、结构、标志或例句…";
            search.ForeColor = Color.Gray;
            search.TextChanged += (s, e) => RefreshList();
            search.GotFocus += (s, e) => { if (search.Text == "搜索时态、结构、标志或例句…") { search.Clear(); search.ForeColor = SystemColors.WindowText; } };
            search.LostFocus += (s, e) => { if (search.Text.Length == 0) { search.Text = "搜索时态、结构、标志或例句…"; search.ForeColor = Color.Gray; } };
            var clear = Button("清空搜索", 580, 14, 92);
            clear.Click += (s, e) => { search.Clear(); search.Focus(); };
            var copy = Button("复制详情", 684, 14, 92);
            copy.Click += (s, e) => Copy(DetailText(selected), "时态详情已复制");
            tools.Controls.AddRange(new Control[] { group, search, clear, copy });

            var body = new SafeSplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Panel1MinSize = 430, Panel2MinSize = 160, BackColor = Color.FromArgb(226, 232, 240) };
            SplitterSafety.Set(body, 485);
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.GridLines = false;
            list.Columns.Add("时态", 135);
            list.Columns.Add("基本结构", 310);
            list.Columns.Add("常见时间标志", 240);
            list.Columns.Add("例句", 330);
            LayoutSafety.FillLastColumn(list);
            list.SelectedIndexChanged += (s, e) => ShowSelected();
            list.DoubleClick += (s, e) => Copy(DetailText(selected), "时态详情已复制");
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

        private Button Button(string text, int x, int y, int width)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 28), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(225, 234, 245), ForeColor = Color.FromArgb(30, 64, 110), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void RefreshList()
        {
            string keyword = search.Text.Trim();
            if (keyword == "搜索时态、结构、标志或例句…") keyword = "";
            string currentGroup = group.SelectedIndex <= 0 ? "全部时态" : group.Text;
            List<TenseItem> result = all.FindAll(delegate(TenseItem t)
            {
                bool groupOk = currentGroup == "全部时态" || t.Group == currentGroup;
                bool searchOk = keyword.Length == 0 || t.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.Structure.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 || t.Markers.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.Example.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
                return groupOk && searchOk;
            });
            list.BeginUpdate();
            list.Items.Clear();
            foreach (TenseItem t in result)
            {
                ListViewItem row = new ListViewItem(t.Name);
                row.SubItems.Add(t.Structure);
                row.SubItems.Add(t.Markers);
                row.SubItems.Add(t.Example);
                row.Tag = t;
                list.Items.Add(row);
            }
            list.EndUpdate();
            stats.Text = "共 16 种时态 · 当前显示 " + result.Count + " 种　|　双击复制详情";
            if (list.Items.Count > 0) list.Items[0].Selected = true;
            else { selected = null; detail.Text = "没有匹配的时态。\r\n\r\n请调整分类或搜索关键词。"; }
        }

        private void ShowSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            selected = list.SelectedItems[0].Tag as TenseItem;
            detail.Text = DetailText(selected);
        }

        private string DetailText(TenseItem t)
        {
            if (t == null) return "请选择一种时态。";
            return "【" + t.Name + "】\r\n分类：" + t.Group + "\r\n\r\n基本结构\r\n" + t.Structure +
                "\r\n\r\n常见时间标志\r\n" + t.Markers + "\r\n\r\n例句\r\n" + t.Example;
        }

        private void Copy(string text, string message)
        {
            if (String.IsNullOrWhiteSpace(text)) { MessageBox.Show("请先选择一种时态。", TenseData.ToolName); return; }
            try { Clipboard.SetText(text); stats.Text = message; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, TenseData.ToolName); }
        }
    }
}
