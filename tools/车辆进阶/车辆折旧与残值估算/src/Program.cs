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
    NumericUpDown newPrice, years, kmPerYear, mileage;
    ComboBox brand;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "车辆折旧与残值估算";
        Font = Kit.UiFont;
        ClientSize = new Size(840, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("新车落地价 万元", 20, 22, 110, 23));
        newPrice = Kit.Number(15m, 1, 500, 2, 134, 19, 90); Controls.Add(newPrice);
        Controls.Add(Kit.Label("已使用年数", 236, 22, 80, 23));
        years = Kit.Number(3m, 0, 20, 1, 320, 19, 70); Controls.Add(years);
        Controls.Add(Kit.Label("年行驶 km", 402, 22, 76, 23));
        kmPerYear = Kit.Number(15000m, 1000, 100000, 0, 484, 19, 90); Controls.Add(kmPerYear);
        Controls.Add(Kit.Label("当前总里程 km", 586, 22, 100, 23));
        mileage = Kit.Number(45000m, 0, 1000000, 0, 692, 19, 100); Controls.Add(mileage);
        Controls.Add(Kit.Label("品牌类型", 20, 60, 66, 23));
        brand = Kit.ComboBox(new string[] { "合资主流", "豪华品牌", "自主品牌", "新能源", "商用/微面" }, 88, 57, 120); Controls.Add(brand);
        err = Kit.ErrorLabel(220, 60, 600); Controls.Add(err);
        Controls.Add(Kit.Button("估算残值", 20, 88, 120, Calc));
        res = Kit.Label("", 20, 128, 800, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 170, 800, true);
        detail.Height = 430;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double p = (double)newPrice.Value;
        double y = (double)years.Value;
        double km = (double)kmPerYear.Value;
        double total = (double)mileage.Value;
        int b = brand.SelectedIndex;
        double keep;
        if (b == 1) keep = Math.Pow(0.78, y);
        else if (b == 2) keep = Math.Pow(0.75, y);
        else if (b == 3) keep = Math.Pow(0.70, y);
        else if (b == 4) keep = Math.Pow(0.75, y);
        else keep = Math.Pow(0.82, y);
        double normalKm = y * km;
        double kmFactor = 1.0;
        if (total > normalKm * 1.5) kmFactor = 0.9;
        else if (total > normalKm * 1.2) kmFactor = 0.95;
        else if (total < normalKm * 0.7) kmFactor = 1.04;
        double val = p * keep * kmFactor;
        double yearDep = y > 0 ? (p - val) / y : 0;
        res.Text = "估算残值 " + val.ToString("0.00") + " 万元｜保值率 " + (keep * kmFactor * 100).ToString("0.0") + "%｜年均折旧 " + yearDep.ToString("0.00") + " 万元";
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("一、估算过程");
        sb.AppendLine("  新车落地价 " + p.ToString("0.00") + " 万元，使用 " + y.ToString("0.0") + " 年。");
        sb.AppendLine("  品牌折旧系数：" + BrandName(b) + " 约 " + ((1 - Math.Pow(keep, 1.0 / Math.Max(y, 0.01))) * 100).ToString("0.0") + "%/年，累计保值 " + (keep * 100).ToString("0.0") + "%。");
        sb.AppendLine("  里程系数：" + (kmFactor == 1.0 ? "正常里程，无调整" : (kmFactor < 1 ? "高于/低于常规，折减 ×" : "里程偏低，上浮 ×") + kmFactor.ToString("0.00")) +
            "（当前 " + total.ToString("0") + " km，常规应为 " + normalKm.ToString("0") + " km）。");
        sb.AppendLine("  残值 = " + p.ToString("0.00") + " × " + keep.ToString("0.000") + " × " + kmFactor.ToString("0.00") + " = " + val.ToString("0.00") + " 万元。");
        sb.AppendLine();
        sb.AppendLine("二、逐年参考（按当前品牌系数，里程按常规）");
        for (int i = 1; i <= 6; i++)
        {
            double v = p * (b == 1 ? Math.Pow(0.78, i) : b == 2 ? Math.Pow(0.75, i) : b == 3 ? Math.Pow(0.70, i) : b == 4 ? Math.Pow(0.75, i) : Math.Pow(0.82, i));
            sb.AppendLine("  第 " + i + " 年：约 " + v.ToString("0.00") + " 万元（保值率 " + (v / p * 100).ToString("0.0") + "%）");
        }
        sb.AppendLine();
        sb.AppendLine("三、影响残值的关键因素");
        sb.AppendLine("  · 事故与结构件更换记录，一次大事故折 10–20%；");
        sb.AppendLine("  · 保养是否在 4S 有完整记录，缺记录折 3–8%；");
        sb.AppendLine("  · 颜色与配置：小众色、手动挡、低配折价明显；");
        sb.AppendLine("  · 新能源车受电池衰减与换代影响，3 年后折旧普遍快于燃油车；");
        sb.AppendLine("  · 出售渠道：个人直卖比车商收购通常高 5–10%，但耗时更长。");
        sb.AppendLine();
        sb.AppendLine("四、用车总成本提示");
        sb.AppendLine("  除折旧外，年均还有保险约 " + (p * 0.04).ToString("0.0") + " 万、保养 " + (0.15 + p * 0.004).ToString("0.00") + " 万、油电与停车等，三年持有成本约 " +
            ((p - val) + (p * 0.04 + 0.2) * y).ToString("0.0") + " 万元。");
        detail.Text = sb.ToString();
    }

    static string BrandName(int b)
    {
        if (b == 1) return "合资主流";
        if (b == 2) return "豪华品牌";
        if (b == 3) return "自主品牌";
        if (b == 4) return "新能源";
        return "商用/微面";
    }
}
