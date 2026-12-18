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
    DateTimePicker day;
    NumericUpDown days;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "钓鱼潮汐与月相查询";
        Font = Kit.UiFont;
        ClientSize = new Size(800, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("查询日期", 20, 22, 70, 23));
        day = Kit.DatePicker(DateTime.Today, 94, 19, 130); Controls.Add(day);
        Controls.Add(Kit.Label("连续查看天数", 250, 22, 90, 23));
        days = Kit.Number(5, 1, 15, 0, 344, 19, 70); Controls.Add(days);
        err = Kit.ErrorLabel(20, 56, 760); Controls.Add(err);
        Controls.Add(Kit.Button("查询", 20, 84, 100, Calc));
        res = Kit.Label("", 20, 124, 760, 30);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 162, 760, true);
        detail.Height = 450;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    static readonly string[] Names = new string[] { "新月（朔）", "蛾眉月", "上弦月", "盈凸月", "满月（望）", "亏凸月", "下弦月", "残月" };

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        int n = (int)days.Value;
        for (int i = 0; i < n; i++)
        {
            DateTime d = day.Value.Date.AddDays(i);
            DateTime refNew = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
            double elapsed = (d.Date - refNew.Date).TotalDays + 0.0;
            double cycles = elapsed / 29.530588853;
            double frac = cycles - Math.Floor(cycles);
            int idx = (int)Math.Round(frac * 8) % 8;
            double illum = (1 - Math.Cos(2 * Math.PI * frac)) / 2 * 100;
            string tide;
            if (frac < 0.06 || frac > 0.94 || Math.Abs(frac - 0.5) < 0.06) tide = "大潮（潮差大，流强）";
            else if (Math.Abs(frac - 0.25) < 0.06 || Math.Abs(frac - 0.75) < 0.06) tide = "小潮（潮差小，流弱）";
            else tide = "中潮";
            sb.AppendLine(d.ToString("yyyy-MM-dd  dddd") + "：" + Names[idx] + "，月龄 " + (frac * 29.53).ToString("0.0") + " 天，亮面 " + illum.ToString("0") + "%，" + tide);
            if (i == 0)
            {
                res.Text = d.ToString("yyyy-MM-dd") + " " + Names[idx] + "，亮面 " + illum.ToString("0") + "%，" + tide;
            }
        }
        sb.AppendLine();
        sb.AppendLine("经验时段建议（需结合当地潮汐表核对）：");
        sb.AppendLine("  · 大潮期间：涨落潮转换前后 1 小时内通常更活跃，适合守钓；");
        sb.AppendLine("  · 小潮期间：水流平缓，改用轻铅细线、延长等待；");
        sb.AppendLine("  · 日出后 1-2 小时与日落前 1-2 小时是通用窗口；");
        sb.AppendLine("  · 满月夜光线强，近岸鱼更警觉，可改钓深水或调整到月光遮挡的岸边。");
        sb.AppendLine();
        sb.AppendLine("说明：本工具用天文周期算法计算月相与月龄，潮汐强弱按月相推断（朔望大潮、上下弦小潮），并不等同于实际潮高。具体潮时潮高请查询当地潮汐表或海洋预报，各地因地形差异会有数小时相位差。");
        detail.Text = sb.ToString();
    }
}
