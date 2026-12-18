using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.StorageEstimate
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
        private readonly RadioButton rdoPhoto = new RadioButton();
        private readonly RadioButton rdoVideo = new RadioButton();
        private readonly GroupBox gbPhoto = new GroupBox();
        private readonly GroupBox gbVideo = new GroupBox();
        private readonly TextBox txtMp = new TextBox();
        private readonly TextBox txtCount = new TextBox();
        private readonly TextBox txtFactor = new TextBox();
        private readonly TextBox txtBitrate = new TextBox();
        private readonly TextBox txtDuration = new TextBox();
        private readonly TextBox txtCard = new TextBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "存储容量估算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(620, 470);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            rdoPhoto.Text = "照片模式";
            rdoPhoto.Location = new Point(20, 18);
            rdoPhoto.AutoSize = true;
            rdoPhoto.Checked = true;
            rdoPhoto.CheckedChanged += (s, e) => SwitchMode();
            Controls.Add(rdoPhoto);

            rdoVideo.Text = "视频模式";
            rdoVideo.Location = new Point(120, 18);
            rdoVideo.AutoSize = true;
            Controls.Add(rdoVideo);

            gbPhoto.Text = "照片参数";
            gbPhoto.Location = new Point(12, 44);
            gbPhoto.Size = new Size(596, 118);
            gbPhoto.Controls.Add(new Label { Text = "分辨率 (MP)", Location = new Point(15, 30), Size = new Size(90, 23) });
            txtMp.Location = new Point(115, 27); txtMp.Size = new Size(80, 23); txtMp.Text = "24";
            gbPhoto.Controls.Add(txtMp);
            gbPhoto.Controls.Add(new Label { Text = "张数", Location = new Point(215, 30), Size = new Size(50, 23) });
            txtCount.Location = new Point(270, 27); txtCount.Size = new Size(80, 23); txtCount.Text = "500";
            gbPhoto.Controls.Add(txtCount);
            gbPhoto.Controls.Add(new Label { Text = "压缩系数 (MB/MP)", Location = new Point(15, 65), Size = new Size(100, 23) });
            txtFactor.Location = new Point(115, 62); txtFactor.Size = new Size(80, 23); txtFactor.Text = "0.5";
            gbPhoto.Controls.Add(txtFactor);
            gbPhoto.Controls.Add(new Label { ForeColor = Color.Gray, Location = new Point(210, 65), Size = new Size(380, 23), Text = "常见：JPEG 0.3-0.6，RAW 1.2-1.6（MB/百万像素）" });
            Controls.Add(gbPhoto);

            gbVideo.Text = "视频参数";
            gbVideo.Location = new Point(12, 44);
            gbVideo.Size = new Size(596, 118);
            gbVideo.Enabled = false;
            gbVideo.Controls.Add(new Label { Text = "码率 (Mbps)", Location = new Point(15, 30), Size = new Size(90, 23) });
            txtBitrate.Location = new Point(115, 27); txtBitrate.Size = new Size(90, 23); txtBitrate.Text = "50";
            gbVideo.Controls.Add(txtBitrate);
            gbVideo.Controls.Add(new Label { Text = "时长", Location = new Point(225, 30), Size = new Size(45, 23) });
            txtDuration.Location = new Point(275, 27); txtDuration.Size = new Size(110, 23); txtDuration.Text = "1:30:00";
            gbVideo.Controls.Add(txtDuration);
            gbVideo.Controls.Add(new Label { ForeColor = Color.Gray, Location = new Point(15, 65), Size = new Size(560, 23), Text = "时长支持 hh:mm:ss、mm:ss 或直接填分钟数；常见 1080p 码率 8-12Mbps，4K 40-55Mbps" });
            Controls.Add(gbVideo);

            Controls.Add(new Label { Text = "存储卡容量 (GB)", Location = new Point(20, 175), Size = new Size(110, 23) });
            txtCard.Location = new Point(140, 172); txtCard.Size = new Size(100, 23); txtCard.Text = "64";
            Controls.Add(txtCard);

            var btn = new Button { Text = "计算", Location = new Point(260, 168), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(385, 174);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 215);
            lblResult.Size = new Size(588, 210);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "按 1GB = 1024MB 估算；存储卡标称容量与实际可用容量存在差异，结果供参考。", Location = new Point(20, 435) });
        }

        private void SwitchMode()
        {
            gbPhoto.Enabled = rdoPhoto.Checked;
            gbVideo.Enabled = rdoVideo.Checked;
        }

        private void Calc()
        {
            lblErr.Text = "";
            double card;
            if (!Dbl(txtCard.Text, out card) || card <= 0) { lblErr.Text = "请输入有效卡容量 (GB)"; return; }

            double totalGb;
            string tail;
            if (rdoPhoto.Checked)
            {
                double mp, count, factor;
                if (!Dbl(txtMp.Text, out mp) || mp <= 0) { lblErr.Text = "请输入有效分辨率 (MP)"; return; }
                if (!Dbl(txtCount.Text, out count) || count <= 0) { lblErr.Text = "请输入有效张数"; return; }
                if (!Dbl(txtFactor.Text, out factor) || factor <= 0) { lblErr.Text = "请输入有效压缩系数"; return; }
                double perMb = mp * factor;
                totalGb = perMb * count / 1024.0;
                double leftGb = card - totalGb;
                double leftShots = leftGb <= 0 ? 0 : Math.Floor(leftGb * 1024.0 / perMb);
                tail = "剩余可拍：约 " + leftShots.ToString("N0", CultureInfo.InvariantCulture) + " 张";
            }
            else
            {
                double mbps, sec;
                if (!Dbl(txtBitrate.Text, out mbps) || mbps <= 0) { lblErr.Text = "请输入有效码率 (Mbps)"; return; }
                if (!TryParseDuration(txtDuration.Text, out sec)) { lblErr.Text = "时长格式有误（如 1:30:00 / 45:00 / 90）"; return; }
                totalGb = mbps * sec / 8.0 / 1024.0;
                double leftGb = card - totalGb;
                double leftMin = leftGb <= 0 ? 0 : leftGb * 1024.0 * 8.0 / mbps / 60.0;
                tail = "剩余可录：约 " + leftMin.ToString("F0", CultureInfo.InvariantCulture) + " 分钟";
            }

            double left = card - totalGb;
            lblResult.Text = "预计占用：" + totalGb.ToString("F2", CultureInfo.InvariantCulture) + " GB\r\n"
                + "卡容量：" + card.ToString("F0", CultureInfo.InvariantCulture) + " GB\r\n"
                + "剩余容量：" + (left >= 0 ? left.ToString("F2", CultureInfo.InvariantCulture) : "0（已超出 " + (-left).ToString("F2", CultureInfo.InvariantCulture) + " GB）") + " GB\r\n"
                + tail;
        }

        // 支持 hh:mm:ss / mm:ss / 纯分钟数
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
