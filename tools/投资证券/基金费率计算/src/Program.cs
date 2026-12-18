using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.FundFee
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
        private readonly TextBox txtAmount = new TextBox();
        private readonly TextBox txtRate = new TextBox();
        private readonly TextBox txtDiscount = new TextBox();
        private readonly TextBox txtDays = new TextBox();
        private readonly TextBox txtMv = new TextBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        // 常见股票型/混合型赎回费档位（内嵌常量）：天数下限(含)、上限(不含)、费率
        private static readonly int[] DayMin = { 0, 7, 365, 730 };
        private static readonly int[] DayMax = { 7, 365, 730, int.MaxValue };
        private static readonly double[] DayRate = { 0.015, 0.005, 0.0025, 0.0 };
        private static readonly string[] DayName = { "<7 天：1.5%", "7-364 天：0.5%", "365-729 天：0.25%", "≥730 天：0%" };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "基金费率计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(590, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "申购金额 (元)", Location = new Point(20, 24), Size = new Size(110, 23) });
            txtAmount.Location = new Point(140, 21); txtAmount.Size = new Size(130, 23); txtAmount.Text = "10000";
            Controls.Add(txtAmount);

            Controls.Add(new Label { Text = "原申购费率 (%)", Location = new Point(20, 58), Size = new Size(110, 23) });
            txtRate.Location = new Point(140, 55); txtRate.Size = new Size(80, 23); txtRate.Text = "1.5";
            Controls.Add(txtRate);

            Controls.Add(new Label { Text = "折扣 (%)", Location = new Point(20, 92), Size = new Size(110, 23) });
            txtDiscount.Location = new Point(140, 89); txtDiscount.Size = new Size(80, 23); txtDiscount.Text = "10";
            Controls.Add(txtDiscount);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "10 表示 1 折，即实际费率 = 原费率 × 10%", AutoSize = true, Location = new Point(232, 92) });

            Controls.Add(new Label { Text = "持有天数", Location = new Point(20, 126), Size = new Size(110, 23) });
            txtDays.Location = new Point(140, 123); txtDays.Size = new Size(80, 23); txtDays.Text = "100";
            Controls.Add(txtDays);

            Controls.Add(new Label { Text = "赎回时市值 (元)", Location = new Point(20, 160), Size = new Size(110, 23) });
            txtMv.Location = new Point(140, 157); txtMv.Size = new Size(130, 23); txtMv.Text = "";
            Controls.Add(txtMv);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "可不填，默认按申购金额估算", AutoSize = true, Location = new Point(280, 160) });

            var btn = new Button { Text = "计算", Location = new Point(140, 192), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(265, 198);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 235);
            lblResult.Size = new Size(555, 190);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "内置赎回费档位（常见股票/混合型）：<7天 1.5% | 7-364天 0.5% | 365-729天 0.25% | ≥730天 0，以基金合同为准。", Location = new Point(20, 436) });
            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "结果仅供参考，不构成投资建议。", Location = new Point(20, 456) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(480, 442), Size = new Size(90, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double amount, rate, discount, days;
            if (!Dbl(txtAmount.Text, out amount) || amount <= 0) { lblErr.Text = "请输入有效申购金额"; return; }
            if (!Dbl(txtRate.Text, out rate) || rate < 0) { lblErr.Text = "请输入有效申购费率"; return; }
            if (!Dbl(txtDiscount.Text, out discount) || discount < 0 || discount > 100) { lblErr.Text = "折扣应为 0-100 之间的百分比"; return; }
            if (!Dbl(txtDays.Text, out days) || days < 0) { lblErr.Text = "请输入有效持有天数"; return; }
            double mv;
            if (txtMv.Text.Trim().Length == 0) mv = amount;
            else if (!Dbl(txtMv.Text, out mv) || mv <= 0) { lblErr.Text = "赎回时市值无效，可留空"; return; }

            double realRate = rate * discount / 100.0 / 100.0; // 实际申购费率
            double buyFee = amount - amount / (1 + realRate);  // 外扣法
            double netBuy = amount - buyFee;

            int idx = DayRate.Length - 1;
            for (int i = 0; i < DayRate.Length; i++)
            {
                if (days >= DayMin[i] && days < DayMax[i]) { idx = i; break; }
            }
            double redRate = DayRate[idx];
            double redemptionFee = mv * redRate;
            double netGet = mv - redemptionFee;
            double profit = netGet - amount;
            double totalFee = buyFee + redemptionFee;

            lblResult.Text =
                "实际申购费率：" + (realRate * 100).ToString("F3", CultureInfo.InvariantCulture) + "%    申购费：" + Money(buyFee) + " 元（净申购 " + Money(netBuy) + " 元）\r\n"
                + "持有 " + days.ToString("F0", CultureInfo.InvariantCulture) + " 天 → 赎回费档位：" + DayName[idx] + "\r\n"
                + "赎回费：" + Money(redemptionFee) + " 元\r\n"
                + "到手净额：" + Money(netGet) + " 元\r\n"
                + "持有收益（相对申购金额）：" + Money(profit) + " 元\r\n"
                + "总费用（申购费 + 赎回费）：" + Money(totalFee) + " 元";
        }

        private static string Money(double v)
        {
            return v.ToString("F2", CultureInfo.InvariantCulture);
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "【基金费率计算 使用说明】\r\n\r\n"
                + "一、申购费（外扣法）\r\n"
                + "· 实际费率 = 原费率 × 折扣；如原费率 1.5%、打 1 折（填 10）即 0.15%；\r\n"
                + "· 外扣法：净申购金额 = 申购金额 ÷（1 + 实际费率），申购费 = 申购金额 − 净申购金额；\r\n"
                + "· 第三方平台常见 1 折，银行渠道折扣较少甚至没有。\r\n\r\n"
                + "二、赎回费档位（内置常见股票型/混合型）\r\n"
                + "· 持有 <7 天：1.5%（监管规定的惩罚性费率下限）；\r\n"
                + "· 7-364 天：0.5%；365-729 天：0.25%；≥730 天：0；\r\n"
                + "· 债券型、货币型、C 类份额档位不同，请以基金合同与招募说明书为准。\r\n\r\n"
                + "三、口径\r\n"
                + "· 赎回费按赎回时市值计算；市值不填则按申购金额估算（假设净值不涨不跌）；\r\n"
                + "· 到手净额 = 市值 − 赎回费；持有收益 = 到手净额 − 申购金额。\r\n\r\n"
                + "四、提示\r\n"
                + "结果仅供参考，不构成投资建议；7 天内赎回费极高，短线申赎务必慎重。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
