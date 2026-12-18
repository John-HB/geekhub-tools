using System;
using System.Drawing;
using System.Windows.Forms;

namespace BatteryCalc
{
    public class MainForm : Form
    {
        ComboBox cboPreset;
        TextBox txtVolt, txtMah, txtWh;
        Label lblErr, lblResult;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "电池容量换算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 480);
            MinimumSize = new Size(500, 420);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 电压
            var pnV = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 4) };
            pnV.Controls.Add(new Label { Text = "电压预设：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            cboPreset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
            cboPreset.Items.AddRange(new object[] { "3.7 V（锂离子电芯）", "3.85 V（锂聚合物高压）", "7.4 V（2串 2S）", "11.1 V（3串 3S）", "14.8 V（4串 4S）", "22.2 V（6串 6S）", "自定义电压" });
            cboPreset.SelectedIndex = 0;
            pnV.Controls.Add(cboPreset);
            pnV.Controls.Add(new Label { Text = "  V：", AutoSize = true, Margin = new Padding(8, 6, 0, 0) });
            txtVolt = new TextBox { Width = 70, Text = "3.7" };
            pnV.Controls.Add(txtVolt);
            cboPreset.SelectedIndexChanged += (s, e) =>
            {
                double[] v = { 3.7, 3.85, 7.4, 11.1, 14.8, 22.2, 0 };
                int i = cboPreset.SelectedIndex;
                txtVolt.Text = i < 6 ? v[i].ToString("0.00") : "";
                txtVolt.Enabled = i == 6;
                ClearErr();
            };
            root.Controls.Add(pnV);

            // 换算输入
            var pn1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pn1.Controls.Add(new Label { Text = "mAh：", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtMah = new TextBox { Width = 120 };
            pn1.Controls.Add(txtMah);
            pn1.Controls.Add(new Label { Text = "   Wh：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtWh = new TextBox { Width = 120 };
            pn1.Controls.Add(txtWh);
            root.Controls.Add(pn1);

            var pn2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            var btnM = new Button { Text = "mAh → Wh", Width = 110 };
            btnM.Click += (s, e) => Calc(true);
            pn2.Controls.Add(btnM);
            var btnW = new Button { Text = "Wh → mAh", Width = 110, Margin = new Padding(8, 0, 0, 0) };
            btnW.Click += (s, e) => Calc(false);
            pn2.Controls.Add(btnW);
            var lbEx = new LinkLabel { Text = "示例：10000mAh@3.7V", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(10, 6, 0, 0) };
            lbEx.Click += (s, e) =>
            {
                cboPreset.SelectedIndex = 0;
                txtVolt.Text = "3.7";
                txtMah.Text = "10000";
                Calc(true);
            };
            pn2.Controls.Add(lbEx);
            root.Controls.Add(pn2);

            lblErr = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr);

            lblResult = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 4),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold)
            };
            root.Controls.Add(lblResult);

            var lblNote = new Label
            {
                Text = "换算公式：Wh = mAh ÷ 1000 × V（V 为标称电压）。\r\n\r\n串并联组合（以相同单节电池为例）：\r\n  · 串联（S，电压相加）：总电压 = 单节 × 串数，容量 mAh 不变；\r\n    如 2 节 3.7V 2000mAh 串联 → 7.4V 2000mAh，Wh 翻倍。\r\n  · 并联（P，容量相加）：电压不变，总容量 = 单节 × 并数；\r\n    如 2 节 3.7V 2000mAh 并联 → 3.7V 4000mAh，Wh 翻倍。\r\n  · 先并后串（如 3S2P）：6 节 → 11.1V 4000mAh。\r\n结果仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 0)
            };
            root.Controls.Add(lblNote);

            txtMah.TextChanged += (s, e) => ClearErr();
            txtWh.TextChanged += (s, e) => ClearErr();
            txtVolt.TextChanged += (s, e) => ClearErr();
        }

        void ClearErr()
        {
            lblErr.Visible = false;
            lblResult.Text = "";
        }

        void ShowErr(string msg)
        {
            lblErr.Text = msg;
            lblErr.Visible = true;
            lblResult.Text = "";
        }

        // toWh=true 由 mAh 算 Wh，否则反向
        void Calc(bool toWh)
        {
            double v;
            if (!double.TryParse(txtVolt.Text.Trim(), out v) || v <= 0)
            {
                ShowErr("请输入有效的电压（大于 0 的数字）"); return;
            }
            if (toWh)
            {
                double mah;
                if (!double.TryParse(txtMah.Text.Trim(), out mah) || mah <= 0)
                {
                    ShowErr("mAh 请输入大于 0 的数字"); return;
                }
                double wh = mah / 1000.0 * v;
                lblResult.Text = string.Format("{0:0.#} mAh × {1:0.##} V ≈ {2:0.###} Wh", mah, v, wh);
            }
            else
            {
                double wh;
                if (!double.TryParse(txtWh.Text.Trim(), out wh) || wh <= 0)
                {
                    ShowErr("Wh 请输入大于 0 的数字"); return;
                }
                double mah = wh / v * 1000.0;
                lblResult.Text = string.Format("{0:0.###} Wh ÷ {1:0.##} V ≈ {2:0.#} mAh", wh, v, mah);
            }
            lblErr.Visible = false;
        }
    }
}
