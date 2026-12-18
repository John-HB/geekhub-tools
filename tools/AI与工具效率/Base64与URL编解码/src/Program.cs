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
    ComboBox mode;
    Label err;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "Base64与URL编解码";
        Font = Kit.UiFont;
        ClientSize = new Size(900, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("模式", 20, 22, 40, 23));
        mode = Kit.ComboBox(new string[] { "Base64 编码", "Base64 解码", "URL 编码", "URL 解码", "Base64 URL 安全编码" }, 62, 19, 180);
        Controls.Add(mode);
        Controls.Add(Kit.Button("转换 ↓", 260, 17, 100, Run));
        Controls.Add(Kit.Button("交换上下", 370, 17, 100, Swap));
        Controls.Add(Kit.Button("复制结果", 480, 17, 100, Copy));
        Controls.Add(Kit.Button("清空", 590, 17, 80, (s, e) => { src.Text = ""; dst.Text = ""; }));
        err = Kit.ErrorLabel(20, 52, 860); Controls.Add(err);
        Controls.Add(Kit.Label("原文", 20, 80, 40, 23));
        src = Kit.TextBox("", 20, 106, 860, true);
        src.Height = 230;
        src.ScrollBars = ScrollBars.Vertical;
        src.TextChanged += (s, e) => Auto();
        Controls.Add(src);
        Controls.Add(Kit.Label("结果", 20, 346, 40, 23));
        dst = Kit.TextBox("", 20, 372, 860, true);
        dst.Height = 220;
        dst.ScrollBars = ScrollBars.Vertical;
        dst.ReadOnly = true;
        Controls.Add(dst);
        Label tip = Kit.Label("提示：Base64 结果为标准 UTF-8 编码；URL 编码按 UTF-8 再做百分号转义。解码失败会给出原因，不会破坏原文。", 20, 600, 860, 30);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        Auto();
    }

    void Auto()
    {
        if (src.Text.Length > 0 && src.Text.Length < 200000) Run(null, null);
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string t = src.Text;
        if (t.Length == 0) { dst.Text = ""; return; }
        int m = mode.SelectedIndex;
        try
        {
            if (m == 0) dst.Text = Convert.ToBase64String(Encoding.UTF8.GetBytes(t));
            else if (m == 1) dst.Text = Encoding.UTF8.GetString(Convert.FromBase64String(Clean(t)));
            else if (m == 2) dst.Text = Uri.EscapeDataString(t);
            else if (m == 3) dst.Text = Uri.UnescapeDataString(t);
            else dst.Text = Convert.ToBase64String(Encoding.UTF8.GetBytes(t)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }
        catch (FormatException)
        {
            dst.Text = "";
            Kit.SetError(err, "Base64 解码失败：内容含非法字符或长度不是 4 的倍数，请检查是否复制完整。");
        }
        catch (Exception ex)
        {
            dst.Text = "";
            Kit.SetError(err, "转换失败：" + ex.Message);
        }
    }

    static string Clean(string s)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char c in s)
        {
            if (c == ' ' || c == '\r' || c == '\n' || c == '\t') continue;
            sb.Append(c == '-' ? '+' : (c == '_' ? '/' : c));
        }
        string r = sb.ToString();
        int pad = r.Length % 4;
        if (pad == 2) r += "==";
        else if (pad == 3) r += "=";
        return r;
    }

    void Swap(object sender, EventArgs e)
    {
        string t = src.Text;
        src.Text = dst.Text;
        dst.Text = t;
    }

    void Copy(object sender, EventArgs e)
    {
        if (dst.Text.Length == 0) { Kit.SetError(err, "结果为空，无可复制内容。"); return; }
        Clipboard.SetText(dst.Text);
        Kit.SetError(err, "已复制 " + dst.Text.Length + " 个字符到剪贴板。");
    }
}
