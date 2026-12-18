using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace WaterCal
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "浇水养护日历");

        class Plant { public string Name; public int Period; public DateTime Last; public string Note; }

        TextBox txtName, txtPeriod, txtNote;
        DateTimePicker dtpLast;
        ListView lv;
        Label lblMsg, lblToday;
        readonly List<Plant> plants = new List<Plant>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "浇水养护日历";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(760, 700);
            MinimumSize = new Size(740, 660);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "植物名称：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtName = new TextBox { Width = 110 };
            p1.Controls.Add(txtName);
            p1.Controls.Add(new Label { Text = "浇水周期(天)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtPeriod = new TextBox { Width = 50 };
            p1.Controls.Add(txtPeriod);
            p1.Controls.Add(new Label { Text = "上次浇水：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            dtpLast = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110 };
            p1.Controls.Add(dtpLast);
            p1.Controls.Add(new Label { Text = "备注：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtNote = new TextBox { Width = 160 };
            p1.Controls.Add(txtNote);
            var btnAdd = new Button { Text = "添加植物", Width = 86, Height = 27 };
            btnAdd.Click += (s, e) => AddPlant();
            p1.Controls.Add(btnAdd);
            var btnDel = new Button { Text = "删除选中", Width = 86, Height = 27, Margin = new Padding(6, 0, 0, 0) };
            btnDel.Click += (s, e) => DelPlant();
            p1.Controls.Add(btnDel);
            root.Controls.Add(p1);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 3, 0, 0) };
            root.Controls.Add(lblMsg);

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 2) };
            var btnWater = new Button { Text = "浇了（今日）", Width = 110, Height = 30, BackColor = Color.FromArgb(220, 240, 220) };
            btnWater.Click += (s, e) => WaterNow();
            p2.Controls.Add(btnWater);
            lblToday = new Label { AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(10, 9, 0, 0) };
            p2.Controls.Add(lblToday);
            root.Controls.Add(p2);

            lv = new ListView { Width = 700, Height = 330, View = View.Details, FullRowSelect = true, GridLines = true };
            lv.Columns.Add("植物", 110);
            lv.Columns.Add("周期(天)", 90);
            lv.Columns.Add("上次浇水", 110);
            lv.Columns.Add("下次应浇", 110);
            lv.Columns.Add("剩余天数", 110);
            lv.Columns.Add("备注", 150);
            root.Controls.Add(lv);

            root.Controls.Add(new Label
            {
                Text = "排序按剩余天数从近到远；红色 = 7 天内临期（含今天/已逾期），橙色 = 已逾期超期。\r\n周期按季节灵活调整：夏季快、冬季慢；宁干勿涝，浇则浇透。仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0)
            });
            Controls.Add(root);

            LoadData();
            RefreshList();
        }

        void AddPlant()
        {
            lblMsg.Text = "";
            string name = txtName.Text.Trim();
            if (name.Length == 0) { lblMsg.Text = "请输入植物名称"; return; }
            int period;
            if (!int.TryParse(txtPeriod.Text.Trim(), out period) || period < 1 || period > 365)
            { lblMsg.Text = "浇水周期请输入 1-365 的天数"; return; }
            if (dtpLast.Value.Date > DateTime.Today) { lblMsg.Text = "上次浇水日期不能晚于今天"; return; }
            plants.Add(new Plant { Name = name, Period = period, Last = dtpLast.Value.Date, Note = txtNote.Text.Trim() });
            txtName.Text = ""; txtPeriod.Text = ""; txtNote.Text = "";
            Save();
            RefreshList();
        }

        void DelPlant()
        {
            if (lv.SelectedItems.Count == 0) { lblMsg.Text = "请先选中要删除的植物"; return; }
            string name = lv.SelectedItems[0].Text;
            if (MessageBox.Show("确定删除植物「" + name + "」吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            plants.RemoveAll(p => p.Name == name);
            Save();
            RefreshList();
        }

        void WaterNow()
        {
            if (lv.SelectedItems.Count == 0) { lblMsg.Text = "请先在列表中选中刚浇过水的植物"; return; }
            string name = lv.SelectedItems[0].Text;
            Plant p = plants.Find(x => x.Name == name);
            if (p == null) return;
            p.Last = DateTime.Today;
            Save();
            RefreshList();
            lblMsg.Text = "";
        }

        void RefreshList()
        {
            var items = new List<Tuple<Plant, DateTime, int>>();
            foreach (var p in plants)
            {
                DateTime next = p.Last.AddDays(p.Period);
                items.Add(Tuple.Create(p, next, (int)(next - DateTime.Today).TotalDays));
            }
            items.Sort((a, b) => a.Item2.CompareTo(b.Item2));   // 剩余天数从近到远

            lv.BeginUpdate();
            lv.Items.Clear();
            int todayCount = 0, soonCount = 0;
            foreach (var t in items)
            {
                var p = t.Item1;
                var it = new ListViewItem(p.Name);
                it.SubItems.Add(p.Period.ToString());
                it.SubItems.Add(p.Last.ToString("yyyy-MM-dd"));
                it.SubItems.Add(t.Item2.ToString("yyyy-MM-dd"));
                string remain = t.Item3 < 0 ? "已逾期 " + (-t.Item3) + " 天" : (t.Item3 == 0 ? "今天" : t.Item3 + " 天");
                it.SubItems.Add(remain);
                it.SubItems.Add(p.Note);
                it.Tag = p;
                if (t.Item3 < 0) { it.ForeColor = Color.DarkOrange; }                          // 逾期橙标
                else if (t.Item3 <= 7) { it.ForeColor = Color.Red; soonCount++; if (t.Item3 == 0) todayCount++; }  // 临期红标
                else if (t.Item3 == 0) { todayCount++; }
                lv.Items.Add(it);
            }
            lv.EndUpdate();
            lblToday.Text = "今日 " + DateTime.Today.ToString("yyyy-MM-dd") + "｜今天应浇 " + todayCount + " 株，7 天内临期 " + soonCount + " 株";
        }

        // ---------- 持久化（CSV，手写转义） ----------
        static string Esc(string s)
        {
            s = s ?? "";
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        static string[] ParseLine(string line)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            bool inQ = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQ)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQ = false;
                    }
                    else cur.Append(c);
                }
                else
                {
                    if (c == '"') inQ = true;
                    else if (c == ',') { list.Add(cur.ToString()); cur.Length = 0; }
                    else cur.Append(c);
                }
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder();
                foreach (var p in plants)
                    sb.AppendLine(Esc(p.Name) + "," + p.Period + "," + p.Last.ToString("yyyy-MM-dd") + "," + Esc(p.Note));
                File.WriteAllText(Path.Combine(DataDir, "plants.csv"), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        void LoadData()
        {
            try
            {
                string f = Path.Combine(DataDir, "plants.csv");
                if (!File.Exists(f))
                {
                    // 首次运行预置 3 个示例植物（上次浇水取半周期前）
                    plants.Add(new Plant { Name = "绿萝", Period = 7, Last = DateTime.Today.AddDays(-3), Note = "忌暴晒" });
                    plants.Add(new Plant { Name = "多肉", Period = 14, Last = DateTime.Today.AddDays(-7), Note = "干透浇透" });
                    plants.Add(new Plant { Name = "君子兰", Period = 10, Last = DateTime.Today.AddDays(-5), Note = "忌积水" });
                    return;
                }
                foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = ParseLine(line);
                    if (p.Length < 4) continue;
                    DateTime d;
                    int period;
                    if (DateTime.TryParseExact(p[2], "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d) &&
                        int.TryParse(p[1], out period))
                        plants.Add(new Plant { Name = p[0], Period = period, Last = d, Note = p[3] });
                }
            }
            catch { }
        }
    }
}
