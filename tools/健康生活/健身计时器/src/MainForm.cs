using System;
using System.Diagnostics;
using System.Drawing;
using System.Media;
using System.Windows.Forms;

namespace FitnessTimer
{
    enum Phase { Idle, Training, Resting, Paused }

    public class MainForm : Form
    {
        NumericUpDown numTrain, numRest, numSets;
        CheckBox chkTopMost;
        Label lblBig, lblPhase, lblSet;
        ProgressPanel pnProgress;
        Button btnStart, btnPause, btnStop;
        Timer tmr;
        Phase phase = Phase.Idle;
        int remainSec;            // 当前阶段剩余秒
        int setNum = 1;           // 当前组
        int trainSec, restSec, totalSets;
        DateTime phaseEnd;
        Stopwatch sw = new Stopwatch();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "健身计时器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(520, 560);
            MinimumSize = new Size(480, 500);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var pnCfg = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
            pnCfg.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pnCfg.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            AddCfg(pnCfg, 0, "训练时长(秒)：", out numTrain, 45, 5, 600);
            AddCfg(pnCfg, 1, "组间休息(秒)：", out numRest, 30, 0, 600);
            AddCfg(pnCfg, 2, "循环组数：", out numSets, 4, 1, 50);
            root.Controls.Add(pnCfg);

            var pnOpt = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            chkTopMost = new CheckBox { Text = "窗口置顶", AutoSize = true };
            chkTopMost.CheckedChanged += (s, e) => TopMost = chkTopMost.Checked;
            pnOpt.Controls.Add(chkTopMost);
            root.Controls.Add(pnOpt);

