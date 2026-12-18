using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

public static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += Kit.GlobalException;
        AppDomain.CurrentDomain.UnhandledException += Kit.DomainException;
        Application.Run(new MainForm());
    }
}

public sealed class ReminderMed
{
    public string Id, Name, Dose, Frequency, Start, End;
}

public sealed class DueItem
{
    public ReminderMed Med;
    public string Time;
    public string Key;
}

public sealed class MainForm : Form
{
    const string Tool = "用药提醒";
    readonly List<ReminderMed> meds = new List<ReminderMed>();
    readonly List<DueItem> todayItems = new List<DueItem>();
    readonly HashSet<string> taken = new HashSet<string>();
    readonly HashSet<string> notified = new HashSet<string>();
    TextBox medName, dose;
    ComboBox frequency;
    DateTimePicker start, end;
    DataGridView medGrid, todayGrid;
    Label error, summary, nextInfo;
    NotifyIcon notify;
    Timer timer;
    bool loading = true;
    int editIndex = -1;
    string currentDay = DateTime.Today.ToString("yyyy-MM-dd");

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "用药提醒";
        Font = Kit.UiFont;
        ClientSize = new Size(1120, 730);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("用药计划", 18, 15, 300, 24));
        Controls.Add(Kit.Label("药品", 18, 51, 78, 23));
        medName = Kit.TextBox("", 102, 48, 200, false); Controls.Add(medName);
        Controls.Add(Kit.Label("剂量", 18, 87, 78, 23));
        dose = Kit.TextBox("", 102, 84, 200, false); Controls.Add(dose);
        Controls.Add(Kit.Label("频次", 18, 123, 78, 23));
        frequency = Kit.ComboBox(new string[] { "每日1次（08:00）", "每日2次（08:00/20:00）", "每日3次（08:00/14:00/20:00）", "每周1次（周一08:00）" }, 102, 120, 200); Controls.Add(frequency);
        Controls.Add(Kit.Label("开始日期", 18, 159, 78, 23));
        start = Kit.DatePicker(DateTime.Today, 102, 156, 200); Controls.Add(start);
        Controls.Add(Kit.Label("结束日期", 18, 195, 78, 23));
        end = Kit.DatePicker(DateTime.Today.AddDays(7), 102, 192, 200); Controls.Add(end);
        error = Kit.ErrorLabel(18, 232, 285); Controls.Add(error);
        Controls.Add(Kit.Button("保存计划", 18, 270, 135, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 165, 270, 137, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 312, 135, Delete));
        Label tip = Kit.Label("提醒仅在程序运行期间生效；请按医嘱服药，本工具不能替代专业诊疗。关闭程序后不会后台提醒。", 18, 360, 285, 75); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        summary = Kit.Label("", 330, 15, 765, 28); Controls.Add(summary);
        nextInfo = Kit.Label("", 330, 45, 765, 28); nextInfo.ForeColor = Color.Firebrick; Controls.Add(nextInfo);
        medGrid = Kit.Grid(330, 78, 765, 215, "编号", "药品", "剂量", "频次", "开始日期", "结束日期");
        medGrid.SelectionChanged += MedSelectionChanged; Controls.Add(medGrid); medGrid.Columns[0].Visible = false;
        Controls.Add(Kit.Label("今日待服（勾选已服）", 330, 305, 400, 24));
        todayGrid = Kit.Grid(330, 334, 765, 345, "药品编号", "时间", "药品", "剂量", "频次", "已服");
        todayGrid.ReadOnly = false; todayGrid.Columns[0].Visible = false; todayGrid.Columns.RemoveAt(5);
        DataGridViewCheckBoxColumn check = new DataGridViewCheckBoxColumn(); check.Name = "已服"; check.HeaderText = "已服"; check.FillWeight = 70; check.ReadOnly = false; todayGrid.Columns.Add(check);
        for (int c = 0; c < todayGrid.Columns.Count; c++) if (c != 5) todayGrid.Columns[c].ReadOnly = true;
        todayGrid.CellValueChanged += TodayGridCellValueChanged; Controls.Add(todayGrid);

        notify = new NotifyIcon(); notify.Icon = SystemIcons.Information; notify.Visible = true; notify.Text = "GeekHub 用药提醒";
        timer = new Timer(); timer.Interval = 30000; timer.Tick += delegate { TimerTick(); }; timer.Enabled = true;
        LoadData(); LoadTaken(); RefreshMeds(); RefreshToday();
        Shown += delegate { CheckDue(); };
        FormClosed += delegate { timer.Stop(); notify.Dispose(); };
    }

    void LoadData()
    {
        meds.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "reminders.csv"))
        {
            ReminderMed m = new ReminderMed { Id = Kit.Get(r, 0), Name = Kit.Get(r, 1), Dose = Kit.Get(r, 2), Frequency = Kit.Get(r, 3), Start = Kit.Get(r, 4), End = Kit.Get(r, 5) };
            meds.Add(m);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (ReminderMed m in meds) rows.Add(new string[] { m.Id, m.Name, m.Dose, m.Frequency, m.Start, m.End });
        Kit.SaveCsv(Tool, "reminders.csv", rows);
    }

    void LoadTaken()
    {
        taken.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "taken.csv")) taken.Add(Kit.Get(r, 0) + "|" + Kit.Get(r, 1) + "|" + Kit.Get(r, 2));
    }

    void SaveTaken()
    {
        List<string[]> rows = new List<string[]>();
        foreach (string key in taken)
        {
            string[] p = key.Split('|'); if (p.Length != 3) continue;
            rows.Add(new string[] { p[0], p[1], p[2] });
        }
        Kit.SaveCsv(Tool, "taken.csv", rows);
    }

    static string[] Times(string frequency)
    {
        if (frequency.StartsWith("每日3次")) return new string[] { "08:00", "14:00", "20:00" };
        if (frequency.StartsWith("每日2次")) return new string[] { "08:00", "20:00" };
        return new string[] { "08:00" };
    }

    bool Active(ReminderMed m, DateTime day)
    {
        DateTime s, e;
        return DateTime.TryParse(m.Start, out s) && DateTime.TryParse(m.End, out e) && day.Date >= s.Date && day.Date <= e.Date;
    }

    void RefreshMeds()
    {
        loading = true; medGrid.Rows.Clear();
        foreach (ReminderMed m in meds)
        {
            int i = medGrid.Rows.Add();
            medGrid.Rows[i].Cells[0].Value = m.Id; medGrid.Rows[i].Cells[1].Value = m.Name; medGrid.Rows[i].Cells[2].Value = m.Dose;
            medGrid.Rows[i].Cells[3].Value = m.Frequency; medGrid.Rows[i].Cells[4].Value = m.Start; medGrid.Rows[i].Cells[5].Value = m.End;
        }
        loading = false;
    }

    void RefreshToday()
    {
        loading = true; todayGrid.Rows.Clear(); todayItems.Clear();
        DateTime today = DateTime.Today; string ds = today.ToString("yyyy-MM-dd");
        foreach (ReminderMed m in meds)
        {
            if (!Active(m, today)) continue;
            if (m.Frequency.StartsWith("每周") && today.DayOfWeek != DayOfWeek.Monday) continue;
            foreach (string t in Times(m.Frequency))
            {
                DueItem item = new DueItem { Med = m, Time = t, Key = m.Id + "|" + ds + "|" + t };
                todayItems.Add(item);
            }
        }
        todayItems.Sort(delegate(DueItem a, DueItem b) { return a.Time.CompareTo(b.Time); });
        foreach (DueItem item in todayItems)
        {
            ReminderMed m = item.Med;
            int i = todayGrid.Rows.Add();
            todayGrid.Rows[i].Cells[0].Value = m.Id; todayGrid.Rows[i].Cells[1].Value = item.Time; todayGrid.Rows[i].Cells[2].Value = m.Name;
            todayGrid.Rows[i].Cells[3].Value = m.Dose; todayGrid.Rows[i].Cells[4].Value = m.Frequency; todayGrid.Rows[i].Cells[5].Value = taken.Contains(item.Key);
            if (taken.Contains(item.Key)) todayGrid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(232, 246, 233);
        }
        int done = 0; foreach (DueItem item in todayItems) if (taken.Contains(item.Key)) done++;
        summary.Text = string.Format("今日待服 {0} 项，已服 {1} 项，剩余 {2} 项", todayItems.Count, done, todayItems.Count - done);
        nextInfo.Text = GetNextText();
        loading = false;
    }

    string GetNextText()
    {
        DateTime now = DateTime.Now; string ds = now.ToString("yyyy-MM-dd");
        foreach (DueItem item in todayItems)
        {
            if (taken.Contains(item.Key)) continue;
            DateTime due = DateTime.ParseExact(ds + " " + item.Time, "yyyy-MM-dd HH:mm", null);
            if (due >= now) return string.Format("下一次：{0} {1}（{2}）", item.Time, item.Med.Name, item.Med.Dose);
        }
        return "今日计划已全部完成或暂无后续待服项目。";
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (medName.Text.Trim().Length == 0) { Kit.SetError(error, "请输入药品名称。"); return; }
        if (dose.Text.Trim().Length == 0) { Kit.SetError(error, "请输入剂量，例如 1片、5ml。"); return; }
        if (end.Value.Date < start.Value.Date) { Kit.SetError(error, "结束日期不能早于开始日期。"); return; }
        ReminderMed m = new ReminderMed { Id = editIndex >= 0 ? meds[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Name = medName.Text.Trim(), Dose = dose.Text.Trim(), Frequency = frequency.Text, Start = start.Value.ToString("yyyy-MM-dd"), End = end.Value.ToString("yyyy-MM-dd") };
        if (editIndex >= 0) meds[editIndex] = m; else meds.Add(m);
        Save(); RefreshMeds(); RefreshToday(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; medName.Clear(); dose.Clear(); frequency.SelectedIndex = 0; start.Value = DateTime.Today; end.Value = DateTime.Today.AddDays(7); Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (medGrid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条用药计划。"); return; }
        int i = medGrid.SelectedRows[0].Index;
        if (i < 0 || i >= meds.Count || !Kit.DeleteConfirm(meds[i].Name)) return;
        meds.RemoveAt(i); Save(); RefreshMeds(); RefreshToday(); ClearInput(null, EventArgs.Empty);
    }

    void MedSelectionChanged(object sender, EventArgs e)
    {
        if (medGrid.SelectedRows.Count == 0) return;
        int i = medGrid.SelectedRows[0].Index;
        if (i < 0 || i >= meds.Count) return;
        ReminderMed m = meds[i]; editIndex = i;
        medName.Text = m.Name; dose.Text = m.Dose;
        if (frequency.Items.Contains(m.Frequency)) frequency.SelectedItem = m.Frequency;
        DateTime d; if (DateTime.TryParse(m.Start, out d)) start.Value = d; if (DateTime.TryParse(m.End, out d)) end.Value = d;
    }

    void TodayGridCellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        if (loading || e.RowIndex < 0 || e.ColumnIndex != 5 || e.RowIndex >= todayItems.Count) return;
        object v = todayGrid.Rows[e.RowIndex].Cells[5].Value;
        bool yes = v != null && Convert.ToBoolean(v);
        string key = todayItems[e.RowIndex].Key;
        if (yes) taken.Add(key); else taken.Remove(key);
        SaveTaken(); RefreshToday();
    }

    void TimerTick()
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        if (today != currentDay)
        {
            currentDay = today; notified.Clear(); RefreshToday();
        }
        CheckDue();
    }

    void CheckDue()
    {
        DateTime now = DateTime.Now; string ds = now.ToString("yyyy-MM-dd");
        foreach (DueItem item in todayItems)
        {
            if (taken.Contains(item.Key)) continue;
            DateTime due = DateTime.ParseExact(ds + " " + item.Time, "yyyy-MM-dd HH:mm", null);
            if (now >= due && now <= due.AddMinutes(10) && !notified.Contains(item.Key))
            {
                notified.Add(item.Key);
                notify.BalloonTipTitle = "用药提醒";
                notify.BalloonTipText = string.Format("现在应服用：{0}　剂量：{1}", item.Med.Name, item.Med.Dose);
                notify.ShowBalloonTip(5000);
            }
        }
        nextInfo.Text = GetNextText();
    }
}
