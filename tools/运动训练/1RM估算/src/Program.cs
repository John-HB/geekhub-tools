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
    NumericUpDown weight, reps;
    Label err, res;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "1RM 估算";
        Font = Kit.UiFont;
        ClientSize = new Size(760, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("已举起的重量 (kg)", 20, 22, 120, 23));
        weight = Kit.Number(80, 0.5m, 500, 1, 146, 19, 100); Controls.Add(weight);
        Controls.Add(Kit.Label("完成次数 (1-15)", 270, 22, 100, 23));
        reps = Kit.Number(5, 1, 15, 0, 376, 19, 70); Controls.Add(reps);
        Controls.Add(Kit.Label("（次数越多，公式外推误差越大）", 456, 22, 280, 23));
        err = Kit.ErrorLabel(20, 56, 700); Controls.Add(err);
        Controls.Add(Kit.Button("估算 1RM", 20, 84, 110, Calc));
        res = Kit.Label("", 20, 124, 720, 50);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        Controls.Add(Kit.Label("按 1RM 百分比换算的训练重量（增肌 70-80%，力量 85-90%）", 20, 182, 700, 23));
        grid = Kit.Grid(20, 210, 720, 340, "强度 %1RM", "训练重量", "大约可完成次数", "常见用途");
        Controls.Add(grid);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double w = (double)weight.Value;
        int r = (int)reps.Value;
        if (r < 1) { Kit.SetError(err, "次数至少为 1。"); return; }
        double epley = r == 1 ? w : w * (1 + r / 30.0);
        double brzycki = r >= 37 ? 0 : w * 36.0 / (37 - r);
        double lombardi = w * Math.Pow(r, 0.1);
        double avg = (epley + (brzycki > 0 ? brzycki : epley) + lombardi) / 3;
        res.Text = "估算 1RM ≈ " + avg.ToString("0.0") + " kg   （Epley " + epley.ToString("0.0") +
            " / Brzycki " + (brzycki > 0 ? brzycki.ToString("0.0") : "—") + " / Lombardi " + lombardi.ToString("0.0") + "）";
        grid.Rows.Clear();
        int[] pct = new int[] { 100, 95, 90, 85, 80, 75, 70, 65, 60 };
        string[] rep = new string[] { "1", "2", "4", "6", "8", "10", "12", "15", "20+" };
        string[] use = new string[] { "极限测试，慎做", "力量峰值", "力量", "力量/肌肥大", "肌肥大", "肌肥大", "肌耐力/技术", "肌耐力", "热身/动作练习" };
        for (int i = 0; i < pct.Length; i++)
            Kit.GridRow(grid, pct[i] + "%", (avg * pct[i] / 100).ToString("0.0") + " kg", rep[i], use[i]);
    }
}
