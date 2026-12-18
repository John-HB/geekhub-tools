using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace WorldClock
{
    public class MainForm : Form
    {
        // 城市 → Windows 时区 Id（含圣保罗的固定时区回退，部分系统已移除该旧时区 Id）
        private static readonly string[][] CityDefs = new string[][]
        {
            new[] { "北京",   "China Standard Time" },
            new[] { "上海",   "China Standard Time" },
            new[] { "台北",   "Taipei Standard Time" },
            new[] { "东京",   "Tokyo Standard Time" },
            new[] { "首尔",   "Korea Standard Time" },
            new[] { "新加坡", "Singapore Standard Time" },
            new[] { "曼谷",   "SE Asia Standard Time" },
            new[] { "新德里", "India Standard Time" },
            new[] { "迪拜",   "Gulf Standard Time" },
            new[] { "莫斯科", "Russian Standard Time" },
            new[] { "伦敦",   "GMT Standard Time" },
            new[] { "巴黎",   "Romance Standard Time" },
            new[] { "柏林",   "W. Europe Standard Time" },
            new[] { "罗马",   "W. Europe Standard Time" },
            new[] { "纽约",   "Eastern Standard Time" },
            new[] { "多伦多", "Eastern Standard Time" },
            new[] { "芝加哥", "Central Standard Time" },
            new[] { "丹佛",   "Mountain Standard Time" },
            new[] { "洛杉矶", "Pacific Standard Time" },
            new[] { "温哥华", "Pacific Standard Time" },
            new[] { "圣保罗", "E. South America Standard Time" },
            new[] { "悉尼",   "AUS Eastern Standard Time" },
            new[] { "奥克兰", "New Zealand Standard Time" },
            new[] { "檀香山", "Hawaiian Standard Time" },
        };

        private class City
        {
            public string Name;
            public TimeZoneInfo Tz;
            public ListViewItem Item;
        }

        private readonly List<City> _cities = new List<City>();
        private readonly List<string> _skipped = new List<string>();
        private readonly Dictionary<string, ListViewItem> _meetItems = new Dictionary<string, ListViewItem>();
        private Label _lblNow, _lblSkipped;
        private ListView _lvClock, _lvMeet;
        private DateTimePicker _dtpMeeting;
        private Timer _timer;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "世界时钟换算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(880, 700);
            MinimumSize = new Size(780, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadTimeZones();
            UpdateClocks();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 74 };
            _lblNow = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 90, 160),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0)
            };
            top.Controls.Add(_lblNow);

            // 右侧：会议时间换算
            var right = new Panel { Dock = DockStyle.Right, Width = 340 };
            var gbMeet = new GroupBox { Text = "会议时间换算（输入北京时间）", Dock = DockStyle.Fill };
            _dtpMeeting = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd  HH:mm",
                ShowUpDown = true,
                Location = new Point(16, 32),
                Width = 180
            };
            var btnMeet = new Button { Text = "换 算", Location = new Point(210, 30), Width = 100, Height = 32 };
            btnMeet.Click += OnConvertMeeting;
            _lvMeet = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Location = new Point(16, 74),
                Size = new Size(300, 380),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            _lvMeet.Columns.Add("城市", 100);
            _lvMeet.Columns.Add("对应当地时间", 190);
            var lblDst = new Label
            {
                Text = "夏令时由系统时区数据自动处理。",
                AutoSize = true,
                ForeColor = Color.Gray,
                Location = new Point(16, 462),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            gbMeet.Controls.AddRange(new Control[] { _dtpMeeting, btnMeet, _lvMeet, lblDst });
            right.Controls.Add(gbMeet);

            // 底部：缺失城市提示
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 34 };
            _lblSkipped = new Label { Dock = DockStyle.Fill, ForeColor = Color.Firebrick, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0) };
            bottom.Controls.Add(_lblSkipped);

            // 左侧：实时时钟列表
            _lvClock = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
            _lvClock.Columns.Add("城市", 110);
            _lvClock.Columns.Add("当地日期", 130);
            _lvClock.Columns.Add("当地时间", 130);
            _lvClock.Columns.Add("与北京时差", 130);

            Controls.Add(_lvClock);
            Controls.Add(bottom);
            Controls.Add(right);
            Controls.Add(top);

            _timer = new Timer { Interval = 1000 };
            _timer.Tick += (s, e) => UpdateClocks();
            _timer.Start();
        }

        private void LoadTimeZones()
        {
            foreach (var def in CityDefs)
            {
                try
                {
                    TimeZoneInfo tz;
                    try
                    {
                        tz = TimeZoneInfo.FindSystemTimeZoneById(def[1]);
                    }
                    catch (Exception)
                    {
                        // 旧时区 Id 可能被系统移除：圣保罗自 2019 年起无夏令时，用固定 UTC-3 兜底
                        if (def[0] == "圣保罗")
                            tz = TimeZoneInfo.CreateCustomTimeZone("UTC-03", TimeSpan.FromHours(-3), "圣保罗", "圣保罗");
                        else throw;
                    }
                    var city = new City { Name = def[0], Tz = tz };
                    city.Item = new ListViewItem(city.Name);
                    city.Item.SubItems.Add("--");
                    city.Item.SubItems.Add("--");
                    city.Item.SubItems.Add("--");
                    _lvClock.Items.Add(city.Item);
                    _cities.Add(city);
                }
                catch
                {
                    _skipped.Add(def[0] + "（时区数据缺失）");
                }
            }
            if (_skipped.Count > 0)
                _lblSkipped.Text = "以下城市因系统时区数据缺失已跳过：" + string.Join("、", _skipped);
        }

        private static DateTime UtcNow()
        {
            return DateTime.UtcNow;
        }

        private void UpdateClocks()
        {
            try
            {
                DateTime utc = UtcNow();
                DateTime bj = TimeZoneInfo.ConvertTimeFromUtc(utc, _cities[0].Tz); // 北京 = 第一项
                _lblNow.Text = "北京时间  " + bj.ToString("yyyy-MM-dd  HH:mm:ss") + "  " + WeekdayCn(bj.DayOfWeek);
                foreach (var c in _cities)
                {
                    DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utc, c.Tz);
                    TimeSpan diff = local - bj;
                    string diffStr = (diff >= TimeSpan.Zero ? "+" : "-") +
                        Math.Abs(diff.Hours).ToString("0") + ":" + Math.Abs(diff.Minutes).ToString("00") +
                        (diff < TimeSpan.Zero && diff.Minutes == 0 ? "" : "");
                    if (diff == TimeSpan.Zero) diffStr = "±0:00";
                    c.Item.SubItems[1].Text = local.ToString("yyyy-MM-dd");
                    c.Item.SubItems[2].Text = local.ToString("HH:mm:ss");
                    c.Item.SubItems[3].Text = diffStr;
                    // 深夜时间段用灰色区分
                    c.Item.ForeColor = (local.Hour >= 0 && local.Hour < 6) ? Color.Gray : Color.Black;
                }
            }
            catch (Exception ex)
            {
                _timer.Stop();
                MessageBox.Show("时钟刷新失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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

        private void OnConvertMeeting(object sender, EventArgs e)
        {
            try
            {
                if (_cities.Count == 0) return;
                DateTime bjInput = _dtpMeeting.Value; // 视为北京时间的墙上时刻
                DateTime utc;
                try
                {
                    utc = TimeZoneInfo.ConvertTimeToUtc(bjInput, _cities[0].Tz);
                }
                catch (ArgumentException)
                {
                    MessageBox.Show("该时刻无法转换为 UTC（可能落在时区切换的无效时间段）。", "换算失败");
                    return;
                }
                _lvMeet.BeginUpdate();
                _lvMeet.Items.Clear();
                _meetItems.Clear();
                foreach (var c in _cities)
                {
                    string localStr;
                    try
                    {
                        DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utc, c.Tz);
                        localStr = local.ToString("yyyy-MM-dd HH:mm") + "  " + WeekdayCn(local.DayOfWeek);
                    }
                    catch
                    {
                        localStr = "换算失败（无效时刻）";
                    }
                    var item = new ListViewItem(c.Name);
                    item.SubItems.Add(localStr);
                    _lvMeet.Items.Add(item);
                }
                _lvMeet.EndUpdate();
            }
            catch (Exception ex)
            {
                MessageBox.Show("换算失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