            lblPhase = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 8, 0, 0), Text = "就绪，点击「开始训练」" };
            root.Controls.Add(lblPhase);

            lblBig = new Label
            {
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 40F, FontStyle.Bold),
                ForeColor = Color.SteelBlue,
                Margin = new Padding(0, 4, 0, 4),
                Text = FormatSec((int)numTrain.Value)
            };
            root.Controls.Add(lblBig);

            pnProgress = new ProgressPanel { Width = 460, Height = 26, Margin = new Padding(0, 4, 0, 4) };
            root.Controls.Add(pnProgress);

            lblSet = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.Gray, Margin = new Padding(0, 2, 0, 0), Text = "第 0 / 0 组" };
            root.Controls.Add(lblSet);

            var pnBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 12, 0, 0) };
            btnStart = new Button { Text = "开始训练", AutoSize = true, BackColor = Color.FromArgb(210, 235, 210) };
            btnStart.Click += (s, e) => StartTraining();
            btnPause = new Button { Text = "暂停", AutoSize = true, Enabled = false };
            btnPause.Click += (s, e) => TogglePause();
            btnStop = new Button { Text = "停止重置", AutoSize = true, Enabled = false };
            btnStop.Click += (s, e) => ResetAll();
            pnBtn.Controls.Add(btnStart);
            pnBtn.Controls.Add(btnPause);
            pnBtn.Controls.Add(btnStop);
            root.Controls.Add(pnBtn);

            var lblTips = new Label
            {
                AutoSize = true,
                ForeColor = Color.Gray,
                Margin = new Padding(0, 10, 0, 0),
                Text = "说明：开始后进入训练倒计时，结束时蜂鸣且界面变绿提示休息；\r\n休息倒计时结束再蜂鸣并自动进入下一组，全部组数完成后显示总用时统计。"
            };
            root.Controls.Add(lblTips);

            Controls.Add(root);

            tmr = new Timer { Interval = 200 };
            tmr.Tick += (s, e) => Tick();
        }

        static void AddCfg(TableLayoutPanel p, int row, string cap, out NumericUpDown box, int def, int min, int max)
        {
            var l = new Label { Text = cap, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
            box = new NumericUpDown { Minimum = min, Maximum = max, Value = def, Width = 80 };
            p.Controls.Add(l, 0, row);
            p.Controls.Add(box, 1, row);
        }

        static string FormatSec(int s)
        {
            return string.Format("{0:00}:{1:00}", s / 60, s % 60);
        }

        void StartTraining()
        {
            trainSec = (int)numTrain.Value;
            restSec = (int)numRest.Value;
            totalSets = (int)numSets.Value;
            setNum = 1;
            sw.Restart();
            phase = Phase.Training;
            remainSec = trainSec;
            phaseEnd = DateTime.Now.AddSeconds(trainSec);
            btnStart.Enabled = false;
            btnPause.Enabled = true;
            btnPause.Text = "暂停";
            btnStop.Enabled = true;
            numTrain.Enabled = numRest.Enabled = numSets.Enabled = false;
            tmr.Start();
            UpdateUI();
        }

        void TogglePause()
        {
            if (phase == Phase.Training || phase == Phase.Resting)
            {
                phase = Phase.Paused;
                btnPause.Text = "继续";
                lblPhase.Text = "已暂停";
            }
            else if (phase == Phase.Paused)
            {
                // 恢复：重新计算阶段结束时间
                phaseEnd = DateTime.Now.AddSeconds(remainSec);
                phase = setNum < totalSets && lastPhaseWasRest ? Phase.Resting : Phase.Training;
                btnPause.Text = "暂停";
                lblPhase.Text = phase == Phase.Training ? "训练中…" : "休息中…";
            }
            UpdateUI();
        }

        bool lastPhaseWasRest;

        void ResetAll()
        {
            tmr.Stop();
            sw.Reset();
            phase = Phase.Idle;
            setNum = 1;
            btnStart.Enabled = true;
            btnPause.Enabled = false;
            btnStop.Enabled = false;
            numTrain.Enabled = numRest.Enabled = numSets.Enabled = true;
            lblPhase.Text = "就绪，点击「开始训练」";
            lblPhase.ForeColor = Color.DarkSlateBlue;
            lblBig.Text = FormatSec((int)numTrain.Value);
            lblBig.ForeColor = Color.SteelBlue;
            lblSet.Text = "第 0 / 0 组";
            pnProgress.SetProgress(0, Color.SteelBlue);
        }

        void Tick()
        {
            if (phase == Phase.Paused) { UpdateUI(); return; }
            double left = (phaseEnd - DateTime.Now).TotalSeconds;
            remainSec = (int)Math.Ceiling(left);
            if (left <= 0)
            {
                if (phase == Phase.Training)
                {
                    Beep();
                    lastPhaseWasRest = true;
                    if (setNum >= totalSets)
                    {
                        Finish();
                        return;
                    }
                    phase = Phase.Resting;
                    remainSec = restSec;
                    phaseEnd = DateTime.Now.AddSeconds(restSec);
                }
                else if (phase == Phase.Resting)
                {
                    Beep();
                    lastPhaseWasRest = false;
                    setNum++;
                    phase = Phase.Training;
                    remainSec = trainSec;
                    phaseEnd = DateTime.Now.AddSeconds(trainSec);
                }
            }
            UpdateUI();
        }

        void Beep()
        {
            try
            {
                Console.Beep(880, 400);
                Console.Beep(1175, 400);
                SystemSounds.Exclamation.Play();
            }
            catch { /* 蜂鸣失败忽略 */ }
        }

        void Finish()
        {
            tmr.Stop();
            phase = Phase.Idle;
            Beep();
            btnStart.Enabled = true;
            btnPause.Enabled = false;
            btnStop.Enabled = false;
            numTrain.Enabled = numRest.Enabled = numSets.Enabled = true;
            lblPhase.Text = "训练完成！";
            lblPhase.ForeColor = Color.DarkGreen;
            lblBig.Text = "🎉";
            lblBig.ForeColor = Color.DarkGreen;
            double total = sw.Elapsed.TotalSeconds;
            lblSet.Text = string.Format("共 {0} 组，总用时 {1:mm\\:ss}（{2:F0} 秒）", totalSets, sw.Elapsed, total);
            pnProgress.SetProgress(1.0, Color.MediumSeaGreen);
            MessageBox.Show(string.Format("训练完成！\n\n完成组数：{0} 组\n总用时：{1:mm\\:ss}", totalSets, sw.Elapsed),
                "统计", MessageBoxButtons.OK, MessageBoxIcon.Information);
            sw.Reset();
        }

        void UpdateUI()
        {
            switch (phase)
            {
                case Phase.Training:
                    lblPhase.Text = string.Format("第 {0}/{1} 组 · 训练中…", setNum, totalSets);
                    lblPhase.ForeColor = Color.SteelBlue;
                    lblBig.ForeColor = Color.SteelBlue;
                    lblBig.Text = FormatSec(remainSec);
                    lblSet.Text = string.Format("第 {0} / {1} 组", setNum, totalSets);
                    double frac = 1.0 - remainSec / (double)Math.Max(trainSec, 1);
                    double overall = ((setNum - 1) * (trainSec + restSec) + frac * trainSec) / (totalSets * (double)(trainSec + restSec));
                    pnProgress.SetProgress(overall, Color.SteelBlue);
                    break;
                case Phase.Resting:
                    lblPhase.Text = string.Format("第 {0}/{1} 组 · 休息，准备好下一组！", setNum, totalSets);
                    lblPhase.ForeColor = Color.Green;
                    lblBig.ForeColor = Color.Green; // 休息阶段变绿
                    lblBig.Text = FormatSec(remainSec);
                    double rf = 1.0 - remainSec / (double)Math.Max(restSec, 1);
                    double ov = ((setNum - 1) * (trainSec + restSec) + trainSec + rf * restSec) / (totalSets * (double)(trainSec + restSec));
                    pnProgress.SetProgress(ov, Color.MediumSeaGreen);
                    break;
                case Phase.Paused:
                    lblBig.Text = FormatSec(remainSec);
                    break;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            tmr.Stop();
            base.OnFormClosing(e);
        }
    }

    // 自绘进度条：训练蓝 / 休息绿
    public class ProgressPanel : Panel
    {
        double frac;
        Color c = Color.SteelBlue;

        public ProgressPanel() { DoubleBuffered = true; }

        public void SetProgress(double f, Color color)
        {
            frac = Math.Max(0, Math.Min(1, f));
            c = color;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.WhiteSmoke);
            using (var pen = new Pen(Color.Gainsboro))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            int w = (int)((Width - 2) * frac);
            if (w > 0)
            {
                using (var b = new SolidBrush(c))
                    g.FillRectangle(b, 1, 1, w, Height - 2);
            }
            using (var f = new Font("Microsoft YaHei UI", 8F))
            {
                string s = (frac * 100).ToString("F0") + "%";
                g.DrawString(s, f, Brushes.DimGray, Width / 2 - 14, Height / 2 - 8);
            }
        }
    }
}
