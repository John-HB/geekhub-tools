using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace FormulaCalc
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "奶粉冲调计算");

        TextBox txtAge, txtWeight, txtRatio;
        Label lblMsg, lblTotal, lblCnt, lblPer, lblMix, lblWarn;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "奶粉冲调计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(600, 560);
            MinimumSize = new Size(580, 520);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "月龄(月)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtAge = new TextBox { Text = "2", Width = 60 };
            p1.Controls.Add(txtAge);
            p1.Controls.Add(new Label { Text = "体重(kg)：", AutoSize = true, Margin = new Padding(12, 6, 0, 0) });
            txtWeight = new TextBox { Text = "5.5", Width = 60 };
            p1.Controls.Add(txtWeight);
            p1.Controls.Add(new Label { Text = "冲调比例(ml水/平勺)：", AutoSize = true, Margin = new Padding(12, 6, 0, 0) });
            txtRatio = new TextBox { Text = "30", Width = 50 };
            p1.Controls.Add(txtRatio);
            p1.Controls.Add(new Label { Text = "（常见 30/45/60，以奶粉罐为准）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(p1);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { Width = 540, Height = 200, Margin = new Padding(0, 8, 0, 0) };
            lblTotal = R(0, 14F, Color.DarkGreen);
            lblCnt = R(36, 10.5F, Color.Black);
            lblPer = R(62, 12F, Color.DarkSlateBlue);
            lblMix = R(94, 12.5F, Color.DarkOrange);
            lblWarn = R(128, 9F, Color.Gray);
            lblWarn.Width = 530; lblWarn.Height = 66;
            pnRes.Controls.AddRange(new Control[] { lblWarn, lblMix, lblPer, lblCnt, lblTotal });
            root.Controls.Add(pnRes);

            root.Controls.Add(new Label
            {
                Text = "计算口径：每日总奶量 ≈ 150 ml/kg（单日上限参考 1000 ml，含母乳/其他奶量时请相应扣减）；\r\n喂奶次数按月龄常见区间取中值；勺数 = 单次奶量 ÷ 比例，向上取整。结果仅供参考，请以奶粉罐说明与医生建议为准。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 8, 0, 0)
            });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtAge.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtWeight.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtRatio.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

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
            lblTotal.Text = ""; lblCnt.Text = ""; lblPer.Text = ""; lblMix.Text = ""; lblWarn.Text = "";

            int age;
            if (!int.TryParse(txtAge.Text.Trim(), out age) || age < 0 || age > 36)
            { lblMsg.Text = "月龄请输入 0-36 的整数"; return; }
            double w;
            if (!double.TryParse(txtWeight.Text.Trim(), out w) || w < 2 || w > 30)
            { lblMsg.Text = "体重请输入 2-30 kg 的数字"; return; }
            double ratio;
            if (!double.TryParse(txtRatio.Text.Trim(), out ratio) || ratio < 15 || ratio > 90)
            { lblMsg.Text = "冲调比例请输入 15-90 ml/勺"; return; }

            double total = 150 * w;
            bool capped = total > 1000;
            if (capped) total = 1000;

            string cntText; int cnt;
            if (age < 3) { cntText = "7-8 次"; cnt = 8; }
            else if (age < 7) { cntText = "5-6 次"; cnt = 6; }
            else if (age < 10) { cntText = "4-5 次"; cnt = 5; }
            else if (age <= 12) { cntText = "3-4 次"; cnt = 4; }
            else { cntText = "2-3 次（随辅食增加逐渐减奶）"; cnt = 3; }

            double per = total / cnt;
            int scoops = (int)Math.Ceiling(per / ratio);
            double water = scoops * ratio;

            lblTotal.Text = string.Format("每日总奶量参考：{0:F0} ml{1}", total, capped ? "（已按 1000ml 上限封顶）" : "");
            lblCnt.Text = "每日次数参考（" + age + " 月龄）：" + cntText;
            lblPer.Text = string.Format("单次奶量参考：{0:F0} ml", per);
            lblMix.Text = string.Format("冲调：先加 {0:F0} ml 温水，再加入平勺奶粉 {1} 勺", water, scoops);
            lblWarn.Text = "提醒：先加水后加粉，水平勺满；水温 40-50℃ 或按罐体说明；现冲现喝、喝不完不要留存；\r\n6 月龄后逐步引入辅食，奶量应扣除母乳等其他来源。结果仅供参考。";
            SaveInputs(age, w, ratio);
        }

        // 记住上次输入
        void SaveInputs(int age, double w, double ratio)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(Path.Combine(DataDir, "settings.txt"),
                    age + "\n" + w.ToString("F1") + "\n" + ratio, Encoding.UTF8);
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
                int age; double w, r;
                if (p.Length > 0 && int.TryParse(p[0], out age) && age >= 0 && age <= 36) txtAge.Text = age.ToString();
                if (p.Length > 1 && double.TryParse(p[1], out w) && w >= 2 && w <= 30) txtWeight.Text = w.ToString("F1");
                if (p.Length > 2 && double.TryParse(p[2], out r) && r >= 15 && r <= 90) txtRatio.Text = r.ToString("F0");
            }
            catch { }
        }
    }
}
