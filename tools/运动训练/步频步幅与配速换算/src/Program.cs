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
    NumericUpDown cadence, stride, paceMin, paceSec;
    Label err, res, res2;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "步频步幅与配速换算";
        Font = Kit.UiFont;
        ClientSize = new Size(780, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("① 由步频与步幅求配速", 20, 22, 300, 24));
        Controls.Add(Kit.Label("步频 (步/分)", 20, 58, 90, 23));
        cadence = Kit.Number(180, 120, 240, 0, 116, 55, 80); Controls.Add(cadence);
        Controls.Add(Kit.Label("步幅 (m)", 216, 58, 70, 23));
        stride = Kit.Number(1.10m, 0.5m, 2.0m, 2, 292, 55, 90); Controls.Add(stride);
        Controls.Add(Kit.Button("计算配速", 400, 53, 100, Calc));
        res = Kit.Label("", 20, 96, 740, 30);
        res.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        Controls.Add(Kit.Label("② 已知配速与步频，求每步跨多远", 20, 150, 400, 24));
        Controls.Add(Kit.Label("配速", 20, 186, 40, 23));
        paceMin = Kit.Number(6, 2, 20, 0, 66, 183, 60); Controls.Add(paceMin);
        Controls.Add(Kit.Label("分", 132, 186, 18, 23));
        paceSec = Kit.Number(0, 0, 59, 0, 152, 183, 60); Controls.Add(paceSec);
        Controls.Add(Kit.Label("秒 / km", 218, 186, 60, 23));
        Controls.Add(Kit.Button("计算步幅", 300, 181, 110, Calc2));
        res2 = Kit.Label("", 20, 224, 740, 30);
        res2.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res2.ForeColor = Color.SteelBlue;
        Controls.Add(res2);
        Controls.Add(Kit.Label("换算关系：速度(m/min) = 步频 × 步幅；配速(分/km) = 1000 ÷ 速度。\n常见参考：慢跑步频 160-170、节奏跑 175-185、比赛 185-195；步幅过大（跨步）会增加触地冲击与受伤风险，提升步频通常比拉大步幅更安全。\n手表显示的「步幅」常为含腾空距离的有效步幅，与实测会有 3%-8% 偏差。", 20, 276, 740, 140));
        err = Kit.ErrorLabel(20, 246, 700); Controls.Add(err);
        Calc(null, null);
        Calc2(null, null);
    }

    static string Pace(double minPerKm)
    {
        int t = (int)Math.Round(minPerKm * 60);
        return (t / 60) + ":" + (t % 60).ToString("00");
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double cad = (double)cadence.Value, st = (double)stride.Value;
        double mPerMin = cad * st;
        double speed = mPerMin * 60 / 1000.0;
        res.Text = "速度 " + speed.ToString("0.00") + " km/h，配速 " + Pace(1000.0 / mPerMin) + " /km";
    }

    void Calc2(object sender, EventArgs e)
    {
        double sec = (double)paceMin.Value * 60 + (double)paceSec.Value;
        if (sec <= 0) { res2.Text = "配速需大于 0。"; return; }
        double cad = (double)cadence.Value;
        double mPerMin = 1000.0 / (sec / 60.0);
        double st = mPerMin / cad;
        res2.Text = "按步频 " + cad.ToString("0") + " 计算，步幅约 " + st.ToString("0.00") + " m（速度 " + (mPerMin * 0.06).ToString("0.00") + " km/h）";
    }
}
