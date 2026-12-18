using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LoanCalc
{
    // 单期还款计划
    public class ScheduleItem
    {
        public int Period;      // 期数
        public double Payment;  // 月供
        public double Principal;// 本金
        public double Interest; // 利息
        public double Remain;   // 剩余本金
    }

    public class MainForm : Form
    {
        TextBox txtAmount, txtRate, txtMonths;
        RadioButton rbBenxi, rbBenjin;
        Label lblMsg, lblPay, lblInterest, lblTotal, lblMode;
        ListView lv;
        Button btnExport;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "贷款计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(760, 640);
            MinimumSize = new Size(700, 560);
            StartPosition = FormStartPosition.CenterScreen;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 160, Padding = new Padding(10), WrapContents = true };

            top.Controls.Add(MakeRow("贷款总额(万元)", out txtAmount, "100"));
            top.Controls.Add(MakeRow("年利率(%)", out txtRate, "3.6"));
            top.Controls.Add(MakeRow("期限(月)", out txtMonths, "360"));

            var gp = new GroupBox { Text = "还款方式", Width = 620, Height = 60, Margin = new Padding(0, 4, 0, 0) };
            rbBenxi = new RadioButton { Text = "等额本息（月供固定）", Checked = true, Location = new Point(12, 24), AutoSize = true };
            rbBenjin = new RadioButton { Text = "等额本金（逐月递减）", Location = new Point(240, 24), AutoSize = true };
            rbBenxi.CheckedChanged += (s, e) => Recalc();
            gp.Controls.Add(rbBenxi); gp.Controls.Add(rbBenjin);
            top.Controls.Add(gp);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Text = "", Margin = new Padding(4, 6, 0, 0) };
            top.Controls.Add(lblMsg);

            // 结果区
            var pnRes = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(10, 0, 10, 0) };
            lblMode = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 20, ForeColor = Color.DarkSlateBlue, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            lblPay = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 22, Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold) };
            lblInterest = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 22 };
            lblTotal = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 22 };
            pnRes.Controls.Add(lblTotal); pnRes.Controls.Add(lblInterest);
            pnRes.Controls.Add(lblPay); pnRes.Controls.Add(lblMode);

            btnExport = new Button { Text = "导出 CSV", Dock = DockStyle.Top, Height = 30, Width = 200 };
            btnExport.Click += BtnExport_Click;

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = true };
            lv.Columns.Add("期数", 60);
            lv.Columns.Add("月供(元)", 110);
            lv.Columns.Add("本金(元)", 110);
            lv.Columns.Add("利息(元)", 110);
            lv.Columns.Add("剩余本金(元)", 140);

            Controls.Add(lv);
            Controls.Add(btnExport);
            Controls.Add(pnRes);
            Controls.Add(top);
            // Dock 顺序：top → pnRes → btnExport → lv

            // 输入即时重算（防抖 200ms）
            tmr = new Timer { Interval = 200 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtAmount.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtRate.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtMonths.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Control MakeRow(string cap, out TextBox box, string def)
        {
            box = new TextBox { Text = def, Width = 140 };
            var p = new Panel { Width = 600, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            var l = new Label { Text = cap, AutoSize = true, Location = new Point(0, 8) };
            box.Location = new Point(140, 5);
            p.Controls.Add(l); p.Controls.Add(box);
            return p;
        }

        List<ScheduleItem> BuildSchedule()
        {
            var list = new List<ScheduleItem>();
            if (!double.TryParse(txtAmount.Text.Trim(), out double wan) || wan <= 0) return null;
            if (!double.TryParse(txtRate.Text.Trim(), out double rate) || rate < 0) return null;
            if (!int.TryParse(txtMonths.Text.Trim(), out int n) || n <= 0 || n > 1200) return null;

            double P = wan * 10000;
            double r = rate / 100.0 / 12; // 月利率
            if (rbBenxi.Checked)
            {
                if (r == 0)
                {
                    double m = P / n;
                    for (int i = 1; i <= n; i++)
                        list.Add(new ScheduleItem { Period = i, Payment = m, Principal = m, Interest = 0, Remain = P - m * i });
                }
                else
                {
                    double pow = Math.Pow(1 + r, n);
                    double m = P * r * pow / (pow - 1);
                    double remain = P;
                    for (int i = 1; i <= n; i++)
                    {
                        double interest = remain * r;
                        double principal = m - interest;
                        remain -= principal;
                        if (i == n) { principal += remain; m += remain; remain = 0; } // 末期消除尾差
                        list.Add(new ScheduleItem { Period = i, Payment = m, Principal = principal, Interest = interest, Remain = Math.Max(0, remain) });
                    }
                }
            }
            else
            {
                double baseP = P / n;
                double remain = P;
                for (int i = 1; i <= n; i++)
                {
                    double interest = remain * r;
                    double pay = baseP + interest;
                    remain -= baseP;
                    list.Add(new ScheduleItem { Period = i, Payment = pay, Principal = baseP, Interest = interest, Remain = Math.Max(0, remain) });
                }
            }
            return list;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            var list = BuildSchedule();
            if (list == null || list.Count == 0)
            {
                lblMsg.Text = "请输入有效的正数：贷款总额、年利率(≥0)、期限(1-1200月)";
                lblMode.Text = ""; lblPay.Text = ""; lblInterest.Text = ""; lblTotal.Text = "";
                lv.Items.Clear();
                return;
            }
            double totalPay = 0, totalInterest = 0;
            foreach (var it in list) { totalPay += it.Payment; totalInterest += it.Interest; }
            double P = double.Parse(txtAmount.Text.Trim()) * 10000;

            if (rbBenxi.Checked)
            {
                lblMode.Text = "方式：等额本息";
                lblPay.Text = string.Format("每月月供：{0:N2} 元（固定）", list[0].Payment);
            }
            else
            {
                double dec = list.Count >= 2 ? list[0].Principal - list[1].Principal : 0;
                lblMode.Text = "方式：等额本金";
                lblPay.Text = string.Format("首月月供：{0:N2} 元，此后每月递减 {1:N2} 元", list[0].Payment, dec);
            }
            lblInterest.Text = string.Format("利息总额：{0:N2} 元", totalInterest);
            lblTotal.Text = string.Format("还款总额：{0:N2} 元（本金 {1:N0} 元 + 利息 {2:N2} 元）", totalPay, P, totalInterest);

            lv.BeginUpdate();
            lv.Items.Clear();
            // 条数过多时仅保留全部数据用于导出，界面最多显示 1200 行仍可接受
            foreach (var it in list)
            {
                var row = new ListViewItem(it.Period.ToString());
                row.SubItems.Add(it.Payment.ToString("N2"));
                row.SubItems.Add(it.Principal.ToString("N2"));
                row.SubItems.Add(it.Interest.ToString("N2"));
                row.SubItems.Add(it.Remain.ToString("N2"));
                lv.Items.Add(row);
            }
            lv.EndUpdate();
        }

        void BtnExport_Click(object sender, EventArgs e)
        {
            try
            {
                var list = BuildSchedule();
                if (list == null || list.Count == 0) { MessageBox.Show("请先输入有效参数再导出。", "提示"); return; }
                using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "还款计划表_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv" })
                {
                    if (dlg.ShowDialog() != DialogResult.OK) return;
                    var sb = new StringBuilder();
                    sb.AppendLine("期数,月供(元),本金(元),利息(元),剩余本金(元)");
                    foreach (var it in list)
                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4}",
                            it.Period, it.Payment.ToString("N2"), it.Principal.ToString("N2"), it.Interest.ToString("N2"), it.Remain.ToString("N2")));
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("已导出到：\n" + dlg.FileName, "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
