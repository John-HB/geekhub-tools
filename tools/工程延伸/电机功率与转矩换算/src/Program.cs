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
    NumericUpDown power, speed, volt, cos, eff;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "电机功率与转矩换算";
        Font = Kit.UiFont;
        ClientSize = new Size(800, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("功率 P (kW)", 20, 22, 90, 23));
        power = Kit.Number(7.5m, 0.05m, 2000, 3, 116, 19, 90); Controls.Add(power);
        Controls.Add(Kit.Label("转速 n (rpm)", 226, 22, 90, 23));
        speed = Kit.Number(1450, 100, 20000, 0, 322, 19, 90); Controls.Add(speed);
        Controls.Add(Kit.Label("额定电压 (V)", 20, 60, 90, 23));
        volt = Kit.Number(380, 24, 12000, 0, 116, 57, 90); Controls.Add(volt);
        Controls.Add(Kit.Label("功率因数 cosφ", 226, 60, 100, 23));
        cos = Kit.Number(0.85m, 0.3m, 1.0m, 2, 332, 57, 80); Controls.Add(cos);
        Controls.Add(Kit.Label("效率 η", 20, 98, 60, 23));
        eff = Kit.Number(0.90m, 0.5m, 1.0m, 2, 86, 95, 80); Controls.Add(eff);
        err = Kit.ErrorLabel(20, 132, 750); Controls.Add(err);
        Controls.Add(Kit.Button("换算", 20, 160, 100, Calc));
        res = Kit.Label("", 20, 200, 760, 30);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 238, 760, true);
        detail.Height = 356;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double p = (double)power.Value, n = (double)speed.Value, u = (double)volt.Value;
        double cf = (double)cos.Value, ef = (double)eff.Value;
        if (n <= 0 || u <= 0) { Kit.SetError(err, "转速与电压需大于 0。"); return; }
        double t = 9550 * p / n;
        double i3 = p * 1000 / (Math.Sqrt(3) * u * cf * ef);
        double i1 = p * 1000 / (u * cf * ef);
        double slipNote = n % 3000 == 0 ? 3000 : (n > 2900 ? 3000 : n > 1400 ? 1500 : n > 900 ? 1000 : n > 700 ? 750 : 600);
        res.Text = "额定转矩 T ≈ " + t.ToString("0.00") + " N·m    三相电流 I ≈ " + i3.ToString("0.00") + " A";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("公式：");
        sb.AppendLine("  转矩 T = 9550 × P(kW) / n(rpm) → 9550 × " + p + " / " + n + " = " + t.ToString("0.00") + " N·m");
        sb.AppendLine("  三相电流 I = P×1000 / (√3 × U × cosφ × η) = " + i3.ToString("0.00") + " A");
        sb.AppendLine("  单相电流 I = P×1000 / (U × cosφ × η) = " + i1.ToString("0.00") + " A（仅参考）");
        sb.AppendLine();
        sb.AppendLine("启动与保护参考：");
        sb.AppendLine("  1. 直接启动电流约为额定 5-7 倍，选断路器按额定电流 1.5-2.5 倍，接触器按 AC-3 类别选型。");
        sb.AppendLine("  2. 星三角启动可将启动电流降到 1/3，但启动转矩也降到 1/3，只适合空载/轻载启动。");
        sb.AppendLine("  3. 变频器选型按额定电流而非功率，重载启动需放大一档。");
        sb.AppendLine("  4. 4 极电机同步转速 1500 rpm，额定约 1450 rpm（转差率约 3%）；2 极约 2900 rpm。");
        sb.AppendLine();
        sb.AppendLine("常用对照（同功率下转速越低，转矩越大）：");
        sb.AppendLine("  2 极 ≈ 2900 rpm：T ≈ " + (9550 * p / 2900).ToString("0.00") + " N·m");
        sb.AppendLine("  4 极 ≈ 1450 rpm：T ≈ " + (9550 * p / 1450).ToString("0.00") + " N·m");
        sb.AppendLine("  6 极 ≈ 960 rpm：T ≈ " + (9550 * p / 960).ToString("0.00") + " N·m");
        detail.Text = sb.ToString();
    }
}
