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
    TextBox topic, who, num, pain;
    ComboBox style;
    Label err, hint;
    TextBox outBox;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "小红书标题生成与字数检查";
        Font = Kit.UiFont;
        ClientSize = new Size(860, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("主题/产品", 20, 22, 66, 23));
        topic = Kit.TextBox("", 90, 19, 200, false); Controls.Add(topic);
        Controls.Add(Kit.Label("目标人群", 306, 22, 66, 23));
        who = Kit.TextBox("新手", 374, 19, 180, false); Controls.Add(who);
        Controls.Add(Kit.Label("数字", 20, 60, 40, 23));
        num = Kit.TextBox("3", 62, 57, 70, false); Controls.Add(num);
        Controls.Add(Kit.Label("痛点/结果", 146, 60, 66, 23));
        pain = Kit.TextBox("省一半时间", 216, 57, 240, false); Controls.Add(pain);
        Controls.Add(Kit.Label("风格", 470, 60, 40, 23));
        style = Kit.ComboBox(new string[] { "干货型", "情绪型", "测评型" }, 512, 57, 100); Controls.Add(style);
        err = Kit.ErrorLabel(20, 92, 800); Controls.Add(err);
        Controls.Add(Kit.Button("生成 8 个标题", 20, 120, 130, Gen));
        hint = Kit.Label("小红书标题建议不超过 20 字，超出会被折叠；带数字与人群词的标题点击率更高。", 20, 158, 800, 24);
        hint.ForeColor = Color.DimGray;
        Controls.Add(hint);
        outBox = Kit.TextBox("", 20, 188, 820, true);
        outBox.Height = 430;
        outBox.ReadOnly = true;
        outBox.ScrollBars = ScrollBars.Vertical;
        Controls.Add(outBox);
        Gen(null, null);
    }

    void Gen(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string t = topic.Text.Trim();
        if (t.Length == 0) { Kit.SetError(err, "请填写主题或产品名称。"); return; }
        string w = who.Text.Trim().Length == 0 ? "新手" : who.Text.Trim();
        string p = pain.Text.Trim().Length == 0 ? "效率翻倍" : pain.Text.Trim();
        string n = num.Text.Trim().Length == 0 ? "3" : num.Text.Trim();
        string st = style.SelectedItem == null ? "干货型" : style.SelectedItem.ToString();
        string[] list;
        if (st == "干货型")
        {
            list = new string[] {
                w + "必看｜" + t + "的" + n + "个关键细节",
                "别再瞎试了，" + t + "这样做" + p,
                n + "步搞定" + t + "，" + w + "直接抄作业",
                "把" + t + "讲透：从入门到" + p,
                t + "踩坑实录｜" + w + "看完少走半年弯路",
                "花了" + n + "天总结的" + t + "清单，建议收藏",
                w + "如何用" + t + "做到" + p,
                t + "｜" + n + "个细节决定成败"
            };
        }
        else if (st == "情绪型")
        {
            list = new string[] {
                "原来" + t + "可以这么" + p + "，后悔没早知道",
                "被" + t + "救了一次，" + w + "真的需要",
                "如果你也在" + t + "上焦虑，这篇写给你",
                t + "之后，我终于" + p + "了",
                "别硬扛了，" + w + "的" + t + "可以更轻松",
                "关于" + t + "，我想说" + n + "句真心话",
                "从崩溃到" + p + "，只因为换了" + t,
                t + "这件事，越早明白越好"
            };
        }
        else
        {
            list = new string[] {
                t + "横评｜" + n + "款实测，第" + n + "个最惊喜",
                "自费买了" + n + "个" + t + "，只推荐这一个",
                t + "真实使用" + n + "天，" + p + "是真的吗",
                n + "款" + t + "对比：" + w + "该怎么选",
                t + "开箱｜值不值这个价，说点实话",
                "同价位" + t + "怎么挑？看这" + n + "点够了",
                t + "测评避雷：这" + n + "种情况别买",
                "用了一个月，" + t + "的优缺点都在这"
            };
        }
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("建议标题（括号内为字数，≤20 字为佳）：");
        sb.AppendLine();
        int i = 1;
        foreach (string s in list)
        {
            int c = Count(s);
            sb.AppendLine(i.ToString() + ". " + s);
            sb.AppendLine("    字数 " + c + (c > 20 ? "  ⚠ 超过 20 字，可能被折叠" : "  ✓"));
            sb.AppendLine();
            i++;
        }
        sb.AppendLine("写法提示：");
        sb.AppendLine("  · 前 6 个字最关键，把人群词或结果词放最前；");
        sb.AppendLine("  · 数字具体比「几个」更可信（3 个 > 几个）；");
        sb.AppendLine("  · 避免「最」「第一」「治疗」等极限与医疗用语，易被限流；");
        sb.AppendLine("  · 一次生成多个标题后做 A/B 测试，同类内容连发 3 条对比数据。");
        outBox.Text = sb.ToString();
    }

    static int Count(string s)
    {
        int n = 0;
        foreach (char c in s) if (!char.IsWhiteSpace(c)) n++;
        return n;
    }
}
