using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.PositionSize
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
        private readonly TextBox txtTotal = new TextBox();
        private readonly TextBox txtRisk = new TextBox();
        private readonly TextBox txtEntry = new TextBox();
        private readonly TextBox txtStop = new TextBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "仓位管理计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(580, 450);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "总资金 (元)", Location = new Point(20, 24), Size = new Size(110, 23) });
            txtTotal.Location = new Point(140, 21); txtTotal.Size = new Size(140, 23); txtTotal.Text = "100000";
            Controls.Add(txtTotal);

            Controls.Add(new Label { Text = "单笔可承受亏损 (%)", Location = new Point(20, 58), Size = new Size(120, 23) });
            txtRisk.Location = new Point(150, 55); txtRisk.Size = new Size(90, 23); txtRisk.Text = "2";
            Controls.Add(txtRisk);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "常见取 1%-2%", AutoSize = true, Location = new Point(250, 58) });

            Controls.Add(new Label { Text = "入场价 (元)", Location = new Point(20, 92), Size = new Size(110, 23) });
            txtEntry.Location = new Point(140, 89); txtEntry.Size = new Size(140, 23); txtEntry.Text = "20.00";
            Controls.Add(txtEntry);

            Controls.Add(new Label { Text = "止损价 (元)", Location = new Point(20, 126), Size = new Size(110, 23) });
            txtStop.Location = new Point(140, 123); txtStop.Size = new Size(140, 23); txtStop.Text = "18.50";
            Controls.Add(txtStop);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "须低于入场价", AutoSize = true, Location = new Point(290, 126) });

            var btn = new Button { Text = "计算", Location = new Point(140, 160), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(265, 166);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 205);
            lblResult.Size = new Size(545, 200);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "结果仅供参考，不构成投资建议。", Location = new Point(20, 415) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(420, 412), Size = new Size(110, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double total, risk, entry, stop;
            if (!Dbl(txtTotal.Text, out total) || total <= 0) { lblErr.Text = "请输入有效总资金"; return; }
            if (!Dbl(txtRisk.Text, out risk) || risk <= 0 || risk > 100) { lblErr.Text = "亏损比例应在 0-100 之间"; return; }
            if (!Dbl(txtEntry.Text, out entry) || entry <= 0) { lblErr.Text = "请输入有效入场价"; return; }
            if (!Dbl(txtStop.Text, out stop) || stop <= 0) { lblErr.Text = "请输入有效止损价"; return; }
            if (stop >= entry) { lblErr.Text = "止损价必须低于入场价"; return; }

            double riskMoney = total * risk / 100.0;   // 可承受亏损金额
            double perShare = entry - stop;            // 每股风险
            double sharesRaw = riskMoney / perShare;
            long shares = (long)Math.Floor(sharesRaw / 100.0) * 100; // 100 股整数倍向下取整
            double positionPct = shares * entry / total * 100.0;
            double actualLoss = shares * perShare;

            lblResult.Text =
                "可承受亏损金额：" + Money(riskMoney) + " 元\r\n"
                + "每股风险（入场价 - 止损价）：" + perShare.ToString("F3", CultureInfo.InvariantCulture) + " 元\r\n"
                + "理论股数：" + sharesRaw.ToString("F1", CultureInfo.InvariantCulture) + " 股\r\n"
                + "建议买入股数：" + (shares > 0 ? shares.ToString("N0", CultureInfo.InvariantCulture) + " 股（100 股整数倍）" : "0 股")
                + (shares == 0 ? "\r\n提示：按 100 股取整后为 0，说明风险预算不足以覆盖一手，建议缩小止损空间或放弃本次机会。" : "")
                + (shares > 0 ? "\r\n对应仓位：" + positionPct.ToString("F2", CultureInfo.InvariantCulture) + "%（持仓市值 " + Money(shares * entry) + " 元）\r\n预计最大亏损：" + Money(actualLoss) + " 元（占资金 " + (actualLoss / total * 100.0).ToString("F2", CultureInfo.InvariantCulture) + "%）" : "");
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
                "【仓位管理计算 使用说明】\r\n\r\n"
                + "一、公式\r\n"
                + "· 可承受亏损金额 = 总资金 × 单笔亏损%；\r\n"
                + "· 每股风险 = 入场价 − 止损价；\r\n"
                + "· 建议股数 = 可承受亏损金额 ÷ 每股风险，向下取整至 100 股整数倍；\r\n"
                + "· 仓位% = 股数 × 入场价 ÷ 总资金。\r\n\r\n"
                + "二、原理\r\n"
                + "这是「固定风险仓位法」：无论止损空间宽窄，每笔交易的最大亏损都锁定在预算内（如总资金的 2%），连错多次也只产生有限回撤，避免单笔爆亏伤及本金。\r\n\r\n"
                + "三、参数建议\r\n"
                + "· 单笔亏损常见取 1%-2%，激进者不超过 3%；\r\n"
                + "· 止损越窄可承载的仓位越大，但过窄容易被正常波动扫损，需平衡；\r\n"
                + "· 结果为 0 股说明风险预算不足以覆盖一手，应缩小止损空间或放弃本次机会。\r\n\r\n"
                + "四、提示\r\n"
                + "结果仅供参考，不构成投资建议；分散持仓时请按该笔资金占总资金的比例折算。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· 为什么按 100 股取整？——A 股买入最小单位为 1 手（100 股），实际仓位只能向下取整，最大亏损只会比预算更少而非更多；\r\n"
                + "· 止损价怎么定？——常用前低下方 1%-2%、关键均线跌破位或固定百分比，先定止损才能算出每股风险；\r\n"
                + "· 加仓后怎么处理？——加仓后成本价与止损价都会变化，请用新的成本价与止损价重新计算股数与仓位占比；\r\n"
                + "· 为什么不直接满仓？——固定风险法把「判断错误」的成本锁定在预算内，满仓一次误判就可能重创账户；\r\n"
                + "· 分批建仓怎么算？——每批按各自入场价与同一止损价分别计算，总亏损仍应不超过单笔风险预算。\r\n"
                + "六、纪律提示\r\n"
                + "· 到价止损、不临时放宽，止损触发后按计划执行；\r\n"
                + "· 连续亏损达到月度上限时先停止交易做复盘，而不是加大仓位试图翻本；\r\n"
                + "· 每笔交易记录入场理由、止损位与结果，定期统计胜率与盈亏比后再微调风险预算。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
