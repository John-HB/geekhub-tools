using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace DesktopFloatList
{
    // 一条清单项
    public class Item
    {
        public string Text = "";
        public bool Done = false;
    }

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
        private readonly string dataDir;
        private readonly string dataFile;
        private List<Item> items = new List<Item>();
        private double opacity = 0.88;

        private Panel titleBar, contentPanel;
        private Label lblTitle, lblCount;
        private FlowLayoutPanel listPanel;
        private TextBox txtNew;
        private Button btnAdd, btnClose, btnOpacity, btnClearDone;
        private ContextMenuStrip opacityMenu;
        private bool dragging = false;
        private Point dragOffset;
        private bool locked = false;

        // 配色（淡蓝灰，克制不刺眼）
        static readonly Color C_HEAD = Color.FromArgb(230, 238, 248);
        static readonly Color C_BG = Color.FromArgb(248, 250, 253);
        static readonly Color C_LINE = Color.FromArgb(205, 216, 230);
        static readonly Color C_TEXT = Color.FromArgb(42, 52, 68);
        static readonly Color C_DONE = Color.FromArgb(155, 165, 178);
        static readonly Color C_ACCENT = Color.FromArgb(35, 105, 185);
        static readonly Color C_BTN = Color.FromArgb(60, 75, 95);

        public MainForm()
        {
            dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "桌面悬浮清单");
            Directory.CreateDirectory(dataDir);
            dataFile = Path.Combine(dataDir, "items.txt");

            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = true;
            BackColor = C_BG;
            Font = new Font("Microsoft YaHei UI", 9.5F);
            Text = "桌面悬浮清单";
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            BuildUI();    // 先建界面（含默认右侧位置）
            LoadData();   // 再读配置和内容，覆盖保存的位置/透明度
            ApplyOpacity();
            RenderList();
        }

        private void BuildUI()
        {
            int w = 270;
            ClientSize = new Size(w, 560);
            var area = Screen.FromControl(this).WorkingArea;
            // 默认悬浮在桌面右侧中部
            Location = new Point(area.Right - w - 12, area.Top + 80);

            // 标题栏（可拖动）
            titleBar = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = C_HEAD, Cursor = Cursors.SizeAll };
            lblTitle = new Label { Text = "📝 今日计划", Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
                ForeColor = C_ACCENT, AutoSize = true, Location = new Point(10, 9) };
            lblCount = new Label { Text = "", ForeColor = Color.Gray, AutoSize = true, Location = new Point(w - 70, 11) };
            btnClose = new Button { Text = "✕", Location = new Point(w - 28, 5), Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat, ForeColor = C_BTN, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => Close();
            titleBar.Controls.Add(lblTitle); titleBar.Controls.Add(lblCount); titleBar.Controls.Add(btnClose);
            titleBar.MouseDown += Title_MouseDown;
            titleBar.MouseMove += Title_MouseMove;
            titleBar.MouseUp += Title_MouseUp;

            // 内容区
            contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = C_BG, Padding = new Padding(8, 8, 8, 6) };
            listPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true, BackColor = C_BG, Margin = new Padding(0) };

            // 底部输入 + 工具条
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 78, BackColor = C_BG, Padding = new Padding(8, 6, 8, 6) };
            string ph = "输入一条提示词/计划，回车添加";
            txtNew = new TextBox { Dock = DockStyle.Top, Height = 26, Text = ph, ForeColor = Color.Gray };
            txtNew.Enter += (s, e) => { if (txtNew.Text == ph) { txtNew.Text = ""; txtNew.ForeColor = C_TEXT; } };
            txtNew.Leave += (s, e) => { if (string.IsNullOrWhiteSpace(txtNew.Text)) { txtNew.Text = ph; txtNew.ForeColor = Color.Gray; } };
            txtNew.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { AddItem(txtNew.Text); txtNew.Text = "输入一条提示词/计划，回车添加"; txtNew.ForeColor = Color.Gray; e.SuppressKeyPress = true; } };
            var bar = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
            btnAdd = MakeBtn("＋ 添加", 62, C_ACCENT, 0, (s, e) => { AddItem(txtNew.Text); txtNew.Text = "输入一条提示词/计划，回车添加"; txtNew.ForeColor = Color.Gray; });
            btnOpacity = MakeBtn("透明度", 68, C_BTN, 68, (s, e) => opacityMenu.Show(btnOpacity, 0, btnOpacity.Height));
            btnClearDone = MakeBtn("清理已完成", 86, C_BTN, 142, (s, e) => ClearDone());
            bar.Controls.Add(btnAdd); bar.Controls.Add(btnOpacity); bar.Controls.Add(btnClearDone);
            bottom.Controls.Add(bar); bottom.Controls.Add(txtNew);

            // 透明度菜单
            opacityMenu = new ContextMenuStrip();
            foreach (int pct in new int[] { 100, 90, 80, 70, 60, 50, 40, 30 })
            {
                int v = pct;
                opacityMenu.Items.Add(pct + "%", null, (s, e) => { opacity = v / 100.0; ApplyOpacity(); SaveData(); });
            }
            opacityMenu.Items.Add("-");
            opacityMenu.Items.Add("🔒 锁定/解锁拖动", null, (s, e) => { locked = !locked; titleBar.Cursor = locked ? Cursors.Default : Cursors.SizeAll; });

            contentPanel.Controls.Add(listPanel);
            Controls.Add(contentPanel); Controls.Add(bottom); Controls.Add(titleBar);

            // 右键菜单（窗口任意处）
            var ctx = new ContextMenuStrip();
            ctx.Items.Add("调整透明度", null, (s, e) => opacityMenu.Show(Cursor.Position));
            ctx.Items.Add("🔒 锁定/解锁拖动", null, (s, e) => { locked = !locked; titleBar.Cursor = locked ? Cursors.Default : Cursors.SizeAll; });
            ctx.Items.Add("-");
            ctx.Items.Add("隐藏到托盘", null, (s, e) => Hide());
            ctx.Items.Add("退出", null, (s, e) => Close());
            ContextMenuStrip = ctx;

            // 托盘图标：点一下显示/隐藏，右键退出
            var tray = new NotifyIcon { Icon = this.Icon, Text = "桌面悬浮清单", Visible = true };
            tray.DoubleClick += (s, e) => { Show(); BringToFront(); };
            tray.ContextMenuStrip = new ContextMenuStrip();
            tray.ContextMenuStrip.Items.Add("显示/隐藏", null, (s, e) => { if (Visible) Hide(); else { Show(); BringToFront(); } });
            tray.ContextMenuStrip.Items.Add("退出", null, (s, e) => { tray.Visible = false; Close(); });
            FormClosing += (s, e) => { SaveData(); tray.Visible = false; tray.Dispose(); };
        }

        private Button MakeBtn(string text, int width, Color color, int x, EventHandler click)
        {
            var b = new Button { Text = text, Location = new Point(x, 0), Size = new Size(width, 26),
                FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 9F), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.Click += click;
            return b;
        }

        private void Title_MouseDown(object sender, MouseEventArgs e)
        {
            if (locked || e.Button != MouseButtons.Left) return;
            dragging = true;
            dragOffset = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
        }
        private void Title_MouseMove(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            Location = new Point(Cursor.Position.X - dragOffset.X, Cursor.Position.Y - dragOffset.Y);
        }
        private void Title_MouseUp(object sender, MouseEventArgs e) { dragging = false; SaveData(); }

        private void ApplyOpacity() { Opacity = opacity; }

        private void AddItem(string text)
        {
            text = text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            items.Add(new Item { Text = text, Done = false });
            RenderList(); SaveData();
        }

        private void ClearDone()
        {
            items.RemoveAll(x => x.Done);
            RenderList(); SaveData();
        }

        private void RenderList()
        {
            listPanel.Controls.Clear();
            int done = 0;
            foreach (var it in items)
            {
                if (it.Done) done++;
                var row = new Panel { Width = ClientSize.Width - 34, Height = 32, BackColor = Color.White,
                    Margin = new Padding(0, 0, 0, 5), BorderStyle = BorderStyle.None };
                var cb = new CheckBox { Checked = it.Done, Location = new Point(6, 6), Size = new Size(16, 16), Cursor = Cursors.Hand };
                var lbl = new Label { Text = it.Text, Location = new Point(28, 6), AutoSize = false,
                    Size = new Size(row.Width - 56, 20), Font = new Font("Microsoft YaHei UI", 9.5F),
                    ForeColor = it.Done ? C_DONE : C_TEXT, TextAlign = ContentAlignment.MiddleLeft };
                if (it.Done) lbl.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Strikeout);
                var del = new Button { Text = "✕", Location = new Point(row.Width - 24, 4), Size = new Size(20, 20),
                    FlatStyle = FlatStyle.Flat, ForeColor = Color.Gray, BackColor = Color.Transparent, Cursor = Cursors.Hand };
                del.FlatAppearance.BorderSize = 0;

                cb.CheckedChanged += (s, e) => { it.Done = cb.Checked; RenderList(); SaveData(); };
                lbl.DoubleClick += (s, e) => {
                    var dlg = new InputBox("编辑这条内容", it.Text);
                    if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.Value))
                    { it.Text = dlg.Value.Trim(); RenderList(); SaveData(); }
                };
                lbl.Click += (s, e) => cb.Checked = !cb.Checked;   // 点文字也能勾选
                del.Click += (s, e) => { items.Remove(it); RenderList(); SaveData(); };

                row.Controls.Add(cb); row.Controls.Add(lbl); row.Controls.Add(del);
                listPanel.Controls.Add(row);
            }
            lblCount.Text = done + "/" + items.Count;
        }

        private void LoadData()
        {
            try
            {
                if (File.Exists(dataFile))
                {
                    foreach (var line in File.ReadAllLines(dataFile, Encoding.UTF8))
                    {
                        if (line.Length < 2) continue;
                        items.Add(new Item { Done = line[0] == '1', Text = line.Substring(2) });
                    }
                }
                var cfg = Path.Combine(dataDir, "config.txt");
                if (File.Exists(cfg))
                {
                    foreach (var line in File.ReadAllLines(cfg, Encoding.UTF8))
                    {
                        var kv = line.Split('=');
                        if (kv.Length < 2) continue;
                        if (kv[0] == "opacity") { double v; if (double.TryParse(kv[1], out v)) opacity = Math.Max(0.25, Math.Min(1.0, v)); }
                        else if (kv[0] == "x" || kv[0] == "y")
                        {
                            int p; if (int.TryParse(kv[1], out p))
                            {
                                if (kv[0] == "x") Left = p; else Top = p;
                            }
                        }
                    }
                }
            }
            catch (Exception) { }
        }

        private void SaveData()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var it in items) sb.Append(it.Done ? "1|" : "0|").Append(it.Text).Append('\n');
                File.WriteAllText(dataFile, sb.ToString(), new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(dataDir, "config.txt"),
                    string.Format("opacity={0}\nx={1}\ny={2}\n", opacity, Left, Top), new UTF8Encoding(false));
            }
            catch (Exception) { }
        }
    }

    // 简易输入对话框（编辑条目）
    class InputBox : Form
    {
        private TextBox tb;
        public string Value { get; private set; }
        public InputBox(string title, string initial)
        {
            Text = title; Width = 340; Height = 130; FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen; MaximizeBox = false; MinimizeBox = false;
            BackColor = Color.White; Font = new Font("Microsoft YaHei UI", 10F);
            tb = new TextBox { Text = initial, Dock = DockStyle.Top, Height = 30, Margin = new Padding(10) };
            var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Dock = DockStyle.Bottom, Height = 32,
                BackColor = Color.FromArgb(35, 105, 185), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            ok.FlatAppearance.BorderSize = 0;
            ok.Click += (s, e) => Value = tb.Text;
            var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Dock = DockStyle.Bottom, Height = 32,
                FlatStyle = FlatStyle.Flat };
            Controls.Add(tb); Controls.Add(ok); Controls.Add(cancel);
            AcceptButton = ok; CancelButton = cancel;
        }
    }
}
