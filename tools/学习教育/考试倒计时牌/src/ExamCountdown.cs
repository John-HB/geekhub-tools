using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ExamCountdown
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

    internal class Exam { public string Name; public DateTime Target; }

    internal class MainForm : Form
    {
        readonly string _file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "考试倒计时牌", "exams.txt");
        List<Exam> _exams = new List<Exam>();
        ComboBox _cmb;
        Label _lblBig;
        Timer _timer;
        bool _redTheme = true;
        Form _full;
        Button _btnFull;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "考试倒计时牌";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(640, 320);

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 8, 0, 0) };
            _cmb = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Microsoft YaHei UI", 10F) };
            var btnAdd = new Button { Text = "添加考试", Width = 80, Height = 27 };
            var btnDel = new Button { Text = "删除", Width = 60, Height = 27 };
            var btnTheme = new Button { Text = "主题切换", Width = 80, Height = 27 };
            _btnFull = new Button { Text = "全屏显示", Width = 80, Height = 27 };
            top.Controls.AddRange(new Control[] { _cmb, btnAdd, btnDel, btnTheme, _btnFull });

            _lblBig = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 28F, FontStyle.Bold) };

            Controls.Add(_lblBig);
            Controls.Add(top);

            btnAdd.Click += (s, e) => AddExam();
            btnDel.Click += (s, e) => DelExam();
            btnTheme.Click += (s, e) => { _redTheme = !_redTheme; ApplyTheme(); };
            _btnFull.Click += (s, e) => ToggleFull();
            _cmb.SelectedIndexChanged += (s, e) => ApplyTheme();

            _timer = new Timer { Interval = 1000 };
            _timer.Tick += (s, e) => UpdateDisplay();
            _timer.Start();

            LoadExams();
            if (_exams.Count == 0)
                _exams.Add(new Exam { Name = "期末考试", Target = DateTime.Today.AddDays(30).AddHours(9) });
            RefreshCombo();
            ApplyTheme();
        }

        void AddExam()
        {
            var nameForm = new Form { Text = "添加考试", Size = new Size(360, 220), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, Font = Font };
            var lbl1 = new Label { Text = "考试名称：", Location = new Point(16, 18), AutoSize = true };
            var txtName = new TextBox { Location = new Point(96, 14), Width = 220, Text = "模拟考试" };
            var lbl2 = new Label { Text = "开始时间：", Location = new Point(16, 56), AutoSize = true };
            var dtp = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", ShowUpDown = true, Location = new Point(96, 52), Width = 160, Value = DateTime.Today.AddDays(7).AddHours(9) };
            var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(110, 110), Width = 90, Height = 32 };
            var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(220, 110), Width = 90, Height = 32 };
            nameForm.Controls.AddRange(new Control[] { lbl1, txtName, lbl2, dtp, ok, cancel });
            nameForm.AcceptButton = ok;
            if (nameForm.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(txtName.Text))
            {
                _exams.Add(new Exam { Name = txtName.Text.Trim(), Target = dtp.Value });
                SaveExams();
                RefreshCombo();
            }
        }

        void DelExam()
        {
            if (_cmb.SelectedIndex < 0) return;
            if (MessageBox.Show("确定删除「" + _exams[_cmb.SelectedIndex].Name + "」？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _exams.RemoveAt(_cmb.SelectedIndex);
            SaveExams();
            RefreshCombo();
        }

        void RefreshCombo()
        {
            _cmb.Items.Clear();
            foreach (var ex in _exams) _cmb.Items.Add(ex.Name + "（" + ex.Target.ToString("MM-dd HH:mm") + "）");
            if (_exams.Count > 0) _cmb.SelectedIndex = 0;
            UpdateDisplay();
        }

        Exam Current { get { return _cmb.SelectedIndex >= 0 && _cmb.SelectedIndex < _exams.Count ? _exams[_cmb.SelectedIndex] : null; } }

        void UpdateDisplay()
        {
            var ex = Current;
            if (ex == null) { _lblBig.Text = "点击「添加考试」创建倒计时"; return; }
            var span = ex.Target - DateTime.Now;
            if (span.TotalSeconds <= 0)
            {
                _lblBig.Text = ex.Name + " 已开始！";
                return;
            }
            _lblBig.Text = string.Format("距 {0}\r\n还有 {1} 天 {2:00}:{3:00}:{4:00}", ex.Name, (int)span.TotalDays, span.Hours, span.Minutes, span.Seconds);
            if (_full != null && !_full.IsDisposed) _full.Controls[0].Text = _lblBig.Text;
        }

        void ApplyTheme()
        {
            if (_redTheme)
            {
                BackColor = Color.FromArgb(190, 40, 40);
                _lblBig.ForeColor = Color.White;
            }
            else
            {
                BackColor = Color.FromArgb(245, 246, 248);
                _lblBig.ForeColor = Color.FromArgb(50, 60, 90);
            }
        }

        void ToggleFull()
        {
            var ex = Current;
            if (_full == null || _full.IsDisposed)
            {
                _full = new Form
                {
                    FormBorderStyle = FormBorderStyle.None,
                    WindowState = FormWindowState.Maximized,
                    KeyPreview = true,
                    BackColor = BackColor
                };
                var lbl = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 60F, FontStyle.Bold), ForeColor = _lblBig.ForeColor };
                _full.Controls.Add(lbl);
                _full.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) _full.Close(); };
                _full.Click += (s, e) => _full.Close();
                _full.Show();
                _btnFull.Text = "退出全屏";
            }
            else
            {
                _full.Close();
                _btnFull.Text = "全屏显示";
            }
            UpdateDisplay();
        }

        void SaveExams()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_file));
                var sb = new StringBuilder();
                foreach (var ex in _exams) sb.Append(ex.Name.Replace('\t', ' ')).Append('\t').Append(ex.Target.ToString("yyyy-MM-dd HH:mm:ss")).Append('\n');
                File.WriteAllText(_file, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        void LoadExams()
        {
            try
            {
                if (!File.Exists(_file)) return;
                foreach (var line in File.ReadAllLines(_file, new UTF8Encoding(false)))
                {
                    var p = line.Split('\t');
                    DateTime dt;
                    if (p.Length < 2 || !DateTime.TryParse(p[1], out dt)) continue;
                    _exams.Add(new Exam { Name = p[0], Target = dt });
                }
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _timer.Stop();
            base.OnFormClosing(e);
        }
    }
}
