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
    NumericUpDown d1, d2, c, n1;
    ComboBox type;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "皮带轮传动比与带长计算";
        Font = Kit.UiFont;
        ClientSize = new Size(800, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("主动轮直径 D1 (mm)", 20, 22, 120, 23));
        d1 = Kit.Number(100, 10, 3000, 1, 146, 19, 90); Controls.Add(d1);
        Controls.Add(Kit.Label("从动轮直径 D2 (mm)", 256, 22, 120, 23));
        d2 = Kit.Number(250, 10, 3000, 1, 382, 19, 90); Controls.Add(d2);
        Controls.Add(Kit.Label("中心距 C (mm)", 20, 60, 90, 23));
        c = Kit.Number(400, 20, 5000, 1, 116, 57, 90); Controls.Add(c);
        Controls.Add(Kit.Label("主动轮转速 (rpm)", 226, 60, 110, 23));
        n1 = Kit.Number(1450, 1, 20000, 0, 342, 57, 90); Controls.Add(n1);
        Controls.Add(Kit.Label("带型", 452, 60, 34, 23));
        type = Kit.ComboBox(new string[] { "V 带（普通）", "同步带", "平带" }, 490, 57, 130); Controls.Add(type);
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
        double a = (double)d1.Value, b = (double)d2.Value, cc = (double)c.Value, n = (double)n1.Value;
        if (cc <= (a + b) / 2.0) { Kit.SetError(err, "中心距需大于两轮半径之和，否则无法装配。"); return; }
        double ratio = b / a;
        double n2 = n / ratio;
        double L = 2 * cc + Math.PI * (a + b) / 2.0 + Math.Pow(b - a, 2) / (4 * cc);
        double wrap = 180 - (b - a) / cc * 57.3;
        double speed = Math.PI * a * n / 60000.0;
        res.Text = "传动比 " + ratio.ToString("0.000") + "    从动轮转速 " + n2.ToString("0") + " rpm    带长 " + L.ToString("0.0") + " mm";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、基本参数");
        sb.AppendLine("  传动比 i = D2/D1 = " + ratio.ToString("0.000") + "（增速/减速：" + (ratio >= 1 ? "减速" : "增速") + "）");
        sb.AppendLine("  从动轮转速 n2 = n1/i = " + n2.ToString("0") + " rpm");
        sb.AppendLine("  带速 v = π·D1·n1/60000 = " + speed.ToString("0.00") + " m/s" + (speed > 30 ? "  ← 超过普通 V 带常规上限 25-30 m/s，请复核带型" : ""));
        sb.AppendLine();
        sb.AppendLine("二、几何");
        sb.AppendLine("  包角 α ≈ 180° − (D2−D1)/C × 57.3° = " + wrap.ToString("0.0") + "°" + (wrap < 120 ? "  ← 小于 120°，易打滑，建议加大中心距或加压紧轮" : ""));
        sb.AppendLine("  基准带长 L ≈ 2C + π(D1+D2)/2 + (D2−D1)²/(4C) = " + L.ToString("0.0") + " mm");
        sb.AppendLine("  实际选带需向上取标准长度，再反算中心距，留出张紧余量。");
        sb.AppendLine();
        sb.AppendLine("三、注意");
        sb.AppendLine("  1. " + type.SelectedItem + "：按厂商标准长度表选型，不要按计算值直接订做。");
        sb.AppendLine("  2. 中心距调节量建议留 ±(1%-3%)C，便于安装与张紧。");
        sb.AppendLine("  3. V 带根数需按传递功率、工况系数与小带轮包角修正后查表确定。");
        sb.AppendLine("  4. 同步带必须保证齿数匹配与张紧力，过松会跳齿，过紧会损伤轴承。");
        detail.Text = sb.ToString();
    }
}
