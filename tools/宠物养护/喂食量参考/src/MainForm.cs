using System;
using System.Drawing;
using System.Windows.Forms;

namespace FeedRef
{
    public class MainForm : Form
    {
        ComboBox cbKind, cbStage, cbAct;
        CheckBox chkNeut;
        TextBox txtWeight;
        Label lblMsg, lblRer, lblFactor, lblDer, lblFood;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "喂食量参考";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(620, 560);
            MinimumSize = new Size(600, 520);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "种类：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            cbKind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
            cbKind.Items.AddRange(new object[] { "猫", "狗" });
            cbKind.SelectedIndex = 0;
            p1.Controls.Add(cbKind);
            p1.Controls.Add(new Label { Text = "体重(kg)：", AutoSize = true, Margin = new Padding(12, 6, 0, 0) });
            txtWeight = new TextBox { Text = "4", Width = 70 };
            p1.Controls.Add(txtWeight);
            root.Controls.Add(p1);

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p2.Controls.Add(new Label { Text = "阶段：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            cbStage = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
            cbStage.Items.AddRange(new object[] { "幼年（≤12 月）", "成年", "老年（犬≥7 岁 / 猫≥10 岁）", "减重期" });
            cbStage.SelectedIndex = 1;
            p2.Controls.Add(cbStage);
            chkNeut = new CheckBox { Text = "已绝育", AutoSize = true, Margin = new Padding(10, 7, 0, 0), Checked = true };
            p2.Controls.Add(chkNeut);
            root.Controls.Add(p2);

            var p3 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p3.Controls.Add(new Label { Text = "活动量：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            cbAct = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
            cbAct.Items.AddRange(new object[] { "低（宅家少动）", "中（正常玩耍）", "高（经常户外/运动）" });
            cbAct.SelectedIndex = 1;
            p3.Controls.Add(cbAct);
            root.Controls.Add(p3);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { Width = 560, Height = 190, Margin = new Padding(0, 8, 0, 0) };
            lblRer = R(0, 12.5F, Color.DarkSlateBlue);
            lblFactor = R(32, 10F, Color.Black);
            lblDer = R(58, 14F, Color.DarkGreen);
            lblFood = R(94, 14F, Color.DarkOrange);
            var lblNote = new Label
            {
                Text = "口径：RER = 70 × 体重^0.75；系数参考 WSAVA 常用区间（幼年/减重期不叠加活动量系数）；\r\n干粮按约 3.5 kcal/g 粗估。不同主粮能量密度 3.2-4.0 kcal/g 不等，请以包装建议为主。",
                Location = new Point(0, 130), AutoSize = false, Width = 550, Height = 60, ForeColor = Color.Gray
            };
            pnRes.Controls.AddRange(new Control[] { lblNote, lblFood, lblDer, lblFactor, lblRer });
            root.Controls.Add(pnRes);

            root.Controls.Add(new Label { Text = "湿粮/鲜食热量密度差异大，请按其标注 kcal 换算；喂食请分餐并留有清水。\r\n本工具结果仅供参考，幼宠、孕哺期及患病宠物的喂食请遵医嘱。", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0) });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtWeight.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbKind.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbStage.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbAct.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            chkNeut.CheckedChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Label R(int y, float size, Color c)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold), ForeColor = c };
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblRer.Text = ""; lblFactor.Text = ""; lblDer.Text = ""; lblFood.Text = "";

            double w;
            if (!double.TryParse(txtWeight.Text.Trim(), out w) || w < 0.5 || w > 100)
            { lblMsg.Text = "体重请输入 0.5-100 kg 的数字"; return; }

            bool isDog = cbKind.SelectedIndex == 1;
            int stage = cbStage.SelectedIndex;
            int act = cbAct.SelectedIndex;   // 0低 1中 2高
            double actK = act == 0 ? 0.9 : (act == 2 ? 1.1 : 1.0);
            bool neut = chkNeut.Checked;

            double factor; string desc;
            if (stage == 0)   // 幼年
            {
                factor = isDog ? 2.0 : 2.5;
                desc = isDog ? "幼犬 4-12 月龄 ×2.0（0-4 月龄约 ×3.0）" : "幼猫 ×2.5";
            }
            else if (stage == 3)   // 减重期
            {
                factor = isDog ? 1.0 : 0.8;
                desc = isDog ? "减重期 ×1.0" : "减重期 ×0.8";
            }
            else if (stage == 1)   // 成年
            {
                factor = isDog ? (neut ? 1.6 : 1.8) : (neut ? 1.2 : 1.4);
                desc = isDog ? (neut ? "成犬已绝育 ×1.6" : "成犬未绝育 ×1.8")
                             : (neut ? "成猫已绝育 ×1.2" : "成猫未绝育 ×1.4");
                factor *= actK;
                desc += " × 活动量" + actK.ToString("0.0");
            }
            else   // 老年
            {
                factor = isDog ? 1.4 : 1.1;
                desc = isDog ? "老年犬 ×1.4" : "老年猫 ×1.1";
                factor *= actK;
                desc += " × 活动量" + actK.ToString("0.0");
            }

            double rer = 70 * Math.Pow(w, 0.75);
            double der = rer * factor;
            double food = der / 3.5;

            lblRer.Text = string.Format("静息能量 RER = 70 × {0:F1}^0.75 ≈ {1:F0} kcal/天", w, rer);
            lblFactor.Text = "系数：" + desc;
            lblDer.Text = string.Format("每日建议热量 DER ≈ {0:F0} kcal", der);
            lblFood.Text = string.Format("干粮粗估：约 {0:F0} 克/天（分 2-3 餐）", food);
        }
    }
}
