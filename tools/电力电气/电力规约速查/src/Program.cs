using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace PowerProtocol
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
        private Panel content;
        private TextBox txtSearch;
        private Label lblStatus;
        private string currentSection = "快速入门";

        // 配色（浅色电力蓝风格）
        static readonly Color C_BG = Color.FromArgb(245, 248, 252);
        static readonly Color C_NAV = Color.FromArgb(30, 45, 70);
        static readonly Color C_ACCENT = Color.FromArgb(30, 110, 190);
        static readonly Color C_TEXT = Color.FromArgb(40, 50, 65);
        static readonly Color C_LINE = Color.FromArgb(215, 225, 238);
        // 重点标注用淡色：浅蓝=常用数据，浅绿=命令/控制，浅黄=时标/注意；都很淡，不刺眼
        static readonly Color C_HL_BLUE = Color.FromArgb(234, 243, 251);
        static readonly Color C_HL_GREEN = Color.FromArgb(233, 246, 238);
        static readonly Color C_HL_YELLOW = Color.FromArgb(255, 249, 230);
        static readonly Color C_HEADER = Color.FromArgb(238, 244, 250);

        // 按表格标题+编号，判断该行是否重点，返回淡背景色（Color.Empty 表示普通）
        private Color RowHighlight(string title, string code)
        {
            string t = title ?? "";
            string c = (code ?? "").Trim();
            // ASDU 类型表：常用遥信/遥测=浅蓝，命令类=浅绿，带时标=浅黄
            if (t.Contains("TYPE ID") || t.Contains("类型标识"))
            {
                if (IsAny(c, "1", "3", "9", "11", "13", "21")) return C_HL_BLUE;
                if (IsAny(c, "45", "46", "50", "100", "103")) return C_HL_GREEN;
                if (IsAny(c, "30", "31", "35", "37")) return C_HL_YELLOW;
            }
            // 传送原因：常用的周期/突发/激活/激活确认/总召唤响应=浅蓝
            if (t.Contains("传送原因") && IsAny(c, "1", "3", "6", "7", "20")) return C_HL_BLUE;
            // U 帧：启动/停止/测试=浅绿
            if (t.Contains("U 帧") && (c.Contains("STARTDT") || c.Contains("STOPDT") || c.Contains("TESTFR"))) return C_HL_GREEN;
            // 品质描述：无效位=浅黄
            if (t.Contains("品质") && c.Contains("IV")) return C_HL_YELLOW;
            // 逻辑节点：常用保护/测量/开关=浅蓝
            if (t.Contains("逻辑节点") && IsAny(c, "XCBR", "MMXU", "PTOC", "PDIFF", "CSWI")) return C_HL_BLUE;
            return Color.Empty;
        }
        private bool IsAny(string v, params string[] list)
        {
            foreach (var s in list) if (v == s) return true;
            return false;
        }
        // 说明卡片按标题关键词淡色突出
        private Color CardHighlight(string title)
        {
            string t = title ?? "";
            if (t.Contains("I 帧") || t.Contains("S 帧") || t.Contains("U 帧") ||
                t.Contains("总召唤") || t.Contains("通信流程") || t.Contains("如何快速")) return C_HL_BLUE;
            if (t.Contains("遥控") || t.Contains("对时") || t.Contains("CP56Time2a")) return C_HL_GREEN;
            return Color.White;
        }

        public MainForm()
        {
            Text = "电力规约速查  ·  IEC104 / 61850";
            Size = new Size(1080, 720);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = C_BG;
            Font = new Font("Microsoft YaHei UI", 10F);
            // 从 exe 自身资源提取图标设为窗口图标（任务栏/标题栏显示），
            // ApplicationIcon 只改文件图标，不改运行时窗口，必须显式设 Form.Icon
            try
            {
                var icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (File.Exists(icoPath)) this.Icon = new Icon(icoPath);
                else this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception) { }

            BuildUI();
            ShowSection(currentSection);
        }

        private void BuildUI()
        {
            // 顶部搜索栏
            var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(14, 10, 14, 8) };
            var lblTitle = new Label { Text = "⚡ 电力规约速查", Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
                ForeColor = C_ACCENT, AutoSize = true, Location = new Point(14, 14) };
            var lblTip = new Label { Text = "104 · 61850 · 常用规约  |  可搜索类型/帧/术语", ForeColor = Color.Gray,
                AutoSize = true, Location = new Point(200, 18) };
            txtSearch = new TextBox { Width = 260, Location = new Point(top.Width - 280, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            txtSearch.TextChanged += TxtSearch_TextChanged;
            top.Controls.Add(lblTitle); top.Controls.Add(lblTip); top.Controls.Add(txtSearch);

            // 左侧导航
            var navPanel = new Panel { Dock = DockStyle.Left, Width = 190, BackColor = C_NAV, Padding = new Padding(0, 8, 0, 0) };
            tvNav = new TreeView { Dock = DockStyle.Fill, BackColor = C_NAV, ForeColor = Color.FromArgb(220, 228, 240),
                BorderStyle = BorderStyle.None, LineColor = Color.FromArgb(80, 100, 130),
                Font = new Font("Microsoft YaHei UI", 10F), HideSelection = false, ShowLines = true, Indent = 14 };
            foreach (var sec in ProtocolData.Sections)
            {
                var n = new TreeNode(sec);
                n.ForeColor = Color.FromArgb(220, 228, 240);
                tvNav.Nodes.Add(n);
            }
            tvNav.AfterSelect += (s, e) => { if (e.Node != null) { currentSection = e.Node.Text; txtSearch.Clear(); ShowSection(currentSection); } };
            tvNav.SelectedNode = tvNav.Nodes[0];
            navPanel.Controls.Add(tvNav);

            // 内容区（可滚动）
            content = new Panel { Dock = DockStyle.Fill, BackColor = C_BG, AutoScroll = true, Padding = new Padding(20, 16, 20, 20) };

            // 底部状态栏
            lblStatus = new Label { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.White, ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0),
                Text = "资料依据 IEC 60870-5-101/104、IEC 61850 标准整理，仅供速查；实际以装置规约说明书与工程点表为准。" };

            Controls.Add(content);
            Controls.Add(navPanel);
            Controls.Add(top);
            Controls.Add(lblStatus);
        }

        private void TxtSearch_TextChanged(object sender, EventArgs e)
        {
            string q = txtSearch.Text.Trim();
            if (q.Length == 0) { ShowSection(currentSection); return; }
            Search(q);
        }

        private void ClearContent()
        {
            foreach (Control c in content.Controls) c.Dispose();
            content.Controls.Clear();
            content.AutoScrollPosition = new Point(0, 0);
        }

        private int yPos;
        private void NewRow(int height) { yPos += height; }

        private Label AddHeading(string text, int size, Color color, int height)
        {
            var l = new Label { Text = text, Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold),
                ForeColor = color, AutoSize = false, Location = new Point(0, yPos),
                Size = new Size(content.ClientSize.Width - 40, height) };
            content.Controls.Add(l); NewRow(height); return l;
        }

        private Label AddBody(string text)
        {
            // 用 AutoSize + MaximumSize(宽度限制,高度不限) 让 WinForms 自己排版换行，
            // 不再手动 MeasureString 测高——后者对中文多行文本会算小，导致末行被截断
            int w = content.ClientSize.Width - 40;
            var l = new Label { Text = text, Font = new Font("Microsoft YaHei UI", 10F),
                ForeColor = C_TEXT, AutoSize = true, MaximumSize = new Size(w, 0),
                Location = new Point(0, yPos) };
            content.Controls.Add(l); NewRow(l.Height + 8); return l;
        }

        private void AddCard(string title, string body)
        {
            int w = content.ClientSize.Width - 40;
            var card = new Panel { Location = new Point(0, yPos), Size = new Size(w, 10), BackColor = CardHighlight(title),
                BorderStyle = BorderStyle.None, Padding = new Padding(0) };
            int innerY = 10;
            if (!string.IsNullOrEmpty(title))
            {
                var t = new Label { Text = title, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
                    ForeColor = C_ACCENT, AutoSize = true, MaximumSize = new Size(w - 28, 0),
                    Location = new Point(14, innerY) };
                card.Controls.Add(t); innerY += t.Height + 6;
            }
            var b = new Label { Text = body, Font = new Font("Microsoft YaHei UI", 10F), ForeColor = C_TEXT,
                AutoSize = true, MaximumSize = new Size(w - 28, 0), Location = new Point(14, innerY) };
            card.Controls.Add(b);
            card.Height = innerY + b.Height + 12;
            content.Controls.Add(card);
            NewRow(card.Height + 10);
        }

        private void AddTable(TableData td)
        {
            int w = content.ClientSize.Width - 40;
            var card = new Panel { Location = new Point(0, yPos), Size = new Size(w, 10), BackColor = Color.White, Padding = new Padding(0) };
            int innerY = 10;
            var t = new Label { Text = td.Title, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
                ForeColor = C_ACCENT, AutoSize = true, Location = new Point(14, innerY) };
            card.Controls.Add(t); innerY += t.Height + 4;
            if (!string.IsNullOrEmpty(td.Note))
            {
                var note = new Label { Text = td.Note, Font = new Font("Microsoft YaHei UI", 9F), ForeColor = Color.Gray,
                    AutoSize = true, Location = new Point(14, innerY) };
                card.Controls.Add(note); innerY += note.Height + 8;
            }
            var grid = new DataGridView { Location = new Point(14, innerY), Width = w - 28, Height = 200,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ScrollBars = ScrollBars.Vertical, Font = new Font("Microsoft YaHei UI", 9.5F),
                GridColor = C_LINE, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal };
            // 允许选中并复制单元格：单元格选择 + 复制模式 + Ctrl+C + 双击复制
            grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            grid.MultiSelect = true;
            grid.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText;
            grid.KeyDown += (s, e) => {
                if (e.Control && e.KeyCode == Keys.C && grid.SelectedCells.Count > 0)
                {
                    var data = grid.GetClipboardContent();
                    if (data != null) { try { Clipboard.SetDataObject(data); } catch (Exception) { } }
                    e.Handled = true;
                }
            };
            grid.CellDoubleClick += (s, e) => {
                if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
                var val = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
                if (val != null) { try { Clipboard.SetText(val.ToString()); } catch (Exception) { } }
            };
            grid.Columns.Add("c0", "编号 / 代码");
            grid.Columns.Add("c1", "名称");
            grid.Columns.Add("c2", "说明");
            grid.Columns[0].Width = 120;
            grid.Columns[1].Width = 150;
            foreach (var r in td.Rows) grid.Rows.Add(r[0], r[1], r[2]);
            grid.RowTemplate.Height = 24;
            // 【修复表头被压扁】表头高度显式设定，且不参与自动行高计算
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 34;
            grid.ColumnHeadersDefaultCellStyle.BackColor = C_HEADER;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(55, 75, 100);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            // 说明列允许换行；只按数据行自动调高度，不碰表头（AllCells 会连表头一起算→表头压扁）
            grid.Columns[2].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            // 重点行淡色标注（浅蓝/浅绿/浅黄）
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                Color hc = RowHighlight(td.Title, Convert.ToString(grid.Rows[i].Cells[0].Value));
                if (hc != Color.Empty) grid.Rows[i].DefaultCellStyle.BackColor = hc;
            }
            // 高度按实际行高累加（含表头），最多 440
            int gh = grid.ColumnHeadersHeight + 2;
            foreach (DataGridViewRow row in grid.Rows) gh += row.Height;
            gh = Math.Min(440, gh);
            grid.Height = gh;
            card.Controls.Add(grid);
            card.Height = innerY + gh + 14;
            content.Controls.Add(card);
            NewRow(card.Height + 10);
        }

        private void ShowSection(string sec)
        {
            ClearContent();
            yPos = 0;
            AddHeading(sec, 16, C_ACCENT, 34);
            AddBody("");

            var entries = ProtocolData.Entries.Where(e => e.Section == sec).ToList();
            var tables = ProtocolData.Tables.Where(t => t.Section == sec).ToList();

            foreach (var e in entries) AddCard(e.Title, e.Body);
            foreach (var t in tables) AddTable(t);

            if (entries.Count == 0 && tables.Count == 0)
                AddBody("（本节暂无内容）");
            lblStatus.Text = "当前章节：" + sec + "   ·   资料依据 IEC 60870-5-101/104、IEC 61850 标准整理，仅供速查。";
        }

        private void Search(string q)
        {
            ClearContent();
            yPos = 0;
            string ql = q.ToLowerInvariant();
            var hitEntries = ProtocolData.Entries.Where(e =>
                (e.Title + " " + e.Body + " " + e.Keywords + " " + e.Section).ToLowerInvariant().Contains(ql)).ToList();
            var hitTables = ProtocolData.Tables.Where(t =>
                (t.Title + " " + t.Note).ToLowerInvariant().Contains(ql)).ToList();
            // 表格里逐行命中也列出
            var rowHits = new List<Tuple<string, string[]>>();
            foreach (var t in ProtocolData.Tables)
                foreach (var r in t.Rows)
                    if ((r[0] + " " + r[1] + " " + r[2]).ToLowerInvariant().Contains(ql))
                        rowHits.Add(Tuple.Create(t.Title + " · " + t.Section, r));

            AddHeading("搜索结果：" + q, 14, C_ACCENT, 30);
            AddBody(string.Format("命中 {0} 条说明、{1} 张表、{2} 行对照数据", hitEntries.Count, hitTables.Count, rowHits.Count));

            foreach (var e in hitEntries) { AddHeading("[" + e.Section + "] " + e.Title, 11, C_ACCENT, 24); AddCard("", e.Body); }
            foreach (var t in hitTables) AddTable(t);
            if (rowHits.Count > 0)
            {
                var rt = new TableData("搜索", "命中的对照表行", "双击表格可复制单元格");
                foreach (var rh in rowHits) rt.Add(rh.Item2[0], rh.Item2[1], rh.Item2[2]);
                AddTable(rt);
            }
            if (hitEntries.Count == 0 && hitTables.Count == 0 && rowHits.Count == 0)
                AddBody("没有找到匹配内容，试试关键词：I帧、总召唤、COT、M_SP_NA_1、GOOSE、时标…");
            lblStatus.Text = "搜索「" + q + "」：说明 " + hitEntries.Count + " / 表 " + hitTables.Count + " / 行 " + rowHits.Count;
        }
    }
}
