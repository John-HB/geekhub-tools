using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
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

public sealed class FamilyEvent
{
    public string Id, Date, Member, Title, Remind, RemindTime;
}

public sealed class MainForm : Form
{
    const string Tool = "家庭共享日历";
    readonly List<FamilyEvent> events = new List<FamilyEvent>();
    readonly List<string> members = new List<string>();
    TextBox memberInput, title;
    ListBox memberList;
    ComboBox memberCombo;
    DateTimePicker eventDate, remindTime;
    CheckBox remind;
    MonthCalendar calendar;
    DataGridView grid;
    ListBox todayList;
    Label error, todaySummary;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "家庭共享日历";
        Font = Kit.UiFont;
        ClientSize = new Size(1060, 750);
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(Kit.Label("家庭成员", 18, 15, 270, 24));
        memberInput = Kit.TextBox("", 18, 44, 175, false); Controls.Add(memberInput);
        Controls.Add(Kit.Button("添加", 202, 42, 82, AddMember));
        memberList = new ListBox(); memberList.Location = new Point(18, 88); memberList.Size = new Size(266, 100); memberList.Font = Kit.UiFont; Controls.Add(memberList);
        Controls.Add(Kit.Button("删除成员", 18, 194, 125, DeleteMember));
        Label memberTip = Kit.Label("成员删除后，其既有事项仍保留并显示为“未分配”。", 18, 232, 266, 48); memberTip.ForeColor = Color.DimGray; Controls.Add(memberTip);
        calendar = new MonthCalendar(); calendar.Location = new Point(18, 294); calendar.Size = new Size(266, 180); calendar.Font = Kit.UiFont;
        calendar.DateSelected += delegate { eventDate.Value = calendar.SelectionStart; RefreshSelectedDate(); }; Controls.Add(calendar);
        Controls.Add(Kit.Button("导出 ICS", 18, 490, 125, ExportIcs));

