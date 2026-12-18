using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.TakeProfitStopLoss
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
        private readonly TextBox txtTp = new TextBox();
        private readonly TextBox txtSl = new TextBox();
        private readonly TextBox txtQty = new TextBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();
        private string lastSummary = "";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "止盈止损计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(560, 440);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "成本价 (元)", Location = new Point(20, 24), Size = new Size(110, 23) });
            txtCost.Location = new Point(140, 21); txtCost.Size = new Size(120, 23); txtCost.Text = "10.00";
            Controls.Add(txtCost);

            Controls.Add(new Label { Text = "止盈 (%)", Location = new Point(20, 58), Size = new Size(110, 23) });
            txtTp.Location = new Point(140, 55); txtTp.Size = new Size(120, 23); txtTp.Text = "20";
            Controls.Add(txtTp);

            Controls.Add(new Label { Text = "止损 (%)", Location = new Point(20, 92), Size = new Size(110, 23) });
            txtSl.Location = new Point(140, 89); txtSl.Size = new Size(120, 23); txtSl.Text = "10";
            Controls.Add(txtSl);

            Controls.Add(new Label { Text = "数量 (股，可选)", Location = new Point(20, 126), Size = new Size(110, 23) });
            txtQty.Location = new Point(140, 123); txtQty.Size = new Size(120, 23); txtQty.Text = "1000";
            Controls.Add(txtQty);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "填 0 或留空则只看每股盈亏", AutoSize = true, Location = new Point(270, 126) });

            var btn = new Button { Text = "计算", Location = new Point(140, 158), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            var btnCopy = new Button { Text = "复制结果", Location = new Point(265, 158), Size = new Size(110, 30) };
            btnCopy.Click += (s, e) => CopyResult();
            Controls.Add(btnCopy);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(388, 164);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 205);
            lblResult.Size = new Size(525, 190);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "结果仅供参考，不构成投资建议。", Location = new Point(20, 405) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(430, 402), Size = new Size(100, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double cost, tp, sl;
            if (!Dbl(txtCost.Text, out cost) || cost <= 0) { lblErr.Text = "请输入有效成本价"; return; }
            if (!Dbl(txtTp.Text, out tp) || tp < 0) { lblErr.Text = "止盈百分比应为非负数"; return; }
            if (!Dbl(txtSl.Text, out sl) || sl < 0) { lblErr.Text = "止损百分比应为非负数"; return; }
            if (tp == 0 && sl == 0) { lblErr.Text = "止盈与止损不能同时为 0"; return; }
            double qty = 0;
            if (txtQty.Text.Trim().Length > 0 && !Dbl(txtQty.Text, out qty)) { lblErr.Text = "数量无效"; return; }
            if (qty < 0) { lblErr.Text = "数量不能为负"; return; }

            double tpPrice = cost * (1 + tp / 100.0);
            double slPrice = cost * (1 - sl / 100.0);
            double tpPer = cost * tp / 100.0;
            double slPer = cost * sl / 100.0;

            lastSummary =
                "成本价：" + cost.ToString("F3", CultureInfo.InvariantCulture) + " 元\r\n"
                + "止盈目标价：" + tpPrice.ToString("F3", CultureInfo.InvariantCulture) + " 元（止盈 " + tp.ToString("F2", CultureInfo.InvariantCulture) + "%）\r\n"
                + "止损触发价：" + slPrice.ToString("F3", CultureInfo.InvariantCulture) + " 元（止损 " + sl.ToString("F2", CultureInfo.InvariantCulture) + "%）\r\n"
                + "每股止盈额：+" + tpPer.ToString("F3", CultureInfo.InvariantCulture) + " 元    每股止损额：-" + slPer.ToString("F3", CultureInfo.InvariantCulture) + " 元";
            if (qty > 0)
            {
                lastSummary += "\r\n按 " + qty.ToString("F0", CultureInfo.InvariantCulture) + " 股计：止盈 +" + (tpPer * qty).ToString("F2", CultureInfo.InvariantCulture)
                    + " 元 / 止损 -" + (slPer * qty).ToString("F2", CultureInfo.InvariantCulture) + " 元";
            }
            lblResult.Text = lastSummary;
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

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "【止盈止损计算 使用说明】\r\n\r\n"
                + "一、输入与公式\r\n"
                + "· 止盈目标价 = 成本价 ×（1 + 止盈%）；止损触发价 = 成本价 ×（1 − 止损%）；\r\n"
                + "· 每股盈亏额 = 成本价 × 对应百分比；填写数量后同时显示总盈亏金额。\r\n\r\n"
                + "二、常见设定方法\r\n"
                + "· 固定比例法：如止盈 20%、止损 10%，盈亏比 2:1；\r\n"
                + "· 技术位法：把止损放在支撑位/前低下方，再配合仓位管理工具倒推仓位；\r\n"
                + "· 盈亏比建议不低于 1.5:1，否则对胜率要求过高。\r\n\r\n"
                + "三、执行纪律\r\n"
                + "· 使用条件单/预埋单可避免盘中情绪化操作；\r\n"
                + "· 跳空低开跌破止损价时，实际成交价可能劣于设定值；\r\n"
                + "· 止损后价格反弹是常态，纪律的价值在于把单笔最大损失锁定在预算内。\r\n\r\n"
                + "四、提示\r\n"
                + "结果仅供参考，不构成投资建议。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· 止盈止损要不要对称设置？——多数策略止盈空间大于止损空间（盈亏比 2:1 更常见），靠胜率与盈亏比共同盈利；\r\n"
                + "· 移动止损怎么处理？——浮盈后把止损价上移到成本价上方锁定利润，可再用新成本重算目标价；\r\n"
                + "· 除权除息后怎么办？——除权后持仓成本会变化，请按新的成本价重新计算目标价；\r\n"
                + "· 百分比和绝对金额哪个好？——短线看技术位更实用，长线按估值与基本面设定，本工具适合比例法。\r\n"
                + "六、复制结果说明\r\n"
                + "· 复制内容为纯文本多行，可直接粘贴到交易计划、备忘录或聊天窗口，方便核对执行纪律；\r\n"
                + "· 建议下单前把止盈价、止损价同时填入交易软件的条件单，避免盘中手忙脚乱。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
