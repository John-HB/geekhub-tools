using System;
using System.Drawing;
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
    NumericUpDown power, len;
    ComboBox phase, wire, method;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "电线线径与载流量选型";
        Font = Kit.UiFont;
        ClientSize = new Size(830, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("负载功率 W", 20, 22, 90, 23));
        power = Kit.Number(3000m, 1, 200000, 0, 114, 19, 110); Controls.Add(power);
        Controls.Add(Kit.Label("相数", 236, 22, 40, 23));
        phase = Kit.ComboBox(new string[] { "单相 220V", "三相 380V" }, 278, 19, 110); Controls.Add(phase);
        Controls.Add(Kit.Label("线材", 400, 22, 40, 23));
        wire = Kit.ComboBox(new string[] { "铜芯", "铝芯" }, 442, 19, 90); Controls.Add(wire);
        Controls.Add(Kit.Label("线路长度 m", 20, 60, 80, 23));
        len = Kit.Number(20m, 1, 300, 0, 104, 57, 80); Controls.Add(len);
        Controls.Add(Kit.Label("敷设方式", 196, 60, 66, 23));
        method = Kit.ComboBox(new string[] { "穿管暗敷", "明敷", "桥架" }, 264, 57, 110); Controls.Add(method);
        err = Kit.ErrorLabel(20, 94, 790); Controls.Add(err);
        Controls.Add(Kit.Button("计算选型", 20, 122, 110, Calc));
        res = Kit.Label("", 20, 162, 790, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 204, 790, true);
        detail.Height = 396;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double p = (double)power.Value;
        bool three = phase.SelectedIndex == 1;
        bool copper = wire.SelectedIndex == 0;
        double v = three ? 380 : 220;
        double pf = 0.85;
        double cur = three ? p / (1.732 * v * pf) : p / (v * pf);
        double[] sizes = new double[] { 1.5, 2.5, 4, 6, 10, 16, 25, 35, 50, 70, 95 };
        double[] cu = new double[] { 16, 23, 30, 40, 55, 75, 95, 120, 145, 175, 210 };
        double[] al = new double[] { 12, 17, 23, 30, 42, 57, 72, 90, 110, 135, 160 };
        double k = method.SelectedIndex == 0 ? 0.8 : (method.SelectedIndex == 1 ? 1.0 : 0.9);
        double need = cur * 1.25;
        double size = sizes[sizes.Length - 1];
        double amp = 0;
        for (int i = 0; i < sizes.Length; i++)
        {
            double cap = (copper ? cu[i] : al[i]) * k;
            if (cap >= need) { size = sizes[i]; amp = cap; break; }
        }
        double drop = (copper ? 0.0175 : 0.0283) * 2 * (double)len.Value * cur / size;
        double dropPct = drop / v * 100;
        double brk = 16;
        double[] brks = new double[] { 6, 10, 16, 20, 25, 32, 40, 50, 63, 80, 100, 125, 160, 200 };
        foreach (double b in brks) if (b >= cur * 1.1) { brk = b; break; }
        res.Text = "工作电流 " + cur.ToString("0.0") + " A｜建议 " + (copper ? "铜" : "铝") + "芯 " + size.ToString("0.#") + " mm²（载流量约 " +
            amp.ToString("0") + " A）｜断路器 " + brk.ToString("0") + " A";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、负载与电流");
        sb.AppendLine("  功率 " + p.ToString("0") + " W，" + (three ? "三相 380V" : "单相 220V") + "，功率因数取 0.85。");
        sb.AppendLine("  计算电流 I = " + cur.ToString("0.00") + " A；按 1.25 倍安全系数选线，需 " + need.ToString("0.0") + " A 载流量。");
        sb.AppendLine();
        sb.AppendLine("二、选型结果");
        sb.AppendLine("  线径 " + size.ToString("0.#") + " mm²（" + (copper ? "铜" : "铝") + "芯，" + method.SelectedItem + "，载流量修正后约 " + amp.ToString("0") + " A）。");
        sb.AppendLine("  断路器 " + brk.ToString("0") + " A（应满足：负载电流 < 断路器 < 导线载流量）。");
        sb.AppendLine("  电压降约 " + drop.ToString("0.0") + " V（" + dropPct.ToString("0.00") + "%）" + (dropPct > 5 ? "，⚠ 超过 5%，建议加粗一档线径。" : "，在 5% 允许范围内。"));
        sb.AppendLine();
        sb.AppendLine("三、常用对照（铜芯穿管，参考）");
        sb.AppendLine("  1.5 mm² ≈ 16 A（约 3.5 kW 单相）；2.5 mm² ≈ 23 A（约 5 kW）；4 mm² ≈ 30 A（约 6.6 kW）；");
        sb.AppendLine("  6 mm² ≈ 40 A（约 8.8 kW）；10 mm² ≈ 55 A（约 12 kW）；16 mm² ≈ 75 A（约 16 kW）。");
        sb.AppendLine();
        sb.AppendLine("四、安全提醒");
        sb.AppendLine("  · 空调、热水器、烤箱等大功率电器必须单独回路，禁止与插座混用；");
        sb.AppendLine("  · 卫生间、厨房回路必须加 30 mA 漏电保护；");
        sb.AppendLine("  · 铝线与铜线不得直接绞接，须用专用接线端子；");
        sb.AppendLine("  · 以上为估算，实际施工须由持证电工按当地规范（GB 50054）核算并验收。");
        detail.Text = sb.ToString();
    }
}
