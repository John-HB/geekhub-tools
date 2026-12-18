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
    const string Tool = "压力自评量表";
    static readonly string[] Questions = new string[] {
        "1. 最近一个月，你因为意外发生的事情而感到心烦",
        "2. 感到无法控制生活中重要的事情",
        "3. 感到紧张、有压力",
        "4. 有信心处理个人问题（反向计分）",
        "5. 觉得事情正按你的意愿发展（反向计分）",
        "6. 发现无法应付所有必须做的事情",
        "7. 能够控制生活中的恼人琐事（反向计分）",
        "8. 觉得自己掌控着局面（反向计分）",
        "9. 因为无法控制的事情而生气",
        "10. 感到困难堆积到无法克服"
    };
    readonly ComboBox[] answers = new ComboBox[10];
    Label err;
    TextBox res;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(880, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("近一个月内，下列情况出现的频率（0 从不 / 1 很少 / 2 有时 / 3 经常 / 4 总是）", 16, 14, 848, 24));
        int y = 44;
        for (int i = 0; i < Questions.Length; i++)
        {
            Controls.Add(Kit.Label(Questions[i], 16, y + 3, 620, 23));
            ComboBox c = Kit.ComboBox(new string[] { "0 从不", "1 很少", "2 有时", "3 经常", "4 总是" }, 650, y, 110);
            c.SelectedIndex = 0;
            answers[i] = c;
            Controls.Add(c);
            y += 30;
        }
        err = Kit.ErrorLabel(16, y + 4, 700); Controls.Add(err);
        Controls.Add(Kit.Button("计算得分", 16, y + 34, 110, Run));
        Controls.Add(Kit.Button("重置", 136, y + 34, 80, (s, e) => { foreach (ComboBox c in answers) c.SelectedIndex = 0; res.Text = ""; Kit.SetError(err, ""); }));
        res = Kit.TextBox("", 16, y + 76, 848, true);
        res.Height = 690 - (y + 76) - 12;
        res.ReadOnly = true;
        res.ScrollBars = ScrollBars.Vertical;
        Controls.Add(res);
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        int total = 0;
        int[] scores = new int[10];
        for (int i = 0; i < 10; i++)
        {
            int v = answers[i].SelectedIndex;
            bool reverse = i == 3 || i == 4 || i == 6 || i == 7;
            scores[i] = reverse ? 4 - v : v;
            total += scores[i];
        }
        string band, advice;
        if (total <= 13) { band = "低压力（0-13）"; advice = "当前压力水平较低，保持规律作息与运动即可。"; }
        else if (total <= 26) { band = "中等压力（14-26）"; advice = "压力处于中等水平，建议安排固定的放松时段，梳理待办优先级。"; }
        else { band = "高压力（27-40）"; advice = "压力偏高，建议减少非必要负荷、增加睡眠与运动；若持续两周以上影响生活，考虑寻求专业支持。"; }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("总分：" + total + " / 40（分数越高，主观压力越大）");
        sb.AppendLine("压力等级：" + band);
        sb.AppendLine("建议：" + advice);
        sb.AppendLine();
        sb.AppendLine("分项得分（已按反向题处理）：");
        for (int i = 0; i < 10; i++) sb.AppendLine("  第 " + (i + 1) + " 题：" + scores[i] + (scores[i] >= 3 ? "  ← 值得关注" : ""));
        sb.AppendLine();
        sb.AppendLine("说明：本表为 PSS-10 压力知觉量表的简化自评版，仅用于自我观察，不能替代专业评估或诊断。请以两周以上的连续变化为准，而非单次结果。");
        res.Text = sb.ToString();
    }
}
