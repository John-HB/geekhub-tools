using System;
using System.Drawing;
using System.Windows.Forms;

namespace LunarQuery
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
        DateTimePicker _dtp;
        Label _lblResult, _lblFestival;
        TableLayoutPanel _grid;
        Label _lblMonthTitle;
        int _viewYear, _viewMonth;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "农历查询";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(700, 620);

            var top = new Panel { Dock = DockStyle.Top, Height = 168, Padding = new Padding(10) };
            var row = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, FlowDirection = FlowDirection.LeftToRight };
            row.Controls.Add(new Label { Text = "选择日期：", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _dtp = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130, Value = DateTime.Today };
            row.Controls.Add(_dtp);
            var btnToday = new Button { Text = "回到今天", Width = 90, Height = 27 };
            row.Controls.Add(btnToday);
            _dtp.ValueChanged += (s, e) => UpdateDate();

            _lblResult = new Label { Dock = DockStyle.Top, Height = 64, Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), ForeColor = Color.FromArgb(160, 40, 40), TextAlign = ContentAlignment.MiddleCenter };
            _lblFestival = new Label { Dock = DockStyle.Top, Height = 26, Font = new Font("Microsoft YaHei UI", 10F), ForeColor = Color.FromArgb(200, 120, 20), TextAlign = ContentAlignment.MiddleCenter };

            top.Controls.Add(_lblFestival);
            top.Controls.Add(_lblResult);
            top.Controls.Add(row);
            row.BringToFront();

            var calHead = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(10, 4, 10, 0) };
            var btnPrev = new Button { Text = "◀", Width = 40, Height = 26, Location = new Point(10, 4) };
            var btnNext = new Button { Text = "▶", Width = 40, Height = 26, Location = new Point(620, 4) };
            var btnCur = new Button { Text = "当月", Width = 60, Height = 26, Location = new Point(320, 4) };
            _lblMonthTitle = new Label { Text = "", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), AutoSize = false, Width = 240, Height = 26, Location = new Point(230, 4), TextAlign = ContentAlignment.MiddleCenter };
            calHead.Controls.AddRange(new Control[] { btnPrev, btnNext, _lblMonthTitle, btnCur });

            _grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 7, BackColor = Color.White, Padding = new Padding(8) };
            for (int i = 0; i < 7; i++) _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28f));

            Controls.Add(_grid);
            Controls.Add(calHead);
            Controls.Add(top);

            btnPrev.Click += (s, e) => ShiftMonth(-1);
            btnNext.Click += (s, e) => ShiftMonth(1);
            btnCur.Click += (s, e) => { _viewYear = _dtp.Value.Year; _viewMonth = _dtp.Value.Month; BuildGrid(); };
            _dtp.ValueChanged += (s, e) => { _viewYear = _dtp.Value.Year; _viewMonth = _dtp.Value.Month; BuildGrid(); };
            btnToday.Click += (s, e) => _dtp.Value = DateTime.Today;

            _viewYear = DateTime.Today.Year;
            _viewMonth = DateTime.Today.Month;
            UpdateDate();
            BuildGrid();
        }

        void ShiftMonth(int delta)
        {
            _viewMonth += delta;
            if (_viewMonth < 1) { _viewMonth = 12; _viewYear--; }
            if (_viewMonth > 12) { _viewMonth = 1; _viewYear++; }
            BuildGrid();
        }

        void UpdateDate()
        {
            try
            {
                var ld = LunarCore.FromSolarSimple(_dtp.Value);
                _lblResult.Text = ld.Full + "\r\n" + _dtp.Value.ToString("yyyy年MM月dd日 dddd");
                var fest = LunarCore.Festival(_dtp.Value);
                _lblFestival.Text = fest != null ? "🎈 " + fest : "";
            }
            catch (Exception ex)
            {
                _lblResult.Text = "转换失败：" + ex.Message;
                _lblFestival.Text = "";
            }
        }

        void BuildGrid()
        {
            _lblMonthTitle.Text = _viewYear + " 年 " + _viewMonth + " 月";
            _grid.Controls.Clear();
            _grid.RowStyles.Clear();
            for (int i = 0; i < 7; i++) _grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 7));

            string[] heads = { "日", "一", "二", "三", "四", "五", "六" };
            for (int i = 0; i < 7; i++)
                _grid.Controls.Add(new Label { Text = heads[i], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), BackColor = Color.FromArgb(235, 238, 242), Margin = new Padding(1) }, i, 0);

            var first = new DateTime(_viewYear, _viewMonth, 1);
            int days = DateTime.DaysInMonth(_viewYear, _viewMonth);
            int lead = (int)first.DayOfWeek;
            int cell = 1 + lead; // 行偏移
            int row0 = 1;
            for (int d = 1; d <= days; d++)
            {
                int idx = lead + d - 1;
                int r = idx / 7, c = idx % 7;
                var date = new DateTime(_viewYear, _viewMonth, d);
                var ld = LunarCore.FromSolarSimple(date);
                string lunarText = ld.Day == 1 ? ld.MonthName : ld.DayName;
                var fest = LunarCore.Festival(date);
                var pnl = new Panel { Dock = DockStyle.Fill, Margin = new Padding(1), BackColor = date.Date == DateTime.Today ? Color.FromArgb(255, 243, 205) : Color.White };
                var lblDay = new Label { Text = d.ToString(), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), Dock = DockStyle.Top, Height = 22, TextAlign = ContentAlignment.MiddleCenter, ForeColor = c == 0 ? Color.Firebrick : Color.FromArgb(50, 50, 50) };
                var lblLunar = new Label { Text = fest ?? lunarText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 8F), ForeColor = fest != null ? Color.FromArgb(200, 80, 10) : Color.Gray };
                pnl.Controls.Add(lblLunar);
                pnl.Controls.Add(lblDay);
                pnl.Click += (s, e) => { _dtp.Value = date; };
                lblLunar.Click += (s, e) => { _dtp.Value = date; };
                lblDay.Click += (s, e) => { _dtp.Value = date; };
                _grid.Controls.Add(pnl, c, row0 + r);
                cell++;
            }
        }
    }
}
