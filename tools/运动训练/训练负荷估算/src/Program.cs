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
    NumericUpDown mins, avgHr, restHr, maxHr;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "训练负荷估算";
        Font = Kit.UiFont;
        ClientSize = new Size(780, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("训练时长 (分钟)", 20, 22, 110, 23));
        mins = Kit.Number(60, 5, 600, 0, 136, 19, 90); Controls.Add(mins);
        Controls.Add(Kit.Label("平均心率", 20, 60, 70, 23));
        avgHr = Kit.Number(140, 60, 220, 0, 96, 57, 90); Controls.Add(avgHr);
        Controls.Add(Kit.Label("静息心率", 210, 60, 70, 23));
        restHr = Kit.Number(55, 30, 120, 0, 284, 57, 80); Controls.Add(restHr);
        Controls.Add(Kit.Label("最大心率", 390, 60, 70, 23));
        maxHr = Kit.Number(190, 120, 230, 0, 464, 57, 80); Controls.Add(maxHr);
        err = Kit.ErrorLabel(20, 94, 740); Controls.Add(err);
        Controls.Add(Kit.Button("估算负荷", 20, 122, 110, Calc));
        res = Kit.Label("", 20, 162, 740, 56);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 226, 740, true);
        detail.Height = 340;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double t = (double)mins.Value;
        double avg = (double)avgHr.Value, rest = (double)restHr.Value, max = (double)maxHr.Value;
        if (max <= rest + 20) { Kit.SetError(err, "最大心率需明显高于静息心率。"); return; }
        if (avg <= rest || avg > max) { Kit.SetError(err, "平均心率应在静息心率与最大心率之间。"); return; }
        double hrr = (avg - rest) / (max - rest);
        double trimp = t * hrr * 0.64 * Math.Exp(1.92 * hrr);
        string level;
        if (trimp < 50) level = "低负荷（恢复日水平）";
        else if (trimp < 100) level = "中等负荷（可每周 3-4 次）";
        else if (trimp < 200) level = "较高负荷（注意次日恢复）";
        else level = "高负荷（建议安排恢复日，避免连续高负荷）";
        double weekly = trimp * 4;
        res.Text = "单次 TRIMP ≈ " + trimp.ToString("0") + "    强度占比 " + (hrr * 100).ToString("0") + "%HRR";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("负荷等级：" + level);
        sb.AppendLine();
        sb.AppendLine("计算方式（Banister TRIMP 简化）：TRIMP = 时长 × HRr × 0.64 × e^(1.92 × HRr)，HRr =（平均心率-静息）/（最大-静息）。");
        sb.AppendLine();
        sb.AppendLine("参考用法：");
        sb.AppendLine("  1. 把每周各次 TRIMP 相加得到周负荷，用它比较不同周的训练量变化。");
        sb.AppendLine("  2. 周负荷环比增幅建议控制在 10%-20% 以内，连续两周大幅增加容易受伤。");
        sb.AppendLine("  3. 急慢性负荷比（本周负荷 / 近四周平均）宜在 0.8-1.3；超过 1.5 提示风险上升。");
        sb.AppendLine("  4. 若按每周 4 次同强度估算，本周负荷约 " + weekly.ToString("0") + "；实际请按每次真实数据累加。");
        sb.AppendLine();
        sb.AppendLine("注意：公式基于心率，未计入力量训练、热环境与高原影响；服用影响心率的药物时数值会失真。");
        detail.Text = sb.ToString();
    }
}
