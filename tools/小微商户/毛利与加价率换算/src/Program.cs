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
    NumericUpDown cost, price;
    TextBox extra;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "毛利与加价率换算";
        Font = Kit.UiFont;
        ClientSize = new Size(800, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("成本价 (元)", 20, 22, 90, 23));
        cost = Kit.Number(100m, 0, 1000000, 2, 116, 19, 110); Controls.Add(cost);
        Controls.Add(Kit.Label("售价 (元)", 244, 22, 70, 23));
        price = Kit.Number(150m, 0, 1000000, 2, 318, 19, 110); Controls.Add(price);
        Controls.Add(Kit.Label("其他变动成本 (元)", 446, 22, 120, 23));
        extra = Kit.TextBox("0", 570, 19, 90, false); Controls.Add(extra);
        err = Kit.ErrorLabel(20, 56, 760); Controls.Add(err);
        Controls.Add(Kit.Button("换算", 20, 84, 110, Calc));
        Controls.Add(Kit.Button("按目标毛利率反推", 140, 84, 160, Reverse));
        res = Kit.Label("", 20, 124, 760, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 166, 760, true);
        detail.Height = 414;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double c = (double)cost.Value;
        double p = (double)price.Value;
        double ex;
        if (!double.TryParse(extra.Text.Trim(), out ex)) ex = 0;
        if (c <= 0) { Kit.SetError(err, "成本价需大于 0。"); return; }
        double full = c + ex;
        double gross = p - full;
        double rate = gross / p * 100;
        double markup = gross / full * 100;
        res.Text = "毛利 " + gross.ToString("0.00") + " 元｜毛利率 " + rate.ToString("0.0") + "%｜加价率 " + markup.ToString("0.0") + "%";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、基础结果");
        sb.AppendLine("  成本 " + c.ToString("0.00") + " 元，其他变动成本 " + ex.ToString("0.00") + " 元，总成本 " + full.ToString("0.00") + " 元。");
        sb.AppendLine("  售价 " + p.ToString("0.00") + " 元 → 毛利 " + gross.ToString("0.00") + " 元。");
        sb.AppendLine("  毛利率（毛利/售价）= " + rate.ToString("0.0") + "%；加价率（毛利/成本）= " + markup.ToString("0.0") + "%。");
        sb.AppendLine("  两者换算：毛利率 = 加价率 / (1 + 加价率)；加价率 = 毛利率 / (1 − 毛利率)。");
        sb.AppendLine();
        sb.AppendLine("二、保本与盈亏");
        if (gross < 0) sb.AppendLine("  ⚠ 当前售价低于成本，每卖一件亏 " + Math.Abs(gross).ToString("0.00") + " 元。");
        else sb.AppendLine("  保本售价（不含固定费用摊销）= " + full.ToString("0.00") + " 元。");
        sb.AppendLine("  固定费用（房租人工）另需摊销到每件，毛利率需覆盖摊销后才真正盈利。");
        sb.AppendLine();
        sb.AppendLine("三、行业常见区间（参考）");
        sb.AppendLine("  餐饮堂食 55–65%，零售百货 25–40%，生鲜 15–25%，服装 50–65%，美妆 60–75%，便利店 20–30%。");
        sb.AppendLine("  毛利率低于 20% 且客单价低时，需靠高周转或附加服务维持。");
        sb.AppendLine();
        sb.AppendLine("四、调价测算");
        sb.AppendLine("  售价 +10% → " + (p * 1.1).ToString("0.00") + " 元，毛利率 " + ((p * 1.1 - full) / (p * 1.1) * 100).ToString("0.0") + "%");
        sb.AppendLine("  售价 −10% → " + (p * 0.9).ToString("0.00") + " 元，毛利率 " + ((p * 0.9 - full) / (p * 0.9) * 100).ToString("0.0") + "%");
        sb.AppendLine("  折扣 8 折 → " + (p * 0.8).ToString("0.00") + " 元，毛利率 " + ((p * 0.8 - full) / (p * 0.8) * 100).ToString("0.0") + "%（促销前先确认仍为正毛利）");
        detail.Text = sb.ToString();
    }

    void Reverse(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double c = (double)cost.Value;
        double ex;
        if (!double.TryParse(extra.Text.Trim(), out ex)) ex = 0;
        double full = c + ex;
        if (full <= 0) { Kit.SetError(err, "成本需大于 0。"); return; }
        double[] targets = new double[] { 20, 30, 40, 50, 60, 70 };
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("按目标毛利率反推售价（总成本 " + full.ToString("0.00") + " 元）：");
        sb.AppendLine();
        foreach (double t in targets)
        {
            double p = full / (1 - t / 100);
            sb.AppendLine("  毛利率 " + t.ToString("0") + "% → 售价 " + p.ToString("0.00") + " 元，加价率 " + ((p - full) / full * 100).ToString("0.0") + "%");
        }
        sb.AppendLine();
        sb.AppendLine("公式：售价 = 成本 ÷ (1 − 目标毛利率)。");
        sb.AppendLine("注意：此价格未包含固定费用摊销、平台佣金与运费，实际定价需再加 5–15% 缓冲。");
        detail.Text = sb.ToString();
        res.Text = "已按 20%–70% 目标毛利率反推售价，见下方明细";
    }
}
