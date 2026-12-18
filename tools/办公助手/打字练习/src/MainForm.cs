using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TypingPractice
{
    internal class MainForm : Form
    {
        // 中文短文（100-200 字）
        private static readonly string[] ChinesePassages =
        {
            "效率不是把更多事情塞进一天，而是把真正重要的事情放进一天的开始。先列三件必须完成的任务，关掉不必要的通知，专注做完整件事再切换。小步快跑，及时复盘，比一次性熬夜冲刺更能带来稳定的进步。",
            "良好的文档习惯是团队协作的基石。写清楚背景、目标与边界，别人才能少问一遍、少改一版。命名统一、结构清晰、示例充分，几个月后回头看，你感谢的正是当初认真写下这些文字的自己。",
            "会议开始前明确议题和期望产出，结束时确认负责人与时间点。没有记录的会议很容易变成重复讨论。把结论写进共享文档，让缺席的人也能十分钟追上进度，这是对所有人时间的尊重。"
        };

        // 英文段落（150-300 字符）
        private static readonly string[] EnglishPassages =
        {
            "Practice makes progress, not perfection. Set a small goal, work in focused blocks, and take short breaks between them. The habit of steady daily effort beats sudden bursts of motivation.",
            "Clear writing saves time for everyone. Use short sentences, name the subject early, and remove words that add no meaning. If a paragraph can be split into two, it usually should be.",
            "Debugging is a skill of patience. Reproduce the problem, narrow the scope, and test one assumption at a time. Most bugs hide where nobody thought to look first, so question the obvious."
        };

        private const int TimeLimitSeconds = 60;
        private static readonly Color ColorCorrect = Color.Green;
        private static readonly Color ColorWrong = Color.Red;
        private static readonly Color ColorUntyped = Color.Black;

        private readonly ComboBox cboMode = new ComboBox();
        private readonly Button btnRestart = new Button();
        private readonly Button btnNext = new Button();
        private readonly RichTextBox rtbTarget = new RichTextBox();
        private readonly TextBox txtInput = new TextBox();
        private readonly Label lblSpeed = new Label();
        private readonly Label lblAccuracy = new Label();
        private readonly Label lblTime = new Label();
        private readonly Label lblProgress = new Label();
        private readonly Stopwatch stopwatch = new Stopwatch();
        private readonly Timer uiTimer = new Timer();

        private string target = "";
        private bool finished;
        private bool timeUp;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "打字练习";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(720, 520);
            Size = new Size(820, 600);

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(8, 8, 8, 8),
                AutoSize = true,
                WrapContents = false
            };
            top.Controls.Add(new Label { Text = "模式:", AutoSize = true, Padding = new Padding(0, 6, 4, 0) });
            cboMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cboMode.Width = 260;
            cboMode.Items.AddRange(new object[]
            {
                "中文 · 第 1 篇", "中文 · 第 2 篇", "中文 · 第 3 篇",
                "英文 · 第 1 段", "英文 · 第 2 段", "英文 · 第 3 段",
                "限时 60 秒（随机短文）"
            });
            cboMode.SelectedIndex = 0;
            cboMode.SelectedIndexChanged += (s, e) => LoadPassage();
            btnRestart.Text = "重新开始";
            btnRestart.AutoSize = true;
            btnRestart.Click += (s, e) => LoadPassage();
            btnNext.Text = "换一篇";
            btnNext.AutoSize = true;
            btnNext.Click += OnNextPassage;
            top.Controls.Add(cboMode);
            top.Controls.Add(btnRestart);
            top.Controls.Add(btnNext);

            rtbTarget.Dock = DockStyle.Top;
            rtbTarget.Height = 170;
            rtbTarget.ReadOnly = true;
            rtbTarget.BackColor = Color.White;
            rtbTarget.Font = new Font("Microsoft YaHei UI", 12F);
            rtbTarget.ScrollBars = RichTextBoxScrollBars.Vertical;

            txtInput.Dock = DockStyle.Top;
            txtInput.Multiline = true;
            txtInput.Height = 120;
            txtInput.Font = new Font("Microsoft YaHei UI", 12F);
            txtInput.ScrollBars = ScrollBars.Vertical;
            txtInput.TextChanged += OnInputChanged;

            var stats = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 4,
                RowCount = 1,
                Height = 64,
                Padding = new Padding(8)
            };
            for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            lblSpeed.Font = lblAccuracy.Font = lblTime.Font = lblProgress.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
            lblSpeed.Text = "速度：0"; lblSpeed.TextAlign = ContentAlignment.MiddleLeft;
            lblAccuracy.Text = "正确率：--"; lblAccuracy.TextAlign = ContentAlignment.MiddleLeft;
            lblTime.Text = "已用时间：0.0s"; lblTime.TextAlign = ContentAlignment.MiddleLeft;
            lblProgress.Text = "进度：0%"; lblProgress.TextAlign = ContentAlignment.MiddleLeft;
            stats.Controls.Add(lblSpeed, 0, 0);
            stats.Controls.Add(lblAccuracy, 1, 0);
            stats.Controls.Add(lblTime, 2, 0);
            stats.Controls.Add(lblProgress, 3, 0);

            var bottom = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                Text = "在下方输入框中对照上方文本输入；绿色=正确，红色=错误。输入完成自动判卷。",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray
            };

            Controls.Add(stats);
            Controls.Add(txtInput);
            Controls.Add(rtbTarget);
            Controls.Add(top);
            Controls.Add(bottom);

            uiTimer.Interval = 200;
            uiTimer.Tick += OnUiTimer;
            LoadPassage();
        }

        private bool IsEnglishMode
        {
            get { return cboMode.SelectedIndex >= 3 && cboMode.SelectedIndex <= 5; }
        }

        private void LoadPassage()
        {
            int idx = cboMode.SelectedIndex;
            if (idx <= 2) target = ChinesePassages[idx];
            else if (idx <= 5) target = EnglishPassages[idx - 3];
            else
            {
                var rnd = new Random();
                target = rnd.Next(2) == 0 ? ChinesePassages[rnd.Next(ChinesePassages.Length)]
                                          : EnglishPassages[rnd.Next(EnglishPassages.Length)];
            }
            rtbTarget.Text = target;
            txtInput.Text = "";
            finished = false;
            timeUp = false;
            stopwatch.Reset();
            uiTimer.Stop();
            UpdateStats();
            txtInput.Focus();
        }

        private void OnNextPassage(object sender, EventArgs e)
        {
            int idx = cboMode.SelectedIndex;
            if (idx <= 2) cboMode.SelectedIndex = (idx + 1) % 3;
            else if (idx <= 5) cboMode.SelectedIndex = 3 + (idx - 3 + 1) % 3;
            else LoadPassage(); // 限时模式：随机换一篇
        }

        private void OnInputChanged(object sender, EventArgs e)
        {
            if (finished || timeUp) return;
            if (!stopwatch.IsRunning && txtInput.Text.Length > 0)
                stopwatch.Start();
            if (stopwatch.IsRunning) uiTimer.Start();

            UpdateColors();
            UpdateStats();

            if (txtInput.Text.Length >= target.Length)
                Finish(false);
        }

        // 逐字着色：正确绿、错误红、未输入黑
        private void UpdateColors()
        {
            string input = txtInput.Text;
            rtbTarget.SelectAll();
            rtbTarget.SelectionColor = ColorUntyped;
            rtbTarget.DeselectAll();
            int n = Math.Min(input.Length, target.Length);
            for (int i = 0; i < n; i++)
            {
                rtbTarget.Select(i, 1);
                rtbTarget.SelectionColor = input[i] == target[i] ? ColorCorrect : ColorWrong;
            }
            rtbTarget.SelectionLength = 0;
        }

        private void OnUiTimer(object sender, EventArgs e)
        {
            UpdateStats();
            if (cboMode.SelectedIndex == 6 && stopwatch.Elapsed.TotalSeconds >= TimeLimitSeconds && !finished && !timeUp)
                Finish(true);
        }

        private int CountCorrect(string input)
        {
            int n = Math.Min(input.Length, target.Length);
            int correct = 0;
            for (int i = 0; i < n; i++)
                if (input[i] == target[i]) correct++;
            return correct;
        }

        private void UpdateStats()
        {
            string input = txtInput.Text;
            double minutes = stopwatch.Elapsed.TotalMinutes;
            int typed = Math.Min(input.Length, target.Length);
            int correct = CountCorrect(input);

            double speed;
            if (IsEnglishMode)
                speed = minutes > 0 ? (correct / 5.0) / minutes : 0; // WPM：5 字符 = 1 词
            else
                speed = minutes > 0 ? correct / minutes : 0;

            lblSpeed.Text = IsEnglishMode
                ? "速度：" + speed.ToString("F1") + " WPM"
                : "速度：" + speed.ToString("F1") + " 字/分钟";
            lblAccuracy.Text = typed > 0
                ? "正确率：" + (100.0 * correct / typed).ToString("F1") + "%"
                : "正确率：--";
            lblTime.Text = "已用时间：" + stopwatch.Elapsed.TotalSeconds.ToString("F1") + "s";
            if (cboMode.SelectedIndex == 6)
            {
                double remain = Math.Max(0, TimeLimitSeconds - stopwatch.Elapsed.TotalSeconds);
                lblTime.Text = "剩余时间：" + remain.ToString("F1") + "s";
            }
            int progress = target.Length == 0 ? 0 : (int)(100.0 * Math.Min(input.Length, target.Length) / target.Length);
            lblProgress.Text = "进度：" + progress + "%";
        }

        private void Finish(bool byTime)
        {
            finished = true;
            timeUp = byTime;
            uiTimer.Stop();
            stopwatch.Stop();
            UpdateStats();

            string input = txtInput.Text;
            int typed = Math.Min(input.Length, target.Length);
            int correct = CountCorrect(input);
            double minutes = stopwatch.Elapsed.TotalMinutes;
            double speed = IsEnglishMode
                ? (minutes > 0 ? (correct / 5.0) / minutes : 0)
                : (minutes > 0 ? correct / minutes : 0);
            double accuracy = typed > 0 ? 100.0 * correct / typed : 0;

            string title = byTime ? "时间到！" : (input.Length >= target.Length ? "练习完成！" : "练习结束");
            string verdict;
            if (IsEnglishMode)
                verdict = speed >= 40 ? "手速惊人，办公效率拉满！" : speed >= 25 ? "不错，继续巩固！" : "多练几次就会更快。";
            else
                verdict = speed >= 40 ? "非常熟练！" : speed >= 20 ? "不错，继续巩固！" : "多练几次就会更快。";

            MessageBox.Show(this,
                string.Format("{0}\n\n速度：{1}\n正确率：{2:F1}%\n用时：{3:F1} 秒\n进度：{4:F0}%\n\n{5}",
                    title,
                    IsEnglishMode ? speed.ToString("F1") + " WPM" : speed.ToString("F1") + " 字/分钟",
                    accuracy,
                    stopwatch.Elapsed.TotalSeconds,
                    100.0 * typed / Math.Max(1, target.Length),
                    verdict),
                "成绩", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            uiTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}
