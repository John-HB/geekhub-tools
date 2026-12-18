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
    TextBox spec, newSpec;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "轮胎规格解读与升级换算";
        Font = Kit.UiFont;
        ClientSize = new Size(830, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("原规格", 20, 22, 60, 23));
        spec = Kit.TextBox("205/55R16", 84, 19, 150, false); Controls.Add(spec);
        Controls.Add(Kit.Label("拟换规格", 250, 22, 70, 23));
        newSpec = Kit.TextBox("215/50R17", 324, 19, 150, false); Controls.Add(newSpec);
        err = Kit.ErrorLabel(20, 54, 790); Controls.Add(err);
        Controls.Add(Kit.Button("解读并对比", 20, 82, 130, Calc));
        res = Kit.Label("", 20, 122, 790, 34);
        res.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 164, 790, true);
        detail.Height = 436;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    static bool Parse(string s, out double w, out double ar, out double rim, out string extra)
    {
        w = 0; ar = 0; rim = 0; extra = "";
        s = s.Trim().ToUpper().Replace(" ", "");
        int slash = s.IndexOf('/');
        int r = s.IndexOf('R');
        if (slash <= 0 || r <= slash) return false;
        if (!double.TryParse(s.Substring(0, slash), out w)) return false;
        if (!double.TryParse(s.Substring(slash + 1, r - slash - 1), out ar)) return false;
        string rest = s.Substring(r + 1);
        int cut = 0;
        while (cut < rest.Length && (char.IsDigit(rest[cut]) || rest[cut] == '.')) cut++;
        if (cut == 0) return false;
        if (!double.TryParse(rest.Substring(0, cut), out rim)) return false;
        extra = rest.Substring(cut);
        return true;
    }

    static double Diameter(double w, double ar, double rim)
    {
        return rim * 25.4 + 2 * (w * ar / 100.0);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double w1, a1, r1, w2, a2, r2;
        string ex1, ex2;
        if (!Parse(spec.Text, out w1, out a1, out r1, out ex1)) { Kit.SetError(err, "原规格格式不对，示例：205/55R16"); return; }
        bool hasNew = Parse(newSpec.Text, out w2, out a2, out r2, out ex2);
        double d1 = Diameter(w1, a1, r1);
        double circ1 = Math.PI * d1;
        res.Text = "原规格 205/55R16 外径 " + (d1 / 10).ToString("0.0") + " cm｜周长 " + (circ1 / 10).ToString("0.0") + " cm｜胎宽 " + w1.ToString("0") + " mm";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、原规格解读");
        sb.AppendLine("  " + w1.ToString("0") + " = 胎宽 " + w1.ToString("0") + " mm（断面宽度）");
        sb.AppendLine("  " + a1.ToString("0") + " = 扁平比 " + a1.ToString("0") + "%，胎壁高度 " + (w1 * a1 / 100).ToString("0.0") + " mm");
        sb.AppendLine("  R = 子午线轮胎（Radial），" + r1.ToString("0") + " = 轮辋直径 " + r1.ToString("0") + " 英寸");
        sb.AppendLine("  外径 = " + r1.ToString("0") + "×25.4 + 2×" + (w1 * a1 / 100).ToString("0.0") + " = " + d1.ToString("0.0") + " mm");
        sb.AppendLine("  周长 " + circ1.ToString("0.0") + " mm，车速表按此周长标定。");
        if (ex1.Length > 0) sb.AppendLine("  后缀 " + ex1 + "：常见 91V 表示载重指数 91（615 kg）、速度级别 V（240 km/h）。");
        sb.AppendLine();
        if (hasNew)
        {
            double d2 = Diameter(w2, a2, r2);
            double diff = (d2 - d1) / d1 * 100;
            res.Text = "外径 " + (d1 / 10).ToString("0.0") + " → " + (d2 / 10).ToString("0.0") + " cm（" + diff.ToString("+0.00;-0.00") + "%）" + (Math.Abs(diff) <= 3 ? "｜✓ 在 ±3% 合理范围" : "｜✗ 超出 ±3%，不建议");
            sb.AppendLine("二、升级对比");
            sb.AppendLine("  新规格 " + newSpec.Text.Trim().ToUpper() + "：胎宽 " + w2.ToString("0") + " mm，扁平比 " + a2.ToString("0") + "%，轮辋 " + r2.ToString("0") + " 英寸。");
            sb.AppendLine("  外径 " + d2.ToString("0.0") + " mm（原 " + d1.ToString("0.0") + " mm），差值 " + (d2 - d1).ToString("+0;-0") + " mm，偏差 " + diff.ToString("+0.00;-0.00") + "%。");
            sb.AppendLine("  实际车速 = 表显车速 × " + (d2 / d1).ToString("0.0000") + "；" + (Math.Abs(diff) > 0.5 ? "车速表会有 " + Math.Abs(diff).ToString("0.0") + "% 偏差。" : "基本无偏差。"));
            sb.AppendLine("  " + (Math.Abs(diff) <= 3 ? "✓ 在行业常用的 ±3% 以内，可接受。" : "✗ 超出 ±3%，会导致 ABS/ESP 误判、动力下降与年检风险，请换方案。"));
            sb.AppendLine("  离地间隙变化 " + ((d2 - d1) / 2).ToString("+0.0;-0.0") + " mm；胎宽变化 " + (w2 - w1).ToString("+0;-0") + " mm（加宽 10 mm 以上注意轮眉与转向刮蹭）。");
            sb.AppendLine();
        }
        sb.AppendLine(hasNew ? "三、升级要点" : "三、选胎要点");
        sb.AppendLine("  · 外径偏差控制在 ±3% 内，否则车速表、ABS、ESP 都会失准；");
        sb.AppendLine("  · 轮辋加 1 英寸时，扁平比通常要降 5（如 55→50）才能保持外径接近；");
        sb.AppendLine("  · 胎宽加宽会增加滚动阻力，油耗约升 2–5%，但抓地与制动更好；");
        sb.AppendLine("  · 载重指数不得低于原厂要求（查车门 B 柱或油箱盖标签），速度级别不低于原厂；");
        sb.AppendLine("  · 四条一起换，同轴必须同规格同花纹；单换一条时新旧花纹深度差 ≤2 mm；");
        sb.AppendLine("  · 换装后做动平衡与四轮定位，胎压按车门标签（通常 2.3–2.5 bar 冷态）。");
        sb.AppendLine();
        sb.AppendLine("四、常见换算示例");
        sb.AppendLine("  205/55R16 → 215/50R17：外径 +0.8%，最接近的升级；");
        sb.AppendLine("  225/45R17 → 225/40R18：外径 +0.9%，常见运动取向；");
        sb.AppendLine("  195/65R15 → 205/55R16：外径 +0.4%，家用舒适向。");
        detail.Text = sb.ToString();
    }
}
