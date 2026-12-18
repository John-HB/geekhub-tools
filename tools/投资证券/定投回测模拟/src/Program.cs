using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.DcaSimulator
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
        private readonly TextBox txtMonthly = new TextBox();
        private readonly TextBox txtAnnual = new TextBox();
        private readonly TextBox txtYears = new TextBox();
        private readonly ListView lst = new ListView();
        private readonly Label lblConclusion = new Label();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "定投回测模拟";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(640, 540);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "每月定投 (元)", Location = new Point(16, 22), Size = new Size(95, 23) });
            txtMonthly.Location = new Point(120, 19); txtMonthly.Size = new Size(100, 23); txtMonthly.Text = "1000";
            Controls.Add(txtMonthly);

            Controls.Add(new Label { Text = "年化假设 (%)", Location = new Point(240, 22), Size = new Size(90, 23) });
            txtAnnual.Location = new Point(338, 19); txtAnnual.Size = new Size(80, 23); txtAnnual.Text = "8";
            Controls.Add(txtAnnual);

            Controls.Add(new Label { Text = "年限 (年)", Location = new Point(438, 22), Size = new Size(70, 23) });
            txtYears.Location = new Point(514, 19); txtYears.Size = new Size(60, 23); txtYears.Text = "10";
            Controls.Add(txtYears);

            var btn = new Button { Text = "开始模拟", Location = new Point(120, 50), Size = new Size(110, 30) };
            btn.Click += (s, e) => Simulate();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(245, 56);
            Controls.Add(lblErr);

            lst.View = View.Details;
            lst.FullRowSelect = true;
            lst.GridLines = true;
            lst.Location = new Point(16, 92);
            lst.Size = new Size(608, 360);
            lst.Columns.Add("年份", 60);
            lst.Columns.Add("当年投入", 90);
            lst.Columns.Add("累计投入", 110);
            lst.Columns.Add("期末价值", 110);
            lst.Columns.Add("累计收益", 110);
            lst.Columns.Add("收益率", 110);
            Controls.Add(lst);

            lblConclusion.Location = new Point(16, 458);
            lblConclusion.Size = new Size(608, 30);
            lblConclusion.BackColor = Color.WhiteSmoke;
            lblConclusion.Text = "尚未模拟";
            Controls.Add(lblConclusion);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "本工具为假设收益率的模拟演示，非真实历史回测；结果仅供参考，不构成投资建议。", Location = new Point(16, 496) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(520, 492), Size = new Size(90, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Simulate()
        {
            lblErr.Text = "";
            double pmt, annual;
            int years;
            if (!Dbl(txtMonthly.Text, out pmt) || pmt <= 0) { lblErr.Text = "请输入有效每月定投金额"; return; }
            if (!Dbl(txtAnnual.Text, out annual) || annual < -90 || annual > 100) { lblErr.Text = "年化假设应在 -90 到 100 之间"; return; }
            if (!int.TryParse(txtYears.Text.Trim(), out years) || years < 1 || years > 50) { lblErr.Text = "年限应为 1-50 的整数"; return; }

            double r = annual / 100.0 / 12.0;
            double value = 0;
            double invested = 0;

            lst.BeginUpdate();
            lst.Items.Clear();
            for (int y = 1; y <= years; y++)
            {
                for (int m = 0; m < 12; m++)
                {
                    value = (value + pmt) * (1 + r); // 月初投入，当月起息
                    invested += pmt;
                }
                var it = new ListViewItem(y + " 年");
                it.SubItems.Add(Money(pmt * 12));
                it.SubItems.Add(Money(invested));
                it.SubItems.Add(Money(value));
                it.SubItems.Add(Money(value - invested));
                it.SubItems.Add((invested > 0 ? (value - invested) / invested * 100.0 : 0).ToString("F2", CultureInfo.InvariantCulture) + "%");
                if (value < invested) it.ForeColor = Color.Firebrick;
                lst.Items.Add(it);
            }
            lst.EndUpdate();

            lblConclusion.Text = "结论：总投入 " + Money(pmt * 12 * years) + " 元，期末价值 " + Money(value)
                + " 元，总收益 " + Money(value - pmt * 12 * years) + " 元（收益率 "
                + ((pmt * 12 * years) > 0 ? (value - pmt * 12 * years) / (pmt * 12 * years) * 100.0 : 0).ToString("F2", CultureInfo.InvariantCulture) + "%）";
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
                "【定投回测模拟 使用说明】\r\n\r\n"
                + "一、模型\r\n"
                + "· 每月月初投入固定金额，当月起按月利率复利计息；月利率 = 年化假设 ÷ 12；\r\n"
                + "· 表格每年末记录：当年投入（12 × 月投）、累计投入、期末价值、累计收益与收益率；\r\n"
                + "· 收益为负的年份以红字显示，便于观察悲观假设下的结果；结论行给出总投入、期末价值与总收益率。\r\n\r\n"
                + "二、阅读要点\r\n"
                + "· 以年化 8%、每月 1000 元为例：10 年总投入 12 万，期末约 18 万；20 年约 59 万——复利的大头在后半段，坚持是关键；\r\n"
                + "· 把年化改成 -10% 可以观察持续下跌情景下的亏损幅度。\r\n\r\n"
                + "三、重要声明\r\n"
                + "· 本工具是「假设收益率」的平滑模拟，不是真实历史回测；真实市场存在波动、回撤与熊市，实际结果会明显偏离；\r\n"
                + "· 未计入申购赎回费用、通货膨胀与中途止盈止损操作。\r\n\r\n"
                + "四、提示\r\n"
                + "结果仅供参考，不构成投资建议。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· 为什么年化 8% 十年收益不到本金翻倍？——定投资金是逐月进入的，平均占用的本金只有一半左右，属于正常现象；\r\n"
                + "· 月初投入和月末投入差别大吗？——相差一个月的复利，长期略有差异，本工具按月初投入当月计息；\r\n"
                + "· 可以加一次性投入吗？——本工具只模拟等额定投，一次性资金请自行折算后叠加估计；\r\n"
                + "· 年化假设怎么取？——可参考宽基指数长期年化 6%-10%，悲观情景取 0% 甚至负值测试承受能力。\r\n"
                + "六、使用建议\r\n"
                + "· 同时跑乐观、中性、悲观三组假设，观察期末价值区间比看单一数字更有意义；\r\n"
                + "· 年限越长复利效应越明显，但请务必配合真实波动预期管理心态；\r\n"
                + "· 定投的核心价值是纪律与摊薄成本，模拟结果不能替代对具体标的的研究。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
