using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ExpiryReminder
{
    public class ExpiryItem
    {
        public string Name;
        public string Cat;
        public DateTime Due;
        public int WarnDays;
        public int DaysLeft { get { return (int)(Due.Date - DateTime.Today).TotalDays; } }
    }

    public class MainForm : Form
    {
        private static readonly string[] Cats = { "食品保质期", "药品", "证件", "保修", "会员", "自定义" };
        private static readonly string[] CatIcons = { "🍞", "💊", "🪪", "🔧", "💳", "📦" };

        private readonly List<ExpiryItem> _items = new List<ExpiryItem>();
        private TextBox _txtName;
        private ComboBox _cmbCat;
        private DateTimePicker _dtpDue;
        private NumericUpDown _numWarn;
        private ListView _lv;
        private CheckBox _chkTray;
        private NotifyIcon _notify;
        private Timer _dailyTimer;
        private bool _realExit;
        private DateTime _lastCheckDay = DateTime.MinValue;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "到期提醒管家";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(860, 620);
            MinimumSize = new Size(760, 540);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadSettings();
            LoadCsv();
            RefreshList();
            // 启动即检查一次到期/临期
            var due = DueItems();
            if (due.Count > 0) ShowDueDialog(due);
            _lastCheckDay = DateTime.Today;
            SaveSettings();
            _dailyTimer.Start();
        }

        private static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "到期提醒管家");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string CsvPath { get { return Path.Combine(DataDir, "items.csv"); } }
        private static string SettingsPath { get { return Path.Combine(DataDir, "settings.txt"); } }

        private void BuildUi()
        {
            var top = new GroupBox { Text = "添加条目", Dock = DockStyle.Top, Height = 88 };
            var lblName = new Label { Text = "名称:", AutoSize = true, Location = new Point(14, 40) };
            _txtName = new TextBox { Location = new Point(56, 36), Width = 170 };
            var lblCat = new Label { Text = "类别:", AutoSize = true, Location = new Point(240, 40) };
            _cmbCat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(282, 36), Width = 110 };
            _cmbCat.Items.AddRange(Cats);
            _cmbCat.SelectedIndex = 0;
            var lblDue = new Label { Text = "到期日:", AutoSize = true, Location = new Point(408, 40) };
            _dtpDue = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(464, 36), Width = 110 };
            var lblWarn = new Label { Text = "提前提醒(天):", AutoSize = true, Location = new Point(590, 40) };
            _numWarn = new NumericUpDown { Location = new Point(678, 36), Width = 56, Maximum = 365, Value = 30 };
            var btnAdd = new Button { Text = "添加", Location = new Point(746, 32), Width = 90, Height = 34 };
            btnAdd.Click += OnAdd;
            top.Controls.AddRange(new Control[] { lblName, _txtName, lblCat, _cmbCat, lblDue, _dtpDue, lblWarn, _numWarn, btnAdd });
            _txtName.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) OnAdd(null, null); };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56 };
            _chkTray = new CheckBox { Text = "托盘常驻（最小化/关闭时隐藏到托盘，每日自动检查一次）", AutoSize = true, Location = new Point(14, 18) };
            var btnCheck = new Button { Text = "立即检查提醒", Location = new Point(500, 13), Width = 130, Height = 30 };
            btnCheck.Click += (s, e) => { var due = DueItems(); if (due.Count > 0) ShowDueDialog(due); else MessageBox.Show("当前没有到期或临期条目，一切正常。", "检查完成"); };
            var btnDel = new Button { Text = "删除选中", Location = new Point(644, 13), Width = 110, Height = 30 };
            btnDel.Click += OnDelete;
            bottom.Controls.AddRange(new Control[] { _chkTray, btnCheck, btnDel });

            _lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = false };
            _lv.Columns.Add("名称", 200);
            _lv.Columns.Add("类别", 120);
            _lv.Columns.Add("到期日期", 110);
            _lv.Columns.Add("剩余天数", 90, HorizontalAlignment.Right);
            _lv.Columns.Add("状态", 150);

            Controls.Add(_lv);
            Controls.Add(bottom);
            Controls.Add(top);

            // 托盘图标
            _notify = new NotifyIcon { Icon = SystemIcons.Application, Text = "到期提醒管家", Visible = true };
            var menu = new ContextMenuStrip();
            menu.Items.Add("显示主窗体", null, (s, e) => ShowFromTray());
            menu.Items.Add("退出", null, (s, e) => { _realExit = true; Close(); });
            _notify.ContextMenuStrip = menu;
            _notify.DoubleClick += (s, e) => ShowFromTray();

            // 每小时醒来一次，跨天时执行当日检查
            _dailyTimer = new Timer { Interval = 3600000 };
            _dailyTimer.Tick += DailyTick;
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            ShowInTaskbar = true;
            Activate();
        }

        private void DailyTick(object sender, EventArgs e)
        {
            if (DateTime.Today != _lastCheckDay)
            {
                _lastCheckDay = DateTime.Today;
                SaveSettings();
                var due = DueItems();
                if (due.Count > 0)
                {
                    string text = "有 " + due.Count + " 项已到期或临期：" + string.Join("、", due.Take(3).Select(x => x.Name)) + (due.Count > 3 ? " 等" : "");
                    _notify.ShowBalloonTip(5000, "到期提醒", text, ToolTipIcon.Warning);
                }
            }
        }

        private List<ExpiryItem> DueItems()
        {
            return _items.Where(x => x.DaysLeft <= x.WarnDays).OrderBy(x => x.DaysLeft).ToList();
        }

        private void ShowDueDialog(List<ExpiryItem> due)
        {
            var sb = new StringBuilder();
            foreach (var it in due)
                sb.AppendLine("· " + it.Name + "（" + it.Cat + "）到期 " + it.Due.ToString("yyyy-MM-dd") + "：" + StatusText(it));
            MessageBox.Show("以下条目已到期或临近到期：\n\n" + sb, "到期提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static string StatusText(ExpiryItem it)
        {
            if (it.DaysLeft < 0) return "已到期 " + (-it.DaysLeft) + " 天";
            if (it.DaysLeft == 0) return "今天到期";
            return "剩 " + it.DaysLeft + " 天";
        }

        private void OnAdd(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_txtName.Text)) { MessageBox.Show("请输入条目名称。", "提示"); return; }
                _items.Add(new ExpiryItem
                {
                    Name = _txtName.Text.Trim(),
                    Cat = _cmbCat.Text,
                    Due = _dtpDue.Value.Date,
                    WarnDays = (int)_numWarn.Value
                });
                _txtName.Text = "";
                SaveCsv();
                RefreshList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("添加失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDelete(object sender, EventArgs e)
        {
            if (_lv.SelectedItems.Count == 0) { MessageBox.Show("请先选中要删除的条目。", "提示"); return; }
            var r = MessageBox.Show("确定删除选中的 " + _lv.SelectedItems.Count + " 条记录吗？", "删除确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
            foreach (ListViewItem it in _lv.SelectedItems)
            {
                var item = it.Tag as ExpiryItem;
                if (item != null) _items.Remove(item);
            }
            SaveCsv();
            RefreshList();
        }

        private void RefreshList()
        {
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (var it in _items.OrderBy(x => x.DaysLeft))
            {
                int idx = Array.IndexOf(Cats, it.Cat);
                string catShow = (idx >= 0 ? CatIcons[idx] + " " : "") + it.Cat;
                var item = new ListViewItem(it.Name) { Tag = it };
                item.SubItems.Add(catShow);
                item.SubItems.Add(it.Due.ToString("yyyy-MM-dd"));
                item.SubItems.Add(it.DaysLeft.ToString());
                item.SubItems.Add(StatusText(it));
                // 剩余天数着色：<7 天红（含已到期）/<30 天橙/其他正常
                if (it.DaysLeft < 7) item.BackColor = Color.FromArgb(255, 214, 210);
                else if (it.DaysLeft < 30) item.BackColor = Color.FromArgb(255, 232, 200);
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();
        }

        private void SaveCsv()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("名称,类别,到期日,提前提醒天数");
                foreach (var it in _items)
                    sb.Append(it.Name.Replace(",", "，")).Append(',')
                      .Append(it.Cat).Append(',')
                      .Append(it.Due.ToString("yyyy-MM-dd")).Append(',')
                      .Append(it.WarnDays).AppendLine();
                File.WriteAllText(CsvPath, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadCsv()
        {
            try
            {
                _items.Clear();
                if (!File.Exists(CsvPath)) return;
                var lines = File.ReadAllLines(CsvPath);
                for (int i = 1; i < lines.Length; i++)
                {
                    var p = lines[i].Split(',');
                    if (p.Length < 4) continue;
                    DateTime d;
                    int warn;
                    if (!DateTime.TryParse(p[2], out d)) continue;
                    if (!int.TryParse(p[3], out warn)) warn = 30;
                    _items.Add(new ExpiryItem { Name = p[0], Cat = p[1], Due = d.Date, WarnDays = warn });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取历史数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveSettings()
        {
            try
            {
                File.WriteAllText(SettingsPath,
                    "tray=" + (_chkTray.Checked ? "1" : "0") + "\nlastCheck=" + _lastCheckDay.ToString("yyyy-MM-dd"), Encoding.UTF8);
            }
            catch { /* 设置保存失败不影响主功能 */ }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                foreach (var line in File.ReadAllLines(SettingsPath))
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim(), v = line.Substring(idx + 1).Trim();
                    if (k == "tray") _chkTray.Checked = v == "1";
                    if (k == "lastCheck")
                    {
                        DateTime d;
                        if (DateTime.TryParse(v, out d)) _lastCheckDay = d.Date;
                    }
                }
            }
            catch { /* 设置损坏时使用默认值 */ }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.CloseReason == CloseReason.UserClosing && !_realExit && _chkTray.Checked)
            {
                // 托盘常驻：隐藏而不是退出
                e.Cancel = true;
                Hide();
                ShowInTaskbar = false;
                _notify.ShowBalloonTip(2000, "到期提醒管家", "已隐藏到托盘，双击图标可再次打开。", ToolTipIcon.Info);
                return;
            }
            _dailyTimer.Stop();
            _notify.Visible = false;
            _notify.Dispose();
            SaveSettings();
        }
    }
}
