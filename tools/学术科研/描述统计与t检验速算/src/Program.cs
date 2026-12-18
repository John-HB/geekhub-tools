using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
    const string Tool = "描述统计与t检验速算";
    TextBox gA, gB;
    CheckBox pairedBox;
    Label err;
    TextBox res;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(860, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("A 组数据", 16, 18, 90, 23));
        Controls.Add(Kit.Label("B 组数据", 300, 18, 90, 23));
        gA = Kit.TextBox("", 16, 44, 260, true); gA.Height = 240; gA.ScrollBars = ScrollBars.Vertical; Controls.Add(gA);
        gB = Kit.TextBox("", 300, 44, 260, true); gB.Height = 240; gB.ScrollBars = ScrollBars.Vertical; Controls.Add(gB);
        Controls.Add(Kit.Label("每行一个数值；也可用逗号、空格、分号分隔。", 16, 292, 540, 23));
        pairedBox = new CheckBox();
        pairedBox.Text = "配对设计（两组数据一一对应，长度需相同）";
        pairedBox.Location = new Point(16, 320);
        pairedBox.Size = new Size(520, 24);
        pairedBox.Font = Kit.UiFont;
        Controls.Add(pairedBox);
        err = Kit.ErrorLabel(16, 350, 820); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 16, 380, 110, Run));
        Controls.Add(Kit.Button("清空", 136, 380, 90, (s, e) => { gA.Text = ""; gB.Text = ""; res.Text = ""; }));
        res = Kit.TextBox("", 16, 424, 828, true);
        res.Height = 196;
        res.ReadOnly = true;
        res.ScrollBars = ScrollBars.Vertical;
        Controls.Add(res);
    }

    List<double> Parse(string text)
    {
        List<double> list = new List<double>();
        char[] sep = new char[] { ',', '，', ' ', '\t', ';', '；', '\r', '\n' };
        foreach (string part in text.Split(sep, StringSplitOptions.RemoveEmptyEntries))
        {
            double v;
            if (double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) list.Add(v);
            else if (double.TryParse(part, NumberStyles.Float, CultureInfo.CurrentCulture, out v)) list.Add(v);
        }
        return list;
    }

    static string S(double v) { return v.ToString("0.####"); }

    static void Desc(System.Text.StringBuilder sb, string name, List<double> xs)
    {
        double sum = 0; foreach (double x in xs) sum += x;
        double mean = sum / xs.Count;
        double ss = 0; foreach (double x in xs) ss += (x - mean) * (x - mean);
        double sd = xs.Count > 1 ? Math.Sqrt(ss / (xs.Count - 1)) : 0;
        double se = sd / Math.Sqrt(xs.Count);
        List<double> sorted = new List<double>(xs); sorted.Sort();
        sb.AppendLine(name + "：n=" + xs.Count + "，均值=" + S(mean) + "，SD=" + S(sd) + "，SE=" + S(se));
        sb.AppendLine("  中位数=" + S(Median(sorted)) + "，最小=" + S(sorted[0]) + "，最大=" + S(sorted[sorted.Count - 1]));
    }

    static double Median(List<double> s)
    {
        int n = s.Count;
        if (n == 0) return 0;
        return n % 2 == 1 ? s[n / 2] : (s[n / 2 - 1] + s[n / 2]) / 2.0;
    }

    // Student t 分布尾部概率（双侧）
    static double PBeta(double x, double a, double b)
    {
        double bt = Math.Exp(LogGamma(a + b) - LogGamma(a) - LogGamma(b) + a * Math.Log(x) + b * Math.Log(1 - x));
        if (x < (a + 1) / (a + b + 2)) return bt * BetaCf(x, a, b) / a;
        return 1 - bt * BetaCf(1 - x, b, a) / b;
    }

    static double BetaCf(double x, double a, double b)
    {
        double qab = a + b, qap = a + 1, qam = a - 1;
        double c = 1, d = 1 - qab * x / qap;
        if (Math.Abs(d) < 1e-30) d = 1e-30;
        d = 1 / d;
        double h = d;
        for (int m = 1; m <= 200; m++)
        {
            int m2 = 2 * m;
            double aa = m * (b - m) * x / ((qam + m2) * (a + m2));
            d = 1 + aa * d; if (Math.Abs(d) < 1e-30) d = 1e-30;
            c = 1 + aa / c; if (Math.Abs(c) < 1e-30) c = 1e-30;
            d = 1 / d; h *= d * c;
            aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2));
            d = 1 + aa * d; if (Math.Abs(d) < 1e-30) d = 1e-30;
            c = 1 + aa / c; if (Math.Abs(c) < 1e-30) c = 1e-30;
            d = 1 / d;
            double del = d * c; h *= del;
            if (Math.Abs(del - 1) < 1e-12) break;
        }
        return h;
    }

    static double LogGamma(double x)
    {
        double[] cof = { 76.18009172947146, -86.50532032941677, 24.01409824083091, -1.231739572450155, 0.1208650973866179e-2, -0.5395239384953e-5 };
        double y = x, tmp = x + 5.5;
        tmp -= (x + 0.5) * Math.Log(tmp);
        double ser = 1.000000000190015;
        for (int j = 0; j < 6; j++) ser += cof[j] / ++y;
        return -tmp + Math.Log(2.5066282746310005 * ser / x);
    }

    static double PTwoTail(double t, double df)
    {
        if (double.IsNaN(t) || df <= 0) return double.NaN;
        double x = df / (df + t * t);
        return PBeta(x, df / 2.0, 0.5);
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        res.Text = "";
        List<double> a = Parse(gA.Text), b = Parse(gB.Text);
        if (a.Count < 2) { Kit.SetError(err, "A 组至少需要 2 个有效数值。"); return; }
        if (b.Count < 2) { Kit.SetError(err, "B 组至少需要 2 个有效数值。"); return; }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("【描述统计】");
        Desc(sb, "A 组", a);
        Desc(sb, "B 组", b);
        sb.AppendLine();
        if (pairedBox.Checked)
        {
            if (a.Count != b.Count) { Kit.SetError(err, "配对设计要求两组数值个数相同。"); return; }
            List<double> dif = new List<double>();
            for (int i = 0; i < a.Count; i++) dif.Add(a[i] - b[i]);
            double sum = 0; foreach (double d in dif) sum += d;
            double md = sum / dif.Count;
            double ss = 0; foreach (double d in dif) ss += (d - md) * (d - md);
            double sd = Math.Sqrt(ss / (dif.Count - 1));
            double se = sd / Math.Sqrt(dif.Count);
            double t = se == 0 ? 0 : md / se;
            double df = dif.Count - 1;
            double p = PTwoTail(t, df);
            double dz = sd == 0 ? 0 : md / sd;
            sb.AppendLine("【配对样本 t 检验】");
            sb.AppendLine("  差值均值=" + S(md) + "，差值 SD=" + S(sd) + "，n=" + dif.Count);
            sb.AppendLine("  t(" + df + ")=" + S(t) + "，P=" + (p < 0.0001 ? "<0.0001" : S(p)) + "，Cohen's dz=" + S(dz));
            sb.AppendLine("  解读：" + (p < 0.05 ? "两组差异具统计学显著性。" : "两组差异未达统计学显著（P≥0.05）。"));
        }
        else
        {
            double ma = Mean(a), mb = Mean(b);
            double va = Var(a), vb = Var(b);
            int na = a.Count, nb = b.Count;
            double sp2 = ((na - 1) * va + (nb - 1) * vb) / (na + nb - 2);
            double tPool = (ma - mb) / Math.Sqrt(sp2 * (1.0 / na + 1.0 / nb));
            double seW = Math.Sqrt(va / na + vb / nb);
            double tW = (ma - mb) / seW;
            double dfW = Math.Pow(va / na + vb / nb, 2) / (Math.Pow(va / na, 2) / (na - 1) + Math.Pow(vb / nb, 2) / (nb - 1));
            double pP = PTwoTail(tPool, na + nb - 2);
            double pW = PTwoTail(tW, dfW);
            double d = Math.Sqrt(sp2) == 0 ? 0 : (ma - mb) / Math.Sqrt(sp2);
            double diff = ma - mb;
            double ciLo = diff - 1.96 * seW, ciHi = diff + 1.96 * seW;
            sb.AppendLine("【独立样本 t 检验】");
            sb.AppendLine("  均值差 (A-B)=" + S(diff) + "，差值 95% CI≈[" + S(ciLo) + ", " + S(ciHi) + "]");
            sb.AppendLine("  等方差：t(" + (na + nb - 2) + ")=" + S(tPool) + "，P=" + (pP < 0.0001 ? "<0.0001" : S(pP)));
            sb.AppendLine("  Welch：t(" + S(Math.Round(dfW, 1)) + ")=" + S(tW) + "，P=" + (pW < 0.0001 ? "<0.0001" : S(pW)));
            sb.AppendLine("  Cohen's d=" + S(d) + "（0.2 小 / 0.5 中 / 0.8 大）");
            sb.AppendLine("  建议：方差不齐或样本量不等时以 Welch 结果为准。");
            sb.AppendLine("  解读：" + (pW < 0.05 ? "两组差异具统计学显著性（以 Welch 为准）。" : "两组差异未达统计学显著（以 Welch 为准）。"));
        }
        res.Text = sb.ToString();
    }

    static double Mean(List<double> xs) { double s = 0; foreach (double x in xs) s += x; return s / xs.Count; }

    static double Var(List<double> xs)
    {
        double m = Mean(xs), s = 0;
        foreach (double x in xs) s += (x - m) * (x - m);
        return xs.Count > 1 ? s / (xs.Count - 1) : 0;
    }
}
