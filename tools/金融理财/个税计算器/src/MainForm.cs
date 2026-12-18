using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace TaxCalc
{
    // 综合所得税年度税率表（现行）
    public static class TaxTable
    {
        // 上限(元/年) + 税率 + 速算扣除数
        public static readonly double[] Upper = { 36000, 144000, 300000, 420000, 660000, 960000, double.MaxValue };
        public static readonly double[] Rate = { 0.03, 0.10, 0.20, 0.25, 0.30, 0.35, 0.45 };
        public static readonly double[] Quick = { 0, 2520, 16920, 31920, 52920, 85920, 181920 };
        public const double AnnualDeduct = 60000; // 起征点 5000/月

        public static int Bracket(double taxable)
        {
            for (int i = 0; i < 7; i++)
                if (taxable <= Upper[i]) return i;
            return 6;
        }
    }

    public class MainForm : Form
    {
        TextBox txtIncome, txtInsurance, txtSpecial;
        RadioButton rbMonthly;
        Label lblMsg, l1, l2, l3, l4, l5;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "个税计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(640, 540);
            MinimumSize = new Size(560, 460);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var pnMode = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            rbMonthly = new RadioButton { Text = "按月薪输入", Checked = true, AutoSize = true };
            var rbYear = new RadioButton { Text = "按年薪输入", AutoSize = true };
            rbMonthly.CheckedChanged += (s, e) => Recalc();
            rbYear.CheckedChanged += (s, e) => Recalc();
            pnMode.Controls.Add(new Label { Text = "收入口径：", AutoSize = true, Margin = new Padding(0, 5, 0, 0) });
            pnMode.Controls.Add(rbMonthly);
            pnMode.Controls.Add(rbYear);
            root.Controls.Add(pnMode);

            root.Controls.Add(MakeRow("税前收入", out txtIncome, "15000", "月薪或年薪，取决于上方选择"));
            root.Controls.Add(MakeRow("五险一金(同口径)", out txtInsurance, "3000", "个人缴纳部分，可选，默认 0"));
            root.Controls.Add(MakeRow("专项附加扣除", out txtSpecial, "0", "房租/房贷/子女教育等，可选，同口径"));

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            l1 = NewResLabel(0); l2 = NewResLabel(24); l3 = NewResLabel(48);
            l4 = NewResLabel(72); l5 = NewResLabel(96);
            pnRes.Controls.AddRange(new Control[] { l5, l4, l3, l2, l1 });
            root.Controls.Add(pnRes);

            var pnBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
            var btnHelp = new Button { Text = "查看税率表", AutoSize = true };
            btnHelp.Click += (s, e) => ShowTaxTable();
            pnBtn.Controls.Add(btnHelp);
            root.Controls.Add(pnBtn);

            var lblNote = new Label
            {
                Text = "注：按固定税率表估算（年度累计平均口径），不含年终奖单独计税、劳务报酬等特殊情形。",
                ForeColor = Color.Gray, AutoSize = true, Margin = new Padding(0, 12, 0, 0)
            };
            root.Controls.Add(lblNote);

            Controls.Add(root);

            var tmr = new Timer { Interval = 250 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtIncome.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtInsurance.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtSpecial.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Label NewResLabel(int y)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold) };
        }

        Control MakeRow(string cap, out TextBox box, string def, string tip)
        {
            box = new TextBox { Text = def, Width = 180 };
            var p = new Panel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            var l = new Label { Text = cap, AutoSize = true, Location = new Point(0, 6) };
            box.Location = new Point(170, 3);
            var tipL = new Label { Text = tip, AutoSize = true, ForeColor = Color.Gray, Location = new Point(370, 6) };
            p.Controls.Add(l); p.Controls.Add(box); p.Controls.Add(tipL);
            return p;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            l1.Text = l2.Text = l3.Text = l4.Text = l5.Text = "";
            if (!double.TryParse(txtIncome.Text.Trim(), out double income) || income <= 0)
            { lblMsg.Text = "请输入有效的税前收入（正数）"; return; }
            if (!double.TryParse(txtInsurance.Text.Trim(), out double ins) || ins < 0)
            { lblMsg.Text = "五险一金请输入 ≥0 的数字"; return; }
            if (!double.TryParse(txtSpecial.Text.Trim(), out double special) || special < 0)
            { lblMsg.Text = "专项附加扣除请输入 ≥0 的数字"; return; }

            bool monthly = rbMonthly.Checked;
            double annualIncome = monthly ? income * 12 : income;
            double annualIns = monthly ? ins * 12 : ins;
            double annualSpecial = monthly ? special * 12 : special;

            double taxable = annualIncome - TaxTable.AnnualDeduct - annualIns - annualSpecial;
            if (taxable < 0) taxable = 0;
            int b = TaxTable.Bracket(taxable);
            double tax = taxable * TaxTable.Rate[b] - TaxTable.Quick[b];
            if (tax < 0) tax = 0;
            double afterTaxAnnual = annualIncome - annualIns - tax;

            l1.Text = string.Format("年应纳税所得额：{0:N2} 元", taxable);
            l2.Text = string.Format("适用税率：{0:P0}    速算扣除数：{1:N0} 元", TaxTable.Rate[b], TaxTable.Quick[b]);
            l3.Text = string.Format("全年应纳税额：{0:N2} 元", tax);
            l4.Text = string.Format("年税后收入：{0:N2} 元", afterTaxAnnual);
            if (monthly)
                l5.Text = string.Format("月均应纳税额：{0:N2} 元    月均税后收入：{1:N2} 元", tax / 12.0, afterTaxAnnual / 12.0);
            else
                l5.Text = "（按年薪口径，五险一金与专项扣除已按年计算）";
        }

        void ShowTaxTable()
        {
            var sb = new StringBuilder();
            sb.AppendLine("综合所得税年度税率表（现行）");
            sb.AppendLine("起征点：5000 元/月（60000 元/年）");
            sb.AppendLine();
            sb.AppendLine("全年应纳税所得额            税率    速算扣除数");
            sb.AppendLine("不超过 36,000 元            3%      0");
            sb.AppendLine("36,000 ~ 144,000 元         10%     2,520");
            sb.AppendLine("144,000 ~ 300,000 元        20%     16,920");
            sb.AppendLine("300,000 ~ 420,000 元        25%     31,920");
            sb.AppendLine("420,000 ~ 660,000 元        30%     52,920");
            sb.AppendLine("660,000 ~ 960,000 元        35%     85,920");
            sb.AppendLine("超过 960,000 元             45%     181,920");
            sb.AppendLine();
            sb.AppendLine("应纳税额 = 应纳税所得额 × 税率 − 速算扣除数");
            sb.AppendLine("月薪口径按年度累计平均估算，月均数值为全年除以 12。");
            MessageBox.Show(sb.ToString(), "税率表", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
