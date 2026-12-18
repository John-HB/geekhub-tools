using System;
using System.Drawing;
using System.Text;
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
    ComboBox goal, equip, days;
    NumericUpDown weeks;
    Label err;
    TextBox plan;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "力量训练计划生成";
        Font = Kit.UiFont;
        ClientSize = new Size(880, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("训练目标", 20, 22, 70, 23));
        goal = Kit.ComboBox(new string[] { "增肌（肌肥大）", "提升力量", "增肌与力量兼顾", "肌耐力/塑形" }, 94, 19, 200); Controls.Add(goal);
        Controls.Add(Kit.Label("器械条件", 316, 22, 70, 23));
        equip = Kit.ComboBox(new string[] { "健身房（杠铃哑铃器械齐全）", "只有哑铃", "只有自重" }, 390, 19, 300); Controls.Add(equip);
        Controls.Add(Kit.Label("每周训练", 20, 60, 70, 23));
        days = Kit.ComboBox(new string[] { "2 天", "3 天", "4 天", "5 天" }, 94, 57, 90); Controls.Add(days);
        Controls.Add(Kit.Label("周期（周）", 210, 60, 70, 23));
        weeks = Kit.Number(8, 4, 24, 0, 284, 57, 70); Controls.Add(weeks);
        err = Kit.ErrorLabel(20, 92, 800); Controls.Add(err);
        Controls.Add(Kit.Button("生成计划", 20, 120, 110, Build));
        plan = Kit.TextBox("", 20, 166, 840, true);
        plan.Height = 500;
        plan.ReadOnly = true;
        plan.ScrollBars = ScrollBars.Vertical;
        Controls.Add(plan);
        Build(null, null);
    }

    void Build(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        int d = days.SelectedIndex + 2;
        int w = (int)weeks.Value;
        bool gym = equip.SelectedIndex == 0, dumbbell = equip.SelectedIndex == 1;
        int g = goal.SelectedIndex;
        string reps, sets, rest, rpe;
        if (g == 0) { reps = "8-12 次"; sets = "3-4 组"; rest = "60-90 秒"; rpe = "RPE 7-8（留 2-3 次余力）"; }
        else if (g == 1) { reps = "3-5 次"; sets = "4-5 组"; rest = "2-3 分钟"; rpe = "RPE 8-9（留 1-2 次余力）"; }
        else if (g == 2) { reps = "5-8 次"; sets = "4 组"; rest = "90-120 秒"; rpe = "RPE 8"; }
        else { reps = "12-20 次"; sets = "3 组"; rest = "30-60 秒"; rpe = "RPE 7-8"; }

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("【" + goal.SelectedItem + " · 每周 " + d + " 天 · " + w + " 周】");
        sb.AppendLine("主要参数：每组 " + reps + "，" + sets + "，组间休息 " + rest + "，强度 " + rpe + "。");
        sb.AppendLine();
        sb.AppendLine("一、训练分化");
        if (d == 2) sb.AppendLine("  第 1 天：全身 A（深蹲类 + 推 + 拉）\n  第 2 天：全身 B（硬拉/髋主导 + 推 + 拉 + 核心）");
        else if (d == 3) sb.AppendLine("  第 1 天：推（胸肩三头）\n  第 2 天：拉（背二头）\n  第 3 天：腿 + 核心");
        else if (d == 4) sb.AppendLine("  第 1 天：上肢推\n  第 2 天：下肢（蹲为主）\n  第 3 天：上肢拉\n  第 4 天：下肢（髋为主）");
        else sb.AppendLine("  第 1 天：胸\n  第 2 天：背\n  第 3 天：腿\n  第 4 天：肩臂\n  第 5 天：弱项补强 + 核心");
        sb.AppendLine();
        sb.AppendLine("二、动作清单（按现有器械选择）");
        if (gym)
        {
            sb.AppendLine("  下肢：杠铃深蹲、罗马尼亚硬拉、腿举、保加利亚分腿蹲");
            sb.AppendLine("  推：卧推、上斜哑铃卧推、站姿推举、双杠臂屈伸");
            sb.AppendLine("  拉：引体向上/高位下拉、杠铃划船、坐姿绳索划船、面拉");
            sb.AppendLine("  核心：悬垂举腿、卷腹、农夫行走");
        }
        else if (dumbbell)
        {
            sb.AppendLine("  下肢：高脚杯深蹲、哑铃箭步蹲、哑铃罗马尼亚硬拉、提踵");
            sb.AppendLine("  推：哑铃卧推（地面/长凳）、哑铃推举、俯身飞鸟");
            sb.AppendLine("  拉：单臂哑铃划船、哑铃硬拉、哑铃弯举");
            sb.AppendLine("  核心：平板支撑、死虫式、哑铃侧屈");
        }
        else
        {
            sb.AppendLine("  下肢：自重深蹲、箭步蹲、臀桥、单腿臀桥、提踵");
            sb.AppendLine("  推：俯卧撑（可抬高脚）、钻石俯卧撑、pike 俯卧撑");
            sb.AppendLine("  拉：门框/桌下反向划船、毛巾划船、俯卧 Y-T-W");
            sb.AppendLine("  核心：平板支撑、侧支撑、登山跑、死虫式");
        }
        sb.AppendLine();
        sb.AppendLine("三、" + w + " 周推进（渐进超负荷）");
        for (int i = 1; i <= w; i++)
        {
            double pct = 100 + (i - 1) * 2.5;
            string tip;
            if (i % 4 == 0) tip = "减量周：组数减 30%-40%，重量降 10%，重点是恢复与技术";
            else tip = "每周同一动作多完成 1-2 次，或重量增加 2.5%-5%";
            sb.AppendLine("  第 " + i + " 周（负荷约 " + pct.ToString("0") + "%）：" + tip);
        }
        sb.AppendLine();
        sb.AppendLine("四、执行要点");
        sb.AppendLine("  1. 每次训练前 5-10 分钟动态热身（关节活动 + 空杆/轻重量组）。");
        sb.AppendLine("  2. 动作优先保证全程范围与稳定，宁可减重量也不牺牲动作质量。");
        sb.AppendLine("  3. 同一肌群两次训练间隔至少 48 小时；连续两周同一部位持续酸痛应减量。");
        sb.AppendLine("  4. 蛋白质每日约 1.6-2.0 g/kg 体重，睡眠 7 小时以上，否则增肌效果会明显打折。");
        sb.AppendLine("  5. 出现关节刺痛（非肌肉酸胀）立即停止该动作并换变式，必要时就医。");
        plan.Text = sb.ToString();
    }
}
