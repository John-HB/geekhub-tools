using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DepositCalc
{
    public class MainForm : Form
    {
        TextBox txtPrincipal, txtRate, txtCustomMonths, txtRollover, txtDays;
        ComboBox cbTerm;
        CheckBox chkRollover;
        Label lblMsg, lblResult, lblModel, lblRefRate;
        ListView lv;

        // 内置默认参考利率（%，仅参考，可手动改）
        static readonly double[] DefRate = { 0.20, 1.10, 1.30, 1.55, 2.05, 2.60, 2.65 }; // 活期/3月/6月/1年/2年/3年/5年

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "存款利息计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(680, 600);
            MinimumSize = new Size(620, 520);
            StartPosition = FormStartPosition.CenterScreen;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 210, Padding = new Padding(10), WrapContents = true };
            top.Controls.Add(Row("本金(元)", out txtPrincipal, "100000"));
            top.Controls.Add(TermRow());
            top.Controls.Add(Row("年利率(%)", out txtRate, "1.55"));

            var pnDays = new Panel { Width = 620, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            var lblD = new Label { Text = "存期(天)：", AutoSize = true, Location = new Point(0, 8) };
            txtDays = new TextBox { Text = "365", Location = new Point(150, 5), Width = 100, Enabled = false };
            pnDays.Controls.Add(lblD); pnDays.Controls.Add(txtDays);
            top.Controls.Add(pnDays);

            var pnCustom = new Panel { Width = 620, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            var lblC = new Label { Text = "自定义(月)：", AutoSize = true, Location = new Point(0, 8) };
            txtCustomMonths = new TextBox { Location = new Point(150, 5), Width = 100, Enabled = false };
            pnCustom.Controls.Add(lblC); pnCustom.Controls.Add(txtCustomMonths);
            top.Controls.Add(pnCustom);

            var pnRoll = new Panel { Width = 620, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            chkRollover = new CheckBox { Text = "到期自动转存（按期复利）", AutoSize = true, Location = new Point(0, 6) };
            chkRollover.CheckedChanged += (s, e) => { txtRollover.Enabled = chkRollover.Checked; Recalc(); };
            var lblR = new Label { Text = "转存期数：", AutoSize = true, Location = new Point(240, 8) };
            txtRollover = new TextBox { Text = "0", Location = new Point(330, 5), Width = 80, Enabled = false };
            txtRollover.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            pnRoll.Controls.Add(chkRollover); pnRoll.Controls.Add(lblR); pnRoll.Controls.Add(txtRollover);
            top.Controls.Add(pnRoll);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Text = "", Margin = new Padding(4, 6, 0, 0) };
            top.Controls.Add(lblMsg);

            var pnRes = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(10, 0, 10, 0) };
            lblModel = new Label { Dock = DockStyle.Top, Height = 20, AutoSize = false, ForeColor = Color.DarkSlateBlue };
            lblResult = new Label { Dock = DockStyle.Top, Height = 26, AutoSize = false, Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold), ForeColor = Color.DarkGreen };
            lblRefRate = new Label { Dock = DockStyle.Top, Height = 20, AutoSize = false, ForeColor = Color.Gray };
            pnRes.Controls.Add(lblRefRate); pnRes.Controls.Add(lblResult); pnRes.Controls.Add(lblModel);

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = true };
            lv.Columns.Add("明细段", 170);
            lv.Columns.Add("期初本金(元)", 120, HorizontalAlignment.Right);
            lv.Columns.Add("期间利息(元)", 120, HorizontalAlignment.Right);
            lv.Columns.Add("期末本息(元)", 140, HorizontalAlignment.Right);

            Controls.Add(lv);
            Controls.Add(pnRes);
            Controls.Add(top);

            tmr = new Timer { Interval = 250 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtPrincipal.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtRate.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtDays.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtCustomMonths.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbTerm.SelectedIndexChanged += (s, e) => OnTermChanged();
            chkRollover.CheckedChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            OnTermChanged();
        }

        Timer tmr;

        Control Row(string cap, out TextBox box, string def)
        {
            box = new TextBox { Text = def, Width = 150 };
            var p = new Panel { Width = 620, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            var l = new Label { Text = cap, AutoSize = true, Location = new Point(0, 8) };
            box.Location = new Point(150, 5);
            p.Controls.Add(l); p.Controls.Add(box);
            return p;
        }

        Control TermRow()
        {
            cbTerm = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
            cbTerm.Items.AddRange(new object[] { "活期（按天）", "定期 3 个月", "定期 6 个月", "定期 1 年", "定期 2 年", "定期 3 年", "定期 5 年", "自定义月数" });
            cbTerm.SelectedIndex = 3;
            var p = new Panel { Width = 620, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            var l = new Label { Text = "存期类型", AutoSize = true, Location = new Point(0, 8) };
            cbTerm.Location = new Point(150, 5);
            p.Controls.Add(l); p.Controls.Add(cbTerm);
            return p;
        }

        void OnTermChanged()
        {
            int i = cbTerm.SelectedIndex;
            txtDays.Enabled = i == 0;
            txtCustomMonths.Enabled = i == 7;
            txtRollover.Enabled = chkRollover.Checked && i > 0 && i != 7; // 自定义月数也可转存
            txtRollover.Enabled = chkRollover.Checked && i > 0;
            if (i >= 0 && i <= 6)
            {
                txtRate.Text = DefRate[i].ToString("0.00");
                lblRefRate.Text = "利率为内置默认参考值（" + DefRate[i].ToString("0.00") + "%），请按实际挂牌利率修改";
            }
            else
            {
                lblRefRate.Text = "自定义存期请手动输入年利率";
            }
            Recalc();
        }

        // 返回明细行：名称/期初本金/利息/期末本息
        List<object[]> Compute()
        {
            if (!double.TryParse(txtPrincipal.Text.Trim(), out double P) || P <= 0) return null;
            if (!double.TryParse(txtRate.Text.Trim(), out double rate) || rate < 0) return null;
            double r = rate / 100.0;
            var rows = new List<object[]>();
            int term = cbTerm.SelectedIndex;

            if (term == 0)
            {
                // 活期：单利按天，一年按 365 天
                if (!double.TryParse(txtDays.Text.Trim(), out double days) || days <= 0 || days > 36500) return null;
                int years = (int)Math.Ceiling(days / 365.0);
                double bal = P, acc = 0;
                for (int y = 1; y <= years; y++)
                {
                    double d = Math.Min(365, days - 365 * (y - 1));
                    double interest = P * r * d / 365.0;
                    acc += interest;
                    rows.Add(new object[] { "第 " + y + " 年（" + d + " 天）", bal, interest, P + acc });
                }
            }
            else
            {
                double months;
                if (term == 7)
                {
                    if (!double.TryParse(txtCustomMonths.Text.Trim(), out months) || months <= 0 || months > 600) return null;
                }
                else
                {
                    months = new[] { 3.0, 6.0, 12.0, 24.0, 36.0, 60.0 }[term - 1];
                }

                int roll = 0;
                if (chkRollover.Checked)
                {
                    if (!int.TryParse(txtRollover.Text.Trim(), out roll) || roll < 0 || roll > 50) return null;
                }

                double bal = P;
                if (chkRollover.Checked)
                {
                    // 转存复利：每期利息 = 期初本金 × 年利率 × 期月数/12，到期本息滚入下期
                    for (int k = 1; k <= roll + 1; k++)
                    {
                        double interest = bal * r * months / 12.0;
                        double begin = bal;
                        bal += interest;
                        string name = (k == roll + 1 && roll > 0) ? "第 " + k + " 期（末期）" : "第 " + k + " 期（" + months + " 个月）";
                        if (roll == 0) name = "整存整取 " + months + " 个月";
                        rows.Add(new object[] { name, begin, interest, bal });
                    }
                }
                else
                {
                    // 单利：利息不计入本金
                    double interest = P * r * months / 12.0;
                    rows.Add(new object[] { "单利存款 " + months + " 个月", P, interest, P + interest });
                    // 补充逐年明细（同利率假设下）
                    int totalMonths = (int)Math.Round(months);
                    int years = (totalMonths + 11) / 12;
                    double ybal = P;
                    for (int y = 1; y <= years; y++)
                    {
                        int m = Math.Min(12, totalMonths - 12 * (y - 1));
                        double iy = P * r * m / 12.0;
                        ybal += iy;
                        rows.Add(new object[] { "第 " + y + " 年（" + m + " 个月）", P, iy, ybal });
                    }
                }
            }
            return rows;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            var rows = Compute();
            if (rows == null || rows.Count == 0)
            {
                lblMsg.Text = "请输入有效数值：本金 > 0，利率 ≥ 0，存期/转存期数在允许范围内";
                lblModel.Text = ""; lblResult.Text = "";
                lv.Items.Clear();
                return;
            }
            var last = rows[rows.Count - 1];
            double totalInterest = (double)last[3] - double.Parse(txtPrincipal.Text.Trim());
            if (cbTerm.SelectedIndex == 0)
                lblModel.Text = "模式：活期，按日单利（一年按 365 天）";
            else if (chkRollover.Checked)
                lblModel.Text = "模式：整存整取 + 到期自动转存（每期到期本息滚入下期计息，期内单利）";
            else
                lblModel.Text = "模式：整存整取单利（利息不计入本金）";
            lblResult.Text = string.Format("到期本息合计：{0:N2} 元    利息合计：{1:N2} 元", (double)last[3], totalInterest);

            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var row in rows)
            {
                var it = new ListViewItem((string)row[0]);
                it.SubItems.Add(((double)row[1]).ToString("N2"));
                it.SubItems.Add(((double)row[2]).ToString("N2"));
                it.SubItems.Add(((double)row[3]).ToString("N2"));
                lv.Items.Add(it);
            }
            lv.EndUpdate();
        }
    }
}
