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
    const string Tool = "睡眠质量自评";
    static readonly string[][] Items = new string[][] {
        new string[] { "主观睡眠质量", "很好", "较好", "较差", "很差" },
        new string[] { "入睡时间（从上床到睡着）", "≤15 分钟", "16-30 分钟", "31-60 分钟", ">60 分钟" },
        new string[] { "实际睡眠时长", "≥7 小时", "6-7 小时", "5-6 小时", "<5 小时" },
        new string[] { "睡眠效率（睡着时间/卧床时间）", "≥85%", "75-84%", "65-74%", "<65%" },
        new string[] { "夜间醒来或早醒", "无", "每周 1 次", "每周 2 次", "每周 ≥3 次" },
        new string[] { "需借助药物助眠", "无", "每月 <1 次", "每周 1-2 次", "每周 ≥3 次" },
        new string[] { "白天困倦、影响做事", "无", "偶尔", "经常", "几乎每天" }
    };
    readonly ComboBox[] answers = new ComboBox[7];
    Label err;
    TextBox res;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(880, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("按最近一个月的多数情况作答，每项 0-3 分（左侧选项为 0 分）", 16, 14, 848, 24));
        int y = 46;
        for (int i = 0; i < Items.Length; i++)
        {
            Controls.Add(Kit.Label(Items[i][0], 16, y + 3, 300, 23));
            ComboBox c = Kit.ComboBox(new string[] { "0  " + Items[i][1], "1  " + Items[i][2], "2  " + Items[i][3], "3  " + Items[i][4] }, 324, y, 300);
            c.SelectedIndex = 0;
            answers[i] = c;
            Controls.Add(c);
            y += 32;
        }
        err = Kit.ErrorLabel(16, y + 4, 700); Controls.Add(err);
        Controls.Add(Kit.Button("计算得分", 16, y + 34, 110, Run));
        Controls.Add(Kit.Button("重置", 136, y + 34, 80, (s, e) => { foreach (ComboBox c in answers) c.SelectedIndex = 0; res.Text = ""; }));
        res = Kit.TextBox("", 16, y + 76, 848, true);
        res.Height = 630 - (y + 76);
        res.ReadOnly = true;
        res.ScrollBars = ScrollBars.Vertical;
        Controls.Add(res);
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        int total = 0;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("各分项得分：");
        for (int i = 0; i < Items.Length; i++)
        {
            int v = answers[i].SelectedIndex;
            total += v;
            sb.AppendLine("  " + Items[i][0] + "：" + v + " 分" + (v >= 2 ? "  ← 主要问题项" : ""));
        }
        string band, advice;
        if (total <= 4) { band = "睡眠质量良好（0-4）"; advice = "保持当前作息与睡前习惯，避免睡前长时间使用手机。"; }
        else if (total <= 7) { band = "睡眠质量一般（5-7，达到“差”的界值）"; advice = "建议固定起床时间、睡前 1 小时减少强光与咖啡因；卧室温度保持在 18-22℃。"; }
        else { band = "睡眠质量较差（8-21）"; advice = "建议记录两周睡眠日志后就医评估，排查睡眠呼吸暂停、焦虑或药物影响，不要长期自行服用助眠药。"; }
        sb.AppendLine();
        sb.AppendLine("总分：" + total + " / 21");
        sb.AppendLine("判定：" + band);
        sb.AppendLine("建议：" + advice);
        sb.AppendLine();
        sb.AppendLine("说明：本工具按 PSQI 七个成分的简化计分方式实现，仅作自评筛查，不能替代多导睡眠监测或医生诊断。");
        res.Text = sb.ToString();
    }
}
