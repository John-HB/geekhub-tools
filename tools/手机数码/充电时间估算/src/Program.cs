using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.ChargeTime
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序遇到未处理的异常：\r\n" + e.Exception.Message, "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序遇到严重异常：\r\n" + (ex != null ? ex.Message : "未知错误"), "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private readonly TextBox txtMah = new TextBox();
        private readonly TextBox txtVolt = new TextBox();
        private readonly TextBox txtWatt = new TextBox();
        private readonly TextBox txtEff = new TextBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "充电时间估算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(560, 400);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "电池容量 (mAh)", Location = new Point(20, 24), Size = new Size(120, 23) });
            txtMah.Location = new Point(150, 21); txtMah.Size = new Size(110, 23); txtMah.Text = "5000";
            Controls.Add(txtMah);

            Controls.Add(new Label { Text = "标称电压 (V)", Location = new Point(20, 58), Size = new Size(120, 23) });
            txtVolt.Location = new Point(150, 55); txtVolt.Size = new Size(110, 23); txtVolt.Text = "3.85";
            Controls.Add(txtVolt);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "锂电常用 3.7-3.87V", AutoSize = true, Location = new Point(270, 58) });

            Controls.Add(new Label { Text = "充电器功率 (W)", Location = new Point(20, 92), Size = new Size(120, 23) });
            txtWatt.Location = new Point(150, 89); txtWatt.Size = new Size(110, 23); txtWatt.Text = "33";
            Controls.Add(txtWatt);

            Controls.Add(new Label { Text = "充电效率 (%)", Location = new Point(20, 126), Size = new Size(120, 23) });
            txtEff.Location = new Point(150, 123); txtEff.Size = new Size(110, 23); txtEff.Text = "85";
            Controls.Add(txtEff);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "充电过程能量转换损耗", AutoSize = true, Location = new Point(270, 126) });

            var btn = new Button { Text = "估算", Location = new Point(150, 162), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(275, 168);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 210);
            lblResult.Size = new Size(525, 140);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "恒流近似估算；0-80% 快充段按 1.5 倍功率简化计算，实际受涓流阶段影响通常更长。", Location = new Point(20, 365) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(440, 362), Size = new Size(100, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double mah, volt, watt, eff;
            if (!Dbl(txtMah.Text, out mah) || mah <= 0) { lblErr.Text = "请输入有效电池容量"; return; }
            if (!Dbl(txtVolt.Text, out volt) || volt <= 0) { lblErr.Text = "请输入有效标称电压"; return; }
            if (!Dbl(txtWatt.Text, out watt) || watt <= 0) { lblErr.Text = "请输入有效充电器功率"; return; }
            if (!Dbl(txtEff.Text, out eff) || eff <= 0 || eff > 100) { lblErr.Text = "充电效率应为 1-100"; return; }

            double wh = mah * volt / 1000.0;               // 电池能量
            double pFull = watt * eff / 100.0;             // 有效功率
            double tFull = wh / pFull;                     // 0-100% 小时
            double pFast = watt * 1.5 * eff / 100.0;       // 快充段按 1.5 倍功率
            double t80 = wh * 0.8 / pFast;                 // 0-80% 小时

            lblResult.Text =
                "电池能量：" + wh.ToString("F2", CultureInfo.InvariantCulture) + " Wh（" + mah.ToString("F0", CultureInfo.InvariantCulture) + " mAh × " + volt + " V）\r\n"
                + "0 → 100%：约 " + Hours(tFull) + "（有效功率 " + pFull.ToString("F1", CultureInfo.InvariantCulture) + " W）\r\n"
                + "0 → 80%（快充段 1.5 倍功率）：约 " + Hours(t80) + "（有效功率 " + pFast.ToString("F1", CultureInfo.InvariantCulture) + " W）";
        }

        private static string Hours(double h)
        {
            int totalMin = (int)Math.Round(h * 60);
            if (totalMin < 60) return totalMin + " 分钟";
            return (totalMin / 60) + " 小时 " + (totalMin % 60) + " 分钟";
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "【充电时间估算 使用说明】\r\n\r\n"
                + "一、模型\r\n"
                + "· 电池能量 Wh = 容量 mAh × 标称电压 ÷ 1000（锂电常用 3.7-3.87V）；\r\n"
                + "· 有效功率 = 充电器功率 × 充电效率（默认 85%，含线损与转换损耗）；\r\n"
                + "· 0→100% 时间 = 电池能量 ÷ 有效功率；\r\n"
                + "· 0→80% 按快充段 1.5 倍功率简化计算，因此明显快于线性折算。\r\n\r\n"
                + "二、结果解读\r\n"
                + "· 手机 5000mAh、3.85V 约合 19.3Wh，33W 充电器 0-100% 约 40 分钟量级；\r\n"
                + "· 真实快充曲线「前快后慢」：最后 20% 进入涓流保护阶段，往往占总时间 20%-30%。\r\n\r\n"
                + "三、影响因素\r\n"
                + "· 无线充电效率仅 60%-75%，明显更慢；\r\n"
                + "· 边玩边充、低温环境、老旧电池都会显著拖慢充电速度；\r\n"
                + "· 第三方充电器未触发私有快充协议时，实际只有基础功率。\r\n\r\n"
                + "四、提示\r\n"
                + "本结果为恒流近似估算，仅供选充电器与安排时间参考，请以厂商标称为准。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· 为什么 0-80% 比 80-100% 快这么多？——锂电池恒流段可接受功率高，接近充满时必须降电流保护电池，本工具用 1.5 倍功率近似快充段；\r\n"
                + "· 标称电压填 3.7V 还是 3.85V？——手机电芯普遍 3.85V 左右，笔电电芯多为 3.7V，按电池本体标注填写即可；\r\n"
                + "· 效率 85% 怎么来的？——包含适配器转换、线缆与设备内部降压的综合损耗，无线充电建议填 70%；\r\n"
                + "· 双电芯设备怎么算？——把两节电芯容量相加、电压按单节标注填入即可，总能量不变。\r\n"
                + "六、养护提示\r\n"
                + "· 长期边玩边充与高温环境会加速电池老化，充电时让设备散热良好；\r\n"
                + "· 长期存放建议保持 40%-60% 电量，浅充浅放最有利于延长寿命。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
