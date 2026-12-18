using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace Pomodoro
{
    public class MainForm : Form
    {
        private enum Mode { Work, Rest }

        private readonly Button _btnP25 = new Button();
        private readonly Button _btnP45 = new Button();
        private readonly Button _btnP15 = new Button();
        private readonly NumericUpDown _numCustom = new NumericUpDown();
        private readonly Button _btnCustom = new Button();
        private readonly RadioButton _rdoWork = new RadioButton();
        private readonly RadioButton _rdoRest = new RadioButton();
        private readonly Label _lblMode = new Label();
        private readonly Label _lblTime = new Label();
        private readonly Button _btnStart = new Button();
        private readonly Button _btnPause = new Button();
        private readonly Button _btnReset = new Button();
        private readonly CheckBox _chkTopMost = new CheckBox();
        private readonly CheckBox _chkAutoRest = new CheckBox();
        private readonly Label _lblToday = new Label();
        private readonly Timer _tick = new Timer();
        private readonly string _statsFile;

        private Mode _mode = Mode.Work;
        private TimeSpan _duration = TimeSpan.FromMinutes(25);
        private TimeSpan _remaining = TimeSpan.FromMinutes(25);
        private DateTime _endAt;
        private bool _running;
        private int _todayCount;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            _statsFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "Pomodoro", "stats.txt");
            try { Directory.CreateDirectory(Path.GetDirectoryName(_statsFile)); } catch { }

            SetupUi();
            LoadStats();
            UpdateTodayLabel();
            UpdateTimeLabel();
            UpdateModeLabel();
        }

        private void SetupUi()
        {
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "番茄钟计时器";
            ClientSize = new Size(436, 300);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            _btnP25.Location = new Point(12, 10);
            _btnP25.Size = new Size(72, 28);
            _btnP25.Text = "25 分钟";
            _btnP25.Click += (s, e) => SetDuration(25, Mode.Work);

            _btnP45.Location = new Point(90, 10);
            _btnP45.Size = new Size(72, 28);
            _btnP45.Text = "45 分钟";
            _btnP45.Click += (s, e) => SetDuration(45, Mode.Work);

            _btnP15.Location = new Point(168, 10);
            _btnP15.Size = new Size(110, 28);
            _btnP15.Text = "15 分钟休息";
            _btnP15.Click += (s, e) => SetDuration(15, Mode.Rest);

            var lblCustom = new Label { Text = "自定义：", Location = new Point(292, 17), AutoSize = true };
            _numCustom.Location = new Point(348, 13);
            _numCustom.Size = new Size(46, 24);
            _numCustom.Minimum = 1;
            _numCustom.Maximum = 180;
            _numCustom.Value = 30;
            _btnCustom.Location = new Point(398, 10);
            _btnCustom.Size = new Size(30, 28);
            _btnCustom.Text = "设";
            _btnCustom.Click += (s, e) =>
                SetDuration((int)_numCustom.Value, _rdoRest.Checked ? Mode.Rest : Mode.Work);

            _rdoWork.Text = "工作模式";
            _rdoWork.Location = new Point(12, 46);
            _rdoWork.AutoSize = true;
            _rdoWork.Checked = true;
            _rdoRest.Text = "休息模式";
            _rdoRest.Location = new Point(100, 46);
            _rdoRest.AutoSize = true;

            _lblMode.Location = new Point(0, 76);
            _lblMode.Size = new Size(436, 24);
            _lblMode.TextAlign = ContentAlignment.MiddleCenter;
            _lblMode.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);

            _lblTime.Location = new Point(0, 100);
            _lblTime.Size = new Size(436, 76);
            _lblTime.TextAlign = ContentAlignment.MiddleCenter;
            _lblTime.Font = new Font("Consolas", 40F, FontStyle.Bold); // 等宽，数字跳动不抖

            _btnStart.Location = new Point(86, 186);
            _btnStart.Size = new Size(84, 34);
            _btnStart.Text = "开始";
            _btnStart.Click += (s, e) => StartRun();

            _btnPause.Location = new Point(176, 186);
            _btnPause.Size = new Size(84, 34);
            _btnPause.Text = "暂停";
            _btnPause.Click += (s, e) => PauseRun();

            _btnReset.Location = new Point(266, 186);
            _btnReset.Size = new Size(84, 34);
            _btnReset.Text = "重置";
            _btnReset.Click += (s, e) => ResetRun();

            _chkTopMost.Text = "窗口置顶";
            _chkTopMost.Location = new Point(12, 232);
            _chkTopMost.AutoSize = true;
            _chkTopMost.CheckedChanged += (s, e) => { TopMost = _chkTopMost.Checked; };

            _chkAutoRest.Text = "完成后自动进入 5 分钟休息";
            _chkAutoRest.Location = new Point(100, 232);
            _chkAutoRest.AutoSize = true;
            _chkAutoRest.Checked = true;

            _lblToday.Location = new Point(12, 264);
            _lblToday.AutoSize = true;
            _lblToday.ForeColor = Color.DimGray;

            Controls.AddRange(new Control[]
            {
                _btnP25, _btnP45, _btnP15, lblCustom, _numCustom, _btnCustom,
                _rdoWork, _rdoRest, _lblMode, _lblTime,
                _btnStart, _btnPause, _btnReset,
                _chkTopMost, _chkAutoRest, _lblToday
            });

            _tick.Interval = 250;
            _tick.Tick += TickTick;
            UpdateButtons();
        }

        // ----- 计时控制 -----
        private void SetDuration(int minutes, Mode mode)
        {
            _mode = mode;
            _duration = TimeSpan.FromMinutes(minutes);
            if (!_running)
            {
                _remaining = _duration;
                UpdateTimeLabel();
            }
            _rdoWork.Checked = mode == Mode.Work;
            _rdoRest.Checked = mode == Mode.Rest;
            UpdateModeLabel();
        }

        private void StartRun()
        {
            if (_running || _remaining <= TimeSpan.Zero) return;
            _running = true;
            _endAt = DateTime.Now + _remaining;
            _tick.Start();
            UpdateButtons();
            UpdateModeLabel();
        }

        private void PauseRun()
        {
            if (!_running) return;
            _running = false;
            _remaining = _endAt - DateTime.Now; // 保留剩余时间
            if (_remaining < TimeSpan.Zero) _remaining = TimeSpan.Zero;
            _tick.Stop();
            UpdateButtons();
        }

        private void ResetRun()
        {
            _running = false;
            _tick.Stop();
            _remaining = _duration;
            UpdateTimeLabel();
            UpdateButtons();
        }

        private void TickTick(object sender, EventArgs e)
        {
            if (!_running) return;
            _remaining = _endAt - DateTime.Now;
            if (_remaining <= TimeSpan.Zero)
            {
                _remaining = TimeSpan.Zero;
                UpdateTimeLabel();
                Finish();
                return;
            }
            UpdateTimeLabel();
        }

        private void Finish()
        {
            _running = false;
            _tick.Stop();
            try { SystemSounds.Exclamation.Play(); } catch { }
            bool wasWork = _mode == Mode.Work;
            if (wasWork)
            {
                IncrementToday();
                ShowReminder("番茄完成！休息一下吧 🍅");
                if (_chkAutoRest.Checked)
                {
                    SetDuration(5, Mode.Rest);
                    StartRun(); // 自动进入 5 分钟休息倒计时
                    return;
                }
            }
            else
            {
                ShowReminder("休息结束！继续工作吧");
            }
            _remaining = _duration;
            UpdateTimeLabel();
            UpdateButtons();
            UpdateModeLabel();
        }

        private void ShowReminder(string msg)
        {
            using (var dlg = new ReminderForm(msg))
            {
                dlg.ShowDialog(this);
            }
        }

        private void UpdateButtons()
        {
            _btnStart.Text = _remaining < _duration && _remaining > TimeSpan.Zero && !_running ? "继续" : "开始";
            _btnStart.Enabled = !_running;
            _btnPause.Enabled = _running;
        }

        private void UpdateTimeLabel()
        {
            int totalSec = (int)Math.Ceiling(_remaining.TotalSeconds);
            _lblTime.Text = (totalSec / 60).ToString("00") + ":" + (totalSec % 60).ToString("00");
            UpdateButtons();
        }

        private void UpdateModeLabel()
        {
            if (_mode == Mode.Work)
            {
                _lblMode.Text = _running ? "工作中…" : "工作模式";
                _lblMode.ForeColor = Color.Tomato;
            }
            else
            {
                _lblMode.Text = _running ? "休息中…" : "休息模式";
                _lblMode.ForeColor = Color.SeaGreen;
            }
        }

        // ----- 今日统计 -----
        private void UpdateTodayLabel()
        {
            _lblToday.Text = "今日完成 " + _todayCount + " 个番茄";
        }

        private void LoadStats()
        {
            try
            {
                if (!File.Exists(_statsFile)) return;
                string today = DateTime.Today.ToString("yyyy-MM-dd");
                foreach (string line in File.ReadAllLines(_statsFile))
                {
                    string[] parts = line.Trim().Split(' ');
                    if (parts.Length == 2 && parts[0] == today)
                    {
                        int v;
                        if (int.TryParse(parts[1], out v)) _todayCount = v;
                    }
                }
            }
            catch { } // 统计损坏时忽略
        }

        private void IncrementToday()
        {
            _todayCount++;
            UpdateTodayLabel();
            try
            {
                // 每行「yyyy-MM-dd 计数」，重写时保留历史行
                string today = DateTime.Today.ToString("yyyy-MM-dd");
                var lines = new List<string>();
                if (File.Exists(_statsFile))
                {
                    foreach (string line in File.ReadAllLines(_statsFile))
                        if (!string.IsNullOrWhiteSpace(line) && !line.Trim().StartsWith(today))
                            lines.Add(line.Trim());
                }
                lines.Add(today + " " + _todayCount);
                File.WriteAllText(_statsFile, string.Join(Environment.NewLine, lines) + Environment.NewLine);
            }
            catch { } // 保存失败不影响计时
        }
    }
}
