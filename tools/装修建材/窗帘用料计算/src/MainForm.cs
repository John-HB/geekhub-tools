using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace CurtainCalc
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "窗帘用料计算");

        TextBox txtWinW, txtWinH, txtCount;
        ComboBox cbFold, cbWidth;
        Label lblMsg, lblFold, lblResult, lblRail;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "窗帘用料计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(600, 620);
            MinimumSize = new Size(580, 580);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "窗宽(m)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtWinW = new TextBox { Text = "2.0", Width = 60 };
            p1.Controls.Add(txtWinW);
            p1.Controls.Add(new Label { Text = "窗高(m)：", AutoSize = true, Margin = new Padding(12, 6, 0, 0) });
            txtWinH = new TextBox { Text = "2.4", Width = 60 };
            p1.Controls.Add(txtWinH);
            p1.Controls.Add(new Label { Text = "（1.5m 幅宽需按窗高买布）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(p1);

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p2.Controls.Add(new Label { Text = "褶皱倍数：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            cbFold = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
            cbFold.Items.AddRange(new object[] { "1.8", "2.0", "2.5" });
            cbFold.SelectedIndex = 1;
            p2.Controls.Add(cbFold);
            p2.Controls.Add(new Label { Text = "布幅宽：", AutoSize = true, Margin = new Padding(14, 6, 0, 0) });
            cbWidth = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
            cbWidth.Items.AddRange(new object[] { "2.8m 幅（定高买宽，常见大布）", "1.5m 幅（定宽买高）" });
            cbWidth.SelectedIndex = 0;
            p2.Controls.Add(cbWidth);
            root.Controls.Add(p2);

            var p3 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p3.Controls.Add(new Label { Text = "窗帘数量(扇)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtCount = new TextBox { Text = "1", Width = 50 };
            p3.Controls.Add(txtCount);
            p3.Controls.Add(new Label { Text = "（同规格多扇时按数量合计）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(p3);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { Width = 540, Height = 185, Margin = new Padding(0, 8, 0, 0) };
            lblFold = R(0, 11F, Color.Black);
            lblResult = R(30, 14F, Color.DarkGreen);
            lblRail = R(72, 14F, Color.DarkSlateBlue);
            var lblNote = new Label
            {
                Text = "口径：2.8m 幅宽沿高度方向使用，用料米数 = 窗宽×褶皱倍数；\r\n1.5m 幅宽需横向拼接，幅数 = 总褶宽÷1.5 向上取整，用料 = 幅数×窗高。\r\n建议用料另加 0.2-0.3m 余量备边；轨道长度 = 窗宽 + 15cm（两端各留约 7.5cm）。",
                Location = new Point(0, 112), AutoSize = false, Width = 520, Height = 70, ForeColor = Color.Gray
            };
            pnRes.Controls.AddRange(new Control[] { lblNote, lblRail, lblResult, lblFold });
            root.Controls.Add(pnRes);

            root.Controls.Add(new Label { Text = "落地帘建议窗高按地面到帘轨量取；罗马帘、百叶帘算法不同；接幅处对花会额外损耗。\r\n结果仅供参考，请以商家量尺为准。", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0) });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtWinW.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtWinH.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbFold.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbWidth.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtCount.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            LoadInputs();
            Recalc();
        }

        Label R(int y, float size, Color c)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold), ForeColor = c };
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblFold.Text = ""; lblResult.Text = ""; lblRail.Text = "";

            double ww, wh;
            if (!double.TryParse(txtWinW.Text.Trim(), out ww) || ww < 0.3 || ww > 10) { lblMsg.Text = "窗宽请输入 0.3-10 的数字"; return; }
            if (!double.TryParse(txtWinH.Text.Trim(), out wh) || wh < 0.5 || wh > 5) { lblMsg.Text = "窗高请输入 0.5-5 的数字"; return; }
            int count;
            if (!int.TryParse(txtCount.Text.Trim(), out count) || count < 1 || count > 50) { lblMsg.Text = "窗帘数量请输入 1-50 的整数"; return; }

            double fold = double.Parse(cbFold.Text);
            double totalFoldW = ww * fold;

            lblFold.Text = string.Format("建议布料总褶宽：{0:F2} m（窗宽 {1:F2} × {2:F1} 倍褶）", totalFoldW, ww, fold);
            lblRail.Text = string.Format("轨道长度：{0:F2} m（窗宽 + 0.15m）{1}", ww + 0.15, count > 1 ? string.Format("｜{0} 扇合计 {1:F2} m", count, (ww + 0.15) * count) : "");

            if (cbWidth.SelectedIndex == 0)
            {
                double meters = totalFoldW;
                lblResult.Text = string.Format("2.8m 幅：1 幅/扇，用料 {0:F2} m/扇{1}", meters,
                    count > 1 ? string.Format("｜{0} 扇合计 {1:F2} m", count, meters * count) : "");
            }
            else
            {
                int panels = (int)Math.Ceiling(totalFoldW / 1.5);
                double meters = panels * wh;
                lblResult.Text = string.Format("1.5m 幅：{0} 幅/扇拼接，用料 {1:F2} m/扇{2}", panels, meters,
                    count > 1 ? string.Format("｜{0} 扇合计 {1:F2} m", count, meters * count) : "");
            }
            SaveInputs(ww, wh, cbFold.SelectedIndex, cbWidth.SelectedIndex, count);
        }

        // 记住上次输入
        void SaveInputs(double w, double h, int fold, int width, int count)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(Path.Combine(DataDir, "settings.txt"),
                    w.ToString("F2") + "\n" + h.ToString("F2") + "\n" + fold + "\n" + width + "\n" + count, Encoding.UTF8);
            }
            catch { }
        }

        void LoadInputs()
        {
            try
            {
                string f = Path.Combine(DataDir, "settings.txt");
                if (!File.Exists(f)) return;
                var p = File.ReadAllLines(f, Encoding.UTF8);
                double w, h; int fold, width, count;
                if (p.Length > 0 && double.TryParse(p[0], out w) && w >= 0.3 && w <= 10) txtWinW.Text = w.ToString("F2");
                if (p.Length > 1 && double.TryParse(p[1], out h) && h >= 0.5 && h <= 5) txtWinH.Text = h.ToString("F2");
                if (p.Length > 2 && int.TryParse(p[2], out fold) && fold >= 0 && fold <= 2) cbFold.SelectedIndex = fold;
                if (p.Length > 3 && int.TryParse(p[3], out width) && width >= 0 && width <= 1) cbWidth.SelectedIndex = width;
                if (p.Length > 4 && int.TryParse(p[4], out count) && count >= 1 && count <= 50) txtCount.Text = count.ToString();
            }
            catch { }
        }
    }
}
