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
    NumericUpDown dist, mins, secs;
    Label err, res;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "跑配速计算器";
        Font = Kit.UiFont;
        ClientSize = new Size(760, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("距离 (km)", 20, 22, 80, 23));
        dist = Kit.Number(10, 0.1m, 1000, 2, 104, 19, 110); Controls.Add(dist);
        Controls.Add(Kit.Label("用时", 240, 22, 32, 23));
        mins = Kit.Number(50, 0, 10000, 0, 276, 19, 90); Controls.Add(mins);
        Controls.Add(Kit.Label("分", 372, 22, 20, 23));
        secs = Kit.Number(0, 0, 59, 0, 392, 19, 70); Controls.Add(secs);
        Controls.Add(Kit.Label("秒", 468, 22, 20, 23));
        Controls.Add(Kit.Button("计算", 520, 17, 100, Calc));
        err = Kit.ErrorLabel(20, 56, 700); Controls.Add(err);
        res = Kit.Label("", 20, 92, 720, 50);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        Controls.Add(Kit.Label("同配速下的常见距离预估（含 Riegel 1.06 疲劳指数修正）", 20, 150, 700, 23));
        grid = Kit.Grid(20, 180, 720, 380, "距离", "匀速同配速", "Riegel 修正预测");
        Controls.Add(grid);
        Calc(null, null);
    }

    static string Fmt(double sec)
    {
        if (sec <= 0 || double.IsNaN(sec)) return "—";
        int t = (int)Math.Round(sec);
        return (t / 3600 > 0 ? (t / 3600) + ":" : "") + (t % 3600 / 60).ToString(t / 3600 > 0 ? "00" : "0") + ":" + (t % 60).ToString("00");
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double d = (double)dist.Value;
        double total = (double)mins.Value * 60 + (double)secs.Value;
        if (d <= 0 || total <= 0) { Kit.SetError(err, "距离和用时都需要大于 0。"); return; }
        double pace = total / d;
        res.Text = "配速 " + Fmt(pace) + " /km    速度 " + (d / (total / 3600)).ToString("0.00") + " km/h";
        grid.Rows.Clear();
        double[] targets = new double[] { 3, 5, 10, 21.0975, 42.195 };
        string[] names = new string[] { "3 km", "5 km", "10 km", "半程马拉松 21.0975 km", "马拉松 42.195 km" };
        for (int i = 0; i < targets.Length; i++)
        {
            double even = pace * targets[i];
            double riegel = total * Math.Pow(targets[i] / d, 1.06);
            Kit.GridRow(grid, names[i], Fmt(even), Fmt(riegel));
        }
    }
}
