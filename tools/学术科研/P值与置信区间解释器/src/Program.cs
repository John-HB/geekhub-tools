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
    const string Tool = "P值与置信区间解释器";
    NumericUpDown pVal, nVal, ciLow, ciHigh;
    ComboBox side;
    Label err;
    TextBox res;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(800, 580);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("P 值", 20, 22, 60, 23));
        pVal = Kit.Number(0.03m, 0m, 1m, 4, 90, 19, 120); Controls.Add(pVal);
        Controls.Add(Kit.Label("样本量 n", 240, 22, 70, 23));
        nVal = Kit.Number(100, 2, 1000000, 0, 320, 19, 120); Controls.Add(nVal);
        Controls.Add(Kit.Label("检验类型", 20, 62, 70, 23));
        side = Kit.ComboBox(new string[] { "双侧检验", "单侧（预期增大）", "单侧（预期减小）" }, 90, 59, 200);
        side.SelectedIndexChanged += (s, e) => Run(null, null);
        Controls.Add(side);
        Controls.Add(Kit.Label("95% CI 下限", 20, 102, 100, 23));
        ciLow = Kit.Number(-0.5m, -1000000m, 1000000m, 3, 124, 99, 120); Controls.Add(ciLow);
        Controls.Add(Kit.Label("上限", 260, 102, 40, 23));
        ciHigh = Kit.Number(0.8m, -1000000m, 1000000m, 3, 300, 99, 120); Controls.Add(ciHigh);
        err = Kit.ErrorLabel(20, 138, 760); Controls.Add(err);
        Controls.Add(Kit.Button("解释这个结果", 20, 168, 140, Run));
        res = Kit.TextBox("", 20, 212, 760, true);
        res.Height = 340;
        res.ReadOnly = true;
        res.ScrollBars = ScrollBars.Vertical;
        Controls.Add(res);
        Run(null, null);
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double p = (double)pVal.Value;
        double alpha = 0.05;
        bool sig = p < alpha;
        string dir = side.SelectedIndex == 0 ? "双侧" : (side.SelectedIndex == 1 ? "单侧（预期增大）" : "单侧（预期减小）");
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、结论（α = 0.05，" + dir + "）");
        sb.AppendLine(sig
            ? "  P = " + p.ToString("0.0000") + " < 0.05：在 0.05 水平下结果具统计学显著性，可以认为样本观察到的差异不太可能仅由抽样误差造成。"
            : "  P = " + p.ToString("0.0000") + " ≥ 0.05：在 0.05 水平下结果不具统计学显著性，现有数据不足以否定原假设。");
        sb.AppendLine();
        sb.AppendLine("二、P 值的准确含义");
        sb.AppendLine("  若原假设成立，重复同样研究时出现「当前或更极端」结果的概率为 " + p.ToString("0.0000") + "。");
        sb.AppendLine("  它描述的是数据与原假设的相容程度，不是「原假设为真的概率」，也不是「结论错误的概率」。");
        sb.AppendLine();
        sb.AppendLine("三、置信区间解读");
        double lo = (double)ciLow.Value, hi = (double)ciHigh.Value;
        if (lo >= hi) { Kit.SetError(err, "置信区间下限应小于上限。"); return; }
        bool crossZero = lo < 0 && hi > 0;
        sb.AppendLine("  95% CI = [" + lo.ToString("0.###") + ", " + hi.ToString("0.###") + "]，宽度 " + (hi - lo).ToString("0.###") + "。");
        sb.AppendLine(crossZero
            ? "  区间跨越 0，与「差异不显著」一致；但同时说明效应方向仍不确定，不能断言没有效应。"
            : "  区间不跨越 0，方向与显著性结论一致，且可据此判断效应大小的可能范围。");
        sb.AppendLine();
        sb.AppendLine("四、常见误读提示");
        sb.AppendLine("  1. P 小 ≠ 效应大：样本量越大，同样大小的效应越容易得到小 P。");
        sb.AppendLine("  2. P 大 ≠ 没有效应：可能只是样本量不足（当前 n = " + nVal.Value.ToString("0") + "）。");
        sb.AppendLine("  3. 显著性 ≠ 临床/实际重要性：需结合效应量与置信区间判断。");
        sb.AppendLine("  4. 多次比较会抬高假阳性率：比较 k 次时建议使用 Bonferroni（α/k）等校正。");
        sb.AppendLine();
        sb.AppendLine("五、写作建议");
        sb.AppendLine("  报告格式：统计量、自由度、P 值、效应量与 95% CI 一并给出，例如「t(48)=2.31, P=0.026, d=0.66, 95% CI [0.05, 0.71]」。");
        res.Text = sb.ToString();
    }
}