        Controls.Add(Kit.Label("家庭事项", 320, 15, 300, 24));
        Controls.Add(Kit.Label("日期", 320, 51, 70, 23));
        eventDate = Kit.DatePicker(DateTime.Today, 398, 48, 170); Controls.Add(eventDate);
        Controls.Add(Kit.Label("成员", 588, 51, 60, 23));
        memberCombo = Kit.ComboBox(new string[0], 656, 48, 170); Controls.Add(memberCombo);
        Controls.Add(Kit.Label("事项", 320, 87, 70, 23));
        title = Kit.TextBox("", 398, 84, 428, false); Controls.Add(title);
        Controls.Add(Kit.Label("提醒", 320, 123, 70, 23));
        remind = new CheckBox(); remind.Text = "启用"; remind.Location = new Point(398, 122); remind.Size = new Size(70, 24); remind.Font = Kit.UiFont; Controls.Add(remind);
        remindTime = new DateTimePicker(); remindTime.Location = new Point(485, 120); remindTime.Size = new Size(110, 27); remindTime.Font = Kit.UiFont;
        remindTime.Format = DateTimePickerFormat.Time; remindTime.ShowUpDown = true; remindTime.Value = DateTime.Today.AddHours(9); Controls.Add(remindTime);
        error = Kit.ErrorLabel(320, 158, 700); Controls.Add(error);
        Controls.Add(Kit.Button("保存事项", 320, 195, 130, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 462, 195, 110, ClearInput));
        Controls.Add(Kit.Button("删除选中", 584, 195, 130, Delete));
        Controls.Add(Kit.Label("所选日期事项", 320, 238, 300, 22));
        grid = Kit.Grid(320, 263, 715, 280, "编号", "日期", "成员", "事项", "提醒", "提醒时间");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        todaySummary = Kit.Label("", 320, 554, 715, 24); Controls.Add(todaySummary);
        todayList = new ListBox(); todayList.Location = new Point(320, 580); todayList.Size = new Size(715, 125); todayList.Font = Kit.UiFont; Controls.Add(todayList);
        LoadData(); RefreshMembers(); RefreshSelectedDate(); RefreshToday();
    }

    void LoadData()
    {
        members.Clear();
        foreach (string s in Kit.ReadLines(Tool, "members.txt")) if (s.Trim().Length > 0) members.Add(s.Trim());
        if (members.Count == 0) members.Add("我");
        events.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "events.csv"))
        {
            FamilyEvent e = new FamilyEvent { Id = Kit.Get(r, 0), Date = Kit.Get(r, 1), Member = Kit.Get(r, 2), Title = Kit.Get(r, 3), Remind = Kit.Get(r, 4), RemindTime = Kit.Get(r, 5) };
            events.Add(e);
        }
    }

    void SaveMembers()
    {
        Kit.WriteText(Tool, "members.txt", string.Join(Environment.NewLine, members.ToArray()) + Environment.NewLine);
    }

    void SaveEvents()
    {
        List<string[]> rows = new List<string[]>();
        foreach (FamilyEvent e in events) rows.Add(new string[] { e.Id, e.Date, e.Member, e.Title, e.Remind, e.RemindTime });
        Kit.SaveCsv(Tool, "events.csv", rows);
    }

    void RefreshMembers()
    {
        memberList.Items.Clear(); memberCombo.Items.Clear();
        foreach (string m in members) { memberList.Items.Add(m); memberCombo.Items.Add(m); }
        if (memberCombo.Items.Count > 0) memberCombo.SelectedIndex = 0;
    }

    void RefreshSelectedDate()
    {
        grid.Rows.Clear();
        string ds = calendar.SelectionStart.ToString("yyyy-MM-dd");
        foreach (FamilyEvent e in events)
        {
            if (e.Date != ds) continue;
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = e.Id; grid.Rows[i].Cells[1].Value = e.Date; grid.Rows[i].Cells[2].Value = members.Contains(e.Member) ? e.Member : "未分配";
            grid.Rows[i].Cells[3].Value = e.Title; grid.Rows[i].Cells[4].Value = e.Remind == "1" ? "是" : "否"; grid.Rows[i].Cells[5].Value = e.RemindTime;
        }
    }

    void RefreshToday()
    {
        todayList.Items.Clear();
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        int count = 0;
        foreach (FamilyEvent e in events)
        {
            if (e.Date != today) continue;
            count++;
            todayList.Items.Add((e.Remind == "1" ? e.RemindTime + " 提醒　" : "") + e.Member + "：" + e.Title);
        }
        todaySummary.Text = "今日事项（" + DateTime.Today.ToString("yyyy-MM-dd") + "），共 " + count + " 项";
    }

    void AddMember(object sender, EventArgs e)
    {
        string m = memberInput.Text.Trim();
        if (m.Length == 0) { Kit.SetError(error, "请输入成员名称。"); return; }
        if (members.Contains(m)) { Kit.SetError(error, "该成员已存在。"); return; }
        members.Add(m); SaveMembers(); RefreshMembers(); memberInput.Clear(); memberCombo.SelectedItem = m; Kit.SetError(error, "");
    }

    void DeleteMember(object sender, EventArgs e)
    {
        if (memberList.SelectedIndex < 0) { Kit.SetError(error, "请先选择要删除的成员。"); return; }
        string m = memberList.SelectedItem.ToString();
        if (!Kit.DeleteConfirm(m)) return;
        members.Remove(m); SaveMembers(); RefreshMembers(); RefreshSelectedDate(); RefreshToday();
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (title.Text.Trim().Length == 0) { Kit.SetError(error, "请输入家庭事项内容。"); return; }
        if (memberCombo.SelectedItem == null) { Kit.SetError(error, "请先添加并选择家庭成员。"); return; }
        FamilyEvent ev = new FamilyEvent();
        ev.Id = editIndex >= 0 ? events[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8);
        ev.Date = eventDate.Value.ToString("yyyy-MM-dd"); ev.Member = memberCombo.SelectedItem.ToString(); ev.Title = title.Text.Trim();
        ev.Remind = remind.Checked ? "1" : "0"; ev.RemindTime = remindTime.Value.ToString("HH:mm");
        if (editIndex >= 0) events[editIndex] = ev; else events.Add(ev);
        SaveEvents(); calendar.SelectionStart = eventDate.Value; calendar.SelectionEnd = eventDate.Value;
        RefreshSelectedDate(); RefreshToday(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; title.Clear(); remind.Checked = false; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条家庭事项。"); return; }
        int i = grid.SelectedRows[0].Index;
        FamilyEvent target = null;
        string id = grid.Rows[i].Cells[0].Value == null ? "" : grid.Rows[i].Cells[0].Value.ToString();
        target = events.Find(delegate(FamilyEvent ev) { return ev.Id == id; });
        if (target == null) { Kit.SetError(error, "未找到对应事项，请刷新后重试。"); return; }
        if (!Kit.DeleteConfirm(target.Title)) return;
        events.Remove(target); SaveEvents(); RefreshSelectedDate(); RefreshToday(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        string id = grid.Rows[i].Cells[0].Value == null ? "" : grid.Rows[i].Cells[0].Value.ToString();
        FamilyEvent target = events.Find(delegate(FamilyEvent ev) { return ev.Id == id; });
        if (target == null) return;
        editIndex = events.IndexOf(target);
        DateTime d; if (DateTime.TryParse(target.Date, out d)) eventDate.Value = d;
        if (memberCombo.Items.Contains(target.Member)) memberCombo.SelectedItem = target.Member;
        title.Text = target.Title; remind.Checked = target.Remind == "1";
        DateTime t; if (DateTime.TryParse(target.RemindTime, out t)) remindTime.Value = DateTime.Today.Add(t.TimeOfDay);
    }

    static string IcsText(string s)
    {
        return (s ?? "").Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", " ").Replace("\n", " ");
    }

    void ExportIcs(object sender, EventArgs e)
    {
        if (events.Count == 0) { Kit.Info("当前没有可导出的家庭事项。"); return; }
        SaveFileDialog d = new SaveFileDialog(); d.Filter = "iCalendar 文件 (*.ics)|*.ics"; d.FileName = "家庭共享日历.ics";
        if (d.ShowDialog() != DialogResult.OK) return;
        try
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("BEGIN:VCALENDAR"); sb.AppendLine("VERSION:2.0"); sb.AppendLine("PRODID:-//GeekHub//Family Calendar//ZH-CN");
            foreach (FamilyEvent ev in events)
            {
                DateTime date; if (!DateTime.TryParse(ev.Date, out date)) continue;
                sb.AppendLine("BEGIN:VEVENT"); sb.AppendLine("UID:" + (ev.Id.Length == 0 ? Guid.NewGuid().ToString() : ev.Id) + "@geekhub.local");
                sb.AppendLine("DTSTAMP:" + DateTime.Now.ToString("yyyyMMddTHHmmss")); sb.AppendLine("DTSTART;VALUE=DATE:" + date.ToString("yyyyMMdd"));
                sb.AppendLine("DTEND;VALUE=DATE:" + date.AddDays(1).ToString("yyyyMMdd"));
                sb.AppendLine("SUMMARY:" + IcsText(ev.Title)); sb.AppendLine("DESCRIPTION:" + IcsText("成员：" + ev.Member + (ev.Remind == "1" ? "；提醒时间：" + ev.RemindTime : "")));
                sb.AppendLine("END:VEVENT");
            }
            sb.AppendLine("END:VCALENDAR");
            File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
            Kit.Info("已导出 ICS 文件：" + d.FileName);
        }
        catch (Exception ex) { Kit.Error("导出失败：" + ex.Message); }
    }
}
