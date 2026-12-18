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
    NumericUpDown t, r, angle, k, lenA, lenB;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "钣金展开长度计算";
        Font = Kit.UiFont;
        ClientSize = new Size(800, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("板厚 t (mm)", 20, 22, 90, 23));
        t = Kit.Number(2, 0.2m, 20, 2, 114, 19, 90); Controls.Add(t);
        Controls.Add(Kit.Label("内折弯半径 r (mm)", 224, 22, 120, 23));
        r = Kit.Number(2, 0.1m, 50, 2, 348, 19, 90); Controls.Add(r);
        Controls.Add(Kit.Label("折弯角 (°)", 20, 60, 80, 23));
        angle = Kit.Number(90, 1, 179, 1, 104, 57, 90); Controls.Add(angle);
        Controls.Add(Kit.Label("K 因子", 214, 60, 50, 23));
        k = Kit.Number(0.44m, 0.2m, 0.5m, 2, 268, 57, 80); Controls.Add(k);
        Controls.Add(Kit.Label("（冷轧钢约 0.42-0.45，不锈钢 0.45-0.5，铝 0.4-0.45）", 358, 60, 420, 23));
        Controls.Add(Kit.Label("外侧尺寸 A (mm)", 20, 98, 110, 23));
        lenA = Kit.Number(50, 0.1m, 5000, 2, 136, 95, 100); Controls.Add(lenA);
        Controls.Add(Kit.Label("外侧尺寸 B (mm)", 256, 98, 110, 23));
        lenB = Kit.Number(50, 0.1m, 5000, 2, 372, 95, 100); Controls.Add(lenB);
        err = Kit.ErrorLabel(20, 132, 740); Controls.Add(err);
        Controls.Add(Kit.Button("计算展开长", 20, 160, 120, Calc));
        res = Kit.Label("", 20, 200, 760, 50);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 258, 760, true);
        detail.Height = 340;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double th = (double)t.Value, rr = (double)r.Value, ang = (double)angle.Value, kk = (double)k.Value;
        double a = (double)lenA.Value, b = (double)lenB.Value;
        if (rr < 0 || th <= 0) { Kit.SetError(err, "板厚需大于 0。"); return; }
        double rad = ang * Math.PI / 180.0;
        double setback = (rr + th) * Math.Tan(rad / 2.0);
        double arc = rad * (rr + kk * th);
        double deduction = 2 * setback - arc;
        double flat = a + b - deduction;
        double ba = arc;
        res.Text = "展开长度 L ≈ " + flat.ToString("0.000") + " mm（折弯扣除 " + deduction.ToString("0.000") + " mm）";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("计算过程：");
        sb.AppendLine("  外尺寸之和 A+B = " + (a + b).ToString("0.000") + " mm");
        sb.AppendLine("  外侧让位（setback）= (r+t)·tan(θ/2) = " + setback.ToString("0.000") + " mm，两侧合计 " + (2 * setback).ToString("0.000") + " mm");
        sb.AppendLine("  中性层弧长（bend allowance）= θ(rad)·(r + K·t) = " + ba.ToString("0.000") + " mm");
        sb.AppendLine("  折弯扣除 BD = 2·setback − BA = " + deduction.ToString("0.000") + " mm");
        sb.AppendLine("  展开长 L = A + B − BD = " + flat.ToString("0.000") + " mm");
        sb.AppendLine();
        sb.AppendLine("参考提示：");
        sb.AppendLine("  1. K 因子随材料、r/t 比与折弯方式变化；r/t 越小，K 越接近 0.33-0.4。");
        sb.AppendLine("  2. 多折弯零件应逐弯扣除后累加，不要用总长一次性扣除。");
        sb.AppendLine("  3. 首件务必试折并实测，再修正 K 因子写入工艺卡片。");
        sb.AppendLine("  4. 折弯内半径小于板厚时，外侧易开裂，建议 r ≥ t（软料可放宽）。");
        detail.Text = sb.ToString();
    }
}
