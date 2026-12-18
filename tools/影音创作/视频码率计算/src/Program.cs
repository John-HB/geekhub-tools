using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.VideoBitrate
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
        // H.264 推荐码率经验表：[分辨率, 0=24/25/30fps, 1=50/60fps]，单位 kbps
        private static readonly string[] ResNames = { "480p（854×480）", "720p（1280×720）", "1080p（1920×1080）", "2K/1440p（2560×1440）", "4K/2160p（3840×2160）", "8K/4320p（7680×4320）" };
        private static readonly double[,] ResKbps = { { 1500, 2500 }, { 5000, 7500 }, { 8000, 12000 }, { 16000, 24000 }, { 40000, 55000 }, { 120000, 160000 } };

        private readonly RadioButton rdoSize = new RadioButton();
        private readonly RadioButton rdoRec = new RadioButton();
        private readonly GroupBox gbSize = new GroupBox();
        private readonly GroupBox gbRec = new GroupBox();
        private readonly TextBox txtGb = new TextBox();
        private readonly TextBox txtDuration = new TextBox();
        private readonly ComboBox cmbAudio = new ComboBox();
        private readonly ComboBox cmbRes = new ComboBox();
        private readonly ComboBox cmbFps = new ComboBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "视频码率计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(600, 440);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            rdoSize.Text = "模式一：目标大小 → 所需码率";
            rdoSize.Location = new Point(20, 18);
            rdoSize.AutoSize = true;
            rdoSize.Checked = true;
            rdoSize.CheckedChanged += (s, e) => SwitchMode();
            Controls.Add(rdoSize);

            rdoRec.Text = "模式二：分辨率帧率 → 推荐码率";
            rdoRec.Location = new Point(280, 18);
            rdoRec.AutoSize = true;
            Controls.Add(rdoRec);

            gbSize.Text = "目标大小反推";
            gbSize.Location = new Point(12, 44);
            gbSize.Size = new Size(576, 130);
            gbSize.Controls.Add(new Label { Text = "目标大小 (GB)", Location = new Point(15, 30), Size = new Size(100, 23) });
            txtGb.Location = new Point(125, 27); txtGb.Size = new Size(90, 23); txtGb.Text = "2";
            gbSize.Controls.Add(txtGb);
            gbSize.Controls.Add(new Label { Text = "时长", Location = new Point(240, 30), Size = new Size(45, 23) });
            txtDuration.Location = new Point(290, 27); txtDuration.Size = new Size(110, 23); txtDuration.Text = "1:30:00";
            gbSize.Controls.Add(txtDuration);
            gbSize.Controls.Add(new Label { ForeColor = Color.Gray, Location = new Point(415, 30), Size = new Size(150, 23), Text = "hh:mm:ss / 分钟数" });
            gbSize.Controls.Add(new Label { Text = "音频轨码率", Location = new Point(15, 68), Size = new Size(100, 23) });
            cmbAudio.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAudio.Location = new Point(125, 64); cmbAudio.Size = new Size(110, 23);
            cmbAudio.Items.AddRange(new object[] { "无音频轨", "128 kbps", "256 kbps", "320 kbps" });
            cmbAudio.SelectedIndex = 1;
            gbSize.Controls.Add(cmbAudio);
            Controls.Add(gbSize);

            gbRec.Text = "按分辨率帧率推荐（H.264 经验表）";
            gbRec.Location = new Point(12, 44);
            gbRec.Size = new Size(576, 130);
            gbRec.Enabled = false;
            gbRec.Controls.Add(new Label { Text = "分辨率", Location = new Point(15, 30), Size = new Size(60, 23) });
            cmbRes.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbRes.Location = new Point(85, 27); cmbRes.Size = new Size(200, 23);
            cmbRes.Items.AddRange(ResNames);
            cmbRes.SelectedIndex = 2;
            gbRec.Controls.Add(cmbRes);
            gbRec.Controls.Add(new Label { Text = "帧率", Location = new Point(310, 30), Size = new Size(45, 23) });
            cmbFps.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFps.Location = new Point(360, 27); cmbFps.Size = new Size(80, 23);
            cmbFps.Items.AddRange(new object[] { "24", "25", "30", "50", "60" });
            cmbFps.SelectedIndex = 2;
            gbRec.Controls.Add(cmbFps);
            Controls.Add(gbRec);

            var btn = new Button { Text = "计算", Location = new Point(125, 182), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(250, 188);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 228);
            lblResult.Size = new Size(568, 170);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "结果为平均码率；高动态画面建议上浮 10%-20%，HEVC/AV1 可降 30%-50%。", Location = new Point(20, 405) });
        }

        private void SwitchMode()
        {
            gbSize.Enabled = rdoSize.Checked;
            gbRec.Enabled = rdoRec.Checked;
        }

        private void Calc()
        {
            lblErr.Text = "";
            if (rdoSize.Checked)
            {
                double gb, sec;
                if (!Dbl(txtGb.Text, out gb) || gb <= 0) { lblErr.Text = "请输入有效目标大小 (GB)"; return; }
                if (!TryParseDuration(txtDuration.Text, out sec)) { lblErr.Text = "时长格式有误（如 1:30:00 / 45:00 / 90）"; return; }
                double audio = cmbAudio.SelectedIndex == 0 ? 0 : new double[] { 128, 256, 320 }[cmbAudio.SelectedIndex - 1];
                double totalKbps = gb * 1024.0 * 1024.0 * 1024.0 * 8.0 / sec / 1000.0;
                double videoKbps = totalKbps - audio;
                lblResult.Text = "所需总码率：" + totalKbps.ToString("F0", CultureInfo.InvariantCulture) + " kbps（" + (totalKbps / 1000.0).ToString("F2", CultureInfo.InvariantCulture) + " Mbps）\r\n"
                    + "音频轨：" + audio.ToString("F0", CultureInfo.InvariantCulture) + " kbps\r\n"
                    + "视频码率上限：" + (videoKbps > 0 ? videoKbps.ToString("F0", CultureInfo.InvariantCulture) + " kbps（" + (videoKbps / 1000.0).ToString("F2", CultureInfo.InvariantCulture) + " Mbps）" : "不足（目标大小过小）") + "\r\n"
                    + "时长：" + sec.ToString("F0", CultureInfo.InvariantCulture) + " 秒";
                if (videoKbps > 0 && videoKbps < 200) lblResult.Text += "\r\n提示：视频码率极低，画质会很差，建议增大目标体积或缩短时长。";
            }
            else
            {
                int col = cmbFps.SelectedIndex >= 3 ? 1 : 0;
                double kbps = ResKbps[cmbRes.SelectedIndex, col];
                lblResult.Text = "分辨率：" + ResNames[cmbRes.SelectedIndex] + "\r\n"
                    + "帧率：" + cmbFps.Text + " fps\r\n"
                    + "推荐视频码率：约 " + kbps.ToString("F0", CultureInfo.InvariantCulture) + " kbps（" + (kbps / 1000.0).ToString("F1", CultureInfo.InvariantCulture) + " Mbps）\r\n"
                    + "常见浮动范围：约 " + (kbps * 0.75).ToString("F0", CultureInfo.InvariantCulture) + " - " + (kbps * 1.25).ToString("F0", CultureInfo.InvariantCulture) + " kbps";
            }
        }

        private static bool TryParseDuration(string s, out double seconds)
        {
            seconds = 0;
            s = s.Trim().Replace("：", ":");
            if (s.Length == 0) return false;
            if (s.IndexOf(':') >= 0)
            {
                string[] parts = s.Split(':');
                if (parts.Length > 3) return false;
                double sec = 0;
                for (int i = 0; i < parts.Length; i++)
                {
                    double v;
                    if (!double.TryParse(parts[parts.Length - 1 - i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || v < 0) return false;
                    sec += v * Math.Pow(60, i);
                }
                seconds = sec;
                return sec > 0;
            }
            double min;
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out min) || min <= 0) return false;
            seconds = min * 60;
            return true;
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
