using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace HabitTracker
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine + (ex == null ? "未知错误" : ex.Message),
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public class Habit
    {
        public int Id;
        public string Name;
        public long CreatedTicks; // DateTime.Ticks
        public HashSet<string> Dates = new HashSet<string>(); // yyyy-MM-dd 已打卡日期
    }

    public class MainForm : Form
    {
        private readonly List<Habit> _habits = new List<Habit>();
        private int _nextId = 1;
        private TextBox txtNewHabit;
        private ListView lv;
        private Label[] _dayBlocks;
        private Label[] _dayTitles;
        private Label lblDetail;
        private string _dataDir;
        private bool _loading;

        private static string DataDir
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "习惯打卡");
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                return p;
            }
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "习惯打卡";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen;

            // 顶部操作区
            var lblNew = new Label();
            lblNew.Text = "新习惯名称：";
            lblNew.SetBounds(14, 18, 92, 24);
            lblNew.Parent = this;
            txtNewHabit = new TextBox();
            txtNewHabit.SetBounds(106, 14, 220, 26);
            txtNewHabit.Parent = this;
            txtNewHabit.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) AddHabit(); };

            var btnAdd = new Button();
            btnAdd.Text = "添加习惯";
            btnAdd.SetBounds(334, 13, 90, 28);
            btnAdd.Parent = this;
            btnAdd.Click += (s, e) => AddHabit();

            var btnCheck = new Button();
            btnCheck.Text = "打卡/取消今日";
            btnCheck.SetBounds(434, 13, 110, 28);
            btnCheck.Parent = this;
            btnCheck.Click += (s, e) => ToggleSelectedToday();

            var btnCheckAll = new Button();
            btnCheckAll.Text = "一键打卡全部";
            btnCheckAll.SetBounds(552, 13, 100, 28);
            btnCheckAll.Parent = this;
            btnCheckAll.Click += (s, e) => CheckAllToday();

            var btnDelete = new Button();
            btnDelete.Text = "删除习惯";
            btnDelete.SetBounds(660, 13, 86, 28);
            btnDelete.Parent = this;
            btnDelete.Click += (s, e) => DeleteSelected();

            // 列表
            lv = new ListView();
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.MultiSelect = false;
            lv.HideSelection = false;
            lv.GridLines = true;
            lv.SetBounds(14, 52, 560, 440);
            lv.Parent = this;
            lv.Columns.Add("习惯", 150);
            lv.Columns.Add("今日", 46);
            lv.Columns.Add("连续天数", 68);
            lv.Columns.Add("本周完成率", 80);
            lv.Columns.Add("累计次数", 68);
            lv.Columns.Add("近7天", 130);
            lv.SelectedIndexChanged += (s, e) => RefreshDetail();
            lv.DoubleClick += (s, e) => ToggleSelectedToday();

            // 右侧近7天方块
            var grpRecent = new GroupBox();
            grpRecent.Text = "近7天记录（选中习惯）";
            grpRecent.SetBounds(584, 52, 164, 200);
            grpRecent.Parent = this;
            _dayTitles = new Label[7];
            _dayBlocks = new Label[7];
            for (int i = 0; i < 7; i++)
            {
                var t = new Label();
                t.TextAlign = ContentAlignment.MiddleCenter;
                t.SetBounds(14 + i * 20, 30, 18, 60);
                t.Parent = grpRecent;
                _dayTitles[i] = t;

                var b = new Label();
                b.TextAlign = ContentAlignment.MiddleCenter;
                b.BorderStyle = BorderStyle.FixedSingle;
                b.SetBounds(14 + i * 20, 94, 18, 44);
                b.Parent = grpRecent;
                _dayBlocks[i] = b;
            }

            lblDetail = new Label();
            lblDetail.SetBounds(584, 262, 164, 120);
            lblDetail.ForeColor = Color.DimGray;
            lblDetail.Text = "选中左侧习惯查看详情";
            lblDetail.Parent = this;

            var lblNote = new Label();
            lblNote.SetBounds(14, 502, 560, 44);
            lblNote.ForeColor = Color.DimGray;
            lblNote.Text = "提示：双击列表行可打卡/取消今日打卡；数据保存在本机 %LOCALAPPDATA%\\GeekHubTools\\习惯打卡\\ 下。";
            lblNote.Parent = this;

            AcceptButton = btnAdd;
            Load += (s, e) => { LoadData(); RefreshList(); };
        }

        private static string Today()
        {
            return DateTime.Now.ToString("yyyy-MM-dd");
        }

        private static string DayStr(DateTime d)
        {
            return d.ToString("yyyy-MM-dd");
        }

        // ---------- 数据读写（制表符分隔文本） ----------
        private void LoadData()
        {
            _habits.Clear();
            _nextId = 1;
            _loading = true;
            try
            {
                string hf = Path.Combine(DataDir, "habits.tsv");
                if (File.Exists(hf))
                {
                    foreach (string line in File.ReadAllLines(hf, Encoding.UTF8))
                    {
                        string[] parts = line.Split('\t');
                        if (parts.Length < 3) continue;
                        int id;
                        long ticks;
                        if (!int.TryParse(parts[0], out id)) continue;
                        if (!long.TryParse(parts[2], out ticks)) ticks = DateTime.Now.Ticks;
                        var h = new Habit { Id = id, Name = parts[1], CreatedTicks = ticks };
                        _habits.Add(h);
                        if (id >= _nextId) _nextId = id + 1;
                    }
                }
                string cf = Path.Combine(DataDir, "checkins.tsv");
                if (File.Exists(cf))
                {
                    var map = new Dictionary<int, Habit>();
                    foreach (Habit h in _habits) map[h.Id] = h;
                    foreach (string line in File.ReadAllLines(cf, Encoding.UTF8))
                    {
                        string[] parts = line.Split('\t');
                        if (parts.Length < 2) continue;
                        int id;
                        if (!int.TryParse(parts[0], out id)) continue;
                        Habit h;
                        if (map.TryGetValue(id, out h)) h.Dates.Add(parts[1]);
                    }
                }
            }
            finally
            {
                _loading = false;
            }
        }

        private void SaveData()
        {
            if (_loading) return;
            var sb = new StringBuilder();
            foreach (Habit h in _habits)
            {
                sb.Append(h.Id).Append('\t').Append(Sanitize(h.Name)).Append('\t').Append(h.CreatedTicks).Append('\n');
            }
            File.WriteAllText(Path.Combine(DataDir, "habits.tsv"), sb.ToString(), Encoding.UTF8);

            var sb2 = new StringBuilder();
            foreach (Habit h in _habits)
            {
                List<string> ds = new List<string>(h.Dates);
                ds.Sort();
                foreach (string d in ds)
                {
                    sb2.Append(h.Id).Append('\t').Append(d).Append('\n');
                }
            }
            File.WriteAllText(Path.Combine(DataDir, "checkins.tsv"), sb2.ToString(), Encoding.UTF8);
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        private Habit SelectedHabit()
        {
            if (lv.SelectedItems.Count == 0) return null;
            int id;
            if (!int.TryParse(lv.SelectedItems[0].Text.Substring(0, lv.SelectedItems[0].Text.IndexOf(' ')), out id)) return null;
            foreach (Habit h in _habits) if (h.Id == id) return h;
            return null;
        }

        // ---------- 统计 ----------
        private static int Streak(Habit h)
        {
            DateTime start = DateTime.Today;
            DateTime created = new DateTime(h.CreatedTicks).Date;
            if (!h.Dates.Contains(DayStr(start)))
            {
                start = start.AddDays(-1); // 今日未打卡则从昨天起算
            }
            int n = 0;
            DateTime d = start;
            while (d >= created && h.Dates.Contains(DayStr(d)))
            {
                n++;
                d = d.AddDays(-1);
            }
            return n;
        }

        private static double WeekRate(Habit h)
        {
            DateTime today = DateTime.Today;
            int diff = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            DateTime monday = today.AddDays(-diff);
            DateTime created = new DateTime(h.CreatedTicks).Date;
            int total = 0, done = 0;
            for (DateTime d = monday; d <= today; d = d.AddDays(1))
            {
                if (d < created) continue;
                total++;
                if (h.Dates.Contains(DayStr(d))) done++;
            }
            if (total == 0) return 0;
            return done * 100.0 / total;
        }

        // ---------- 界面刷新 ----------
        private void RefreshList()
        {
            string today = Today();
            int selId = -1;
            Habit sel = SelectedHabit();
            if (sel != null) selId = sel.Id;

            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (Habit h in _habits)
            {
                DateTime created = new DateTime(h.CreatedTicks).Date;
                var sb = new StringBuilder();
                for (int i = 6; i >= 0; i--)
                {
                    DateTime d = DateTime.Today.AddDays(-i);
                    if (d < created) sb.Append('·');
                    else if (h.Dates.Contains(DayStr(d))) sb.Append('●');
                    else sb.Append('○');
                }
                bool checkedToday = h.Dates.Contains(today);
                var item = new ListViewItem(new string[]
                {
                    h.Id + " " + h.Name,
                    checkedToday ? "✓" : "",
                    Streak(h).ToString(),
                    WeekRate(h).ToString("0") + "%",
                    h.Dates.Count.ToString(),
                    sb.ToString()
                });
                item.ForeColor = checkedToday ? Color.FromArgb(0, 110, 60) : Color.Black;
                if (checkedToday) item.SubItems[1].ForeColor = Color.FromArgb(0, 110, 60);
                lv.Items.Add(item);
            }
            lv.EndUpdate();

            if (selId >= 0)
            {
                foreach (ListViewItem it in lv.Items)
                {
                    Habit h = _habits[0];
                    int idx;
                    if (int.TryParse(it.Text.Substring(0, it.Text.IndexOf(' ')), out idx) && idx == selId)
                    {
                        it.Selected = true;
                        it.Focused = true;
                        break;
                    }
                }
            }
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            Habit h = SelectedHabit();
            for (int i = 0; i < 7; i++)
            {
                DateTime d = DateTime.Today.AddDays(-(6 - i));
                if (h == null)
                {
                    _dayTitles[i].Text = d.ToString("MM") + "\n" + d.ToString("dd");
                    _dayBlocks[i].BackColor = Color.FromArgb(235, 235, 235);
                    _dayBlocks[i].Text = "";
                    continue;
                }
                DateTime created = new DateTime(h.CreatedTicks).Date;
                _dayTitles[i].Text = d.ToString("MM") + "\n" + d.ToString("dd");
                if (d < created)
                {
                    _dayBlocks[i].BackColor = Color.White;
                    _dayBlocks[i].Text = "—";
                }
                else if (h.Dates.Contains(DayStr(d)))
                {
                    _dayBlocks[i].BackColor = Color.FromArgb(46, 139, 87);
                    _dayBlocks[i].Text = "✓";
                    _dayBlocks[i].ForeColor = Color.White;
                }
                else
                {
                    _dayBlocks[i].BackColor = Color.FromArgb(225, 225, 225);
                    _dayBlocks[i].Text = "";
                }
            }
            if (h == null)
            {
                lblDetail.Text = "选中左侧习惯查看详情";
            }
            else
            {
                lblDetail.Text = "累计打卡 " + h.Dates.Count + " 天\n连续 " + Streak(h) + " 天\n本周完成率 " + WeekRate(h).ToString("0") + "%";
            }
        }

        // ---------- 操作 ----------
        private void AddHabit()
        {
            string name = Sanitize(txtNewHabit.Text);
            if (name.Length == 0)
            {
                MessageBox.Show("请输入习惯名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (name.Length > 30) name = name.Substring(0, 30);
            foreach (Habit h in _habits)
            {
                if (h.Name == name)
                {
                    MessageBox.Show("已存在同名习惯", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            var nh = new Habit { Id = _nextId++, Name = name, CreatedTicks = DateTime.Now.Ticks };
            _habits.Add(nh);
            txtNewHabit.Text = "";
            SaveData();
            RefreshList();
        }

        private void DeleteSelected()
        {
            Habit h = SelectedHabit();
            if (h == null)
            {
                MessageBox.Show("请先在列表中选中要删除的习惯", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult dr = MessageBox.Show("确定删除习惯「" + h.Name + "」吗？\r\n其全部打卡记录将一并删除，此操作不可恢复。",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            _habits.Remove(h);
            SaveData();
            RefreshList();
        }

        private void ToggleSelectedToday()
        {
            Habit h = SelectedHabit();
            if (h == null)
            {
                MessageBox.Show("请先选中一个习惯", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string today = Today();
            if (h.Dates.Contains(today)) h.Dates.Remove(today);
            else h.Dates.Add(today);
            SaveData();
            RefreshList();
        }

        private void CheckAllToday()
        {
            if (_habits.Count == 0) return;
            string today = Today();
            foreach (Habit h in _habits) h.Dates.Add(today);
            SaveData();
            RefreshList();
        }
    }
}
