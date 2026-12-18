using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.VatCalc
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
        private readonly RadioButton rdoGross = new RadioButton();
        private readonly RadioButton rdoNet = new RadioButton();
        private readonly ComboBox cmbRate = new ComboBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();
        private string lastSummary = "";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "增值税计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(540, 380);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "金额 (元)", Location = new Point(20, 24), Size = new Size(90, 23) });
            txtAmount.Location = new Point(120, 21); txtAmount.Size = new Size(160, 23); txtAmount.Text = "11300";
            Controls.Add(txtAmount);

            rdoGross.Text = "输入为含税金额";
            rdoGross.Location = new Point(20, 58);
            rdoGross.AutoSize = true;
            rdoGross.Checked = true;
            Controls.Add(rdoGross);

            rdoNet.Text = "输入为不含税金额";
            rdoNet.Location = new Point(170, 58);
            rdoNet.AutoSize = true;
            Controls.Add(rdoNet);

            Controls.Add(new Label { Text = "税率", Location = new Point(300, 58), Size = new Size(45, 23) });
            cmbRate.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbRate.Location = new Point(350, 54);
            cmbRate.Size = new Size(80, 23);
            cmbRate.Items.AddRange(new object[] { "13%", "9%", "6%", "3%", "1%" });
            cmbRate.SelectedIndex = 0;
            Controls.Add(cmbRate);

            var btn = new Button { Text = "计算", Location = new Point(120, 96), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            var btnCopy = new Button { Text = "复制结果", Location = new Point(245, 96), Size = new Size(110, 30) };
            btnCopy.Click += (s, e) => CopyResult();
            Controls.Add(btnCopy);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(370, 102);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 145);
            lblResult.Size = new Size(510, 130);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "含税转不含税：净额 = 含税 ÷ (1 + 税率)；结果四舍五入到分，仅供参考。", Location = new Point(20, 300) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(430, 296), Size = new Size(100, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double amount, rate;
            if (!Dbl(txtAmount.Text, out amount) || amount <= 0) { lblErr.Text = "请输入有效金额"; return; }
            if (!Dbl(cmbRate.Text.Replace("%", ""), out rate) || rate < 0) { lblErr.Text = "税率无效"; return; }
            double r = rate / 100.0;
            double net, tax, gross;
            if (rdoGross.Checked)
            {
                gross = amount;
                net = amount / (1 + r);
                tax = gross - net;
            }
            else
            {
                net = amount;
                tax = amount * r;
                gross = net + tax;
            }
            net = Math.Round(net, 2, MidpointRounding.AwayFromZero);
            tax = Math.Round(tax, 2, MidpointRounding.AwayFromZero);
            gross = Math.Round(gross, 2, MidpointRounding.AwayFromZero);
            lastSummary = "不含税金额：" + Money(net) + " 元\r\n税额（" + cmbRate.Text + "）：" + Money(tax) + " 元\r\n含税金额：" + Money(gross) + " 元";
            lblResult.Text = lastSummary + "\r\n（输入：" + (rdoGross.Checked ? "含税" : "不含税") + " " + Money(amount) + " 元）";
        }

        private void CopyResult()
        {
            if (lastSummary.Length == 0)
            {
                MessageBox.Show("请先点击「计算」。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Clipboard.SetText(lastSummary); } catch { }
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
                "【增值税计算器 使用说明】\r\n\r\n"
                + "一、两种方向\r\n"
                + "· 输入含税金额：不含税 = 含税 ÷（1 + 税率），税额 = 含税 − 不含税（价税分离）；\r\n"
                + "· 输入不含税金额：税额 = 不含税 × 税率，含税 = 不含税 + 税额。\r\n\r\n"
                + "二、常见税率\r\n"
                + "· 13%：一般货物销售、加工修理修配、有形动产租赁；\r\n"
                + "· 9%：交通运输、邮政、建筑、不动产租赁销售、土地使用权转让、农产品等；\r\n"
                + "· 6%：现代服务、生活服务、金融服务、销售无形资产；\r\n"
                + "· 3%：小规模纳税人征收率；1%：阶段性减按征收（以现行政策为准）。\r\n\r\n"
                + "三、精度说明\r\n"
                + "· 结果四舍五入到分；发票按票面逐行计算时可能存在分位尾差，以开票系统为准；\r\n"
                + "· 含税/不含税切换只改变输入口径，不含税金额、税额、含税金额三项始终齐全。\r\n\r\n"
                + "四、提示\r\n"
                + "具体适用税率、征收率与优惠政策以业务实质和最新税收法规为准。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· 价税分离和价税合计分别什么时候用？——发票票面金额是含税的，做账、报价常用不含税口径，两者来回换算都需要；\r\n"
                + "· 为什么含税 11300 元按 13% 算出的税额不是 1469？——含税价要先除以 (1+13%) 得不含税 10000，再乘 13% 得税额 1300，不能直接拿含税价乘税率；\r\n"
                + "· 小规模纳税人怎么选？——通常按 3% 征收率，减免政策期间按 1%，开专用发票时注意受票方的抵扣需求；\r\n"
                + "· 普票和专票税率一样吗？——税率相同，差别在购买方能否抵扣进项税额。\r\n"
                + "六、提示\r\n"
                + "· 本工具面向日常报价与核对场景，不替代财务软件的精确计税与纳税申报流程；\r\n"
                + "· 混合销售、兼营等情形可能存在多种税率并存，请分项计算。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
