using System;
using System.Drawing;
using System.Windows.Forms;

namespace TileCalc
{
    public class MainForm : Form
    {
        TextBox txtL, txtW;
        ComboBox cbPreset;
        TextBox txtTW, txtTH, txtLoss, txtBox;
        Label lblMsg, lblArea, lblTile, lblCnt, lblBox;
        Timer tmr;
        bool syncing;

        // 预设规格（mm）与常见每箱片数
        static readonly int[][] Presets =
        {
            new[]{300, 300, 11},
            new[]{600, 600, 4},
            new[]{800, 800, 3},
            new[]{750, 1500, 2},
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "瓷砖用量计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(620, 600);
            MinimumSize = new Size(600, 560);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "地面长(m)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtL = new TextBox { Text = "5", Width = 60 };
            p1.Controls.Add(txtL);
            p1.Controls.Add(new Label { Text = "宽(m)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtW = new TextBox { Text = "4", Width = 60 };
            p1.Controls.Add(txtW);
            root.Controls.Add(p1);

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p2.Controls.Add(new Label { Text = "砖规格：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            cbPreset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
            cbPreset.Items.AddRange(new object[] { "300×300", "600×600", "800×800", "750×1500", "自定义" });
            cbPreset.SelectedIndex = 1;
            p2.Controls.Add(cbPreset);
            root.Controls.Add(p2);

            var p3 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p3.Controls.Add(new Label { Text = "规格(mm)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtTW = new TextBox { Text = "600", Width = 60 };
            p3.Controls.Add(txtTW);
            p3.Controls.Add(new Label { Text = "×", AutoSize = true, Margin = new Padding(4, 6, 0, 0) });
            txtTH = new TextBox { Text = "600", Width = 60 };
            p3.Controls.Add(txtTH);
            p3.Controls.Add(new Label { Text = "损耗(%)：", AutoSize = true, Margin = new Padding(14, 6, 0, 0) });
            txtLoss = new TextBox { Text = "10", Width = 50 };
            p3.Controls.Add(txtLoss);
            p3.Controls.Add(new Label { Text = "每箱片数：", AutoSize = true, Margin = new Padding(14, 6, 0, 0) });
            txtBox = new TextBox { Text = "4", Width = 50 };
            p3.Controls.Add(txtBox);
            root.Controls.Add(p3);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { Width = 560, Height = 175, Margin = new Padding(0, 8, 0, 0) };
            lblArea = R(0, 12.5F, Color.DarkSlateBlue);
            lblTile = R(32, 10F, Color.Black);
            lblCnt = R(58, 13F, Color.DarkGreen);
            lblBox = R(96, 14F, Color.DarkOrange);
            pnRes.Controls.AddRange(new Control[] { lblBox, lblCnt, lblTile, lblArea });
            root.Controls.Add(pnRes);

            root.Controls.Add(new Label
            {
                Text = "口径：片数 = 铺贴面积 ×（1+损耗%）÷ 每片面积，向上取整；箱数再按每箱片数向上取整。\r\n常规铺贴损耗 5-10%，斜铺/异形空间建议 15% 以上；腰线、波打线另计。仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 8, 0, 0)
            });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            foreach (var tb in new[] { txtL, txtW, txtTW, txtTH, txtLoss, txtBox })
                tb.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbPreset.SelectedIndexChanged += (s, e) => SyncPreset();

            SyncPreset();
            Recalc();
        }

        Label R(int y, float size, Color c)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold), ForeColor = c };
        }

        void SyncPreset()
        {
            syncing = true;
            int i = cbPreset.SelectedIndex;
            if (i >= 0 && i < Presets.Length)
            {
                txtTW.Text = Presets[i][0].ToString();
                txtTH.Text = Presets[i][1].ToString();
                txtBox.Text = Presets[i][2].ToString();
            }
            syncing = false;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblArea.Text = ""; lblTile.Text = ""; lblCnt.Text = ""; lblBox.Text = "";

            double L, W;
            if (!double.TryParse(txtL.Text.Trim(), out L) || L < 0.5 || L > 100) { lblMsg.Text = "地面长请输入 0.5-100 的数字"; return; }
            if (!double.TryParse(txtW.Text.Trim(), out W) || W < 0.5 || W > 100) { lblMsg.Text = "地面宽请输入 0.5-100 的数字"; return; }
            if (syncing) return;
            double tw, th;
            if (!double.TryParse(txtTW.Text.Trim(), out tw) || tw < 50 || tw > 3000) { lblMsg.Text = "砖规格宽请输入 50-3000 mm"; return; }
            if (!double.TryParse(txtTH.Text.Trim(), out th) || th < 50 || th > 3000) { lblMsg.Text = "砖规格长请输入 50-3000 mm"; return; }
            double loss;
            if (!double.TryParse(txtLoss.Text.Trim(), out loss) || loss < 0 || loss > 50) { lblMsg.Text = "损耗请输入 0-50 的百分比"; return; }
            int perBox;
            if (!int.TryParse(txtBox.Text.Trim(), out perBox) || perBox < 1 || perBox > 100) { lblMsg.Text = "每箱片数请输入 1-100 的整数"; return; }

            double area = L * W;
            double tileArea = tw / 1000.0 * (th / 1000.0);
            if (tileArea <= 0) { lblMsg.Text = "砖规格无效"; return; }
            double theo = area / tileArea;
            int cnt = (int)Math.Ceiling(theo * (1 + loss / 100.0));
            int boxes = (int)Math.Ceiling(cnt / (double)perBox);

            lblArea.Text = string.Format("铺贴面积：{0:F2} ㎡｜每片面积：{1:F3} ㎡", area, tileArea);
            lblTile.Text = string.Format("理论片数（不含损耗）：{0:F0} 片｜损耗 {1:F0}% 后：{2} 片", theo, loss, cnt);
            lblCnt.Text = string.Format("建议购买：{0} 片", cnt);
            lblBox.Text = string.Format("按 {0} 片/箱 → {1} 箱（约 {2} 片）", perBox, boxes, boxes * perBox);
        }
    }
}
