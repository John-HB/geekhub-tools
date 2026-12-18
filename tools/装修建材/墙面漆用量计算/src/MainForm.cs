using System;
using System.Drawing;
using System.Windows.Forms;

namespace PaintCalc
{
    public class MainForm : Form
    {
        TextBox txtL, txtW, txtH;
        TextBox txtDoorN, txtDoorW, txtDoorH;
        TextBox txtWinN, txtWinW, txtWinH;
        TextBox txtCov;
        Label lblMsg, lblArea, lblPrimer, lblTop, lblTotal;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "墙面漆用量计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(620, 620);
            MinimumSize = new Size(600, 580);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "房间长(m)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtL = new TextBox { Text = "5", Width = 60 };
            p1.Controls.Add(txtL);
            p1.Controls.Add(new Label { Text = "宽(m)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtW = new TextBox { Text = "4", Width = 60 };
            p1.Controls.Add(txtW);
            p1.Controls.Add(new Label { Text = "高(m)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtH = new TextBox { Text = "2.8", Width = 60 };
            p1.Controls.Add(txtH);
            root.Controls.Add(p1);

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p2.Controls.Add(new Label { Text = "门：数量", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtDoorN = new TextBox { Text = "2", Width = 40 };
            p2.Controls.Add(txtDoorN);
            p2.Controls.Add(new Label { Text = "×宽(m)", AutoSize = true, Margin = new Padding(4, 6, 0, 0) });
            txtDoorW = new TextBox { Text = "0.9", Width = 50 };
            p2.Controls.Add(txtDoorW);
            p2.Controls.Add(new Label { Text = "×高(m)", AutoSize = true, Margin = new Padding(4, 6, 0, 0) });
            txtDoorH = new TextBox { Text = "2.0", Width = 50 };
            p2.Controls.Add(txtDoorH);
            root.Controls.Add(p2);

            var p3 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p3.Controls.Add(new Label { Text = "窗：数量", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtWinN = new TextBox { Text = "1", Width = 40 };
            p3.Controls.Add(txtWinN);
            p3.Controls.Add(new Label { Text = "×宽(m)", AutoSize = true, Margin = new Padding(4, 6, 0, 0) });
            txtWinW = new TextBox { Text = "1.5", Width = 50 };
            p3.Controls.Add(txtWinW);
            p3.Controls.Add(new Label { Text = "×高(m)", AutoSize = true, Margin = new Padding(4, 6, 0, 0) });
            txtWinH = new TextBox { Text = "1.5", Width = 50 };
            p3.Controls.Add(txtWinH);
            root.Controls.Add(p3);

            var p4 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p4.Controls.Add(new Label { Text = "每桶涂布面积(㎡)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtCov = new TextBox { Text = "70", Width = 60 };
            p4.Controls.Add(txtCov);
            p4.Controls.Add(new Label { Text = "（常见 18L 桶 ≈ 70㎡）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(p4);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { Width = 560, Height = 170, Margin = new Padding(0, 8, 0, 0) };
            lblArea = R(0, 14F, Color.DarkSlateBlue);
            lblPrimer = R(38, 12.5F, Color.DarkGreen);
            lblTop = R(72, 12.5F, Color.DarkOrange);
            lblTotal = R(106, 13F, Color.Black);
            pnRes.Controls.AddRange(new Control[] { lblTotal, lblTop, lblPrimer, lblArea });
            root.Controls.Add(pnRes);

            root.Controls.Add(new Label
            {
                Text = "口径：刷漆面积 = 四面墙 2×(长+宽)×高 − 门/窗洞口面积；底漆 1 遍、面漆 2 遍。\r\n涂布面积受基面粗糙度、漆的遮盖力影响；深色覆盖浅色可能需多涂一遍；桶数已向上取整。仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 8, 0, 0)
            });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            foreach (var tb in new[] { txtL, txtW, txtH, txtDoorN, txtDoorW, txtDoorH, txtWinN, txtWinW, txtWinH, txtCov })
                tb.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Label R(int y, float size, Color c)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold), ForeColor = c };
        }

        bool TryGet(TextBox tb, double min, double max, out double v)
        {
            if (!double.TryParse(tb.Text.Trim(), out v) || v < min || v > max) return false;
            return true;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblArea.Text = ""; lblPrimer.Text = ""; lblTop.Text = ""; lblTotal.Text = "";

            double L, W, H, dw, dh, ww, wh, cov;
            int dn, wn;
            if (!TryGet(txtL, 0.5, 30, out L) || !TryGet(txtW, 0.5, 30, out W) || !TryGet(txtH, 0.5, 10, out H))
            { lblMsg.Text = "房间长/宽请输入 0.5-30、高 0.5-10 的数字"; return; }
            if (!int.TryParse(txtDoorN.Text.Trim(), out dn) || dn < 0 || dn > 20) { lblMsg.Text = "门数量请输入 0-20 的整数"; return; }
            if (!TryGet(txtDoorW, 0.3, 5, out dw) || !TryGet(txtDoorH, 0.3, 5, out dh))
            { lblMsg.Text = "门宽/高请输入 0.3-5 的数字"; return; }
            if (!int.TryParse(txtWinN.Text.Trim(), out wn) || wn < 0 || wn > 20) { lblMsg.Text = "窗数量请输入 0-20 的整数"; return; }
            if (!TryGet(txtWinW, 0.3, 10, out ww) || !TryGet(txtWinH, 0.3, 10, out wh))
            { lblMsg.Text = "窗宽/高请输入 0.3-10 的数字"; return; }
            if (!TryGet(txtCov, 20, 200, out cov)) { lblMsg.Text = "每桶涂布面积请输入 20-200 ㎡"; return; }

            double gross = 2 * (L + W) * H;
            double ded = dn * dw * dh + wn * ww * wh;
            double area = gross - ded;
            if (area <= 0) { lblMsg.Text = "门窗扣减面积不小于墙面面积，请检查输入"; return; }

            int primerBuckets = (int)Math.Ceiling(area / cov);           // 底漆 1 遍
            int topBuckets = (int)Math.Ceiling(area * 2 / cov);          // 面漆 2 遍

            lblArea.Text = string.Format("刷漆墙面面积：{0:F1} ㎡（四面墙 {1:F1} − 门窗扣减 {2:F1}）", area, gross, ded);
            lblPrimer.Text = string.Format("底漆（1 遍）：{0} 桶（约 {1:F1} 升）", primerBuckets, area / cov * 18);
            lblTop.Text = string.Format("面漆（2 遍）：{0} 桶（约 {1:F1} 升）", topBuckets, area * 2 / cov * 18);
            lblTotal.Text = string.Format("合计约需 {0} 桶（升数按 18L 桶折算）", primerBuckets + topBuckets);
        }
    }
}
