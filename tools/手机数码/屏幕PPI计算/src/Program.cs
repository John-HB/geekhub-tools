using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.PpiCalc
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
        private readonly TextBox txtW = new TextBox();
        private readonly TextBox txtH = new TextBox();
        private readonly TextBox txtInch = new TextBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "屏幕PPI计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(540, 380);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "分辨率宽 (px)", Location = new Point(20, 24), Size = new Size(110, 23) });
            txtW.Location = new Point(140, 21); txtW.Size = new Size(120, 23); txtW.Text = "1080";
            Controls.Add(txtW);

            Controls.Add(new Label { Text = "分辨率高 (px)", Location = new Point(20, 58), Size = new Size(110, 23) });
            txtH.Location = new Point(140, 55); txtH.Size = new Size(120, 23); txtH.Text = "2400";
            Controls.Add(txtH);

            Controls.Add(new Label { Text = "对角线 (英寸)", Location = new Point(20, 92), Size = new Size(110, 23) });
            txtInch.Location = new Point(140, 89); txtInch.Size = new Size(120, 23); txtInch.Text = "6.5";
            Controls.Add(txtInch);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "如 6.5 英寸手机 / 24 英寸显示器", AutoSize = true, Location = new Point(270, 92) });

            var btn = new Button { Text = "计算", Location = new Point(140, 128), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(265, 134);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 175);
            lblResult.Size = new Size(505, 150);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "PPI = √(宽² + 高²) ÷ 对角线英寸；评级：<200 低 / 200-400 中 / 400+ 高。", Location = new Point(20, 340) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(430, 337), Size = new Size(100, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double w, h, inch;
            if (!Dbl(txtW.Text, out w) || w <= 0) { lblErr.Text = "请输入有效宽度"; return; }
            if (!Dbl(txtH.Text, out h) || h <= 0) { lblErr.Text = "请输入有效高度"; return; }
            if (!Dbl(txtInch.Text, out inch) || inch <= 0) { lblErr.Text = "请输入有效对角线英寸"; return; }

            double diagPx = Math.Sqrt(w * w + h * h);
            double ppi = diagPx / inch;
            string grade = ppi < 200 ? "低（<200）" : ppi < 400 ? "中（200-400）" : "高（400+）";

            lblResult.Text =
                "PPI（每英寸像素）：" + ppi.ToString("F1", CultureInfo.InvariantCulture) + "\r\n"
                + "密度评级：" + grade + "\r\n"
                + "总像素：" + (w * h / 1000000.0).ToString("F2", CultureInfo.InvariantCulture) + " 百万（对角线 " + diagPx.ToString("F0", CultureInfo.InvariantCulture) + " px）\r\n"
                + "每厘米像素：" + (ppi / 2.54).ToString("F1", CultureInfo.InvariantCulture) + " PPCM";
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "【屏幕PPI计算 使用说明】\r\n\r\n"
                + "一、公式\r\n"
                + "· 对角线像素 = √（宽² + 高²）；PPI = 对角线像素 ÷ 对角线英寸；\r\n"
                + "· 每厘米像素 PPCM = PPI ÷ 2.54；总像素 = 宽 × 高。\r\n\r\n"
                + "二、常见参考\r\n"
                + "· 1080p 24 英寸显示器约 92 PPI；4K 27 英寸约 163 PPI；\r\n"
                + "· 6.5 英寸 FHD+ 手机约 405 PPI；旗舰手机普遍 450+ PPI；\r\n"
                + "· 观看距离越近对 PPI 要求越高：手机 300+ 起步，桌面显示器 100+ 已够细腻，电视 50-100 即可。\r\n\r\n"
                + "三、评级说明\r\n"
                + "· <200 低：近距离颗粒感明显，适合远距离观看的电视；\r\n"
                + "· 200-400 中：主流手机入门到主流、显示器优秀水平；\r\n"
                + "· 400+ 高：旗舰手机与 VR 设备水平。\r\n\r\n"
                + "四、注意\r\n"
                + "OLED Pentile 排列的实际有效细腻度低于同 PPI 的 LCD；系统非原生分辨率缩放会改变有效 PPI。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· PPI 和 DPI 有区别吗？——屏幕习惯说 PPI，印刷上的 DPI 指墨点密度，日常混用影响不大；\r\n"
                + "· 2K、4K 指什么？——泛指约 2560×1440 与 3840×2160 的分辨率等级，同尺寸下分辨率越高 PPI 越大；\r\n"
                + "· 为什么手机 400 PPI 细腻而显示器 100 PPI 也够用？——观看距离不同：手机约 30 厘米，桌面 60-80 厘米，距离越远同等 PPI 观感越细腻；\r\n"
                + "· 带鱼屏、异形屏怎么填？——按面板完整物理分辨率填写即可，系统缩放不影响物理 PPI；\r\n"
                + "· 电视要多少 PPI？——观看距离通常 2.5 米以上，4K 65 寸约 68 PPI 已完全够用，不必追高。\r\n"
                + "六、选购建议\r\n"
                + "· 桌面显示器优先看尺寸、分辨率与支架功能，27 寸 4K（约 163 PPI）体验较佳；\r\n"
                + "· 平板电脑常见约 264 PPI 的视网膜级屏幕，可作为选购参考基准；\r\n"
                + "· VR 头显是 PPI 要求最高的显示设备，800+ 才接近视网膜效果；\r\n"
                + "· 对比屏幕还应关注峰值亮度、调光方式与色准，PPI 只是细腻度这一个维度；\r\n"
                + "· 同价位下分辨率与刷新率往往需要取舍：办公优先分辨率，游戏优先刷新率；\r\n"
                + "· 把常见设备的分辨率与尺寸代入本工具，可以快速建立自己的 PPI 参考系。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
