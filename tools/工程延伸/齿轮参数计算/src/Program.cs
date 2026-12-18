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
    NumericUpDown mod, z1, z2, ha, hf;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "齿轮参数计算";
        Font = Kit.UiFont;
        ClientSize = new Size(800, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("模数 m (mm)", 20, 22, 90, 23));
        mod = Kit.Number(2, 0.2m, 50, 3, 114, 19, 90); Controls.Add(mod);
        Controls.Add(Kit.Label("小齿轮齿数 z1", 224, 22, 100, 23));
        z1 = Kit.Number(20, 5, 500, 0, 328, 19, 80); Controls.Add(z1);
        Controls.Add(Kit.Label("大齿轮齿数 z2", 20, 60, 100, 23));
        z2 = Kit.Number(40, 5, 500, 0, 124, 57, 80); Controls.Add(z2);
        Controls.Add(Kit.Label("齿顶高系数", 224, 60, 80, 23));
        ha = Kit.Number(1, 0.8m, 1.2m, 2, 308, 57, 70); Controls.Add(ha);
        Controls.Add(Kit.Label("齿根高系数", 414, 60, 80, 23));
        hf = Kit.Number(1.25m, 1.0m, 1.4m, 2, 498, 57, 70); Controls.Add(hf);
        err = Kit.ErrorLabel(20, 94, 750); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 20, 122, 100, Calc));
        res = Kit.Label("", 20, 162, 760, 30);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 200, 760, true);
        detail.Height = 396;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double m = (double)mod.Value;
        int a1 = (int)z1.Value, a2 = (int)z2.Value;
        double hA = (double)ha.Value, hF = (double)hf.Value;
        if (a1 < 5 || a2 < 5) { Kit.SetError(err, "齿数过少会严重根切，建议 z ≥ 17（标准直齿）。"); return; }
        double d1 = m * a1, d2 = m * a2;
        double center = (d1 + d2) / 2.0;
        double ratio = (double)a2 / a1;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("小齿轮 z1 = " + a1 + "：分度圆 d1 = " + d1.ToString("0.000") + " mm，齿顶圆 da1 = " + (d1 + 2 * hA * m).ToString("0.000") +
            " mm，齿根圆 df1 = " + (d1 - 2 * hF * m).ToString("0.000") + " mm");
        sb.AppendLine("大齿轮 z2 = " + a2 + "：分度圆 d2 = " + d2.ToString("0.000") + " mm，齿顶圆 da2 = " + (d2 + 2 * hA * m).ToString("0.000") +
            " mm，齿根圆 df2 = " + (d2 - 2 * hF * m).ToString("0.000") + " mm");
        sb.AppendLine("标准中心距 a = (d1 + d2)/2 = " + center.ToString("0.000") + " mm");
        sb.AppendLine("传动比 i = z2/z1 = " + ratio.ToString("0.000") + "（减速 " + ratio.ToString("0.00") + ":1）");
        sb.AppendLine("齿全高 h = (2·ha* + 2·hf*)·m = " + ((2 * hA + 2 * hF) * m).ToString("0.000") + " mm");
        sb.AppendLine();
        sb.AppendLine("若小齿轮转速 n1 = 1450 rpm，则大齿轮转速 n2 ≈ " + (1450.0 / ratio).ToString("0") + " rpm");
        sb.AppendLine();
        sb.AppendLine("校核提示：");
        sb.AppendLine("  1. 标准直齿圆柱齿轮压力角 20°，实际中心距与标准值偏差会产生齿隙或干涉。");
        sb.AppendLine("  2. z < 17 会发生根切，需变位或增大齿数；高速小齿轮建议 z ≥ 20。");
        sb.AppendLine("  3. 齿轮副两轮模数与压力角必须相同，齿宽一般取 b = (6-12)·m。");
        sb.AppendLine("  4. 变位齿轮的分度圆不变，但齿顶圆、齿根圆与中心距会改变，需按变位系数重算。");
        sb.AppendLine("  5. 本工具按标准直齿轮计算，斜齿轮需用端面模数 mt = mn/cosβ。");
        detail.Text = sb.ToString();
        res.Text = "传动比 " + ratio.ToString("0.000") + "    标准中心距 " + center.ToString("0.000") + " mm";
    }
}
