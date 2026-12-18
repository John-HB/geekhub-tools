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
    NumericUpDown faucets, showers, toilets, washers, kitTap, pressure;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "水管管径与流量估算";
        Font = Kit.UiFont;
        ClientSize = new Size(830, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("厨房龙头", 20, 22, 66, 23));
        kitTap = Kit.Number(1m, 0, 10, 0, 88, 19, 60); Controls.Add(kitTap);
        Controls.Add(Kit.Label("洗手盆", 164, 22, 50, 23));
        faucets = Kit.Number(2m, 0, 10, 0, 216, 19, 60); Controls.Add(faucets);
        Controls.Add(Kit.Label("淋浴", 292, 22, 40, 23));
        showers = Kit.Number(1m, 0, 10, 0, 334, 19, 60); Controls.Add(showers);
        Controls.Add(Kit.Label("坐便器", 410, 22, 50, 23));
        toilets = Kit.Number(1m, 0, 10, 0, 462, 19, 60); Controls.Add(toilets);
        Controls.Add(Kit.Label("洗衣机", 538, 22, 50, 23));
        washers = Kit.Number(1m, 0, 10, 0, 590, 19, 60); Controls.Add(washers);
        Controls.Add(Kit.Label("供水压力 MPa", 20, 60, 100, 23));
        pressure = Kit.Number(0.25m, 0.05m, 0.6m, 2, 124, 57, 80); Controls.Add(pressure);
        err = Kit.ErrorLabel(216, 60, 590); Controls.Add(err);
        Controls.Add(Kit.Button("估算流量与管径", 20, 88, 130, Calc));
        res = Kit.Label("", 20, 128, 790, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 170, 790, true);
        detail.Height = 430;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double t = (double)kitTap.Value * 0.2 + (double)faucets.Value * 0.15 + (double)showers.Value * 0.2 + (double)toilets.Value * 0.1 + (double)washers.Value * 0.15;
        double q = t * 0.55;
        if (q < 0.1) q = 0.1;
        double a = (double)faucets.Value + (double)showers.Value + (double)toilets.Value + (double)washers.Value + (double)kitTap.Value;
        double dn = 15;
        double[] dns = new double[] { 15, 20, 25, 32, 40, 50 };
        foreach (double d in dns)
        {
            double v = q / 1000.0 / (Math.PI * Math.Pow(d / 2000.0, 2));
            if (v <= 1.5) { dn = d; break; }
            dn = d;
        }
        double area = Math.PI * Math.Pow(dn / 2000.0, 2);
        double vel = q / 1000.0 / area;
        res.Text = "设计流量 " + q.ToString("0.00") + " L/s（" + (q * 60).ToString("0.0") + " L/min）｜建议主管 DN" + dn.ToString("0") + "｜流速 " + vel.ToString("0.00") + " m/s";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、器具当量与同时使用率");
        sb.AppendLine("  厨房龙头 " + ((int)kitTap.Value) + " 个 ×0.20；洗手盆 " + ((int)faucets.Value) + " 个 ×0.15；淋浴 " + ((int)showers.Value) +
            " 个 ×0.20；坐便器 " + ((int)toilets.Value) + " 个 ×0.10；洗衣机 " + ((int)washers.Value) + " 台 ×0.15。");
        sb.AppendLine("  器具额定流量合计 " + t.ToString("0.00") + " L/s，按住宅同时使用系数 0.55 折减，设计流量 " + q.ToString("0.00") + " L/s。");
        sb.AppendLine("  卫生器具总数 " + a.ToString("0") + " 个。");
        sb.AppendLine();
        sb.AppendLine("二、管径选择");
        sb.AppendLine("  推荐主管 DN" + dn.ToString("0") + "，对应内径流速约 " + vel.ToString("0.00") + " m/s（住宅建议 0.6–1.5 m/s，超过 1.5 会有噪音与冲刷）。");
        sb.AppendLine("  分支：单个龙头 DN15，淋浴 DN15–20，坐便器 DN15，洗衣机 DN15，两卫以上建议分户支管 DN25。");
        sb.AppendLine("  入户总阀建议 DN25–32；燃气热水器进水 DN15，出水口勿缩径。");
        sb.AppendLine();
        sb.AppendLine("三、压力校核");
        sb.AppendLine("  供水压力 " + ((double)pressure.Value).ToString("0.00") + " MPa ≈ " + (((double)pressure.Value) * 102).ToString("0") + " 米水柱。");
        sb.AppendLine("  常规需求：龙头 0.05 MPa、淋浴 0.1 MPa、燃气热水器 0.02–0.5 MPa。");
        if ((double)pressure.Value < 0.15) sb.AppendLine("  ⚠ 压力偏低，高层或末端出水会弱，建议加装增压泵（选 0.15–0.3 MPa 扬程）。");
        if ((double)pressure.Value > 0.45) sb.AppendLine("  ⚠ 压力偏高，建议在入户加装减压阀，避免爆管与水锤。");
        sb.AppendLine();
        sb.AppendLine("四、施工提醒");
        sb.AppendLine("  · PPR 热熔管冷水用 PN2.0、热水用 PN2.5，热水管壁厚更足；");
        sb.AppendLine("  · 冷热水管间距 ≥15 cm，左热右冷，热水管在上；");
        sb.AppendLine("  · 暗埋前必须打压试验：试验压力为工作压力 1.5 倍且不低于 0.8 MPa，稳压 30 分钟压降不超过 0.05 MPa。");
        detail.Text = sb.ToString();
    }
}
