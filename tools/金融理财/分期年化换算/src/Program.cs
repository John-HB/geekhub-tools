using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace InstallmentIrr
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
        private TextBox txtAmount, txtFeeRate, txtPeriods;
        private Label lblErr;
        private Label lblMonthlyPay, lblFeePerMonth, lblFeeTotal, lblTotalPay;
        private Label lblNominalTotal, lblNominalYear, lblIrrMonth, lblIrrYear;
        private Label lblWarn;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "分期年化换算（IRR 真实利率）";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(640, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            var grpInput = new GroupBox();
            grpInput.Text = "分期信息";
            grpInput.SetBounds(12, 10, 616, 120);
            grpInput.Parent = this;

            AddInput(grpInput, "商品金额(元)：", 16, 30, out txtAmount, "例如 6000");
            AddInput(grpInput, "月费率(%)：", 16, 64, out txtFeeRate, "例如 0.6");
            AddInput(grpInput, "期数(月)：", 16, 98, out txtPeriods, "例如 12");

            var btnCalc = new Button();
            btnCalc.Text = "计算真实年化利率";
            btnCalc.SetBounds(320, 60, 170, 34);
            btnCalc.Parent = grpInput;
            btnCalc.Click += OnCalc;

            lblErr = new Label();
            lblErr.SetBounds(320, 100, 290, 22);
            lblErr.ForeColor = Color.Red;
            lblErr.Parent = grpInput;

            var grpResult = new GroupBox();
            grpResult.Text = "计算结果";
            grpResult.SetBounds(12, 136, 616, 380);
            grpResult.Parent = this;

            lblMonthlyPay = MakeRow(grpResult, "每月应还本金：", 30);
            lblFeePerMonth = MakeRow(grpResult, "每月手续费：", 58);
            lblMonthlyPay2(grpResult, 86);
            lblFeeTotal = MakeRow(grpResult, "手续费总额：", 114);
            lblTotalPay = MakeRow(grpResult, "还款总额：", 142);
            lblNominalTotal = MakeRow(grpResult, "名义总费率（月费率×期数）：", 174);
            lblNominalYear = MakeRow(grpResult, "名义年化（月费率×12）：", 202);

            var sep = new Label();
            sep.BorderStyle = BorderStyle.Fixed3D;
            sep.SetBounds(16, 232, 584, 2);
            sep.Parent = grpResult;

            lblIrrYear = new Label();
            lblIrrYear.SetBounds(16, 244, 584, 42);
            lblIrrYear.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
            lblIrrYear.ForeColor = Color.FromArgb(170, 0, 0);
            lblIrrYear.Text = "真实年化利率（IRR）：—";
            lblIrrYear.Parent = grpResult;

            lblIrrMonth = MakeRow(grpResult, "月内部收益率（IRR）：", 292);

            lblWarn = new Label();
            lblWarn.SetBounds(16, 322, 584, 48);
            lblWarn.ForeColor = Color.FromArgb(170, 0, 0);
            lblWarn.Text = "";
            lblWarn.Parent = grpResult;

            var lblNote = new Label();
            lblNote.SetBounds(12, 522, 616, 32);
            lblNote.ForeColor = Color.DimGray;
            lblNote.Text = "计算方式：以「到手金额、每月等额还本付息」现金流做二分法求 IRR。结果仅供参考，实际以平台合同为准。";
            lblNote.Parent = this;
        }

        private void lblMonthlyPay2(Control parent, int y)
        {
            lblMonthlyPay2Row = MakeRow(parent, "每月月供（本金+手续费）：", y);
        }
        private Label lblMonthlyPay2Row;

        private Label MakeRow(Control parent, string text, int y)
        {
            var lbl = new Label();
            lbl.SetBounds(16, y, 584, 24);
            lbl.Text = text + "—";
            lbl.Parent = parent;
            return lbl;
        }

        private void AddInput(Control parent, string label, int x, int y, out TextBox tb, string tip)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, y + 6, 120, 22);
            lbl.Parent = parent;
            tb = new TextBox();
            tb.SetBounds(x + 120, y, 160, 26);
            tb.Parent = parent;
            var t = new Label();
            t.Text = tip;
            t.ForeColor = Color.Gray;
            t.SetBounds(x + 290, y + 6, 130, 22);
            t.Parent = parent;
        }

        private static bool TryNum(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out v);
        }

        // 现金流 NPV：t=0 收到 amount，t=1..n 每月支付 pay；求月 IRR（二分法）
        private static double IrrMonthly(double amount, double pay, int n)
        {
            double lo = 1e-9, hi = 1.0;
            // f(i) = -amount + Σ pay/(1+i)^t，费率>0 时 f(lo)>0、f(hi)<0
            for (int it = 0; it < 200; it++)
            {
                double mid = (lo + hi) / 2.0;
                double npv = -amount;
                double disc = 1.0;
                double x = 1 + mid;
                for (int t = 1; t <= n; t++)
                {
                    disc *= x;
                    npv += pay / disc;
                    if (npv > 1e15) break;
                }
                if (npv > 0) lo = mid; else hi = mid;
            }
            return (lo + hi) / 2.0;
        }

        private void OnCalc(object sender, EventArgs e)
        {
            double amount, feeRate; int periods;
            if (!TryNum(txtAmount.Text, out amount) || amount <= 0)
            {
                lblErr.Text = "商品金额必须为大于 0 的数字"; Reset(); return;
            }
            if (!TryNum(txtFeeRate.Text, out feeRate) || feeRate < 0 || feeRate >= 100)
            {
                lblErr.Text = "月费率必须为 0 ~ 100 之间的百分数（如 0.6）"; Reset(); return;
            }
            if (!double.TryParse(txtPeriods.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double pv)
                || pv < 1 || pv != Math.Floor(pv) || pv > 360)
            {
                lblErr.Text = "期数必须为 1 ~ 360 的整数"; Reset(); return;
            }
            lblErr.Text = "";
            periods = (int)pv;

            double feePerMonth = amount * feeRate / 100.0;
            double principalPerMonth = amount / periods;
            double pay = principalPerMonth + feePerMonth;
            double feeTotal = feePerMonth * periods;
            double totalPay = pay * periods;
            double nominalTotal = feeRate / 100.0 * periods;       // 名义总费率
            double nominalYear = feeRate / 100.0 * 12.0;           // 名义年化（单利）

            lblMonthlyPay.Text = "每月应还本金：" + principalPerMonth.ToString("N2") + " 元";
            lblFeePerMonth.Text = "每月手续费：" + feePerMonth.ToString("N2") + " 元";
            lblMonthlyPay2Row.Text = "每月月供（本金+手续费）：" + pay.ToString("N2") + " 元";
            lblFeeTotal.Text = "手续费总额：" + feeTotal.ToString("N2") + " 元";
            lblTotalPay.Text = "还款总额：" + totalPay.ToString("N2") + " 元";
            lblNominalTotal.Text = "名义总费率（月费率×期数）：" + (nominalTotal * 100).ToString("0.##") + "%";
            lblNominalYear.Text = "名义年化（月费率×12）：" + (nominalYear * 100).ToString("0.##") + "%";

            if (totalPay <= amount + 1e-9)
            {
                lblIrrYear.Text = "真实年化利率（IRR）：0%";
                lblIrrMonth.Text = "月内部收益率（IRR）：0";
                lblWarn.Text = "手续费为 0 或异常，请检查输入。";
                return;
            }

            double irr = IrrMonthly(amount, pay, periods);
            double yearRate = Math.Pow(1 + irr, 12) - 1.0; // 复利年化

            lblIrrYear.Text = "真实年化利率（IRR）：" + (yearRate * 100).ToString("0.00") + "%";
            lblIrrMonth.Text = "月内部收益率（IRR）：" + (irr * 100).ToString("0.000") + "%";

            double multiple = nominalYear > 1e-12 ? yearRate / nominalYear : 0;
            lblWarn.Text = string.Format("⚠ 真实年化约为名义月费率×12 的 {0} 倍：每月手续费始终按全额本金计算，而你的本金在不断归还，实际资金成本远高于名义费率。",
                multiple.ToString("0.0"));
        }

        private void Reset()
        {
            lblMonthlyPay.Text = "每月应还本金：—";
            lblFeePerMonth.Text = "每月手续费：—";
            lblMonthlyPay2Row.Text = "每月月供（本金+手续费）：—";
            lblFeeTotal.Text = "手续费总额：—";
            lblTotalPay.Text = "还款总额：—";
            lblNominalTotal.Text = "名义总费率（月费率×期数）：—";
            lblNominalYear.Text = "名义年化（月费率×12）：—";
            lblIrrYear.Text = "真实年化利率（IRR）：—";
            lblIrrMonth.Text = "月内部收益率（IRR）：—";
            lblWarn.Text = "";
        }
    }
}
