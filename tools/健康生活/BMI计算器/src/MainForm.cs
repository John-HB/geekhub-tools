using System;
using System.Drawing;
using System.Windows.Forms;

namespace BmiCalc
{
    public class MainForm : Form
    {
        TextBox txtHeight, txtWeight, txtAge;
        RadioButton rbMale, rbFemale;
        ComboBox cbActivity;
        Label lblMsg, lblBmi, lblClass, lblIdeal, lblBmr, lblTdee, lblAdvice;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "BMI计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 620);
            MinimumSize = new Size(520, 580);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };
            root.Controls.Add(Row("身高(cm)：", out txtHeight, "170"));
            root.Controls.Add(Row("体重(kg)：", out txtWeight, "65"));

            var pnSex = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pnSex.Controls.Add(new Label { Text = "性别：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            rbMale = new RadioButton { Text = "男", Checked = true, AutoSize = true };
            rbFemale = new RadioButton { Text = "女", AutoSize = true };
            rbMale.CheckedChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            pnSex.Controls.Add(rbMale);
            pnSex.Controls.Add(rbFemale);
            pnSex.Controls.Add(new Label { Text = "年龄：", AutoSize = true, Margin = new Padding(16, 6, 0, 0) });
            txtAge = new TextBox { Text = "30", Width = 70 };
            txtAge.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            pnSex.Controls.Add(txtAge);
            pnSex.Controls.Add(new Label { Text = "（BMR 计算用）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(pnSex);

            var pnAct = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pnAct.Controls.Add(new Label { Text = "活动水平：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            cbActivity = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
            cbActivity.Items.AddRange(new object[] { "久坐（几乎不动）×1.2", "轻度（每周运动1-3次）×1.375", "中度（每周运动3-5次）×1.55", "高度（每周运动6-7次）×1.725" });
            cbActivity.SelectedIndex = 0;
            cbActivity.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            pnAct.Controls.Add(cbActivity);
            root.Controls.Add(pnAct);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { Width = 500, Height = 250, Margin = new Padding(0, 10, 0, 0) };
            lblBmi = R(0, 14F, Color.DarkGreen);
            lblClass = R(36, 11F, Color.DarkSlateBlue);
            lblIdeal = R(64, 9.5F, Color.Black);
            lblBmr = R(92, 9.5F, Color.Black);
            lblTdee = R(116, 9.5F, Color.Black);
            lblAdvice = R(140, 9.5F, Color.Black);
            lblAdvice.Height = 100;
            pnRes.Controls.AddRange(new Control[] { lblAdvice, lblTdee, lblBmr, lblIdeal, lblClass, lblBmi });
            root.Controls.Add(pnRes);

            var lblStd = new Label
            {
                Text = "中国标准：偏瘦 <18.5 | 正常 18.5~23.9 | 超重 24~27.9 | 肥胖 ≥28\r\nBMR：Mifflin-St Jeor 公式；结果仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 8, 0, 0)
            };
            root.Controls.Add(lblStd);

            Controls.Add(root);

            tmr = new Timer { Interval = 250 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtHeight.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtWeight.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Label R(int y, float size, Color c)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold), ForeColor = c };
        }

        Control Row(string cap, out TextBox box, string def)
        {
            var p = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p.Controls.Add(new Label { Text = cap, AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            box = new TextBox { Text = def, Width = 110 };
            box.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            p.Controls.Add(box);
            return p;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblBmi.Text = ""; lblClass.Text = ""; lblIdeal.Text = ""; lblBmr.Text = ""; lblTdee.Text = ""; lblAdvice.Text = "";

            if (!double.TryParse(txtHeight.Text.Trim(), out double h) || h < 40 || h > 250)
            { lblMsg.Text = "请输入有效身高（40-250 cm）"; return; }
            if (!double.TryParse(txtWeight.Text.Trim(), out double w) || w < 10 || w > 400)
            { lblMsg.Text = "请输入有效体重（10-400 kg）"; return; }

            double hm = h / 100.0;
            double bmi = w / (hm * hm);
            lblBmi.Text = string.Format("BMI = {0:F1}", bmi);

            string cls; Color c;
            if (bmi < 18.5) { cls = "偏瘦"; c = Color.DodgerBlue; }
            else if (bmi < 24) { cls = "正常"; c = Color.Green; }
            else if (bmi < 28) { cls = "超重"; c = Color.OrangeRed; }
            else { cls = "肥胖"; c = Color.Red; }
            lblClass.Text = "分类（中国标准）：" + cls;
            lblClass.ForeColor = c;

            double lo = 18.5 * hm * hm, hi = 23.9 * hm * hm;
            lblIdeal.Text = string.Format("理想体重范围：{0:F1} ~ {1:F1} kg", lo, hi);

            // BMR（Mifflin-St Jeor）
            if (!int.TryParse(txtAge.Text.Trim(), out int age) || age < 10 || age > 120)
            { lblBmr.Text = "年龄无效（10-120），无法计算 BMR"; }
            else
            {
                double bmr = 10 * w + 6.25 * h - 5 * age + (rbMale.Checked ? 5 : -161);
                double[] factor = { 1.2, 1.375, 1.55, 1.725 };
                double tdee = bmr * factor[cbActivity.SelectedIndex];
                lblBmr.Text = string.Format("基础代谢 BMR：{0:F0} kcal/天", bmr);
                lblTdee.Text = string.Format("每日总消耗 TDEE：{0:F0} kcal/天", tdee);
                lblAdvice.Text = string.Format(
                    "建议热量（每天）：\r\n  维持体重：{0:F0} kcal\r\n  减脂：{1:F0} ~ {2:F0} kcal（缺口 300-500）\r\n  增肌：{3:F0} ~ {4:F0} kcal（盈余 300-500）",
                    tdee, tdee - 500, tdee - 300, tdee + 300, tdee + 500);
            }
        }
    }
}
