using System;
using System.Drawing;
using System.Windows.Forms;

namespace Teleprompter
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class MainForm : Form
    {
        TextBox _txtScript;
        NumericUpDown _numSpeed, _numFont;
        CheckBox _chkVertical, _chkMirror;
        Timer _timer;
        Form _tele;
        Panel _telePanel;
        Label _teleText;
        bool _running;
        float _pos;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "桌面提词器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(620, 480);

            var top = new Panel { Dock = DockStyle.Top, Height = 150, Padding = new Padding(8) };
            _txtScript = new TextBox { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, Font = new Font("Microsoft YaHei UI", 11F), Text = "在这里粘贴需要提词的文稿……\r\n点击「开始提词」后弹出置顶悬浮字幕条，文字将匀速向上滚动。\r\n悬浮条底部可拖动速度滑块与暂停。" };
            var row = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 72, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 6, 0, 0) };
            _numSpeed = new NumericUpDown { Width = 60, Minimum = 5, Maximum = 300, Value = 40 };
            _numFont = new NumericUpDown { Width = 60, Minimum = 12, Maximum = 96, Value = 36 };
            _chkVertical = new CheckBox { Text = "竖排窗口", AutoSize = true, Padding = new Padding(4, 10, 0, 0) };
            _chkMirror = new CheckBox { Text = "镜像模式（拍摄反射用）", AutoSize = true, Padding = new Padding(4, 10, 0, 0) };
            var btnStart = new Button { Text = "开始提词", Width = 110, Height = 34, BackColor = Color.FromArgb(70, 130, 220), ForeColor = Color.White };
            var btnClear = new Button { Text = "清空文稿", Width = 80, Height = 34 };
            row.Controls.Add(new Label { Text = "速度:", AutoSize = true, Padding = new Padding(0, 12, 0, 0) });
            row.Controls.Add(_numSpeed);
            row.Controls.Add(new Label { Text = "字号:", AutoSize = true, Padding = new Padding(0, 12, 0, 0) });
            row.Controls.Add(_numFont);
            row.Controls.Add(_chkVertical);
            row.Controls.Add(_chkMirror);
            row.Controls.Add(btnStart);
            row.Controls.Add(btnClear);

            top.Controls.Add(_txtScript);
            top.Controls.Add(row);
            btnStart.BringToFront();

            Controls.Add(top);

            btnStart.Click += (s, e) => { if (_tele == null || _tele.IsDisposed) StartTele(); else StopTele(); };
            btnClear.Click += (s, e) => _txtScript.Clear();

            _timer = new Timer { Interval = 40 };
            _timer.Tick += (s, e) => TickScroll();

            FormClosing += (s, e) => { _timer.Stop(); if (_tele != null && !_tele.IsDisposed) _tele.Dispose(); };
        }

        void StartTele()
        {
            if (_txtScript.Text.Trim().Length == 0) { MessageBox.Show("请先粘贴文稿。", "提示"); return; }
            bool vertical = _chkVertical.Checked;
            _tele = new Form
            {
                Text = "提词器",
                FormBorderStyle = FormBorderStyle.None,
                TopMost = true,
                ShowInTaskbar = false,
                BackColor = Color.Black,
                KeyPreview = true,
                Width = vertical ? 220 : Screen.PrimaryScreen.WorkingArea.Width - 80,
                Height = vertical ? 420 : 150,
                StartPosition = FormStartPosition.CenterScreen,
                Opacity = 0.92
            };
            _telePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
            _teleText = new Label
            {
                Text = _txtScript.Text,
                Font = new Font("Microsoft YaHei UI", (float)_numFont.Value),
                ForeColor = Color.FromArgb(230, 240, 60),
                AutoSize = false,
                BackColor = Color.Transparent,
                Width = vertical ? _tele.ClientSize.Width - 20 : _tele.ClientSize.Width * 2,
                Height = 10000,
                Location = vertical ? new Point(10, _tele.ClientSize.Height) : new Point(0, _tele.ClientSize.Height),
                TextAlign = vertical ? ContentAlignment.TopLeft : ContentAlignment.MiddleLeft
            };
            _telePanel.Controls.Add(_teleText);
            _tele.Controls.Add(_telePanel);

            _pos = _tele.ClientSize.Height;
            _timer.Start();
            _running = true;
            _tele.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) StopTele();
                if (e.KeyCode == Keys.Space) { _running = !_running; e.Handled = true; }
            };
            _tele.Click += (s, e) => { _running = !_running; };
            _tele.MouseWheel += (s, e) => { _pos += e.Delta * 1.5f; };
            _tele.Show();
        }

        void TickScroll()
        {
            if (_tele == null || _tele.IsDisposed) { _timer.Stop(); return; }
            if (!_running) return;
            float speed = (float)_numSpeed.Value / 25f;
            if (_chkVertical.Checked)
            {
                _pos -= speed;
                _teleText.Location = new Point(_teleText.Location.X, (int)_pos);
                if (_pos < -_teleText.Height) StopTele();
            }
            else
            {
                _pos += speed * 4f;
                _teleText.Location = new Point(_tele.ClientSize.Width - (int)_pos, _teleText.Location.Y);
                if (_pos > _teleText.Width + _tele.ClientSize.Width) StopTele();
            }
        }

        void StopTele()
        {
            _timer.Stop();
            if (_tele != null && !_tele.IsDisposed) _tele.Close();
        }
    }
}
