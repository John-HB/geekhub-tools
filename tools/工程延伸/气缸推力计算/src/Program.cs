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
    NumericUpDown bore, rod, press, eff, safety;
    ComboBox kind;
    Label err, res;
    TextBox detail;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "气缸与液压缸推力计算";
        Font = Kit.UiFont;
        ClientSize = new Size(820, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("介质", 20, 22, 40, 23));
        kind = Kit.ComboBox(new string[] { "气缸（0.2-0.8 MPa）", "液压缸（1-25 MPa）" }, 66, 19, 220);
        kind.SelectedIndexChanged += (s, e) => Sync();
        Controls.Add(kind);
        Controls.Add(Kit.Label("缸径 D (mm)", 300, 22, 80, 23));
        bore = Kit.Number(40, 6, 1000, 1, 384, 19, 90); Controls.Add(bore);
        Controls.Add(Kit.Label("杆径 d (mm)", 20, 60, 80, 23));
        rod = Kit.Number(16, 0, 900, 1, 104, 57, 90); Controls.Add(rod);
        Controls.Add(Kit.Label("工作压力 (MPa)", 214, 60, 100, 23));
        press = Kit.Number(0.5m, 0.05m, 40, 3, 318, 57, 90); Controls.Add(press);
        Controls.Add(Kit.Label("效率系数", 20, 98, 70, 23));
        eff = Kit.Number(0.85m, 0.5m, 1.0m, 2, 94, 95, 80); Controls.Add(eff);
        Controls.Add(Kit.Label("安全系数", 214, 98, 70, 23));
        safety = Kit.Number(1.5m, 1.0m, 3.0m, 2, 288, 95, 80); Controls.Add(safety);
        err = Kit.ErrorLabel(20, 132, 780); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 20, 160, 100, Calc));
        res = Kit.Label("", 20, 200, 780, 30);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        grid = Kit.Grid(20, 240, 780, 160, "方向", "有效面积", "理论出力", "按效率", "选型建议出力");
        Controls.Add(grid);
        detail = Kit.TextBox("", 20, 416, 780, true);
        detail.Height = 176;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Sync();
    }

    void Sync()
    {
        bool air = kind.SelectedIndex == 0;
        press.Maximum = air ? 1.0m : 40m;
        if (air && press.Value > 1.0m) press.Value = 0.5m;
        if (!air && press.Value < 1.0m) press.Value = 10m;
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        if (err == null) return;
        Kit.SetError(err, "");
        double D = (double)bore.Value, d = (double)rod.Value, p = (double)press.Value;
        double ef = (double)eff.Value, sf = (double)safety.Value;
        if (d >= D) { Kit.SetError(err, "杆径必须小于缸径。"); return; }
        double pushArea = Math.PI * D * D / 4.0;
        double pullArea = Math.PI * (D * D - d * d) / 4.0;
        double push = p * pushArea * ef / 1000.0;
        double pull = p * pullArea * ef / 1000.0;
        res.Text = "伸出推力 " + push.ToString("0.00") + " kN    回程拉力 " + pull.ToString("0.00") + " kN";
        grid.Rows.Clear();
        Kit.GridRow(grid, "伸出（无杆腔）", pushArea.ToString("0") + " mm²", (p * pushArea / 1000).ToString("0.00") + " kN",
            push.ToString("0.00") + " kN", (push / sf).ToString("0.00") + " kN（÷" + sf.ToString("0.00") + "）");
        Kit.GridRow(grid, "回程（有杆腔）", pullArea.ToString("0") + " mm²", (p * pullArea / 1000).ToString("0.00") + " kN",
            pull.ToString("0.00") + " kN", (pull / sf).ToString("0.00") + " kN（÷" + sf.ToString("0.00") + "）");
        detail.Text = "计算：F = p × A × η。无杆腔 A = πD²/4 = " + pushArea.ToString("0") + " mm²，有杆腔 A = π(D²-d²)/4 = " + pullArea.ToString("0") + " mm²。\r\n" +
            "常见缸径推力速查（略）：ф32@0.5MPa≈0.35kN，ф40≈0.53kN，ф50≈0.83kN，ф63≈1.32kN，ф80≈2.13kN，ф100≈3.34kN。\r\n" +
            "选型提示：1）气缸实际出力还要扣除弹簧复位力与摩擦；2）连杆受偏心负载时需按 1.5-2 倍安全系数校核压杆稳定；3）液压系统需同时校核泵流量与油缸速度 v = Q/A。";
    }
}
