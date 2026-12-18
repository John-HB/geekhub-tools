using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.StockProfit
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
        private readonly TextBox txtCost = new TextBox();
        private readonly TextBox txtPrice = new TextBox();
        private readonly TextBox txtQty = new TextBox();
        private readonly TextBox txtRate = new TextBox();
        private readonly CheckBox chkMin5 = new CheckBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();
        private const double StampTax = 0.0005; // 印花税：卖出 0.05%

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "股票盈亏计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(580, 470);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "成本价 (元)", Location = new Point(20, 24), Size = new Size(110, 23) });
            txtCost.Location = new Point(140, 21); txtCost.Size = new Size(120, 23); txtCost.Text = "10.00";
            Controls.Add(txtCost);

            Controls.Add(new Label { Text = "现价/卖出价 (元)", Location = new Point(20, 58), Size = new Size(115, 23) });
            txtPrice.Location = new Point(140, 55); txtPrice.Size = new Size(120, 23); txtPrice.Text = "11.00";
            Controls.Add(txtPrice);

            Controls.Add(new Label { Text = "数量 (股)", Location = new Point(20, 92), Size = new Size(110, 23) });
            txtQty.Location = new Point(140, 89); txtQty.Size = new Size(120, 23); txtQty.Text = "1000";
            Controls.Add(txtQty);

            Controls.Add(new Label { Text = "佣金率（万分之）", Location = new Point(20, 126), Size = new Size(115, 23) });
            txtRate.Location = new Point(140, 123); txtRate.Size = new Size(120, 23); txtRate.Text = "2.5";
            Controls.Add(txtRate);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "双边收取，2.5 = 万 2.5", AutoSize = true, Location = new Point(270, 126) });

            chkMin5.Text = "包含每笔最低 5 元佣金";
            chkMin5.Location = new Point(140, 155);
            chkMin5.AutoSize = true;
            chkMin5.Checked = true;
            Controls.Add(chkMin5);

            Controls.Add(new Label { Text = "印花税：卖出按 0.05%（现行标准，不可调）", ForeColor = Color.Gray, AutoSize = true, Location = new Point(20, 185) });

            var btn = new Button { Text = "计算", Location = new Point(140, 212), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(265, 218);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 255);
            lblResult.Size = new Size(545, 170);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            var lblDisclaimer = new Label
            {
                Text = "以上结果仅供参考，不构成投资建议。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(20, 438)
            };
            Controls.Add(lblDisclaimer);

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(350, 432), Size = new Size(110, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double cost, price, rate;
            long qty;
            if (!Dbl(txtCost.Text, out cost) || cost <= 0) { lblErr.Text = "请输入有效成本价"; return; }
            if (!Dbl(txtPrice.Text, out price) || price <= 0) { lblErr.Text = "请输入有效现价"; return; }
            if (!long.TryParse(txtQty.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out qty) || qty <= 0) { lblErr.Text = "请输入有效数量（正整数股数）"; return; }
            if (!Dbl(txtRate.Text, out rate) || rate < 0) { lblErr.Text = "请输入有效佣金率（万分之几）"; return; }
            double r = rate / 10000.0;
            bool min5 = chkMin5.Checked;

            double buyAmt = cost * qty;
            double buyFee = Fee(buyAmt, r, min5);
            double sellAmt = price * qty;
            double sellFee = Fee(sellAmt, r, min5);
            double stamp = sellAmt * StampTax;
            double totalFee = buyFee + sellFee + stamp;
            double pnl = sellAmt - buyAmt - totalFee;
            double retRate = pnl / (buyAmt + buyFee) * 100.0;

            // 保本卖出价：卖出所得 = 买入金额 + 买入佣金 + 卖出费用
            double p = (buyAmt + buyFee) / (qty * (1 - StampTax - r));
            if (min5 && qty * p * r < 5) p = (buyAmt + buyFee + 5) / (qty * (1 - StampTax));

            lblResult.Text =
                "买入金额：" + Money(buyAmt) + " 元    买入佣金：" + Money(buyFee) + " 元\r\n"
                + "卖出金额：" + Money(sellAmt) + " 元    卖出佣金：" + Money(sellFee) + " 元\r\n"
                + "印花税（卖出 0.05%）：" + Money(stamp) + " 元\r\n"
                + "总费用：" + Money(totalFee) + " 元\r\n"
                + "盈亏额：" + Money(pnl) + " 元    收益率：" + retRate.ToString("F2", CultureInfo.InvariantCulture) + "%\r\n"
                + "保本卖出价：约 " + p.ToString("F3", CultureInfo.InvariantCulture) + " 元";
        }

        private static double Fee(double amt, double rate, bool min5)
        {
            double f = amt * rate;
            if (min5 && f < 5) f = 5;
            return f;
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
                "【股票盈亏计算 使用说明】\r\n\r\n"
                + "一、输入\r\n"
                + "· 成本价：买入均价；现价/卖出价：按此价估算卖出所得；\r\n"
                + "· 数量：持股股数（A 股买入须为 100 股整数倍）；\r\n"
                + "· 佣金率：万分之几（2.5 即万 2.5），双边收取；勾选后单笔佣金不足 5 元按 5 元计（多数券商规则）。\r\n\r\n"
                + "二、口径\r\n"
                + "· 印花税：卖出时按成交金额 0.05%（现行标准）；\r\n"
                + "· 盈亏额 = 卖出金额 − 买入金额 − 买入佣金 − 卖出佣金 − 印花税；\r\n"
                + "· 收益率 = 盈亏额 ÷（买入金额 + 买入佣金）；\r\n"
                + "· 保本卖出价：使卖出后恰好不赚不亏的价格，已考虑双边佣金与印花税及最低佣金。\r\n\r\n"
                + "三、费用注意\r\n"
                + "· 沪市股票另有过户费（约万 0.1，双边），本工具未计入，误差很小；\r\n"
                + "· 场内基金/ETF 卖出无印花税，用本工具估算会略保守；\r\n"
                + "· 融资融券利息、分红补扣税等另计。\r\n\r\n"
                + "四、提示\r\n"
                + "结果仅供参考，不构成投资建议；实际费用以券商成交结算单为准。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· 为什么收益率分母是买入金额加佣金？——这是实际投入的总成本，用它衡量盈亏更真实；\r\n"
                + "· 保本卖出价为什么比成本价高一点？——因为卖出处还要扣佣金与印花税，金额越小、佣金越低，该价格越接近成本价；\r\n"
                + "· 做T怎么用？——先算出保本卖出价，日内高抛只要高于该价即可摊低整体成本；\r\n"
                + "· 分红税算吗？——持股超 1 年免征、1 个月至 1 年 10%、1 个月内 20%，需另行估算，本工具未包含。\r\n"
                + "六、建议\r\n"
                + "· 佣金率可在券商 App 的费率页查询；高频交易者可主动与券商协商调低佣金与最低收费；\r\n"
                + "· 减持、大宗交易等场景费率与税费结构不同，请单独核算。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
