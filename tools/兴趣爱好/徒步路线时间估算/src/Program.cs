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
    NumericUpDown dist, ascent, descent, backHours;
    ComboBox level, pace;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "徒步路线时间估算";
        Font = Kit.UiFont;
        ClientSize = new Size(800, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("距离 (km)", 20, 22, 70, 23));
        dist = Kit.Number(10, 0.2m, 200, 1, 94, 19, 90); Controls.Add(dist);
        Controls.Add(Kit.Label("累计爬升 (m)", 20, 60, 90, 23));
        ascent = Kit.Number(600, 0, 8000, 0, 114, 57, 90); Controls.Add(ascent);
        Controls.Add(Kit.Label("累计下降 (m)", 224, 22, 90, 23));
        descent = Kit.Number(600, 0, 8000, 0, 318, 19, 90); Controls.Add(descent);
        Controls.Add(Kit.Label("体力等级", 20, 98, 70, 23));
        level = Kit.ComboBox(new string[] { "休闲（新手）", "一般（有规律运动）", "较强（常徒步）" }, 94, 95, 200); Controls.Add(level);
        Controls.Add(Kit.Label("预留返程余量 (小时)", 20, 136, 140, 23));
        backHours = Kit.Number(1, 0, 12, 1, 166, 133, 80); Controls.Add(backHours);
        err = Kit.ErrorLabel(20, 170, 760); Controls.Add(err);
        Controls.Add(Kit.Button("估算", 20, 198, 100, Calc));
        res = Kit.Label("", 20, 238, 760, 30);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 276, 760, true);
        detail.Height = 320;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double d = (double)dist.Value, up = (double)ascent.Value, down = (double)descent.Value;
        double flatSpeed = level.SelectedIndex == 0 ? 4.0 : (level.SelectedIndex == 1 ? 4.5 : 5.0);
        double upRate = level.SelectedIndex == 0 ? 300 : (level.SelectedIndex == 1 ? 400 : 500);
        double downRate = level.SelectedIndex == 0 ? 500 : (level.SelectedIndex == 1 ? 600 : 700);
        double tFlat = d / flatSpeed * 60;
        double tUp = up / upRate * 60;
        double tDown = down / downRate * 60;
        double total = tFlat + tUp + tDown;
        double withRest = total * 1.15;
        double sun = 0;
        double latest = 16.0;
        res.Text = "净行走 " + (total / 60).ToString("0.0") + " 小时，含休息约 " + (withRest / 60).ToString("0.0") + " 小时";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("明细（Naismith 法则 + 下降修正）：");
        sb.AppendLine("  平路时间 = " + d.ToString("0.0") + " km ÷ " + flatSpeed.ToString("0.0") + " km/h = " + tFlat.ToString("0") + " 分钟");
        sb.AppendLine("  爬升时间 = " + up.ToString("0") + " m ÷ " + upRate.ToString("0") + " m/h = " + tUp.ToString("0") + " 分钟");
        sb.AppendLine("  下降时间 = " + down.ToString("0") + " m ÷ " + downRate.ToString("0") + " m/h = " + tDown.ToString("0") + " 分钟");
        sb.AppendLine("  净行走合计 " + total.ToString("0") + " 分钟；按每 1 小时加 9 分钟休息计约 " + withRest.ToString("0") + " 分钟");
        sb.AppendLine();
        sb.AppendLine("出发时间倒推（便于天黑前下山）：");
        sb.AppendLine("  按预留 " + backHours.Value.ToString("0.0") + " 小时返程余量、" + latest.ToString("0") + ":00 前必须结束计算，建议最晚 " +
            (latest - (withRest + (double)backHours.Value * 60) / 60.0).ToString("0.0") + ":00 出发。");
        sb.AppendLine("  冬季或阴天请把结束时间提前 1-2 小时，山地天黑更早。");
        sb.AppendLine();
        sb.AppendLine("风险提示：");
        sb.AppendLine("  1. 以上为体力正常、天气良好、路线成熟的估值；雨雪、泥泞、灌木路段可再多留 30%。");
        sb.AppendLine("  2. 队伍用时按最慢者计算，不要按最快者。");
        sb.AppendLine("  3. 单程超过 6 小时或累计爬升 >1200 m 属强度较大，需评估补水点与撤退路线。");
        sb.AppendLine("  4. 带足头灯、保暖层与离线地图；告知他人行程与预计返回时间。");
        detail.Text = sb.ToString();
    }
}
