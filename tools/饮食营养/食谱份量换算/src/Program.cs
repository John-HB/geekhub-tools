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
    NumericUpDown org, target;
    ComboBox unit;
    TextBox recipe;
    Label err, res;
    TextBox outBox;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "食谱份量换算";
        Font = Kit.UiFont;
        ClientSize = new Size(900, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("原配方份量", 20, 22, 80, 23));
        org = Kit.Number(2m, 1, 100, 0, 104, 19, 70); Controls.Add(org);
        Controls.Add(Kit.Label("目标份量", 190, 22, 66, 23));
        target = Kit.Number(5m, 1, 100, 0, 258, 19, 70); Controls.Add(target);
        Controls.Add(Kit.Label("份量单位", 344, 22, 66, 23));
        unit = Kit.ComboBox(new string[] { "人份", "个", "份（盘）" }, 412, 19, 100); Controls.Add(unit);
        err = Kit.ErrorLabel(524, 22, 356); Controls.Add(err);
        Controls.Add(Kit.Label("原料清单（每行：名称 数量 单位，如 面粉 200 g）", 20, 56, 400, 23));
        recipe = Kit.TextBox("面粉 200 g\r\n鸡蛋 2 个\r\n牛奶 120 ml\r\n糖 30 g\r\n黄油 40 g", 20, 84, 420, true);
        recipe.Height = 400;
        recipe.ScrollBars = ScrollBars.Vertical;
        Controls.Add(recipe);
        Controls.Add(Kit.Button("换算并取整建议", 20, 496, 140, Calc));
        Controls.Add(Kit.Button("复制结果", 170, 496, 100, Copy));
        res = Kit.Label("", 20, 532, 860, 30); res.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold); res.ForeColor = Color.SeaGreen; Controls.Add(res);
        outBox = Kit.TextBox("", 456, 84, 424, true);
        outBox.Height = 540;
        outBox.ScrollBars = ScrollBars.Vertical;
        Controls.Add(outBox);
        Label tip = Kit.Label("支持 g/kg/ml/L/个/勺/杯 等常见单位；无法识别的行原样保留，方便手工核对。", 20, 570, 420, 46);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double k = (double)target.Value / (double)org.Value;
        res.Text = "换算系数 ×" + k.ToString("0.000") + "（" + org.Value + " " + unit.SelectedItem + " → " + target.Value + " " + unit.SelectedItem + "）";
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("换算后原料（系数 ×" + k.ToString("0.000") + "）：");
        sb.AppendLine();
        foreach (string line in recipe.Text.Replace("\r\n", "\n").Split('\n'))
        {
            string t = line.Trim();
            if (t.Length == 0) continue;
            string[] p = t.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            double num = 0;
            string amount = "";
            string unitStr = "";
            string name = "";
            bool ok = false;
            for (int i = 1; i < p.Length; i++)
            {
                if (double.TryParse(p[i], out num)) { name = string.Join(" ", p, 0, i); amount = num.ToString("0.###"); unitStr = i + 1 < p.Length ? p[i + 1] : ""; ok = true; break; }
            }
            if (!ok)
            {
                sb.AppendLine("  " + t + "   （未识别，请手工调整）");
                continue;
            }
            double v = num * k;
            string shown = Round(v);
            sb.AppendLine("  " + name + " " + shown + " " + unitStr + "   （原 " + num.ToString("0.###") + " " + unitStr + "）");
        }
        sb.AppendLine();
        sb.AppendLine("操作提示：");
        sb.AppendLine("  · 液体按 ml/L 直接线性放大，固体按 g/kg 放大；");
        sb.AppendLine("  · 盐、酵母、泡打粉、香料等按 0.8–0.9 倍缩放，避免过咸或发苦；");
        sb.AppendLine("  · 鸡蛋不足整数时按「向上取整」并用少量水/牛奶补足液体；");
        sb.AppendLine("  · 烘烤类放大后需延长烘烤时间 10–20%，温度不变；");
        sb.AppendLine("  · 锅具容量有限时宁分两批，不要压薄影响受热。");
        outBox.Text = sb.ToString();
    }

    static string Round(double v)
    {
        if (v >= 100) return Math.Round(v).ToString("0");
        if (v >= 10) return Math.Round(v * 2) / 2 + "";
        if (v >= 1) return (Math.Round(v * 4) / 4).ToString("0.##");
        return v.ToString("0.###");
    }

    void Copy(object sender, EventArgs e)
    {
        if (outBox.Text.Length == 0) { Kit.SetError(err, "没有可复制的结果。"); return; }
        Clipboard.SetText(outBox.Text);
        Kit.SetError(err, "已复制到剪贴板。");
    }
}
