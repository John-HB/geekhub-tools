using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace MatrixCalc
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

    // 精确分数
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

        public static Frac Zero { get { return new Frac(0, 1); } }
        public bool IsZero { get { return Num == 0; } }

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

        public static bool TryParse(string s, out Frac f)
        {
            f = Zero;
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
                if (fp.Length > 10) return false;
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
        private ComboBox cmbRowsA, cmbColsA, cmbRowsB, cmbColsB;
        private TextBox[,] _gridA, _gridB;
        private Panel pnlGridA, pnlGridB;
        private TextBox txtResult;
        private Label lblErr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "矩阵计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(860, 620);
            StartPosition = FormStartPosition.CenterScreen;

            // —— 矩阵 A ——
            var grpA = new GroupBox();
            grpA.Text = "矩阵 A";
            grpA.SetBounds(12, 10, 400, 240);
            grpA.Parent = this;
            cmbRowsA = DimCombo(grpA, "行数：", 14, 26);
            cmbColsA = DimCombo(grpA, "列数：", 130, 26);
            pnlGridA = new Panel();
            pnlGridA.SetBounds(14, 60, 370, 170);
            pnlGridA.Parent = grpA;
            cmbRowsA.SelectedIndexChanged += (s, e) => BuildGrid(pnlGridA, cmbRowsA, cmbColsA, out _gridA);
            cmbColsA.SelectedIndexChanged += (s, e) => BuildGrid(pnlGridA, cmbRowsA, cmbColsA, out _gridA);
            BuildGrid(pnlGridA, cmbRowsA, cmbColsA, out _gridA);

            // —— 矩阵 B ——
            var grpB = new GroupBox();
            grpB.Text = "矩阵 B";
            grpB.SetBounds(424, 10, 400, 240);
            grpB.Parent = this;
            cmbRowsB = DimCombo(grpB, "行数：", 14, 26);
            cmbColsB = DimCombo(grpB, "列数：", 130, 26);
            pnlGridB = new Panel();
            pnlGridB.SetBounds(14, 60, 370, 170);
            pnlGridB.Parent = grpB;
            cmbRowsB.SelectedIndexChanged += (s, e) => BuildGrid(pnlGridB, cmbRowsB, cmbColsB, out _gridB);
            cmbColsB.SelectedIndexChanged += (s, e) => BuildGrid(pnlGridB, cmbRowsB, cmbColsB, out _gridB);
            BuildGrid(pnlGridB, cmbRowsB, cmbColsB, out _gridB);

            // —— 运算按钮 ——
            var grpOps = new GroupBox();
            grpOps.Text = "运算";
            grpOps.SetBounds(12, 258, 836, 80);
            grpOps.Parent = this;
            OpButton(grpOps, "A 的行列式 |A|", 14, 16, (s, e) => RunSingle(true, "det"));
            OpButton(grpOps, "A 的转置 Aᵀ", 154, 16, (s, e) => RunSingle(true, "trans"));
            OpButton(grpOps, "A 的逆矩阵 A⁻¹", 294, 16, (s, e) => RunSingle(true, "inv"));
            OpButton(grpOps, "A × B", 434, 16, (s, e) => RunMul(true), true);
            OpButton(grpOps, "B 的行列式 |B|", 14, 46, (s, e) => RunSingle(false, "det"));
            OpButton(grpOps, "B 的转置 Bᵀ", 154, 46, (s, e) => RunSingle(false, "trans"));
            OpButton(grpOps, "B 的逆矩阵 B⁻¹", 294, 46, (s, e) => RunSingle(false, "inv"));
            OpButton(grpOps, "B × A", 434, 46, (s, e) => RunMul(false), true);
            var lblTip = new Label();
            lblTip.Text = "单元格支持整数/小数/分数（如 1.5、3/4）";
            lblTip.ForeColor = Color.Gray;
            lblTip.SetBounds(590, 32, 240, 40);
            lblTip.Parent = grpOps;

            lblErr = new Label();
            lblErr.ForeColor = Color.Red;
            lblErr.SetBounds(14, 344, 830, 24);
            lblErr.Parent = this;

            txtResult = new TextBox();
            txtResult.Multiline = true;
            txtResult.ReadOnly = true;
            txtResult.ScrollBars = ScrollBars.Both;
            txtResult.WordWrap = false;
            txtResult.Font = new Font("Consolas", 10.5F);
            txtResult.SetBounds(14, 372, 830, 232);
            txtResult.Parent = this;
        }

        private static ComboBox DimCombo(Control parent, string label, int x, int y)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, y + 5, 46, 24);
            lbl.Parent = parent;
            var cb = new ComboBox();
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.Items.Add("2");
            cb.Items.Add("3");
            cb.SelectedIndex = 0;
            cb.SetBounds(x + 46, y, 56, 26);
            cb.Parent = parent;
            return cb;
        }

        private static void OpButton(Control parent, string text, int x, int y, EventHandler onClick, bool highlight = false)
        {
            var b = new Button();
            b.Text = text;
            if (highlight) b.BackColor = Color.FromArgb(215, 228, 248);
            b.SetBounds(x, y, 132, 26);
            b.Parent = parent;
            b.Click += onClick;
        }

        private static void BuildGrid(Panel pnl, ComboBox rowsCb, ComboBox colsCb, out TextBox[,] grid)
        {
            foreach (Control c in pnl.Controls) c.Dispose();
            pnl.Controls.Clear();
            int rows = int.Parse((string)rowsCb.SelectedItem);
            int cols = int.Parse((string)colsCb.SelectedItem);
            grid = new TextBox[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    var tb = new TextBox();
                    tb.TextAlign = HorizontalAlignment.Center;
                    tb.Font = new Font("Consolas", 10F);
                    tb.Text = "0";
                    tb.SetBounds(8 + c * 62, 8 + r * 34, 58, 28);
                    tb.Parent = pnl;
                    grid[r, c] = tb;
                }
            }
        }

        private Frac[,] ReadMatrix(TextBox[,] grid, string name)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            var m = new Frac[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Frac f;
                    if (!Frac.TryParse(grid[r, c].Text, out f))
                    {
                        lblErr.Text = name + " 第 " + (r + 1) + " 行第 " + (c + 1) + " 列「" + grid[r, c].Text.Trim() + "」不是有效数字";
                        return null;
                    }
                    m[r, c] = f;
                }
            }
            return m;
        }

        private static Frac Det2(Frac[,] m) { return m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0]; }

        private static Frac Det3(Frac[,] m)
        {
            return m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1])
                 - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0])
                 + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
        }

        private static Frac[,] Transpose(Frac[,] m)
        {
            int r = m.GetLength(0), c = m.GetLength(1);
            var t = new Frac[c, r];
            for (int i = 0; i < r; i++)
                for (int j = 0; j < c; j++)
                    t[j, i] = m[i, j];
            return t;
        }

        private static Frac[,] Inverse(Frac[,] m)
        {
            int n = m.GetLength(0);
            var inv = new Frac[n, n];
            if (n == 2)
            {
                Frac det2 = Det2(m);
                inv[0, 0] = m[1, 1] / det2;
                inv[0, 1] = -m[0, 1] / det2;
                inv[1, 0] = -m[1, 0] / det2;
                inv[1, 1] = m[0, 0] / det2;
                return inv;
            }
            // 3×3 伴随矩阵法：A⁻¹ = adj(A)/det
            Frac det = Det3(m);
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    int r1 = (i + 1) % 3, r2 = (i + 2) % 3;
                    int c1 = (j + 1) % 3, c2 = (j + 2) % 3;
                    Frac minor = m[r1, c1] * m[r2, c2] - m[r1, c2] * m[r2, c1];
                    Frac cof = ((i + j) % 2 == 0) ? minor : -minor;
                    inv[j, i] = cof / det; // 伴随 = 转置
                }
            }
            return inv;
        }

        private static Frac[,] Multiply(Frac[,] a, Frac[,] b)
        {
            int ra = a.GetLength(0), ca = a.GetLength(1), cb = b.GetLength(1);
            var r = new Frac[ra, cb];
            for (int i = 0; i < ra; i++)
                for (int j = 0; j < cb; j++)
                {
                    Frac s = Frac.Zero;
                    for (int k = 0; k < ca; k++) s = s + a[i, k] * b[k, j];
                    r[i, j] = s;
                }
            return r;
        }

        private static string MatrixText(Frac[,] m)
        {
            int rows = m.GetLength(0), cols = m.GetLength(1);
            var widths = new int[cols];
            var cells = new string[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    cells[i, j] = m[i, j].ToString();
                    if (cells[i, j].Length > widths[j]) widths[j] = cells[i, j].Length;
                }
            var sb = new StringBuilder();
            for (int i = 0; i < rows; i++)
            {
                sb.Append("  ");
                for (int j = 0; j < cols; j++)
                {
                    sb.Append(cells[i, j].PadLeft(widths[j] + 2));
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private static string MatrixDecimal(Frac[,] m)
        {
            int rows = m.GetLength(0), cols = m.GetLength(1);
            var widths = new int[cols];
            var cells = new string[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    cells[i, j] = m[i, j].ToDouble().ToString("0.0000", CultureInfo.InvariantCulture);
                    if (cells[i, j].Length > widths[j]) widths[j] = cells[i, j].Length;
                }
            var sb = new StringBuilder();
            for (int i = 0; i < rows; i++)
            {
                sb.Append("  ");
                for (int j = 0; j < cols; j++)
                    sb.Append(cells[i, j].PadLeft(widths[j] + 2));
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private void RunSingle(bool useA, string op)
        {
            lblErr.Text = "";
            TextBox[,] grid = useA ? _gridA : _gridB;
            string name = useA ? "矩阵 A" : "矩阵 B";
            Frac[,] m = ReadMatrix(grid, name);
            if (m == null) return;
            int n = m.GetLength(0);
            if (n != m.GetLength(1))
            {
                lblErr.Text = "求行列式/逆矩阵要求方阵，当前不是 " + n + "×" + n;
                return;
            }

            var sb = new StringBuilder();
            try
            {
                if (op == "det")
                {
                    Frac det = n == 2 ? Det2(m) : Det3(m);
                    sb.AppendLine(name + " 的行列式 |A|（n=" + n + "）：");
                    sb.Append(MatrixText(m));
                    sb.AppendLine();
                    sb.AppendLine("行列式 = " + det + (det.Den == 1 ? "" : "（≈" + det.ToDouble().ToString("0.####") + "）"));
                }
                else if (op == "trans")
                {
                    Frac[,] t = Transpose(m);
                    sb.AppendLine(name + " 的转置（行列互换）：");
                    sb.Append(MatrixText(m));
                    sb.AppendLine("→");
                    sb.Append(MatrixText(t));
                }
                else // inv
                {
                    Frac det = n == 2 ? Det2(m) : Det3(m);
                    if (det.IsZero)
                    {
                        lblErr.Text = name + " 的行列式为 0，矩阵不可逆（奇异矩阵）";
                        return;
                    }
                    Frac[,] inv = Inverse(m);
                    sb.AppendLine(name + " 的逆矩阵（det = " + det + " ≠ 0，可逆）：");
                    sb.AppendLine("分数形式：");
                    sb.Append(MatrixText(inv));
                    sb.AppendLine("小数形式：");
                    sb.Append(MatrixDecimal(inv));
                }
            }
            catch (OverflowException)
            {
                lblErr.Text = "数值过大导致精确计算溢出，请缩小系数";
                return;
            }
            catch (DivideByZeroException)
            {
                lblErr.Text = "出现除零，请检查输入";
                return;
            }
            txtResult.Text = sb.ToString();
        }

        private void RunMul(bool abOrder)
        {
            lblErr.Text = "";
            Frac[,] a = ReadMatrix(_gridA, "矩阵 A");
            if (a == null) return;
            Frac[,] b = ReadMatrix(_gridB, "矩阵 B");
            if (b == null) return;

            Frac[,] left = abOrder ? a : b;
            Frac[,] right = abOrder ? b : a;
            string ln = abOrder ? "A" : "B";
            string rn = abOrder ? "B" : "A";

            int lc = left.GetLength(1);
            int rr = right.GetLength(0);
            if (lc != rr)
            {
                lblErr.Text = "维度不匹配：" + ln + " 是 " + left.GetLength(0) + "×" + lc + "，" + rn + " 是 " +
                    rr + "×" + right.GetLength(1) + "。矩阵乘法要求左矩阵的列数 = 右矩阵的行数，请调整行/列数。";
                return;
            }

            try
            {
                Frac[,] r = Multiply(left, right);
                var sb = new StringBuilder();
                sb.AppendLine(ln + " × " + rn + "（" + left.GetLength(0) + "×" + lc + " 与 " + rr + "×" + right.GetLength(1) + " → 结果 " +
                    r.GetLength(0) + "×" + r.GetLength(1) + "）：");
                sb.AppendLine("分数形式：");
                sb.Append(MatrixText(r));
                sb.AppendLine("小数形式：");
                sb.Append(MatrixDecimal(r));
                txtResult.Text = sb.ToString();
            }
            catch (OverflowException)
            {
                lblErr.Text = "数值过大导致精确计算溢出，请缩小系数";
            }
        }
    }
}
