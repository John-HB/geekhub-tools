using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.SalaryCalc
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序遇到未处理的异常：\r\n" + e.Exception.Message, "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序遇到严重异常：\r\n" + (ex != null ? ex.Message : "未知错误"), "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private readonly TextBox txtSalary = new TextBox();
        private readonly NumericUpDown numMonth = new NumericUpDown();
        private readonly TextBox txtExtra = new TextBox();
        private readonly NumericUpDown numPension = new NumericUpDown();
        private readonly NumericUpDown numMedical = new NumericUpDown();
        private readonly NumericUpDown numUnemploy = new NumericUpDown();
        private readonly NumericUpDown numHousing = new NumericUpDown();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        // 综合所得月度税率速算表（内嵌常量）
        private static readonly double[] Upper = { 3000, 12000, 25000, 35000, 55000, 80000 };
        private static readonly double[] Rates = { 0.03, 0.10, 0.20, 0.25, 0.30, 0.35, 0.45 };
        private static readonly double[] Deduct = { 0, 210, 1410, 2660, 4410, 7160, 15160 };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "工资到手计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(620, 470);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "税前月薪 (元)", Location = new Point(20, 24), Size = new Size(110, 23) });
            txtSalary.Location = new Point(140, 21); txtSalary.Size = new Size(130, 23); txtSalary.Text = "15000";
            Controls.Add(txtSalary);

            Controls.Add(new Label { Text = "当前第 N 月", Location = new Point(20, 58), Size = new Size(110, 23) });
            numMonth.Location = new Point(140, 55); numMonth.Size = new Size(80, 23);
            numMonth.Minimum = 1; numMonth.Maximum = 12; numMonth.Value = 1;
            Controls.Add(numMonth);

            Controls.Add(new Label { Text = "专项附加扣除 (元/月)", Location = new Point(20, 92), Size = new Size(130, 23) });
            txtExtra.Location = new Point(155, 89); txtExtra.Size = new Size(100, 23); txtExtra.Text = "0";
            Controls.Add(txtExtra);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "如房租 1500 / 赡养 3000 等", AutoSize = true, Location = new Point(265, 92) });

            Controls.Add(new Label { Text = "—— 个人五险一金比例（%，可调）——", Location = new Point(20, 126), Size = new Size(320, 23) });
            AddRate("养老", numPension, 8, 155);
            AddRate("医疗", numMedical, 2, 185);
            AddRate("失业", numUnemploy, 0.5m, 215);
            AddRate("公积金", numHousing, 12, 245);

            var btn = new Button { Text = "计算", Location = new Point(140, 285), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(265, 291);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 330);
            lblResult.Size = new Size(585, 100);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "简化估算：未考虑缴费基数上下限与社保年度调整，实际以单位申报为准；结果仅供参考。", Location = new Point(20, 440) });
        }

        private void AddRate(string name, NumericUpDown num, decimal val, int y)
        {
            Controls.Add(new Label { Text = name, Location = new Point(60, y + 3), Size = new Size(70, 23) });
            num.Location = new Point(140, y); num.Size = new Size(80, 23);
            num.Minimum = 0; num.Maximum = 30; num.DecimalPlaces = 2; num.Increment = 0.5m; num.Value = val;
            Controls.Add(num);
            Controls.Add(new Label { Text = "%", Location = new Point(225, y + 3), Size = new Size(30, 23) });
        }

        private void Calc()
        {
            lblErr.Text = "";
            double salary, extra;
            if (!Dbl(txtSalary.Text, out salary) || salary <= 0) { lblErr.Text = "请输入有效税前月薪"; return; }
            if (!Dbl(txtExtra.Text, out extra) || extra < 0) { lblErr.Text = "专项附加扣除无效"; return; }
            int n = (int)numMonth.Value;

            double pension = salary * (double)numPension.Value / 100.0;
            double medical = salary * (double)numMedical.Value / 100.0;
            double unemploy = salary * (double)numUnemploy.Value / 100.0;
            double housing = salary * (double)numHousing.Value / 100.0;
            double insurance = pension + medical + unemploy + housing;

            double monthlyTaxable = salary - 5000 - insurance - extra;
            double cumulative = Math.Max(0, monthlyTaxable * n);
            double cumTax = Math.Max(0, MonthlyTax(cumulative));
            double cumTaxPrev = n > 1 ? Math.Max(0, MonthlyTax(Math.Max(0, monthlyTaxable * (n - 1)))) : 0;
            double monthTax = Math.Max(0, cumTax - cumTaxPrev);
            double takeHome = salary - insurance - monthTax;

            lblResult.Text =
                "个人五险一金：养老 " + Money(pension) + " + 医疗 " + Money(medical) + " + 失业 " + Money(unemploy) + " + 公积金 " + Money(housing)
                + " = 合计 " + Money(insurance) + " 元\r\n"
                + "第 " + n + " 月累计应纳税所得额：" + Money(cumulative) + " 元    累计应纳个税：" + Money(cumTax) + " 元\r\n"
                + "本月个税（累计预扣法）：" + Money(monthTax) + " 元\r\n"
                + "本月税后到手：" + Money(takeHome) + " 元（税前 " + Money(salary) + " − 五险一金 " + Money(insurance) + " − 个税 " + Money(monthTax) + "）";
        }

        private static double MonthlyTax(double taxable)
        {
            if (taxable <= 0) return 0;
            for (int i = 0; i < Upper.Length; i++)
            {
                if (taxable <= Upper[i]) return taxable * Rates[i] - Deduct[i];
            }
            return taxable * 0.45 - 15160;
        }

        private static string Money(double v)
        {
            return v.ToString("F2", CultureInfo.InvariantCulture);
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
