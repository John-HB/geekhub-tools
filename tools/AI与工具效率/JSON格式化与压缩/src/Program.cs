using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

public static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += Kit.GlobalException;
        AppDomain.CurrentDomain.UnhandledException += Kit.DomainException;
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    TextBox src, dst;
    NumericUpDown indent;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "JSON 格式化与压缩";
        Font = Kit.UiFont;
        ClientSize = new Size(920, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("缩进空格", 20, 22, 66, 23));
        indent = Kit.Number(2m, 0, 8, 0, 88, 19, 60); Controls.Add(indent);
        Controls.Add(Kit.Button("格式化", 166, 17, 100, Format));
        Controls.Add(Kit.Button("压缩成一行", 276, 17, 110, Minify));
        Controls.Add(Kit.Button("校验并统计", 396, 17, 110, Validate));
        Controls.Add(Kit.Button("复制结果", 516, 17, 100, Copy));
        Controls.Add(Kit.Button("清空", 626, 17, 80, (s, e) => { src.Text = ""; dst.Text = ""; stat.Text = ""; }));
        err = Kit.ErrorLabel(20, 52, 880); Controls.Add(err);
        stat = Kit.Label("", 20, 78, 880, 24); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        Controls.Add(Kit.Label("原文", 20, 106, 40, 23));
        src = Kit.TextBox("", 20, 132, 440, true);
        src.Height = 500;
        src.ScrollBars = ScrollBars.Vertical;
        Controls.Add(src);
        Controls.Add(Kit.Label("结果", 476, 106, 40, 23));
        dst = Kit.TextBox("", 476, 132, 424, true);
        dst.Height = 500;
        dst.ScrollBars = ScrollBars.Vertical;
        dst.ReadOnly = true;
        Controls.Add(dst);
        Label tip = Kit.Label("说明：本工具只做排版与基础校验，不修复非法 JSON；字符串内的转义与 Unicode 会原样保留。", 20, 638, 880, 24);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
    }

    void Format(object sender, EventArgs e)
    {
        Run(true);
    }

    void Minify(object sender, EventArgs e)
    {
        Run(false);
    }

    void Run(bool pretty)
    {
        Kit.SetError(err, "");
        string t = src.Text;
        if (t.Trim().Length == 0) { Kit.SetError(err, "请先粘贴 JSON 文本。"); return; }
        try
        {
            StringBuilder sb = new StringBuilder();
            int depth = 0;
            bool inStr = false, esc = false;
            string ind = new string(' ', (int)indent.Value);
            foreach (char c in t)
            {
                if (inStr)
                {
                    sb.Append(c);
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') inStr = false;
                    continue;
                }
                if (c == '"') { inStr = true; sb.Append(c); continue; }
                if (c == '{' || c == '[')
                {
                    sb.Append(c);
                    depth++;
                    if (pretty) sb.Append("\r\n").Append(Rep(ind, depth));
                    continue;
                }
                if (c == '}' || c == ']')
                {
                    depth--;
                    if (pretty) sb.Append("\r\n").Append(Rep(ind, depth));
                    sb.Append(c);
                    continue;
                }
                if (c == ',')
                {
                    sb.Append(c);
                    if (pretty) sb.Append("\r\n").Append(Rep(ind, depth));
                    continue;
                }
                if (c == ':')
                {
                    sb.Append(pretty ? ": " : ":");
                    continue;
                }
                if (char.IsWhiteSpace(c)) continue;
                sb.Append(c);
            }
            dst.Text = sb.ToString();
            stat.Text = "已" + (pretty ? "格式化" : "压缩") + "，输出 " + dst.Text.Length + " 字符。";
        }
        catch (Exception ex)
        {
            Kit.SetError(err, "处理失败：" + ex.Message);
        }
    }

    static string Rep(string ind, int n)
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < n; i++) sb.Append(ind);
        return sb.ToString();
    }

    void Validate(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string t = src.Text;
        if (t.Trim().Length == 0) { Kit.SetError(err, "请先粘贴 JSON 文本。"); return; }
        int b1 = 0, b2 = 0, q = 0;
        bool inStr = false, esc = false;
        int line = 1, col = 0;
        int badLine = 0;
        foreach (char c in t)
        {
            col++;
            if (c == '\n') { line++; col = 0; }
            if (inStr)
            {
                if (esc) esc = false;
                else if (c == '\\') esc = true;
                else if (c == '"') inStr = false;
                continue;
            }
            if (c == '"') { inStr = true; q++; }
            else if (c == '{') b1++;
            else if (c == '}') { b1--; if (b1 < 0 && badLine == 0) badLine = line; }
            else if (c == '[') b2++;
            else if (c == ']') { b2--; if (b2 < 0 && badLine == 0) badLine = line; }
        }
        int keys = 0;
        foreach (char c in t) if (c == ':') keys++;
        StringBuilder sb = new StringBuilder();
        sb.Append("字符 ").Append(t.Length).Append("，行 ").Append(line).Append("，引号 ").Append(q).Append("，冒号 ").Append(keys).Append("；");
        sb.Append("花括号平衡 ").Append(b1 == 0 ? "正常" : "异常（差 " + b1 + "）").Append("，方括号 ");
        sb.Append(b2 == 0 ? "正常" : "异常（差 " + b2 + "）").Append("；");
        sb.Append("字符串 ").Append(inStr ? "未闭合" : "已闭合").Append("。");
        if (badLine > 0) sb.Append(" 第 ").Append(badLine).Append(" 行出现多余的闭合符号。");
        stat.Text = sb.ToString();
        if (b1 != 0 || b2 != 0 || inStr || badLine > 0) Kit.SetError(err, "结构不完整，请检查括号配对与引号闭合。");
    }

    void Copy(object sender, EventArgs e)
    {
        if (dst.Text.Length == 0) { Kit.SetError(err, "结果为空。"); return; }
        Clipboard.SetText(dst.Text);
        Kit.SetError(err, "已复制到剪贴板。");
    }
}
