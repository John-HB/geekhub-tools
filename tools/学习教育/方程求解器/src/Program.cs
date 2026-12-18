using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace EquationSolver
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine + (ex == null ? "未知错误" : ex.Message),
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // 精确分数（用于一元二次的有理根显示）
    public struct Frac
    {
        public long Num;
        public long Den;

        public Frac(long n, long d)
        {
            if (d == 0) throw new DivideByZeroException();
            if (d < 0) { n = -n; d = -d; }
            long g = Gcd(Math.Abs(n), d);
            if (g == 0) g = 1;
            Num = n / g;
            Den = d / g;
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0) { long t = a % b; a = b; b = t; }
            return a == 0 ? 1 : a;
        }

        public static Frac operator +(Frac a, Frac b) { return new Frac(checked(a.Num * b.Den + b.Num * a.Den), checked(a.Den * b.Den)); }
        public static Frac operator -(Frac a) { return new Frac(-a.Num, a.Den); }
        public static Frac operator -(Frac a, Frac b) { return a + (-b); }
        public static Frac operator *(Frac a, Frac b) { return new Frac(checked(a.Num * b.Num), checked(a.Den * b.Den)); }
        public static Frac operator /(Frac a, Frac b) { return new Frac(checked(a.Num * b.Den), checked(a.Den * b.Num)); }

        public double ToDouble() { return (double)Num / (double)Den; }

        public override string ToString()
        {
            return Den == 1 ? Num.ToString() : Num + "/" + Den;
        }

        // 支持整数、小数（如 1.25）、分数（如 3/4）
        public static bool TryParse(string s, out Frac f)
        {
            f = new Frac(0, 1);
            if (s == null) return false;
            s = s.Trim().Replace(" ", "");
            if (s.Length == 0) return false;

            int slash = s.IndexOf('/');
            if (slash >= 0)
            {
                long n, d;
                if (!long.TryParse(s.Substring(0, slash), out n)) return false;
                if (!long.TryParse(s.Substring(slash + 1), out d) || d == 0) return false;
                try { f = new Frac(n, d); } catch { return false; }
                return true;
            }

            // 小数 → 分数
            bool neg = false;
            if (s.StartsWith("-")) { neg = true; s = s.Substring(1); }
            else if (s.StartsWith("+")) s = s.Substring(1);
            int dot = s.IndexOf('.');
            try
            {
                if (dot < 0)
                {
                    long v;
                    if (!long.TryParse(s, out v)) return false;
                    f = new Frac(neg ? -v : v, 1);
                    return true;
                }
                string ip = s.Substring(0, dot);
                string fp = s.Substring(dot + 1);
                if (fp.Length == 0) fp = "0";
                if (fp.Length > 10) return false; // 防溢出
                long iva = ip.Length == 0 ? 0 : long.Parse(ip);
                long fva = long.Parse(fp);
                long den = 1;
                for (int i = 0; i < fp.Length; i++) den = checked(den * 10);
                long num = checked(iva * den + fva);
                f = new Frac(neg ? -num : num, den);
                return true;
            }
            catch { return false; }
        }
    }

    public class MainForm : Form
    {
        private TextBox tA1, tB1, tC1, tA2, tB2, tC2;
        private TextBox tResultQuad, tResultSys;
        private Label lblErrQuad, lblErrSys;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "方程求解器";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(720, 560);
            StartPosition = FormStartPosition.CenterScreen;

            var tc = new TabControl();
            tc.SetBounds(12, 10, 696, 532);
            tc.Parent = this;

            // —— Tab1 一元二次 ——
            var p1 = new TabPage("一元二次 ax²+bx+c=0");
            tc.TabPages.Add(p1);
            p1.Padding = new Padding(10);

            var lblQuad = new Label();
            lblQuad.Text = "输入 a、b、c（支持整数/小数/分数，如 1、-2.5、3/4），a 不能为 0：";
            lblQuad.SetBounds(14, 16, 620, 24);
            lblQuad.Parent = p1;
            tA1 = QuadField(p1, "a =", 14, 48);
            tB1 = QuadField(p1, "b =", 180, 48);
            tC1 = QuadField(p1, "c =", 346, 48);
            var btnQuad = new Button();
            btnQuad.Text = "求解";
            btnQuad.BackColor = Color.FromArgb(215, 235, 215);
            btnQuad.SetBounds(530, 46, 100, 32);
            btnQuad.Parent = p1;
            btnQuad.Click += OnSolveQuad;
            lblErrQuad = new Label();
            lblErrQuad.ForeColor = Color.Red;
            lblErrQuad.SetBounds(14, 84, 620, 24);
            lblErrQuad.Parent = p1;
            tResultQuad = new TextBox();
            tResultQuad.Multiline = true;
            tResultQuad.ReadOnly = true;
            tResultQuad.ScrollBars = ScrollBars.Vertical;
            tResultQuad.Font = new Font("Consolas", 10F);
            tResultQuad.SetBounds(14, 110, 644, 360);
            tResultQuad.Parent = p1;

            // —— Tab2 二元一次方程组 ——
            var p2 = new TabPage("二元一次方程组");
            tc.TabPages.Add(p2);
            p2.Padding = new Padding(10);

            var lblSys = new Label();
            lblSys.Text = "求解方程组 a₁x + b₁y = c₁ ； a₂x + b₂y = c₂（克莱姆法则）：";
            lblSys.SetBounds(14, 16, 620, 24);
            lblSys.Parent = p2;

            var lblE1 = new Label();
            lblE1.Text = "第 1 个方程：";
            lblE1.SetBounds(14, 50, 90, 24);
            lblE1.Parent = p2;
            tA2 = SysField(p2, "a₁ =", 100, 46);
            tB2 = SysField(p2, "b₁ =", 280, 46);
            tC2 = SysField(p2, "c₁ =", 460, 46);
            var lblE2 = new Label();
            lblE2.Text = "第 2 个方程：";
            lblE2.SetBounds(14, 90, 90, 24);
            lblE2.Parent = p2;
            tA2b = SysField(p2, "a₂ =", 100, 86);
            tB2b = SysField(p2, "b₂ =", 280, 86);
            tC2b = SysField(p2, "c₂ =", 460, 86);

            var btnSys = new Button();
            btnSys.Text = "求解";
            btnSys.BackColor = Color.FromArgb(215, 235, 215);
            btnSys.SetBounds(530, 130, 120, 32);
            btnSys.Parent = p2;
            btnSys.Click += OnSolveSystem;
            lblErrSys = new Label();
            lblErrSys.ForeColor = Color.Red;
            lblErrSys.SetBounds(14, 168, 620, 24);
            lblErrSys.Parent = p2;
            tResultSys = new TextBox();
            tResultSys.Multiline = true;
            tResultSys.ReadOnly = true;
            tResultSys.ScrollBars = ScrollBars.Vertical;
            tResultSys.Font = new Font("Consolas", 10F);
            tResultSys.SetBounds(14, 194, 644, 276);
            tResultSys.Parent = p2;
        }

        private TextBox tA2b, tB2b, tC2b;

        private TextBox QuadField(Control parent, string label, int x, int y)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, y + 6, 26, 24);
            lbl.Parent = parent;
            var tb = new TextBox();
            tb.SetBounds(x + 26, y, 120, 26);
            tb.Font = new Font("Consolas", 10F);
            tb.Parent = parent;
            return tb;
        }

        private TextBox SysField(Control parent, string label, int x, int y)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, y + 6, 36, 24);
            lbl.Parent = parent;
            var tb = new TextBox();
            tb.SetBounds(x + 36, y, 120, 26);
            tb.Font = new Font("Consolas", 10F);
            tb.Parent = parent;
            return tb;
        }

        private static string Fmt(double v)
        {
            if (Math.Abs(v - Math.Round(v)) < 1e-10 && Math.Abs(v) < 1e15)
                return ((long)Math.Round(v)).ToString();
            return v.ToString("0.######");
        }

        private static bool IsPerfectSquare(long v)
        {
            if (v < 0) return false;
            long r = (long)Math.Sqrt((double)v);
            while (r * r > v) r--;
            while ((r + 1) * (r + 1) <= v) r++;
            return r * r == v;
        }

        private void OnSolveQuad(object sender, EventArgs e)
        {
            Frac a, b, c;
            if (!Frac.TryParse(tA1.Text, out a)) { ShowQuadErr("a 不是有效数字"); return; }
            if (!Frac.TryParse(tB1.Text, out b)) { ShowQuadErr("b 不是有效数字"); return; }
            if (!Frac.TryParse(tC1.Text, out c)) { ShowQuadErr("c 不是有效数字"); return; }
            if (a.Num == 0) { ShowQuadErr("a = 0 时不是二次方程，请检查输入（一次方程请用第二个标签页的思路处理）"); return; }
            lblErrQuad.Text = "";

            var sb = new StringBuilder();
            sb.AppendLine("方程：" + a + "x² + (" + b + ")x + (" + c + ") = 0");

            // 判别式 Δ = b² - 4ac（精确）
            Frac delta;
            bool exactDelta = true;
            try
            {
                Frac ac4 = a * c * new Frac(4, 1);
                delta = b * b - ac4;
            }
            catch (OverflowException)
            {
                delta = new Frac(0, 1);
                exactDelta = false;
            }

            double ad = a.ToDouble(), bd = b.ToDouble(), cd = c.ToDouble();
            double deltaD = bd * bd - 4 * ad * cd;

            if (exactDelta)
                sb.AppendLine("判别式 Δ = b² - 4ac = " + b + "² - 4×" + a + "×" + c + " = " + delta
                    + "（≈" + Fmt(deltaD) + "）");
            else
                sb.AppendLine("判别式 Δ ≈ " + Fmt(deltaD) + "（系数过大，改用小数计算）");

            try
            {
                if (exactDelta && delta.Num >= 0 && IsPerfectSquare(delta.Num) && IsPerfectSquare(delta.Den))
                {
                    // 精确有理根
                    Frac sq = new Frac((long)Math.Sqrt(delta.Num), (long)Math.Sqrt(delta.Den));
                    Frac denom = a * new Frac(2, 1);
                    Frac x1 = (-b + sq) / denom;
                    Frac x2 = (-b - sq) / denom;
                    if (delta.Num == 0)
                    {
                        sb.AppendLine("Δ = 0，方程有两个相等的实根：");
                        sb.AppendLine("x₁ = x₂ = " + x1 + "（≈" + Fmt(x1.ToDouble()) + "）");
                    }
                    else
                    {
                        sb.AppendLine("Δ > 0，方程有两个不相等的实根（精确分数 + 近似小数）：");
                        sb.AppendLine("x₁ = ( " + (-b) + " + √" + delta + " ) / " + denom + " = " + x1 + "（≈" + Fmt(x1.ToDouble()) + "）");
                        sb.AppendLine("x₂ = ( " + (-b) + " - √" + delta + " ) / " + denom + " = " + x2 + "（≈" + Fmt(x2.ToDouble()) + "）");
                    }
                    // 韦达定理校验
                    Frac sum = x1 + x2;
                    Frac prod = x1 * x2;
                    sb.AppendLine("校验（韦达定理）：x₁+x₂ = -b/a = " + sum + "；x₁·x₂ = c/a = " + prod);
                }
                else if (deltaD > 0)
                {
                    double sq = Math.Sqrt(deltaD);
                    double x1 = (-bd + sq) / (2 * ad);
                    double x2 = (-bd - sq) / (2 * ad);
                    sb.AppendLine("Δ > 0，方程有两个不相等的实根（无理根，小数近似）：");
                    sb.AppendLine("x₁ = " + Fmt(x1));
                    sb.AppendLine("x₂ = " + Fmt(x2));
                }
                else if (Math.Abs(deltaD) < 1e-12)
                {
                    sb.AppendLine("Δ ≈ 0，方程有两个相等的实根：");
                    sb.AppendLine("x₁ = x₂ = " + Fmt(-bd / (2 * ad)));
                }
                else
                {
                    double re = -bd / (2 * ad);
                    double im = Math.Sqrt(-deltaD) / (2 * Math.Abs(ad));
                    sb.AppendLine("Δ < 0，方程没有实根，有两个共轭复根：");
                    sb.AppendLine("x = " + Fmt(re) + " ± " + Fmt(im) + " i");
                }
            }
            catch (OverflowException)
            {
                sb.AppendLine("系数过大导致精确计算溢出，请缩小系数后重试。");
            }
            tResultQuad.Text = sb.ToString();
        }

        private void ShowQuadErr(string msg)
        {
            lblErrQuad.Text = msg;
            tResultQuad.Text = "";
        }

        private static bool TrySysVal(TextBox tb, out double v)
        {
            return double.TryParse((tb.Text ?? "").Trim(), NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out v);
        }

        private void OnSolveSystem(object sender, EventArgs e)
        {
            double a1, b1, c1, a2, b2, c2;
            if (!TrySysVal(tA2, out a1)) { ShowSysErr("a₁ 不是有效数字"); return; }
            if (!TrySysVal(tB2, out b1)) { ShowSysErr("b₁ 不是有效数字"); return; }
            if (!TrySysVal(tC2, out c1)) { ShowSysErr("c₁ 不是有效数字"); return; }
            if (!TrySysVal(tA2b, out a2)) { ShowSysErr("a₂ 不是有效数字"); return; }
            if (!TrySysVal(tB2b, out b2)) { ShowSysErr("b₂ 不是有效数字"); return; }
            if (!TrySysVal(tC2b, out c2)) { ShowSysErr("c₂ 不是有效数字"); return; }
            if (a1 == 0 && b1 == 0) { ShowSysErr("第 1 个方程没有 x、y 项，不是二元一次方程"); return; }
            if (a2 == 0 && b2 == 0) { ShowSysErr("第 2 个方程没有 x、y 项，不是二元一次方程"); return; }
            lblErrSys.Text = "";

            double D = a1 * b2 - a2 * b1;
            double Dx = c1 * b2 - c2 * b1;
            double Dy = a1 * c2 - a2 * c1;

            var sb = new StringBuilder();
            sb.AppendLine("方程组：");
            sb.AppendLine("  ①  " + Fmt(a1) + "x + (" + Fmt(b1) + ")y = " + Fmt(c1));
            sb.AppendLine("  ②  " + Fmt(a2) + "x + (" + Fmt(b2) + ")y = " + Fmt(c2));
            sb.AppendLine();
            sb.AppendLine("克莱姆法则：");
            sb.AppendLine("  D  = a₁b₂ - a₂b₁ = " + Fmt(a1) + "×" + Fmt(b2) + " - " + Fmt(a2) + "×" + Fmt(b1) + " = " + Fmt(D));
            sb.AppendLine("  Dx = c₁b₂ - c₂b₁ = " + Fmt(Dx));
            sb.AppendLine("  Dy = a₁c₂ - a₂c₁ = " + Fmt(Dy));
            sb.AppendLine();

            if (Math.Abs(D) > 1e-12)
            {
                double x = Dx / D, y = Dy / D;
                sb.AppendLine("D ≠ 0，方程组有唯一解：");
                sb.AppendLine("  x = Dx / D = " + Fmt(x));
                sb.AppendLine("  y = Dy / D = " + Fmt(y));
            }
            else
            {
                if (Math.Abs(Dx) < 1e-12 && Math.Abs(Dy) < 1e-12)
                {
                    sb.AppendLine("D = Dx = Dy = 0，两个方程等价（对应两条直线重合），方程组有无穷多解。");
                }
                else
                {
                    sb.AppendLine("D = 0 但 Dx、Dy 不全为 0，两条直线平行，方程组无解。");
                }
            }
            tResultSys.Text = sb.ToString();
        }

        private void ShowSysErr(string msg)
        {
            lblErrSys.Text = msg;
            tResultSys.Text = "";
        }
    }
}
