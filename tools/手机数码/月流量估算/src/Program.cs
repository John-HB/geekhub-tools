using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace GeekHub.MonthlyData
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
        // 场景与默认每分钟消耗（MB/min），内嵌常量
        private static readonly string[] SceneNames = { "视频高清", "视频标清", "短视频", "音乐", "社交聊天", "网页浏览" };
        private static readonly double[] DefaultRate = { 10, 3, 5, 1.5, 1.5, 0.5 };
        private static readonly double[] DefaultMinutes = { 60, 0, 60, 30, 60, 30 };

        private readonly TextBox[] txtRate = new TextBox[6];
        private readonly TextBox[] txtMinutes = new TextBox[6];
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();
        private readonly string settingsPath;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "月流量估算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(560, 500);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            settingsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "月流量估算", "settings.txt");

            Controls.Add(new Label { Text = "场景", Location = new Point(30, 18), Size = new Size(90, 23) });
            Controls.Add(new Label { Text = "MB/分钟（可调）", Location = new Point(160, 18), Size = new Size(130, 23) });
            Controls.Add(new Label { Text = "分钟/天", Location = new Point(330, 18), Size = new Size(90, 23) });

            for (int i = 0; i < 6; i++)
            {
                int y = 46 + i * 34;
                Controls.Add(new Label { Text = SceneNames[i], Location = new Point(30, y + 3), Size = new Size(110, 23) });
                txtRate[i] = new TextBox { Location = new Point(160, y), Size = new Size(90, 23), Text = DefaultRate[i].ToString(CultureInfo.InvariantCulture) };
                Controls.Add(txtRate[i]);
                txtMinutes[i] = new TextBox { Location = new Point(330, y), Size = new Size(70, 23), Text = DefaultMinutes[i].ToString(CultureInfo.InvariantCulture) };
                Controls.Add(txtMinutes[i]);
            }

            var btn = new Button { Text = "估算", Location = new Point(160, 262), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(285, 268);
            Controls.Add(lblErr);

            lblResult.Location = new Point(30, 305);
            lblResult.Size = new Size(510, 160);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "按每月 30 天估算；仅统计移动网络使用量，Wi-Fi 不计入。", Location = new Point(30, 472) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(440, 468), Size = new Size(90, 28) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);

            LoadSettings();
        }

        private void Calc()
        {
            lblErr.Text = "";
            double totalMb = 0;
            string detail = "";
            for (int i = 0; i < 6; i++)
            {
                double rate, min;
                if (!Dbl(txtRate[i].Text, out rate) || rate < 0) { lblErr.Text = SceneNames[i] + " 的消耗量无效"; return; }
                if (!Dbl(txtMinutes[i].Text, out min) || min < 0) { lblErr.Text = SceneNames[i] + " 的分钟数无效"; return; }
                double mb = rate * min * 30.0;
                totalMb += mb;
                detail += SceneNames[i] + "：" + (mb / 1024.0).ToString("F2", CultureInfo.InvariantCulture) + " GB    ";
                if (i == 2 || i == 4) detail += "\r\n";
            }
            double gb = totalMb / 1024.0;
            lblResult.Text = detail.TrimEnd() + "\r\n合计月流量：约 " + gb.ToString("F2", CultureInfo.InvariantCulture) + " GB\r\n推荐套餐档位：" + Plan(gb);
            SaveSettings();
        }

        private static string Plan(double gb)
        {
            if (gb < 1) return "1GB 以下轻量套餐";
            if (gb < 3) return "约 3GB 套餐";
            if (gb < 5) return "约 5GB 套餐";
            if (gb < 10) return "约 10GB 套餐";
            if (gb < 20) return "约 20GB 套餐";
            if (gb < 40) return "约 40GB 套餐";
            if (gb < 60) return "约 60GB 套餐";
            if (gb < 100) return "约 100GB 套餐";
            return "100GB 以上 / 不限量套餐";
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < 6; i++)
                {
                    sb.Append("r").Append(i).Append('=').Append(txtRate[i].Text.Trim()).Append('\n');
                    sb.Append("m").Append(i).Append('=').Append(txtMinutes[i].Text.Trim()).Append('\n');
                }
                File.WriteAllText(settingsPath, sb.ToString());
            }
            catch { /* 保存失败不影响使用 */ }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(settingsPath)) return;
                foreach (string line in File.ReadAllLines(settingsPath))
                {
                    int p = line.IndexOf('=');
                    if (p <= 0) continue;
                    string key = line.Substring(0, p);
                    string val = line.Substring(p + 1).Trim();
                    if (key.Length != 2) continue;
                    int i = key[1] - '0';
                    if (i < 0 || i > 5) continue;
                    if (key[0] == 'r') txtRate[i].Text = val;
                    else if (key[0] == 'm') txtMinutes[i].Text = val;
                }
            }
            catch { /* 读取失败用默认值 */ }
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "【月流量估算 使用说明】\r\n\r\n"
                + "一、计算方式\r\n"
                + "· 每场景月流量 = 每分钟消耗 × 每天分钟数 × 30 天 ÷ 1024（MB→GB）；\r\n"
                + "· 内置消耗参考值：视频高清 10MB/分钟、标清 3MB/分钟、短视频 5MB/分钟、音乐 1.5MB/分钟、社交 1.5MB/分钟、网页 0.5MB/分钟，均可按习惯修改。\r\n\r\n"
                + "二、常见套餐对照\r\n"
                + "· 合计 <5GB：8-30GB 档即可；5-20GB：30-60GB 档；20-60GB：60-100GB 档或大流量卡；\r\n"
                + "· 结果已按 30 天/月折算；Wi-Fi 环境的用量请勿计入，只统计移动网络使用量。\r\n\r\n"
                + "三、省流量提示\r\n"
                + "· 视频类消耗占大头，清晰度从 1080p 降到 720p 可省一半以上；\r\n"
                + "· 音乐、地图、离线包尽量在 Wi-Fi 下缓存；关闭社交应用图片视频自动下载。\r\n\r\n"
                + "四、注意\r\n"
                + "· 各运营商套餐划分不同，推荐档位仅为量级参考；\r\n"
                + "· 开热点共享、云相册备份会显著拉高消耗，请单独预留。\r\n"
                + "· 修改后的参数会自动保存在本机，下次打开自动恢复。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
