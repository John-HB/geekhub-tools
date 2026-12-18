using System;
using System.Drawing;
using System.Windows.Forms;

// 排版装饰助手：符号库 + 分隔线模板，插入编辑框并实时预览
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private TextBox txtMain;    // 编辑框
    private TextBox txtPreview; // 预览框
    private ListBox lstSep;     // 分隔线模板
    private Label lblHint;

    // 符号库（共 110+ 个，按用途分页）
    private static readonly string[] StarSyms = { "✨", "🌟", "💫", "⭐", "☀️", "🌈", "⚡", "🔥", "💎", "🎆", "🎇", "🌠" };
    private static readonly string[] HeartSyms = { "❤️", "🧡", "💛", "💚", "💙", "💜", "🖤", "🤍", "💕", "💞", "💓", "💗", "💖", "💘", "💝", "😍", "🥰", "😘", "😻", "💌" };
    private static readonly string[] LifeSyms = { "🎉", "🎊", "🎈", "🎁", "🏆", "🥂", "🍾", "🎂", "🍰", "☕", "🍵", "🍓", "🌸", "🌻", "🍀", "🌿", "🍃", "💐" };
    private static readonly string[] LineSyms = { "—", "─", "━", "═", "┄", "┆", "⋯", "•", "●", "○", "◈", "◇", "◆", "✦", "✧", "✩", "✪", "✫", "❋", "❈", "❉", "✿", "❀", "➤", "»", "«" };
    private static readonly string[] ArrowSyms = { "→", "←", "↑", "↓", "⇒", "⇢", "↻", "↺", "⤴", "⤵", "▶", "◀", "▲", "▼", "▶️", "⏩" };
    private static readonly string[] BrackSyms = { "「", "」", "『", "』", "【", "】", "（", "）", "◤", "◢", "⌜", "⌟", "∙", "˚", "˖", "⁺", "·", "❝", "❞" };

    private static readonly string[] Separators =
    {
        "✦✦✦✦✦✦✦✦✦",
        "—— ♡ ——",
        "✧･ﾟ: *✧･ﾟ:*",
        "❀❀❀❀❀❀",
        "…………✄…………",
        "••• ••• •••",
        "⸻⸻⸻⸻",
        "⋆ ˚｡⋆୨୧˚ ˚୨୧⋆｡˚ ⋆",
        "✼ ✼ ✼ ✼",
        "— ˗ˏˋ ˎˊ˗ —"
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "排版装饰助手";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(860, 620);
        Size = new Size(940, 660);

        // 左侧：符号分页 + 分隔线
        var tabs = new TabControl { Location = new Point(12, 12), Size = new Size(250, 330) };
        AddTab(tabs, "星星闪光", StarSyms);
        AddTab(tabs, "爱心表情", HeartSyms);
        AddTab(tabs, "生活庆祝", LifeSyms);
        AddTab(tabs, "线条符号", LineSyms);
        AddTab(tabs, "箭头指向", ArrowSyms);
        AddTab(tabs, "括号框线", BrackSyms);
        tabs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;

        var lblSep = new Label { Text = "分隔线模板（双击插入）", AutoSize = true, Location = new Point(14, 352), Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
        lstSep = new ListBox
        {
            IntegralHeight = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
        };
        lstSep.SetBounds(12, 372, 250, ClientSize.Height - 372 - 14);
        foreach (var s in Separators) lstSep.Items.Add(s);
        lstSep.DoubleClick += (s, e) =>
        {
            if (lstSep.SelectedItem != null) InsertText(lstSep.SelectedItem.ToString() + "\r\n");
        };

        // 右侧：编辑框 + 预览
        var lblEdit = new Label { Text = "编辑区（点击符号插入到光标处）", AutoSize = true, Location = new Point(275, 14) };
        txtMain = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        txtMain.SetBounds(275, 34, ClientSize.Width - 290, 220);

        var lblPrev = new Label { Text = "预览效果", AutoSize = true, Location = new Point(275, 262), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        txtPreview = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.White,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Microsoft YaHei UI", 12F),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        txtPreview.SetBounds(275, 282, ClientSize.Width - 290, ClientSize.Height - 282 - 60);
        txtMain.TextChanged += (s, e) => { txtPreview.Text = txtMain.Text; };

        var btnCopy = new Button { Text = "复制结果", Location = new Point(275, ClientSize.Height - 44), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 90 };
        btnCopy.Click += (s, e) =>
        {
            if (txtMain.Text.Length == 0) { lblHint.Text = "编辑区为空，无内容可复制"; return; }
            try { Clipboard.SetText(txtMain.Text); lblHint.Text = "已复制到剪贴板"; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
        };
        var btnClear = new Button { Text = "清空", Location = new Point(375, ClientSize.Height - 44), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 70 };
        btnClear.Click += (s, e) => { txtMain.Text = ""; lblHint.Text = ""; txtMain.Focus(); };
        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Gray, Location = new Point(460, ClientSize.Height - 40), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };

        Controls.AddRange(new Control[] { tabs, lblSep, lstSep, lblEdit, txtMain, lblPrev, txtPreview, btnCopy, btnClear, lblHint });
    }

    private void AddTab(TabControl tabs, string title, string[] syms)
    {
        var page = new TabPage(title);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        foreach (var sym in syms)
        {
            var b = new Button { Text = sym, Width = 36, Height = 34, Margin = new Padding(2), Tag = sym };
            b.Click += (s, e) => InsertText(((Button)s).Tag.ToString());
            flow.Controls.Add(b);
        }
        page.Controls.Add(flow);
        tabs.TabPages.Add(page);
    }

    private void InsertText(string t)
    {
        int pos = txtMain.SelectionStart;
        txtMain.Text = txtMain.Text.Insert(pos, t);
        txtMain.SelectionStart = pos + t.Length;
        lblHint.Text = "已插入 " + t.TrimEnd('\r', '\n');
        txtMain.Focus();
    }
}
