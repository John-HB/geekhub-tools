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
    TextBox body;
    ComboBox platform;
    NumericUpDown speed;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "文案字数与阅读时长估算";
        Font = Kit.UiFont;
        ClientSize = new Size(900, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("目标平台", 20, 22, 70, 23));
        platform = Kit.ComboBox(new string[] { "小红书正文", "抖音口播", "公众号长文", "视频号口播", "微博", "知乎回答" }, 92, 19, 150); Controls.Add(platform);
        Controls.Add(Kit.Label("口播速度 字/分", 256, 22, 110, 23));
        speed = Kit.Number(250m, 120, 400, 0, 372, 19, 80); Controls.Add(speed);
        Controls.Add(Kit.Button("统计", 466, 17, 100, Calc));
        Controls.Add(Kit.Button("清空", 576, 17, 80, (s, e) => { body.Text = ""; res.Text = ""; detail.Text = ""; }));
        err = Kit.ErrorLabel(20, 54, 860); Controls.Add(err);
        body = Kit.TextBox("", 20, 82, 860, true);
        body.Height = 300;
        body.ScrollBars = ScrollBars.Vertical;
        body.TextChanged += (s, e) => Calc(null, null);
        Controls.Add(body);
        res = Kit.Label("", 20, 394, 860, 30);
        res.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 430, 860, true);
        detail.Height = 210;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string t = body.Text;
        int cn = 0, en = 0, digit = 0, punct = 0, space = 0, lines = 0, para = 1;
        foreach (char c in t)
        {
            if (char.IsWhiteSpace(c)) { space++; if (c == '\n') lines++; continue; }
            if (c >= 0x4E00 && c <= 0x9FFF) cn++;
            else if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) en++;
            else if (char.IsDigit(c)) digit++;
            else punct++;
        }
        if (t.Trim().Length == 0) para = 0;
        foreach (string p in t.Replace("\r\n", "\n").Split('\n')) if (p.Trim().Length == 0) para++;
        int total = cn + en + digit + punct;
        double words = cn + en / 2.0 + digit / 2.0;
        double sec = words / (double)speed.Value * 60.0;
        string p0 = platform.SelectedItem == null ? "小红书正文" : platform.SelectedItem.ToString();
        int limit = 0;
        if (p0 == "小红书正文") limit = 1000;
        else if (p0 == "抖音口播") limit = 220;
        else if (p0 == "公众号长文") limit = 20000;
        else if (p0 == "视频号口播") limit = 800;
        else if (p0 == "微博") limit = 2000;
        else limit = 5000;
        res.Text = "总字符 " + total + "（汉字 " + cn + "，英文 " + en + "，数字 " + digit + "，标点 " + punct + "），口播约 " + Fmt(sec);
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("一、平台限制");
        sb.AppendLine("  " + p0 + " 建议/上限约 " + limit + " 字；" + (total > limit ? "⚠ 当前已超出约 " + (total - limit) + " 字，会被截断或折叠。" : "当前在限制内，剩余 " + (limit - total) + " 字。"));
        sb.AppendLine();
        sb.AppendLine("二、结构与可读性");
        sb.AppendLine("  段落 " + para + " 段，换行 " + lines + " 处，平均每段 " + (para > 0 ? (total / para).ToString("0") : "0") + " 字。");
        if (para <= 1 && total > 200) sb.AppendLine("  ⚠ 单段过长，建议每 2–3 句换段，手机屏更易读。");
        if (total > 0)
        {
            double commaRatio = punct > 0 ? 1.0 : 0;
            sb.AppendLine("  句读密度：每 " + (punct > 0 ? (total / punct).ToString("0.0") : "—") + " 字一个标点" + (punct == 0 ? "（建议补标点，利于口播断句）" : "。"));
        }
        sb.AppendLine();
        sb.AppendLine("三、口播节奏");
        sb.AppendLine("  按 " + ((int)speed.Value) + " 字/分估算，全篇约 " + Fmt(sec) + "。");
        sb.AppendLine("  常见平台单条时长：抖音 30–90 秒、视频号 60–180 秒、B站长视频 3–10 分钟。");
        if (sec > 180 && p0.IndexOf("口播") >= 0) sb.AppendLine("  ⚠ 超过 3 分钟，建议拆成系列或压缩到 90 秒内。");
        sb.AppendLine();
        sb.AppendLine("四、优化建议");
        sb.AppendLine("  · 开头 3 秒/前 2 行必须给结论或冲突，别铺垫；");
        sb.AppendLine("  · 每 100 字留一个停顿点（标点或换行），方便口播换气；");
        sb.AppendLine("  · 数字与专有名词控制在 10 个以内，过多会打断听感；");
        sb.AppendLine("  · 结尾加一句明确的行动指令（关注/收藏/评论区留言）。");
        detail.Text = sb.ToString();
    }

    static string Fmt(double sec)
    {
        int m = (int)(sec / 60);
        int s = (int)Math.Round(sec - m * 60);
        if (s == 60) { m++; s = 0; }
        return m > 0 ? m + " 分 " + s + " 秒" : s + " 秒";
    }
}
