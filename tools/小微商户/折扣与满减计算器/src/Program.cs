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
    NumericUpDown total, count, threshold, minus, coupon;
    ComboBox mode;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "折扣与满减计算器";
        Font = Kit.UiFont;
        ClientSize = new Size(820, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("原价合计 (元)", 20, 22, 100, 23));
        total = Kit.Number(299m, 0, 1000000, 2, 124, 19, 110); Controls.Add(total);
        Controls.Add(Kit.Label("件数", 250, 22, 40, 23));
        count = Kit.Number(2m, 1, 9999, 0, 292, 19, 70); Controls.Add(count);
        Controls.Add(Kit.Label("结算方式", 20, 60, 70, 23));
        mode = Kit.ComboBox(new string[] { "直接折扣", "满减", "满减+优惠券" }, 92, 57, 130);
        mode.SelectedIndexChanged += (s, e) => Calc(null, null);
        Controls.Add(mode);
        Controls.Add(Kit.Label("折扣率% / 满", 240, 60, 90, 23));
        threshold = Kit.Number(300m, 0, 1000000, 2, 334, 57, 100); Controls.Add(threshold);
        Controls.Add(Kit.Label("减/折扣", 20, 98, 60, 23));
        minus = Kit.Number(50m, 0, 1000000, 2, 84, 95, 100); Controls.Add(minus);
        Controls.Add(Kit.Label("优惠券 (元)", 196, 98, 80, 23));
        coupon = Kit.Number(0m, 0, 100000, 2, 280, 95, 100); Controls.Add(coupon);
        err = Kit.ErrorLabel(20, 132, 780); Controls.Add(err);
        Controls.Add(Kit.Button("计算到手价", 20, 160, 120, Calc));
        res = Kit.Label("", 20, 200, 780, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 242, 780, true);
        detail.Height = 338;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double t = (double)total.Value;
        double c = (double)count.Value;
        int m = mode.SelectedIndex;
        double pay;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、结算明细");
        sb.AppendLine("  原价合计 " + t.ToString("0.00") + " 元，共 " + c.ToString("0") + " 件，客单价 " + (c > 0 ? (t / c).ToString("0.00") : "—") + " 元。");
        if (m == 0)
        {
            double rate = (double)minus.Value;
            if (rate > 100) { Kit.SetError(err, "折扣率不能超过 100%。"); return; }
            double off = t * rate / 100.0;
            pay = t - off - (double)coupon.Value;
            sb.AppendLine("  直接折扣 " + rate.ToString("0.#") + "%：优惠 " + off.ToString("0.00") + " 元。");
        }
        else
        {
            double th = (double)threshold.Value;
            double mi = (double)minus.Value;
            if (t < th) { sb.AppendLine("  未达满 " + th.ToString("0.00") + " 减 " + mi.ToString("0.00") + " 门槛，本单不参与满减。"); pay = t; }
            else
            {
                int times = th > 0 ? (int)Math.Floor(t / th) : 1;
                if (th <= 0) times = 1;
                double off = times * mi;
                if (off > t) off = t;
                pay = t - off;
                sb.AppendLine("  满 " + th.ToString("0.00") + " 减 " + mi.ToString("0.00") + "：可叠加 " + times + " 次，优惠 " + off.ToString("0.00") + " 元。");
            }
            if (m == 2)
            {
                pay -= (double)coupon.Value;
                sb.AppendLine("  优惠券抵扣 " + ((double)coupon.Value).ToString("0.00") + " 元。");
            }
        }
        if (pay < 0) pay = 0;
        double disc = t > 0 ? (1 - pay / t) * 100 : 0;
        res.Text = "到手价 " + pay.ToString("0.00") + " 元｜整体折扣 " + disc.ToString("0.0") + "%｜省 " + (t - pay).ToString("0.00") + " 元";
        sb.AppendLine("  应付 " + pay.ToString("0.00") + " 元，整体折扣相当于 " + disc.ToString("0.0") + "%（" + (10 - disc / 10).ToString("0.0") + " 折）。");
        sb.AppendLine();
        sb.AppendLine("二、商家视角");
        sb.AppendLine("  让利 " + (t - pay).ToString("0.00") + " 元，若商品成本率 60%（成本 " + (t * 0.6).ToString("0.00") + " 元），本单毛利约 " +
            (pay - t * 0.6).ToString("0.00") + " 元，毛利率 " + (pay > 0 ? ((pay - t * 0.6) / pay * 100).ToString("0.0") + "%" : "—") + "。");
        if (pay - t * 0.6 < 0) sb.AppendLine("  ⚠ 本单已亏本，促销叠加过多，建议设置优惠上限或限制券与满减同享。");
        sb.AppendLine();
        sb.AppendLine("三、促销设计建议");
        sb.AppendLine("  · 满减门槛取客单价的 1.2–1.5 倍，能有效拉高客单；");
        sb.AppendLine("  · 满减力度控制在毛利率的 1/3 以内，避免伤利润；");
        sb.AppendLine("  · 优惠券与满减同享时，先算满减后用券，规则要写清楚；");
        sb.AppendLine("  · 阶梯满减（满 200 减 20、满 400 减 50）比单一档更容易冲高客单。");
        detail.Text = sb.ToString();
    }
}
