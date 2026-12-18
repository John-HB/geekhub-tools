using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace GeekHub.Metronome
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
        private readonly NumericUpDown numBpm = new NumericUpDown();
        private readonly ComboBox cmbSig = new ComboBox();
        private readonly Button btnStart = new Button();
        private readonly Panel pnlBeat = new Panel();
        private readonly Label lblBeat = new Label();
        private readonly Button btnTap = new Button();
        private readonly Label lblTap = new Label();
        private readonly Timer timer = new Timer();
        private readonly Timer flashTimer = new Timer();
        private readonly List<int> taps = new List<int>();
        private int beat;
        private readonly string settingsPath;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "节拍器";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(480, 400);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            settingsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "节拍器", "settings.txt");

            Controls.Add(new Label { Text = "BPM", Location = new Point(24, 26), Size = new Size(45, 23) });
            numBpm.Location = new Point(75, 22);
            numBpm.Size = new Size(80, 23);
            numBpm.Minimum = 30;
            numBpm.Maximum = 300;
            numBpm.Value = 120;
            numBpm.ValueChanged += (s, e) => { if (timer.Enabled) timer.Interval = (int)Math.Round(60000.0 / (double)numBpm.Value); SaveSettings(); };
            Controls.Add(numBpm);

            Controls.Add(new Label { Text = "拍号", Location = new Point(180, 26), Size = new Size(45, 23) });
            cmbSig.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSig.Location = new Point(230, 22);
            cmbSig.Size = new Size(80, 23);
            cmbSig.Items.AddRange(new object[] { "2/4", "3/4", "4/4" });
            cmbSig.SelectedIndex = 2;
            cmbSig.SelectedIndexChanged += (s, e) => { beat = 0; SaveSettings(); };
            Controls.Add(cmbSig);

            btnStart.Text = "开始";
            btnStart.Location = new Point(340, 18);
            btnStart.Size = new Size(110, 32);
            btnStart.Click += (s, e) => Toggle();
            Controls.Add(btnStart);

            pnlBeat.Location = new Point(24, 70);
            pnlBeat.Size = new Size(90, 90);
            pnlBeat.BackColor = Color.Gainsboro;
            Controls.Add(pnlBeat);

            lblBeat.Location = new Point(130, 100);
            lblBeat.Size = new Size(320, 30);
            lblBeat.Text = "—";
            Controls.Add(lblBeat);

            var gbTap = new GroupBox { Text = "点击测速", Location = new Point(12, 180), Size = new Size(456, 190) };
            btnTap.Text = "点击测速（跟随节奏连点）";
            btnTap.Location = new Point(20, 30);
            btnTap.Size = new Size(410, 44);
            btnTap.Click += (s, e) => Tap();
            gbTap.Controls.Add(btnTap);
            lblTap.Location = new Point(20, 84);
            lblTap.Size = new Size(410, 26);
            lblTap.Text = "先点一次开始计时，再按音乐节奏连续点击";
            gbTap.Controls.Add(lblTap);
            var btnReset = new Button { Text = "重置测速", Location = new Point(20, 120), Size = new Size(110, 30) };
            btnReset.Click += (s, e) => { taps.Clear(); lblTap.Text = "已重置，请重新点击"; };
            gbTap.Controls.Add(btnReset);
            Controls.Add(gbTap);

            timer.Tick += OnTick;
            flashTimer.Interval = 130;
            flashTimer.Tick += (s, e) => { pnlBeat.BackColor = Color.Gainsboro; flashTimer.Stop(); };

            LoadSettings();
        }

        private void Toggle()
        {
            if (timer.Enabled)
            {
                timer.Stop();
                beat = 0;
                btnStart.Text = "开始";
                pnlBeat.BackColor = Color.Gainsboro;
                lblBeat.Text = "—";
            }
            else
            {
                timer.Interval = (int)Math.Round(60000.0 / (double)numBpm.Value);
                beat = 0;
                timer.Start();
                btnStart.Text = "停止";
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            int bpb = Math.Max(1, cmbSig.Text[0] - '0');
            beat++;
            int inBar = ((beat - 1) % bpb) + 1;
            if (inBar == 1)
            {
                SystemSounds.Exclamation.Play();
                pnlBeat.BackColor = Color.Firebrick;
            }
            else
            {
                SystemSounds.Beep.Play();
                pnlBeat.BackColor = Color.SteelBlue;
            }
            lblBeat.Text = "第 " + beat + " 拍（小节第 " + inBar + " / " + bpb + " 拍）";
            flashTimer.Start();
        }

        private void Tap()
        {
            int now = Environment.TickCount;
            taps.Add(now);
            if (taps.Count > 9) taps.RemoveAt(0);
            if (taps.Count >= 2)
            {
                double sum = 0;
                for (int i = 1; i < taps.Count; i++) sum += taps[i] - taps[i - 1];
                double avg = sum / (taps.Count - 1);
                if (avg > 0)
                {
                    lblTap.Text = "测得 BPM ≈ " + (60000.0 / avg).ToString("F1", CultureInfo.InvariantCulture) + "（按最近 " + (taps.Count - 1) + " 次间隔）";
                    return;
                }
            }
            lblTap.Text = "继续点击…（至少两次）";
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
                File.WriteAllText(settingsPath, "bpm=" + numBpm.Value.ToString(CultureInfo.InvariantCulture) + "\nsig=" + cmbSig.Text);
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
                    string[] kv = line.Split('=');
                    if (kv.Length != 2) continue;
                    if (kv[0] == "bpm")
                    {
                        decimal d;
                        if (decimal.TryParse(kv[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                            numBpm.Value = Math.Min(300, Math.Max(30, d));
                    }
                    else if (kv[0] == "sig")
                    {
                        int i = cmbSig.Items.IndexOf(kv[1].Trim());
                        if (i >= 0) cmbSig.SelectedIndex = i;
                    }
                }
            }
            catch { /* 读取失败用默认值 */ }
        }
    }
}
