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
    ComboBox platform;
    NumericUpDown w, h, fontPx;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "封面尺寸与安全区检查";
        Font = Kit.UiFont;
        ClientSize = new Size(840, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("平台", 20, 22, 40, 23));
        platform = Kit.ComboBox(new string[] { "小红书(3:4)", "抖音竖版(9:16)", "B站横版(16:9)", "视频号(6:7)", "公众号首图(2.35:1)" }, 62, 19, 190);
        platform.SelectedIndexChanged += (s, e) => Preset();
        Controls.Add(platform);
        Controls.Add(Kit.Label("宽 px", 270, 22, 50, 23));
        w = Kit.Number(1080m, 200, 8000, 0, 322, 19, 80); Controls.Add(w);
        Controls.Add(Kit.Label("高 px", 418, 22, 50, 23));
        h = Kit.Number(1440m, 200, 8000, 0, 470, 19, 80); Controls.Add(h);
        Controls.Add(Kit.Label("正文字号 px", 566, 22, 90, 23));
        fontPx = Kit.Number(48m, 10, 200, 0, 664, 19, 70); Controls.Add(fontPx);
        err = Kit.ErrorLabel(20, 56, 800); Controls.Add(err);
        Controls.Add(Kit.Button("检查安全区", 20, 84, 120, Check));
        res = Kit.Label("", 20, 122, 800, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 164, 800, true);
        detail.Height = 432;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Preset();
        Check(null, null);
    }

    void Preset()
    {
        int i = platform.SelectedIndex;
        if (i == 0) { w.Value = 1080; h.Value = 1440; }
        else if (i == 1) { w.Value = 1080; h.Value = 1920; }
        else if (i == 2) { w.Value = 1920; h.Value = 1080; }
        else if (i == 3) { w.Value = 1080; h.Value = 1260; }
        else { w.Value = 2350; h.Value = 1000; }
    }

    void Check(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double W = (double)w.Value, H = (double)h.Value, F = (double)fontPx.Value;
        double ratio = W / H;
        string p = platform.SelectedItem == null ? "小红书(3:4)" : platform.SelectedItem.ToString();
        double safeTop = 0, safeBottom = 0, safeSide = 0;
        if (p.StartsWith("小红书")) { safeTop = H * 0.03; safeBottom = H * 0.12; safeSide = W * 0.05; }
        else if (p.StartsWith("抖音")) { safeTop = H * 0.14; safeBottom = H * 0.28; safeSide = W * 0.06; }
        else if (p.StartsWith("B站")) { safeTop = H * 0.04; safeBottom = H * 0.14; safeSide = W * 0.05; }
        else if (p.StartsWith("视频号")) { safeTop = H * 0.05; safeBottom = H * 0.15; safeSide = W * 0.05; }
        else { safeTop = H * 0.04; safeBottom = H * 0.10; safeSide = W * 0.04; }
        double safeW = W - safeSide * 2, safeH = H - safeTop - safeBottom;
        int lineChars = (int)Math.Floor(safeW / F);
        int lineRows = (int)Math.Floor(safeH / (F * 1.4));
        res.Text = p + "：" + W.ToString("0") + "×" + H.ToString("0") + "（" + ratio.ToString("0.00") + ":1）安全区 " + safeW.ToString("0") + "×" + safeH.ToString("0") + " px";
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("一、画布与比例");
        sb.AppendLine("  当前尺寸 " + W.ToString("0") + "×" + H.ToString("0") + " px，比例 " + ratio.ToString("0.00") + ":1。");
        double expect = p.StartsWith("小红书") ? 0.75 : p.StartsWith("抖音") ? 0.5625 : p.StartsWith("B站") ? 1.7778 : p.StartsWith("视频号") ? 0.8571 : 2.35;
        sb.AppendLine("  推荐比例 " + expect.ToString("0.00") + ":1；" + (Math.Abs(ratio - expect) < 0.02 ? "当前比例符合要求。" : "当前比例偏离推荐值，平台可能自动裁切。"));
        if (W < 1080 && ratio < 1.2) sb.AppendLine("  宽度低于 1080 px 在高清屏会发虚，建议按 1080 起做。");
        sb.AppendLine();
        sb.AppendLine("二、安全区（避开平台 UI 遮挡）");
        sb.AppendLine("  上边距 " + safeTop.ToString("0") + " px，下边距 " + safeBottom.ToString("0") + " px，左右各 " + safeSide.ToString("0") + " px。");
        sb.AppendLine("  可用文字区 " + safeW.ToString("0") + "×" + safeH.ToString("0") + " px。");
        sb.AppendLine();
        sb.AppendLine("三、文字容量");
        sb.AppendLine("  按 " + F.ToString("0") + " px 字号，单行最多约 " + lineChars + " 个汉字，最多 " + lineRows + " 行（行高 1.4 倍）。");
        sb.AppendLine("  建议主标题 ≤ " + Math.Max(6, lineChars / 2) + " 字、副标题 ≤ " + Math.Max(10, lineChars) + " 字，最多 3 行。");
        if (F < 36 && W >= 1080) sb.AppendLine("  ⚠ 手机缩略图下 " + F.ToString("0") + " px 字偏小，主标题建议 ≥ 48 px。");
        sb.AppendLine();
        sb.AppendLine("四、检查清单");
        sb.AppendLine("  · 主体（人脸/产品）置于安全区内，不被底部文案条压住；");
        sb.AppendLine("  · 四角不要放关键信息，圆角裁切会切掉；");
        sb.AppendLine("  · 对比度足够：浅底用深字、深底用白字并加描边；");
        sb.AppendLine("  · 同一账号封面风格统一（字体、字号、色板不超过 3 色）；");
        sb.AppendLine("  · 导出 PNG（含文字）或 JPG 质量 90 以上，避免二次压缩糊字。");
        detail.Text = sb.ToString();
    }
}
