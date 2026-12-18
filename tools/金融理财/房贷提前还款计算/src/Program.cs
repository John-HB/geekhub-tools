using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace MortgagePrepayCalc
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
        private TextBox txtPrincipal, txtRate, txtMonths, txtLump;
        private Label lblMonthly, lblErrLoan, lblErrPlan;
        private DataGridView dgv;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "房贷提前还款计算（等额本息）";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(870, 610);
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = true;

            // 贷款现状
            var grpLoan = new GroupBox();
            grpLoan.Text = "贷款现状";
            grpLoan.SetBounds(12, 10, 846, 128);
            grpLoan.Parent = this;
            AddInput(grpLoan, "剩余本金(元)：", 16, 32, out txtPrincipal, "例如 500000");
            AddInput(grpLoan, "年利率(%)：", 320, 32, out txtRate, "例如 4.2");
            AddInput(grpLoan, "剩余月数(月)：", 580, 32, out txtMonths, "例如 180");

            lblMonthly = new Label();
            lblMonthly.SetBounds(18, 68, 620, 24);
            lblMonthly.Text = "每月还款额：—";
            lblMonthly.ForeColor = Color.FromArgb(0, 100, 0);
            lblMonthly.Parent = grpLoan;

            var btnCalc = new Button();
            btnCalc.Text = "计算月供";
            btnCalc.SetBounds(710, 64, 110, 30);
            btnCalc.Parent = grpLoan;
            btnCalc.Click += OnCalcMonthly;

            lblErrLoan = new Label();
            lblErrLoan.SetBounds(18, 96, 800, 22);
            lblErrLoan.ForeColor = Color.Red;
            lblErrLoan.Parent = grpLoan;

            // 提前还款方案
            var grpPlan = new GroupBox();
            grpPlan.Text = "提前还款方案对比";
            grpPlan.SetBounds(12, 144, 846, 410);
            grpPlan.Parent = this;

            AddInput(grpPlan, "拟一次性还款金额(元)：", 16, 32, out txtLump, "例如 100000");

            var btnCompare = new Button();
            btnCompare.Text = "生成方案对比";
            btnCompare.SetBounds(280, 28, 140, 30);
            btnCompare.Parent = grpPlan;
            btnCompare.Click += OnCompare;

            lblErrPlan = new Label();
            lblErrPlan.SetBounds(440, 36, 390, 22);
            lblErrPlan.ForeColor = Color.Red;
            lblErrPlan.Parent = grpPlan;

            dgv = new DataGridView();
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = Color.FromArgb(220, 220, 220);
            dgv.SetBounds(16, 66, 812, 300);
            dgv.Parent = grpPlan;
            AddCol(dgv, "方案", "Plan");
            AddCol(dgv, "新月供(元)", "NewMonthly");
            AddCol(dgv, "还款月数(月)", "Months");
            AddCol(dgv, "缩短月数(月)", "ShortMonths");
            AddCol(dgv, "后续还款总额(元)", "FutureTotal");
            AddCol(dgv, "节省利息(元)", "Saved");
            AddCol(dgv, "说明", "Note");

            lblErrPlan.Text = "";
            lblErrLoan.Text = "";

            var lblNote = new Label();
            lblNote.SetBounds(12, 562, 846, 40);
            lblNote.ForeColor = Color.DimGray;
            lblNote.Text = "说明：按等额本息计算。「减月供」= 期限不变、月供降低；「缩期」= 月供不变、期限缩短。\r\n本工具计算结果仅供参考，实际以银行测算为准。";
            lblNote.Parent = this;
        }

        private void AddInput(Control parent, string label, int x, int y, out TextBox tb, string tip)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, y + 5, 130, 22);
            lbl.Parent = parent;
            tb = new TextBox();
            tb.SetBounds(x + 130, y, 150, 26);
            tb.Parent = parent;
            if (tip != null && x + 130 + 150 < 620)
            {
                var t = new Label();
                t.Text = tip;
                t.ForeColor = Color.Gray;
                t.SetBounds(x + 290, y + 5, 120, 22);
                t.Parent = parent;
            }
        }

        private static void AddCol(DataGridView dgv, string header, string name)
        {
            var c = new DataGridViewTextBoxColumn();
            c.HeaderText = header;
            c.Name = name;
            c.ReadOnly = true;
            dgv.Columns.Add(c);
        }

        private static bool TryNum(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out v);
        }

        private static string Money(double v)
        {
            return v.ToString("N2");
        }

        // 等额本息月供：P * r * (1+r)^n / ((1+r)^n - 1)
        private static double Monthly(double p, double r, int n)
        {
            if (r <= 0) return p / n;
            double pow = Math.Pow(1 + r, n);
            return p * r * pow / (pow - 1);
        }

        private bool ComputeBase(out double p, out double r, out int n, out double monthly, out string err)
        {
            p = 0; r = 0; n = 0; monthly = 0; err = "";
            if (!TryNum(txtPrincipal.Text, out p) || p <= 0)
            {
                err = "剩余本金必须为大于 0 的数字"; return false;
            }
            if (!TryNum(txtRate.Text, out r) || r <= 0 || r >= 100)
            {
                err = "年利率必须为 0 ~ 100 之间的数字（百分数）"; return false;
            }
            if (!TryNum(txtMonths.Text, out double mv) || mv < 1 || mv != Math.Floor(mv))
            {
                err = "剩余月数必须为正整数"; return false;
            }
            n = (int)mv;
            r = r / 100.0 / 12.0; // 月利率
            monthly = Monthly(p, r, n);
            return true;
        }

        private void OnCalcMonthly(object sender, EventArgs e)
        {
            double p, r, m; int n; string err;
            if (!ComputeBase(out p, out r, out n, out m, out err))
            {
                lblErrLoan.Text = err;
                lblMonthly.Text = "每月还款额：—";
                return;
            }
            lblErrLoan.Text = "";
            lblMonthly.Text = string.Format("每月还款额：{0} 元/月（共 {1} 期，后续还款总额约 {2} 元，其中利息约 {3} 元）",
                Money(m), n, Money(m * n), Money(m * n - p));
        }

        private void OnCompare(object sender, EventArgs e)
        {
            double p, r, m; int n; string err;
            if (!ComputeBase(out p, out r, out n, out m, out err))
            {
                lblErrPlan.Text = "请先在上方正确填写贷款现状：" + err;
                return;
            }
            double lump;
            if (!TryNum(txtLump.Text, out lump) || lump <= 0)
            {
                lblErrPlan.Text = "拟一次性还款金额必须为大于 0 的数字";
                return;
            }
            if (lump >= p)
            {
                lblErrPlan.Text = "一次性还款金额需小于剩余本金（全部结清请咨询银行）";
                return;
            }
            lblErrPlan.Text = "";

            double p2 = p - lump;
            double futureInterest0 = m * n - p; // 不提前还款的后续利息
            dgv.Rows.Clear();

            // 方案A：减月供（期限不变）
            double mA = Monthly(p2, r, n);
            double savedA = futureInterest0 - (mA * n - p2);
            dgv.Rows.Add("A：减月供（期限不变）", Money(mA), n.ToString(), "0",
                Money(lump + mA * n), Money(savedA), "每月少还 " + Money(m - mA) + " 元");

            // 方案B：缩期（月供不变），解 p2 = m * (1-(1+r)^-k)/r
            if (p2 * r >= m)
            {
                dgv.Rows.Add("B：缩期（月供不变）", Money(m), "—", "—", "—", "—",
                    "原月供不足以覆盖剩余本金月息，无法缩期，请改用减月供或加大还款金额");
            }
            else
            {
                double k;
                if (r <= 0) k = p2 / m;
                else k = -Math.Log(1 - p2 * r / m) / Math.Log(1 + r);
                int kUp = (int)Math.Ceiling(k - 1e-9);
                if (kUp < 1) kUp = 1;
                double savedB = futureInterest0 - (m * kUp - p2);
                dgv.Rows.Add("B：缩期（月供不变）", Money(m), kUp.ToString(), (n - kUp).ToString(),
                    Money(m * kUp), Money(savedB), "最后一期金额可能略有出入");
            }

            dgv.Rows.Add("参考：不提前还款", Money(m), n.ToString(), "0", Money(m * n), "—", "后续利息约 " + Money(futureInterest0) + " 元");
        }
    }
}
