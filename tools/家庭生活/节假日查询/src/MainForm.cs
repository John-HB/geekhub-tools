using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace HolidayCal
{
    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; }
    }

    public class DayTag
    {
        public string Name;    // 节假日名或调休名
        public bool Off;       // 法定节假日（休息）
        public bool Work;      // 调休上班日
        public bool Predicted; // 预测（非官方）
    }

    public class MainForm : Form
    {
        private readonly Dictionary<DateTime, DayTag> _tags = new Dictionary<DateTime, DayTag>();
        private DbPanel _cal;
        private Label _lblTitle, _lblDetail, _lblNote;
        private int _year, _month;
        private DateTime? _selected;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "节假日查询";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(760, 760);
            MinimumSize = new Size(660, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BuildData();
            LoadOverride();
            BuildUi();
            _year = DateTime.Today.Year;
            _month = DateTime.Today.Month;
            _selected = DateTime.Today;
            UpdateHeader();
            UpdateDetail();
        }

        private static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "节假日查询");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        // ---------- 内嵌节假日数据 ----------
        private void AddOff(int y, int m, int d, int days, string name, bool predicted = false)
        {
            for (int i = 0; i < days; i++)
            {
                var t = new DateTime(y, m, d).AddDays(i);
                _tags[t] = new DayTag { Name = name, Off = true, Work = false, Predicted = predicted };
            }
        }

        private void AddWork(int y, int m, int d, string name, bool predicted = false)
        {
            _tags[new DateTime(y, m, d)] = new DayTag { Name = name, Off = false, Work = true, Predicted = predicted };
        }

        private void BuildData()
        {
            // 2024 年（官方已公布）
            AddOff(2024, 1, 1, 1, "元旦");
            AddOff(2024, 2, 10, 8, "春节");
            AddWork(2024, 2, 4, "春节调休");
            AddWork(2024, 2, 18, "春节调休");
            AddOff(2024, 4, 4, 3, "清明节");
            AddWork(2024, 4, 7, "清明节调休");
            AddOff(2024, 5, 1, 5, "劳动节");
            AddWork(2024, 4, 28, "劳动节调休");
            AddOff(2024, 6, 10, 1, "端午节");
            AddOff(2024, 9, 15, 3, "中秋节");
            AddWork(2024, 9, 14, "中秋节调休");
            AddOff(2024, 10, 1, 7, "国庆节");
            AddWork(2024, 9, 29, "国庆节调休");
            AddWork(2024, 10, 12, "国庆节调休");

            // 2025 年（官方已公布）
            AddOff(2025, 1, 1, 1, "元旦");
            AddOff(2025, 1, 28, 8, "春节");
            AddWork(2025, 1, 26, "春节调休");
            AddWork(2025, 2, 8, "春节调休");
            AddOff(2025, 4, 4, 3, "清明节");
            AddOff(2025, 5, 1, 5, "劳动节");
            AddWork(2025, 4, 27, "劳动节调休");
            AddOff(2025, 5, 31, 3, "端午节");
            AddOff(2025, 10, 1, 8, "中秋·国庆");
            AddWork(2025, 9, 28, "中秋国庆调休");
            AddWork(2025, 10, 11, "中秋国庆调休");

            // 2026 年：官方未公布，以下为预测，仅供参考（周末双休默认）
            AddOff(2026, 1, 1, 1, "元旦", true);
            AddOff(2026, 2, 15, 7, "春节", true);
            AddWork(2026, 2, 14, "春节调休", true);
            AddOff(2026, 4, 4, 3, "清明节", true);
            AddOff(2026, 5, 1, 3, "劳动节", true);
            AddOff(2026, 6, 19, 1, "端午节", true);
            AddOff(2026, 9, 25, 1, "中秋节", true);
            AddOff(2026, 10, 1, 3, "国庆节", true);
        }

        // 用户可编辑 holidays.txt 手动维护/覆盖官方安排
        private void LoadOverride()
        {
            try
            {
                string path = Path.Combine(DataDir, "holidays.txt");
                if (!File.Exists(path)) return;
                foreach (var line in File.ReadAllLines(path))
                {
                    var p = line.Split('|');
                    if (p.Length < 3) continue;
                    DateTime d;
                    if (!DateTime.TryParseExact(p[0].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out d)) continue;
                    bool off = p[1].Trim() == "休";
                    _tags[d] = new DayTag { Name = p[2].Trim(), Off = off, Work = !off, Predicted = false };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取 holidays.txt 失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------- UI ----------
        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 104 };
            var btnPrev = new Button { Text = "◀", Location = new Point(16, 14), Size = new Size(48, 34) };
            btnPrev.Click += (s, e) => { ShiftMonth(-1); };
            var btnNext = new Button { Text = "▶", Location = new Point(650, 14), Size = new Size(48, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnNext.Click += (s, e) => { ShiftMonth(1); };
            var btnToday = new Button { Text = "回到今天", Location = new Point(330, 14), Size = new Size(100, 34), Anchor = AnchorStyles.Top };
            btnToday.Click += (s, e) =>
            {
                _year = DateTime.Today.Year;
                _month = DateTime.Today.Month;
                _selected = DateTime.Today;
                UpdateHeader();
                UpdateDetail();
                _cal.Invalidate();
            };
            _lblTitle = new Label
            {
                Text = "",
                Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(300, 18),
                Anchor = AnchorStyles.Top
            };
            _lblNote = new Label { AutoSize = false, Size = new Size(740, 40), Location = new Point(12, 58), ForeColor = Color.Firebrick, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            top.Controls.AddRange(new Control[] { btnPrev, _lblTitle, btnNext, btnToday, _lblNote });

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 78 };
            _lblDetail = new Label
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 246, 250),
                Padding = new Padding(12, 10, 8, 4),
                Font = new Font("Microsoft YaHei UI", 10.5F)
            };
            bottom.Controls.Add(_lblDetail);

            _cal = new DbPanel { Dock = DockStyle.Fill, BackColor = Color.White };
            _cal.Paint += CalPaint;
            _cal.MouseClick += CalClick;
            _cal.Resize += (s, e) => _cal.Invalidate();

            Controls.Add(_cal);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void ShiftMonth(int delta)
        {
            _month += delta;
            if (_month < 1) { _month = 12; _year--; }
            if (_month > 12) { _month = 1; _year++; }
            UpdateHeader();
            _cal.Invalidate();
        }

        private void UpdateHeader()
        {
            _lblTitle.Text = _year + " 年 " + _month + " 月";
            if (_year >= 2026)
                _lblNote.Text = "⚠ " + _year + " 年官方安排未发布，以下为预测，仅供参考；官方公布后可在 holidays.txt 中手动修正。";
            else
                _lblNote.Text = _year + " 年为已公布的官方安排。如官方临时调整，可在数据目录 holidays.txt 中手动维护。";
        }

        private static string WeekdayCn(DayOfWeek d)
        {
            switch (d)
            {
                case DayOfWeek.Monday: return "星期一";
                case DayOfWeek.Tuesday: return "星期二";
                case DayOfWeek.Wednesday: return "星期三";
                case DayOfWeek.Thursday: return "星期四";
                case DayOfWeek.Friday: return "星期五";
                case DayOfWeek.Saturday: return "星期六";
                default: return "星期日";
            }
        }

        private void UpdateDetail()
        {
            if (_selected == null) { _lblDetail.Text = "点击日历中的某一天查看详情。"; return; }
            var d = _selected.Value;
            DayTag tag;
            string text;
            if (_tags.TryGetValue(d, out tag))
            {
                string pre = tag.Predicted ? "（预测，仅供参考）" : "";
                if (tag.Off) text = tag.Name + "，法定节假日（休息）" + pre;
                else text = tag.Name + "，调休上班日" + pre;
            }
            else if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday)
                text = "周末休息日（双休）";
            else
                text = "普通工作日";
            _lblDetail.Text = d.ToString("yyyy-MM-dd") + "  " + WeekdayCn(d.DayOfWeek) + "  ·  " + text;
        }

        private void CalClick(object sender, MouseEventArgs e)
        {
            int headerH = 34;
            int w = _cal.Width, h = _cal.Height;
            int cellW = Math.Max(1, w / 7);
            int cellH = Math.Max(1, (h - headerH) / 6);
            int col = e.X / cellW;
            int row = (e.Y - headerH) / cellH;
            if (row < 0 || col < 0 || col > 6) return;
            var first = new DateTime(_year, _month, 1);
            int offset = ((int)first.DayOfWeek + 6) % 7;
            int day = row * 7 + col - offset + 1;
            int days = DateTime.DaysInMonth(_year, _month);
            if (day < 1 || day > days) return;
            _selected = new DateTime(_year, _month, day);
            UpdateDetail();
            _cal.Invalidate();
        }

        private void CalPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            int w = _cal.Width, h = _cal.Height;
            int headerH = 34;
            int cellW = Math.Max(1, w / 7);
            int cellH = Math.Max(1, (h - headerH) / 6);

            // 星期表头
            string[] wd = { "一", "二", "三", "四", "五", "六", "日" };
            using (var fHead = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold))
            {
                for (int i = 0; i < 7; i++)
                {
                    var rect = new Rectangle(i * cellW, 0, cellW, headerH);
                    g.FillRectangle(new SolidBrush(i >= 5 ? Color.FromArgb(255, 238, 238) : Color.FromArgb(238, 242, 250)), rect);
                    g.DrawRectangle(Pens.Gainsboro, rect);
                    g.DrawString(wd[i], fHead, i >= 5 ? Brushes.Firebrick : Brushes.DimGray,
                        rect, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                }
            }

            var first = new DateTime(_year, _month, 1);
            int offset = ((int)first.DayOfWeek + 6) % 7; // 周一为第一列
            int days = DateTime.DaysInMonth(_year, _month);
            var today = DateTime.Today;
            using (var fDay = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold))
            using (var fTag = new Font("Microsoft YaHei UI", 7.5F))
            using (var fTagB = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Bold))
            {
                for (int day = 1; day <= days; day++)
                {
                    int idx = offset + day - 1;
                    int row = idx / 7, col = idx % 7;
                    var rect = new Rectangle(col * cellW, headerH + row * cellH, cellW, cellH);
                    var date = new DateTime(_year, _month, day);
                    DayTag tag;
                    bool has = _tags.TryGetValue(date, out tag);
                    bool weekend = date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday;

                    Color bg = Color.White;
                    if (has && tag.Off) bg = Color.FromArgb(255, 222, 222);       // 法定节假：浅红
                    else if (has && tag.Work) bg = Color.FromArgb(213, 231, 255); // 调休上班：浅蓝
                    else if (weekend) bg = Color.FromArgb(238, 242, 252);
                    g.FillRectangle(new SolidBrush(bg), rect);
                    g.DrawRectangle(Pens.Gainsboro, rect);

                    g.DrawString(day.ToString(), fDay, has && tag.Work ? Brushes.SteelBlue : Brushes.Black,
                        rect.X + 5, rect.Y + 3);
                    if (has)
                    {
                        string name = tag.Name.Length > 5 ? tag.Name.Substring(0, 5) : tag.Name;
                        string label = (tag.Off ? "休 " : "班 ") + name + (tag.Predicted ? "*" : "");
                        g.DrawString(label, fTagB, tag.Off ? Brushes.Firebrick : Brushes.RoyalBlue,
                            new RectangleF(rect.X + 2, rect.Bottom - 22, cellW - 4, 20),
                            new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                    }
                    if (date == today)
                        g.DrawRectangle(new Pen(Color.Orange, 2), rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
                    if (_selected == date)
                        g.DrawRectangle(new Pen(Color.FromArgb(60, 110, 190), 2), rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
                }
            }
        }
    }
}
