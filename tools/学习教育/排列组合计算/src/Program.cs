using System;
using System.Drawing;
using System.Numerics;
using System.Windows.Forms;

namespace PermCombCalc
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

    public class MainForm : Form
    {
        private RadioButton rdoP, rdoC, rdoFact, rdoRP, rdoRC;
        private TextBox txtN, txtM;
        private Label lblM, lblErr;
        private Label lblResult, lblDigits;
        private TextBox txtFormula;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "排列组合计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(660, 540);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            var grpType = new GroupBox();
            grpType.Text = "运算类型";
            grpType.SetBounds(12, 10, 636, 100);
            grpType.Parent = this;

            rdoP = Radio(grpType, "排列  A(n,m)", 16, 26, true);
            rdoC = Radio(grpType, "组合  C(n,m)", 170, 26, false);
            rdoFact = Radio(grpType, "阶乘  n!", 324, 26, false);
            rdoRP = Radio(grpType, "重复排列  n^m", 470, 26, false);
            rdoRC = Radio(grpType, "重复组合", 16, 60, false);
            foreach (var r in new[] { rdoP, rdoC, rdoFact, rdoRP, rdoRC })
                r.CheckedChanged += (s, e) => UpdateFormula();

            var grpInput = new GroupBox();
            grpInput.Text = "输入（均为非负整数）";
            grpInput.SetBounds(12, 116, 636, 90);
            grpInput.Parent = this;

            var lblN = new Label();
            lblN.Text = "n =";
            lblN.SetBounds(20, 36, 30, 24);
            lblN.Parent = grpInput;
            txtN = new TextBox();
            txtN.SetBounds(50, 32, 130, 26);
            txtN.Parent = grpInput;

            lblM = new Label();
            lblM.Text = "m =";
            lblM.SetBounds(210, 36, 30, 24);
            lblM.Parent = grpInput;
            txtM = new TextBox();
            txtM.SetBounds(240, 32, 130, 26);
            txtM.Parent = grpInput;

            var btnCalc = new Button();
            btnCalc.Text = "计 算";
            btnCalc.BackColor = Color.FromArgb(215, 235, 215);
            btnCalc.SetBounds(430, 30, 100, 32);
            btnCalc.Parent = grpInput;
            btnCalc.Click += OnCalc;

            lblErr = new Label();
            lblErr.ForeColor = Color.Red;
            lblErr.SetBounds(20, 62, 600, 22);
            lblErr.Parent = grpInput;

            lblResult = new Label();
            lblResult.SetBounds(16, 216, 620, 34);
            lblResult.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            lblResult.ForeColor = Color.FromArgb(0, 80, 140);
            lblResult.Text = "结果：—";
            lblResult.Parent = this;

            lblDigits = new Label();
            lblDigits.SetBounds(16, 254, 620, 24);
            lblDigits.ForeColor = Color.DimGray;
            lblDigits.Text = "";
            lblDigits.Parent = this;

            var lblFTitle = new Label();
            lblFTitle.Text = "公式说明：";
            lblFTitle.SetBounds(16, 286, 120, 24);
            lblFTitle.Parent = this;

            txtFormula = new TextBox();
            txtFormula.Multiline = true;
            txtFormula.ReadOnly = true;
            txtFormula.ScrollBars = ScrollBars.Vertical;
            txtFormula.BackColor = Color.FromArgb(246, 246, 246);
            txtFormula.SetBounds(16, 310, 620, 210);
            txtFormula.Parent = this;

            UpdateFormula();
        }

        private RadioButton Radio(Control parent, string text, int x, int y, bool check)
        {
            var r = new RadioButton();
            r.Text = text;
            r.Checked = check;
            r.SetBounds(x, y, 150, 24);
            r.Parent = parent;
            return r;
        }

        private static long ParseInt(string s)
        {
            s = (s ?? "").Trim();
            long v;
            if (!long.TryParse(s, out v)) return -1;
            return v;
        }

        private static BigInteger Factorial(int n)
        {
            BigInteger r = 1;
            for (int i = 2; i <= n; i++) r *= i;
            return r;
        }

        private static BigInteger Permutation(int n, int m)
        {
            BigInteger r = 1;
            for (int i = 0; i < m; i++) r *= (n - i);
            return r;
        }

        private static BigInteger Combination(int n, int m)
        {
            if (m > n - m) m = n - m;
            BigInteger r = 1;
            for (int i = 1; i <= m; i++) r = r * (n - m + i) / i; // 每步均为整数
            return r;
        }

        private void UpdateFormula()
        {
            if (rdoP.Checked)
                txtFormula.Text =
                    "排列 P(n,m)（亦记作 A(n,m) 或 ⁿPₘ）：从 n 个不同元素中取出 m 个按顺序排成一列的方案数。\r\n\r\n" +
                    "公式：A(n,m) = n × (n-1) × … × (n-m+1) = n! / (n-m)!\r\n" +
                    "约束：0 ≤ m ≤ n；当 m = n 时即全排列 A(n,n) = n!\r\n\r\n" +
                    "例：从 8 人中选 3 人排成一排 = A(8,3) = 8×7×6 = 336。";
            else if (rdoC.Checked)
                txtFormula.Text =
                    "组合 C(n,m)：从 n 个不同元素中取出 m 个（不考虑顺序）的方案数。\r\n\r\n" +
                    "公式：C(n,m) = n! / ( m! × (n-m)! ) = A(n,m) / m!\r\n" +
                    "性质：C(n,m) = C(n,n-m)；C(n,0) = C(n,n) = 1；杨辉三角即组合数表。\r\n\r\n" +
                    "例：从 8 人中选 3 人组成小组 = C(8,3) = 56。";
            else if (rdoFact.Checked)
                txtFormula.Text =
                    "阶乘 n!：n × (n-1) × (n-2) × … × 2 × 1。\r\n\r\n" +
                    "定义：0! = 1；n! = n × (n-1)!\r\n" +
                    "增长极快：10! = 3,628,800；20! ≈ 2.43×10¹⁸（超过 long 范围），本工具用 BigInteger 精确计算到 5000!（约 16308 位）。\r\n\r\n" +
                    "例：5! = 120。";
            else if (rdoRP.Checked)
                txtFormula.Text =
                    "重复排列（可重复选取、考虑顺序）：从 n 种元素中取 m 个组成序列，每个位置都有 n 种选择。\r\n\r\n" +
                    "公式：n^m（乘方）\r\n" +
                    "例：4 位数字密码（每位 0~9）共 10^4 = 10000 种。\r\n\r\n" +
                    "注意：结果可能极大（如 99^999 有近 2000 位），超过 10 万位时工具会拒绝计算。";
            else
                txtFormula.Text =
                    "重复组合（可重复选取、不考虑顺序）：从 n 种元素中取 m 个组成多重集的方案数。\r\n\r\n" +
                    "公式：H(n,m) = C(n+m-1, m) = (n+m-1)! / ( m! × (n-1)! )\r\n" +
                    "例：从 3 种水果中买 5 个（同种可多买）= C(3+5-1,5) = C(7,5) = 21。\r\n\r\n" +
                    "隔板法理解：n-1 块隔板把 m 个球分成 n 组，方案数即 C(n+m-1, n-1) = C(n+m-1, m)。";
        }

        private void OnCalc(object sender, EventArgs e)
        {
            long n = ParseInt(txtN.Text);
            lblResult.Text = "结果：—";
            lblDigits.Text = "";

            if (rdoFact.Checked)
            {
                if (n < 0 || n > 5000)
                {
                    lblErr.Text = "阶乘要求 0 ≤ n ≤ 5000（更大结果位数过多，已限制）";
                    return;
                }
                lblErr.Text = "";
                BigInteger r = Factorial((int)n);
                Show(r, n + "! = " + r);
                return;
            }

            long m = ParseInt(txtM.Text);
            if (n < 0 || n > 5000)
            {
                lblErr.Text = "n 必须为 0 ~ 5000 的整数";
                return;
            }
            if (m < 0 || m > 5000)
            {
                lblErr.Text = "m 必须为 0 ~ 5000 的整数";
                return;
            }

            try
            {
                if (rdoP.Checked)
                {
                    if (m > n) { lblErr.Text = "排列要求 0 ≤ m ≤ n"; return; }
                    lblErr.Text = "";
                    BigInteger r = Permutation((int)n, (int)m);
                    Show(r, "A(" + n + "," + m + ") = " + r);
                }
                else if (rdoC.Checked)
                {
                    if (m > n) { lblErr.Text = "组合要求 0 ≤ m ≤ n"; return; }
                    lblErr.Text = "";
                    BigInteger r = Combination((int)n, (int)m);
                    Show(r, "C(" + n + "," + m + ") = " + r);
                }
                else if (rdoRP.Checked)
                {
                    // 位数估算：m × log10(n)
                    double digits = n == 0 ? 1 : m * Math.Log10(n);
                    if (digits > 100000)
                    {
                        lblErr.Text = "结果预计超过 10 万位，已拒绝计算，请减小 n 或 m";
                        return;
                    }
                    lblErr.Text = "";
                    BigInteger r = BigInteger.Pow(n == 0 ? 0 : new BigInteger(n), (int)m);
                    Show(r, n + "^" + m + " = " + r);
                }
                else // 重复组合
                {
                    int total = (int)n + (int)m - 1;
                    if (total > 5000) { lblErr.Text = "n+m-1 超过 5000，请减小输入"; return; }
                    lblErr.Text = "";
                    BigInteger r = Combination(total, (int)m);
                    Show(r, "H(" + n + "," + m + ") = C(" + (n + m - 1) + "," + m + ") = " + r);
                }
            }
            catch (Exception ex)
            {
                lblErr.Text = "计算出错：" + ex.Message;
            }
        }

        private void Show(BigInteger r, string expr)
        {
            string s = r.ToString();
            if (s.Length > 3000)
                s = s.Substring(0, 3000) + "…（共 " + s.Length + " 位，仅显示前 3000 位）";
            lblResult.Text = "结果：" + expr;
            lblDigits.Text = "结果共 " + r.ToString().Length + " 位（BigInteger 精确计算，无浮点误差）";
            txtFormula.Text = txtFormula.Text + "\r\n\r\n—— 本次计算 ——\r\n" + expr;
        }
    }
}
