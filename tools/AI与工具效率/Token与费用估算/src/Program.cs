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
    TextBox body, outTok;
    ComboBox model;
    NumericUpDown calls, outChars;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "Token 与费用估算";
        Font = Kit.UiFont;
        ClientSize = new Size(900, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("模型", 20, 22, 40, 23));
        model = Kit.ComboBox(new string[] { "GPT-4o", "GPT-4o mini", "Claude Sonnet", "DeepSeek V3", "豆包 Pro", "通义千问 Max", "自定义" }, 62, 19, 150);
        model.SelectedIndexChanged += (s, e) => Calc(null, null);
        Controls.Add(model);
        Controls.Add(Kit.Label("调用次数", 226, 22, 70, 23));
        calls = Kit.Number(1m, 1, 1000000, 0, 300, 19, 80); Controls.Add(calls);
        Controls.Add(Kit.Label("预计输出字数", 394, 22, 100, 23));
        outChars = Kit.Number(500m, 0, 1000000, 0, 498, 19, 90); Controls.Add(outChars);
        err = Kit.ErrorLabel(20, 56, 860); Controls.Add(err);
        Controls.Add(Kit.Label("输入内容（粘贴提示词或文本）", 20, 84, 220, 23));
        body = Kit.TextBox("", 20, 112, 860, true);
        body.Height = 250;
        body.ScrollBars = ScrollBars.Vertical;
        body.TextChanged += (s, e) => Calc(null, null);
        Controls.Add(body);
        res = Kit.Label("", 20, 374, 860, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 416, 860, true);
        detail.Height = 200;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    static void Price(string m, out double inP, out double outP, out string note)
    {
        if (m == "GPT-4o") { inP = 2.5; outP = 10; note = "参考 OpenAI 公开定价（每百万 token，美元）"; }
        else if (m == "GPT-4o mini") { inP = 0.15; outP = 0.6; note = "参考 OpenAI 公开定价（每百万 token，美元）"; }
        else if (m == "Claude Sonnet") { inP = 3; outP = 15; note = "参考 Anthropic 公开定价（每百万 token，美元）"; }
        else if (m == "DeepSeek V3") { inP = 0.27; outP = 1.1; note = "参考 DeepSeek 公开定价（每百万 token，美元）"; }
        else if (m == "豆包 Pro") { inP = 0.11; outP = 0.28; note = "按人民币约 0.8 / 2 元每百万 token 折算（美元）"; }
        else if (m == "通义千问 Max") { inP = 0.33; outP = 1.0; note = "按人民币约 2.4 / 7.2 元每百万 token 折算（美元）"; }
        else { inP = 1; outP = 3; note = "自定义占位价，请按实际计费修改"; }
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string t = body.Text;
        int cn = 0, other = 0;
        foreach (char c in t)
        {
            if (char.IsWhiteSpace(c)) continue;
            if (c >= 0x4E00 && c <= 0x9FFF) cn++; else other++;
        }
        double inTok = cn / 1.5 + other / 4.0;
        double outPer = (double)outChars.Value / 1.5;
        double n = (double)calls.Value;
        double inAll = inTok * n, outAll = outPer * n;
        string m = model.SelectedItem == null ? "GPT-4o" : model.SelectedItem.ToString();
        double pin, pout;
        string note;
        Price(m, out pin, out pout, out note);
        double cost = inAll / 1000000.0 * pin + outAll / 1000000.0 * pout;
        res.Text = "单次输入约 " + ((int)inTok) + " token｜单次输出约 " + ((int)outPer) + " token｜" + n.ToString("0") + " 次合计约 " +
            ((int)(inAll + outAll)) + " token，费用约 $" + cost.ToString("0.0000") + "（¥" + (cost * 7.2).ToString("0.000") + "）";
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("一、Token 估算口径");
        sb.AppendLine("  汉字 " + cn + " 个按 1.5 字/token，其他字符 " + other + " 个按 4 字符/token 估算。");
        sb.AppendLine("  单次输入 " + ((int)inTok) + " token，单次输出 " + ((int)outPer) + " token（按 " + ((int)outChars.Value) + " 字折算）。");
        sb.AppendLine("  调用 " + n.ToString("0") + " 次 → 输入 " + ((int)inAll) + "，输出 " + ((int)outAll) + " token。");
        sb.AppendLine();
        sb.AppendLine("二、费用");
        sb.AppendLine("  " + m + "：输入 $" + pin.ToString("0.###") + " / 百万 token，输出 $" + pout.ToString("0.###") + " / 百万 token。");
        sb.AppendLine("  输入费用 $" + (inAll / 1000000.0 * pin).ToString("0.0000") + "，输出费用 $" + (outAll / 1000000.0 * pout).ToString("0.0000") + "，合计 $" + cost.ToString("0.0000") + "。");
        sb.AppendLine("  按 1 美元 ≈ 7.2 元折算约 ¥" + (cost * 7.2).ToString("0.000") + "。");
        sb.AppendLine("  说明：" + note + "；实际以官方计费为准，缓存命中与批量接口通常另有折扣。");
        sb.AppendLine();
        sb.AppendLine("三、省 token 的做法");
        sb.AppendLine("  · 长文档先摘要再喂模型，避免整篇重复传入；");
        sb.AppendLine("  · 固定系统提示可启用上下文缓存，命中价格常为 1/10；");
        sb.AppendLine("  · 输出长度用 max_tokens 限制，比事后截断更省钱；");
        sb.AppendLine("  · 高频简单任务用 mini/小模型，复杂推理再切大模型；");
        sb.AppendLine("  · 批量离线任务走 Batch 接口，普遍 5 折。");
        detail.Text = sb.ToString();
    }
}
