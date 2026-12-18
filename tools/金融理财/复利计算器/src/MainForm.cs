using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace CompoundCalc
{
    public class MainForm : Form
    {
        TextBox txtPrincipal, txtRate, txtYears, txtContrib;
        ComboBox cbFreq;
        CheckBox chkMonthlyComp;
        Label lblMsg, lblTotal, lblPrincipalSum, lblProfit;
        ListView lv;
        List<double[]> rows; // 每年: 本金/收益/合计

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "复利计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(700, 600);
            MinimumSize = new Size(640, 520);
            StartPosition = FormStartPosition.CenterScreen;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 170, Padding = new Padding(10), WrapContents = true };
            top.Controls.Add(MakeRow("本金(元)", out txtPrincipal, "10000"));
            top.Controls.Add(MakeRow("年利率(%)", out txtRate, "5"));
            top.Controls.Add(MakeRow("年限(年)", out txtYears, "10"));
            top.Controls.Add(MakeRow("每年定投(元)", out txtContrib, "0"));
            top.Controls.Add(MakeCombo());

            var pnOpt = new Panel { Width = 620, Height = 30, Margin = new Padding(0, 2, 0, 2) };
            chkMonthlyComp = new CheckBox { Text = "月复利（不勾选为按年复利）", AutoSize = true, Location = new Point(0, 5), Checked = false };
            chkMonthlyComp.CheckedChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            pnOpt.Controls.Add(chkMonthlyComp);
            top.Controls.Add(pnOpt);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Text = "", Margin = new Padding(4, 6, 0, 0) };
            top.Controls.Add(lblMsg);

            var pnRes = new Panel { Dock = DockStyle.Top, Height = 96, Padding = new Padding(10, 0, 10, 0) };
            lblTotal = new Label { Dock = DockStyle.Top, Height = 26, AutoSize = false, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Color.DarkGreen };
            lblPrincipalSum = new Label { Dock = DockStyle.Top, Height = 22, AutoSize = false };
            lblProfit = new Label { Dock = DockStyle.Top, Height = 22, AutoSize = false };
            pnRes.Controls.Add(lblProfit); pnRes.Controls.Add(lblPrincipalSum); pnRes.Controls.Add(lblTotal);

            var btnExport = new Button { Text = "导出 CSV", Dock = DockStyle.Top, Height = 30 };
            btnExport.Click += BtnExport_Click;

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = true };
            lv.Columns.Add("年份", 80);
            lv.Columns.Add("累计本金(元)", 160);
            lv.Columns.Add("累计收益(元)", 160);
            lv.Columns.Add("本息合计(元)", 180);

            Controls.Add(lv);
            Controls.Add(btnExport);
            Controls.Add(pnRes);
            Controls.Add(top);

            tmr = new Timer { Interval = 250 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            foreach (var t in new[] { txtPrincipal, txtRate, txtYears, txtContrib })
                t.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbFreq.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Timer tmr;

        Control MakeRow(string cap, out TextBox box, string def)
        {
            box = new TextBox { Text = def, Width = 150 };
            var p = new Panel { Width = 620, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            var l = new Label { Text = cap, AutoSize = true, Location = new Point(0, 8) };
            box.Location = new Point(150, 5);
            p.Controls.Add(l); p.Controls.Add(box);
            return p;
        }

        Control MakeCombo()
        {
            cbFreq = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            cbFreq.Items.AddRange(new object[] { "定投频率：每年一次", "定投频率：每月一次" });
            cbFreq.SelectedIndex = 0;
            var p = new Panel { Width = 620, Height = 34, Margin = new Padding(0, 2, 0, 2) };
            var l = new Label { Text = "定投频率", AutoSize = true, Location = new Point(0, 8) };
            cbFreq.Location = new Point(150, 5);
            p.Controls.Add(l); p.Controls.Add(cbFreq);
            return p;
        }

        bool Compute()
        {
            if (!double.TryParse(txtPrincipal.Text.Trim(), out double principal) || principal < 0) return false;
            if (!double.TryParse(txtRate.Text.Trim(), out double rate) || rate < 0) return false;
            if (!int.TryParse(txtYears.Text.Trim(), out int years) || years <= 0 || years > 100) return false;
            if (!double.TryParse(txtContrib.Text.Trim(), out double contrib) || contrib < 0) return false;

            rows = new List<double[]>();
            double bal = principal, invested = principal;
            bool monthlyContrib = cbFreq.SelectedIndex == 1;
            double contribPer = monthlyContrib ? contrib / 12.0 : 0; // 年定投折算到每月等额，年内不计息，年末一次性结算
            double rm = rate / 100.0;

            for (int y = 1; y <= years; y++)
            {
                for (int m = 1; m <= 12; m++)
                {
                    if (monthlyContrib) bal += contribPer;
                    if (chkMonthlyComp.Checked) bal *= (1 + rm / 12.0);
                }
                if (!monthlyContrib) bal += contrib;           // 年定投在年末投入
                if (!chkMonthlyComp.Checked) bal *= (1 + rm);  // 年复利按年末计息
                invested = principal + contrib * (monthlyContrib ? 12.0 : 1.0) * y;
                rows.Add(new[] { invested, bal - invested, bal });
            }
            return true;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            if (!Compute())
            {
                lblMsg.Text = "请输入有效数值：本金/定投/利率 ≥ 0，年限 1-100";
                lblTotal.Text = ""; lblPrincipalSum.Text = ""; lblProfit.Text = "";
                lv.Items.Clear(); rows = null;
                return;
            }
            var last = rows[rows.Count - 1];
            lblTotal.Text = string.Format("期末本息合计：{0:N2} 元", last[2]);
            lblPrincipalSum.Text = string.Format("累计本金：{0:N2} 元", last[0]);
            lblProfit.Text = string.Format("累计收益：{0:N2} 元", last[1]);

            lv.BeginUpdate();
            lv.Items.Clear();
            for (int i = 0; i < rows.Count; i++)
            {
                var row = new ListViewItem((i + 1).ToString());
                row.SubItems.Add(rows[i][0].ToString("N2"));
                row.SubItems.Add(rows[i][1].ToString("N2"));
                row.SubItems.Add(rows[i][2].ToString("N2"));
                lv.Items.Add(row);
            }
            lv.EndUpdate();
        }

        void BtnExport_Click(object sender, EventArgs e)
        {
            try
            {
                if (rows == null || rows.Count == 0) { MessageBox.Show("请先输入有效参数再导出。", "提示"); return; }
                using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "复利明细_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv" })
                {
                    if (dlg.ShowDialog() != DialogResult.OK) return;
                    var sb = new StringBuilder();
                    sb.AppendLine("年份,累计本金(元),累计收益(元),本息合计(元)");
                    for (int i = 0; i < rows.Count; i++)
                        sb.AppendLine(string.Format("{0},{1},{2},{3}", i + 1,
                            rows[i][0].ToString("N2"), rows[i][1].ToString("N2"), rows[i][2].ToString("N2")));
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
