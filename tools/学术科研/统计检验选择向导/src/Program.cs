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
    const string Tool = "统计检验选择向导";
    ComboBox dataType, groups, paired, normal;
    Label err;
    TextBox res;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(820, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("1. 因变量数据类型", 20, 22, 150, 23));
        dataType = Kit.ComboBox(new string[] { "连续型（身高、浓度、得分）", "分类型（是/否、有效率）" }, 180, 19, 300);
        Controls.Add(dataType);
        Controls.Add(Kit.Label("2. 比较的组数", 20, 62, 150, 23));
        groups = Kit.ComboBox(new string[] { "1 组（与已知标准比）", "2 组", "3 组及以上" }, 180, 59, 300);
        Controls.Add(groups);
        Controls.Add(Kit.Label("3. 是否为配对/重复测量", 20, 102, 170, 23));
        paired = Kit.ComboBox(new string[] { "否（独立样本）", "是（同一批对象前后测）" }, 195, 99, 280);
        Controls.Add(paired);
        Controls.Add(Kit.Label("4. 数据是否近似正态", 20, 142, 170, 23));
        normal = Kit.ComboBox(new string[] { "是 / 未知但样本量较大", "否 / 明显偏态或等级资料" }, 195, 139, 280);
        Controls.Add(normal);
        err = Kit.ErrorLabel(20, 182, 760); Controls.Add(err);
        Controls.Add(Kit.Button("推荐检验方法", 20, 212, 140, Run));
        res = Kit.TextBox("", 20, 256, 768, true);
        res.Height = 320;
        res.ReadOnly = true;
        res.ScrollBars = ScrollBars.Vertical;
        Controls.Add(res);
        Run(null, null);
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        bool cont = dataType.SelectedIndex == 0;
        bool two = groups.SelectedIndex == 1;
        bool many = groups.SelectedIndex == 2;
        bool one = groups.SelectedIndex == 0;
        bool isPaired = paired.SelectedIndex == 1;
        bool isNormal = normal.SelectedIndex == 0;
        string test, alt, pre, note;
        if (cont && isNormal)
        {
            if (one) { test = "单样本 t 检验"; alt = "单样本 Wilcoxon 符号秩检验"; }
            else if (two && isPaired) { test = "配对样本 t 检验"; alt = "Wilcoxon 符号秩检验"; }
            else if (two) { test = "独立样本 t 检验（方差不齐用 Welch）"; alt = "Mann-Whitney U 检验"; }
            else { test = isPaired ? "重复测量方差分析（ANOVA）" : "单因素方差分析（ANOVA）"; alt = "Kruskal-Wallis 检验"; }
            pre = "正态性可用 Shapiro-Wilk（n<50）或偏度/直方图判断；独立样本需先做方差齐性检验（Levene）。";
            note = "多组比较显著后需做事后两两比较（Tukey 或 Bonferroni 校正）。";
        }
        else if (cont)
        {
            if (one) { test = "单样本 Wilcoxon 符号秩检验"; alt = "—"; }
            else if (two && isPaired) { test = "Wilcoxon 符号秩检验"; alt = "符号检验（样本极少时）"; }
            else if (two) { test = "Mann-Whitney U 检验"; alt = "—"; }
            else { test = "Kruskal-Wallis 检验"; alt = "—"; }
            pre = "非参数方法比较中位数/分布位置，不要求正态，但对分布形状差异敏感。";
            note = "结果表述建议写「中位数（四分位距）」而非均值±标准差。";
        }
        else
        {
            if (two && isPaired) { test = "McNemar 检验"; alt = "—"; }
            else if (two) { test = "卡方检验（2×2）"; alt = "Fisher 精确检验（理论频数<5）"; }
            else if (many) { test = "卡方检验（R×C）"; alt = "Fisher 精确检验（小样本）"; }
            else { test = "单样本比例检验（二项检验）"; alt = "—"; }
            pre = "检查每个单元格理论频数：≥5 用卡方，<5 用 Fisher 精确检验。";
            note = "配对设计的分类型数据用 McNemar；报告应给出率与 95% 置信区间。";
        }
        res.Text = "推荐检验：" + test + "\r\n\r\n备选方法：" + alt + "\r\n\r\n前提检查：" + pre + "\r\n\r\n报告提示：" + note +
            "\r\n\r\n补充：样本量过小（每组<10）或极端偏态时，优先考虑非参数方法或精确检验；多组多因素设计用回归/方差分析模型而非逐对比较。";
    }
}
