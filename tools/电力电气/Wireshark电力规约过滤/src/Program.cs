using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WsFilter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class MainForm : Form
    {
        private TreeView tvNav;
        private Panel list;
        private TextBox txtSearch;
        private Label lblStatus;
        private string currentSection = "104-基础抓包";
        private static readonly Color C_ACCENT = Color.FromArgb(30, 105, 185);
        private static readonly Color C_BG = Color.FromArgb(245, 248, 252);

        public MainForm()
        {
            Text = "Wireshark 电力规约过滤速查";
            Size = new Size(1080, 720);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = C_BG;
            Font = new Font("Microsoft YaHei UI", 10F);
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            BuildUI();
            ShowSection(currentSection);
        }

        private void BuildUI()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(14, 10, 14, 10) };
            var t = new Label { Text = "🔍 Wireshark 电力规约过滤速查", Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
                ForeColor = C_ACCENT, AutoSize = true, Location = new Point(14, 14) };
            var tip = new Label { Text = "点分类查看 · 双击表达式或点复制按钮，直接粘到 Wireshark 过滤栏", ForeColor = Color.Gray,
                AutoSize = true, Location = new Point(280, 18) };
            txtSearch = new TextBox { Width = 250, Location = new Point(top.Width - 270, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            txtSearch.TextChanged += (s, e) => { if (txtSearch.Text.Trim().Length == 0) ShowSection(currentSection); else Search(txtSearch.Text.Trim()); };
            top.Controls.Add(t); top.Controls.Add(tip); top.Controls.Add(txtSearch);

            var nav = new Panel { Dock = DockStyle.Left, Width = 180, BackColor = Color.FromArgb(30, 45, 70), Padding = new Padding(0, 8, 0, 8) };
            tvNav = new TreeView { Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 45, 70), ForeColor = Color.FromArgb(220, 228, 240),
                BorderStyle = BorderStyle.None, Font = new Font("Microsoft YaHei UI", 10F), HideSelection = false, Indent = 14 };
            foreach (var sec in FilterData.Sections)
            {
                var n = new TreeNode(sec);
                n.ForeColor = Color.FromArgb(220, 228, 240);
                tvNav.Nodes.Add(n);
            }
            tvNav.AfterSelect += (s, e) => { if (e.Node != null) { currentSection = e.Node.Text; txtSearch.Clear(); ShowSection(currentSection); } };
            tvNav.SelectedNode = tvNav.Nodes[0];
            nav.Controls.Add(tvNav);

            list = new Panel { Dock = DockStyle.Fill, BackColor = C_BG, AutoScroll = true, Padding = new Padding(16, 12, 16, 12) };

            lblStatus = new Label { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.White, ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0),
                Text = "提示：字段名以 Wireshark 3.2+ 为准；老版本用 104asdu.* 系列（工具内附对照）" };

            Controls.Add(list); Controls.Add(nav); Controls.Add(top); Controls.Add(lblStatus);
        }

        private int y;
        private void ShowSection(string sec)
        {
            var items = FilterData.Items.Where(x => x.Section == sec).ToList();
            Render(items, sec, null);
        }
        private void Search(string q)
        {
            string lq = q.ToLowerInvariant();
            var items = FilterData.Items.Where(x =>
                (x.Title + " " + x.Expr + " " + x.Note + " " + x.Keywords + " " + x.Section).ToLowerInvariant().Contains(lq)).ToList();
            Render(items, "搜索：" + q, q);
        }

        private void Render(System.Collections.Generic.List<FilterItem> items, string heading, string q)
        {
            list.Controls.Clear(); y = 8;
            var h = new Label { Text = heading, Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
                ForeColor = C_ACCENT, AutoSize = true, Location = new Point(4, y) };
            list.Controls.Add(h); y += h.Height + 10;

            foreach (var it in items)
            {
                int w = list.ClientSize.Width - 20;
                var card = new Panel { Location = new Point(4, y), Size = new Size(w, 10), BackColor = Color.White };
                int iy = 8;
                // 标题
                var title = new Label { Text = it.Title, Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(45, 55, 70), AutoSize = true, Location = new Point(10, iy) };
                card.Controls.Add(title); iy += title.Height + 4;
                // 表达式框
                var expr = new TextBox { Text = it.Expr, Font = new Font("Consolas", 10F),
                    Location = new Point(10, iy), Size = new Size(w - 90, 28), ReadOnly = true, BackColor = Color.FromArgb(244, 248, 253) };
                expr.DoubleClick += (s, e) => Copy(it.Expr);
                card.Controls.Add(expr);
                // 复制按钮
                var btn = new Button { Text = "复制", Location = new Point(w - 72, iy), Size = new Size(58, 28),
                    BackColor = C_ACCENT, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += (s, e) => Copy(it.Expr);
                card.Controls.Add(btn);
                iy += 34;
                // 说明
                var note = new Label { Text = it.Note, Font = new Font("Microsoft YaHei UI", 9F), ForeColor = Color.Gray,
                    AutoSize = true, MaximumSize = new Size(w - 24, 0), Location = new Point(10, iy) };
                card.Controls.Add(note); iy += note.Height + 10;
                card.Height = iy;
                list.Controls.Add(card);
                y += card.Height + 6;
            }
            lblStatus.Text = string.Format("共 {0} 条过滤条件   ·   双击表达式或点「复制」直接用", items.Count);
        }

        private void Copy(string text)
        {
            try { Clipboard.SetText(text); lblStatus.Text = "已复制：" + text; }
            catch (Exception) { lblStatus.Text = "复制失败（剪贴板被占用）"; }
        }
    }
}
