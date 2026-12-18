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
    NumericUpDown dist, mins, secs, target;
    ComboBox targetPick;
    Label err;
    DataGridView grid;

    static readonly double[] D = new double[] { 5, 10, 21.0975, 42.195, 50, 100 };
    static readonly string[] N = new string[] { "5 km", "10 km", "半程马拉松", "马拉松", "50 km", "100 km" };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "马拉松完赛预测";
        Font = Kit.UiFont;
        ClientSize = new Size(760, 580);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("已有成绩距离 (km)", 20, 22, 130, 23));
        dist = Kit.Number(10, 0.5m, 200, 4, 156, 19, 110); Controls.Add(dist);
        Controls.Add(Kit.Label("用时", 290, 22, 32, 23));
        mins = Kit.Number(50, 0, 20000, 0, 326, 19, 90); Controls.Add(mins);
        Controls.Add(Kit.Label("分", 422, 22, 20, 23));
        secs = Kit.Number(0, 0, 59, 0, 442, 19, 70); Controls.Add(secs);
        Controls.Add(Kit.Label("秒", 518, 22, 20, 23));
        Controls.Add(Kit.Label("疲劳指数", 20, 60, 70, 23));
        target = Kit.Number(1.06m, 1.01m, 1.15m, 3, 96, 57, 100); Controls.Add(target);
        Controls.Add(Kit.Label("（1.06 为 Riegel 经典值，越大代表耐力下降越明显）", 206, 60, 460, 23));
        err = Kit.ErrorLabel(20, 92, 700); Controls.Add(err);
        Controls.Add(Kit.Button("预测各距离成绩", 20, 120, 140, Calc));
        grid = Kit.Grid(20, 166, 720, 380, "目标距离", "预测用时", "预测配速");
        Controls.Add(grid);
        Calc(null, null);
    }

    static string Fmt(double sec)
    {
        if (sec <= 0 || double.IsNaN(sec) || double.IsInfinity(sec)) return "—";
        int t = (int)Math.Round(sec);
        return (t / 3600 > 0 ? (t / 3600) + ":" : "") + (t % 3600 / 60).ToString(t / 3600 > 0 ? "00" : "0") + ":" + (t % 60).ToString("00");
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double d1 = (double)dist.Value;
        double t1 = (double)mins.Value * 60 + (double)secs.Value;
        if (d1 <= 0 || t1 <= 0) { Kit.SetError(err, "请填写有效的距离与用时。"); return; }
        double k = (double)target.Value;
        grid.Rows.Clear();
        for (int i = 0; i < D.Length; i++)
        {
            double t2 = t1 * Math.Pow(D[i] / d1, k);
            Kit.GridRow(grid, N[i] + "（" + D[i].ToString("0.###") + " km）", Fmt(t2), Fmt(t2 / D[i]) + " /km");
        }
    }
}
