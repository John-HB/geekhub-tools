using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.Timecode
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
        private readonly ComboBox cmbFps = new ComboBox();
        private readonly TextBox txtTc = new TextBox();
        private readonly TextBox txtFrames = new TextBox();
        private readonly TextBox txtSec = new TextBox();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "时间码换算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(600, 300);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "帧率 (fps)", Location = new Point(20, 24), Size = new Size(80, 23) });
            cmbFps.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFps.Location = new Point(110, 21);
            cmbFps.Size = new Size(110, 23);
            cmbFps.Items.AddRange(new object[] { "23.976", "24", "25", "29.97", "30", "50", "60" });
            cmbFps.SelectedIndex = 1;
            Controls.Add(cmbFps);

            Controls.Add(new Label { Text = "时码", Location = new Point(20, 70), Size = new Size(80, 23) });
            txtTc.Location = new Point(110, 67); txtTc.Size = new Size(150, 23); txtTc.Text = "00:01:23:12";
            Controls.Add(txtTc);
            var btnTc = new Button { Text = "时码 → 帧/秒", Location = new Point(275, 64), Size = new Size(130, 28) };
            btnTc.Click += (s, e) => FromTc();
            Controls.Add(btnTc);

            Controls.Add(new Label { Text = "总帧数", Location = new Point(20, 116), Size = new Size(80, 23) });
            txtFrames.Location = new Point(110, 113); txtFrames.Size = new Size(150, 23); txtFrames.Text = "2000";
            Controls.Add(txtFrames);
            var btnFr = new Button { Text = "帧 → 时码/秒", Location = new Point(275, 110), Size = new Size(130, 28) };
            btnFr.Click += (s, e) => FromFrames();
            Controls.Add(btnFr);

            Controls.Add(new Label { Text = "秒", Location = new Point(20, 162), Size = new Size(80, 23) });
            txtSec.Location = new Point(110, 159); txtSec.Size = new Size(150, 23); txtSec.Text = "83.5";
            Controls.Add(txtSec);
            var btnSec = new Button { Text = "秒 → 时码/帧", Location = new Point(275, 156), Size = new Size(130, 28) };
            btnSec.Click += (s, e) => FromSec();
            Controls.Add(btnSec);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(110, 200);
            Controls.Add(lblErr);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "23.976 / 29.97 按非丢帧（NDF）时码处理：时码显示按 24/30 帧每秒，真实秒按实际帧率换算。", Location = new Point(20, 240) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(450, 238), Size = new Size(100, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private double Fps()
        {
            return double.Parse(cmbFps.Text, CultureInfo.InvariantCulture);
        }

        private int FpsDisplay()
        {
            return (int)Math.Round(Fps()); // 23.976→24，29.97→30
        }

        private void FromTc()
        {
            lblErr.Text = "";
            string s = txtTc.Text.Trim().Replace("：", ":");
            string[] parts = s.Split(':');
            if (parts.Length < 3 || parts.Length > 4) { ShowErr("时码格式应为 hh:mm:ss:ff"); return; }
            long hh, mm, ss, ff = 0;
            if (!TryL(parts[0], out hh) || !TryL(parts[1], out mm) || !TryL(parts[2], out ss)) { ShowErr("时码各段应为整数"); return; }
            if (parts.Length == 4 && !TryL(parts[3], out ff)) { ShowErr("帧号应为整数"); return; }
            int fd = FpsDisplay();
            if (hh < 0 || hh > 99 || mm < 0 || mm > 59 || ss < 0 || ss > 59 || ff < 0 || ff >= fd) { ShowErr("数值越界：时/分/秒范围检查，帧号须 < " + fd); return; }
            long frames = ((hh * 60 + mm) * 60 + ss) * fd + ff;
            txtFrames.Text = frames.ToString(CultureInfo.InvariantCulture);
            txtSec.Text = (frames / Fps()).ToString("F3", CultureInfo.InvariantCulture);
        }

        private void FromFrames()
        {
            lblErr.Text = "";
            long frames;
            if (!TryL(txtFrames.Text, out frames) || frames < 0) { ShowErr("请输入有效总帧数（非负整数）"); return; }
            txtTc.Text = FramesToTc(frames);
            txtSec.Text = (frames / Fps()).ToString("F3", CultureInfo.InvariantCulture);
        }

        private void FromSec()
        {
            lblErr.Text = "";
            double sec;
            if (!double.TryParse(txtSec.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out sec) || sec < 0) { ShowErr("请输入有效秒数"); return; }
            long frames = (long)Math.Round(sec * Fps());
            txtFrames.Text = frames.ToString(CultureInfo.InvariantCulture);
            txtTc.Text = FramesToTc(frames);
        }

        private string FramesToTc(long frames)
        {
            int fd = FpsDisplay();
            long hh = frames / (3600 * fd);
            long rem = frames % (3600 * fd);
            long mm = rem / (60 * fd);
            rem %= 60 * fd;
            long ss = rem / fd;
            long ff = rem % fd;
            return ((int)hh).ToString("00", CultureInfo.InvariantCulture) + ":" + ((int)mm).ToString("00", CultureInfo.InvariantCulture)
                + ":" + ((int)ss).ToString("00", CultureInfo.InvariantCulture) + ":" + ((int)ff).ToString("00", CultureInfo.InvariantCulture);
        }

        private void ShowErr(string msg)
        {
            lblErr.Text = msg;
        }

        private static bool TryL(string s, out long v)
        {
            return long.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "【时间码换算 使用说明】\r\n\r\n"
                + "一、三种表示\r\n"
                + "· 时码：hh:mm:ss:ff，ff 为帧号；\r\n"
                + "· 总帧数：从 00:00:00:00 起的累计帧数；\r\n"
                + "· 秒：真实经过的秒数，可带小数。\r\n\r\n"
                + "二、操作\r\n"
                + "1. 先选择帧率；\r\n"
                + "2. 把已知值填入对应输入框，点击该行按钮，结果自动填入另外两个框；\r\n"
                + "3. 输入错误会以红字提示，例如帧号超过该帧率每秒帧数。\r\n\r\n"
                + "三、帧率说明\r\n"
                + "· 23.976 与 29.97 是整数千分比帧率（24000/1001、30000/1001），本工具按非丢帧时码（NDF）处理：时码显示每秒 24/30 帧，真实秒按实际帧率换算，因此 NDF 时码 1 小时对应真实约 3603.6 秒（29.97 时）；\r\n"
                + "· 广播电视的丢帧时码（DF）每分钟跳过 00、01 帧对齐真实时间，本工具不支持，请用专业软件。\r\n\r\n"
                + "四、小技巧\r\n"
                + "· 剪辑对轴常用「总帧数」表达素材偏移量，字幕对时常用「秒」；\r\n"
                + "· 24fps 电影、25fps PAL、29.97/30fps NTSC 最常见，50/60 用于高清与高帧率制作。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
