using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class CalendarEvent { public string Id, Date, Title, Type, Time, Note; public CalendarEvent(string id, string date, string title, string type, string time, string note) { Id=id; Date=date; Title=title; Type=type; Time=time; Note=note; } }

internal sealed class MainForm : Form
{
    private const string ToolName = "工作日历";
    private readonly List<CalendarEvent> events = new List<CalendarEvent>();
    private readonly string path = Store.PathFor(ToolName, "events.csv");
    private readonly MonthCalendar calendarView; private readonly ListView todayList, dayList;
    private readonly TextBox title, note; private readonly ComboBox type; private readonly DateTimePicker time; private readonly Label error;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1040; Height = 760; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("在月历中选择日期，添加提醒、会议或截止事项；上方固定显示今日事项。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        SplitContainer top = new SafeSplitContainer(); top.Dock = DockStyle.Fill; SplitterSafety.Set(top, 410); top.Panel1MinSize = 350; top.Panel2MinSize = 420;
 Panel left = top.Panel1; left.Padding = new Padding(12); calendarView = new MonthCalendar(); calendarView.Dock = DockStyle.Top; calendarView.Height = 260; calendarView.MaxSelectionCount = 1;
        calendarView.DateSelected += delegate { RefreshLists(); }; left.Controls.Add(calendarView);
        Label legend = Theme.Label("蓝色为今日；加粗日期包含工作事项。"); legend.Dock = DockStyle.Top; left.Controls.Add(legend);
calendarView.BringToFront(); // 修正停靠顺序
legend.BringToFront(); // 修正停靠顺序
        SplitContainer lists = new SafeSplitContainer(); lists.Dock = DockStyle.Fill; lists.Orientation = Orientation.Horizontal; SplitterSafety.Set(lists, 280);
        Label tl = Theme.Label("今日事项"); tl.Dock = DockStyle.Top; tl.Height = 26; lists.Panel1.Controls.Add(tl);
        todayList = MakeList(); lists.Panel1.Controls.Add(todayList);
        Label dl = Theme.Label("所选日期：" ); dl.Dock = DockStyle.Top; dl.Height = 26; lists.Panel2.Controls.Add(dl);
        dayList = MakeList(); lists.Panel2.Controls.Add(dayList); top.Panel2.Controls.Add(lists); Controls.Add(top);
 Panel input = new Panel(); input.Dock = DockStyle.Bottom; input.Height = 112; input.Padding = new Padding(10, 6, 10, 6);
        FlowLayoutPanel row = new FlowLayoutPanel(); row.Dock = DockStyle.Top; row.Height = 44;
        row.Controls.Add(Theme.Label("事项")); title = Theme.Input(false); title.Width = 300; title.Name = "事项标题"; row.Controls.Add(title);
        row.Controls.Add(Theme.Label("类型")); type = new ComboBox(); type.Width = 100; type.DropDownStyle = ComboBoxStyle.DropDownList; type.Items.AddRange(new object[] { "提醒", "会议", "截止日" }); type.SelectedIndex = 0; row.Controls.Add(type);
        row.Controls.Add(Theme.Label("时间")); time = new DateTimePicker(); time.Width = 100; time.Format = DateTimePickerFormat.Time; time.ShowUpDown = true; row.Controls.Add(time);
        row.Controls.Add(Theme.Button("添加", AddEvent)); row.Controls.Add(Theme.Button("删除所选", DeleteEvent)); input.Controls.Add(row);
        note = Theme.Input(false); note.Dock = DockStyle.Bottom; note.Height = 28; note.Name = "备注"; input.Controls.Add(note);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 24; input.Controls.Add(error); Controls.Add(input);
        top.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        Load(); RefreshLists();
    }
    private ListView MakeList() { ListView l = new ListView(); l.Dock = DockStyle.Fill; l.View = View.Details; l.FullRowSelect = true; l.GridLines = true; l.Columns.Add("时间", 70); l.Columns.Add("类型", 70); l.Columns.Add("事项", 220); l.Columns.Add("备注", 160); return l; }
    private void AddEvent(object s, EventArgs e)
    {
        if (!OfficeUi.Required(error, title)) return; events.Add(new CalendarEvent(Guid.NewGuid().ToString("N"), calendarView.SelectionStart.ToString("yyyy-MM-dd"), title.Text.Trim(), type.Text, time.Value.ToString("HH:mm"), note.Text.Trim()));
        Persist(); RefreshLists(); title.Clear(); note.Clear(); OfficeUi.Error(error, "事项已添加。");
    }
    private void DeleteEvent(object s, EventArgs e)
    {
        ListView source = dayList.SelectedItems.Count > 0 ? dayList : (todayList.SelectedItems.Count > 0 ? todayList : null);
        if (source == null) { OfficeUi.Error(error, "请先选择要删除的事项。"); return; } CalendarEvent ev = source.SelectedItems[0].Tag as CalendarEvent;
        if (!OfficeUi.ConfirmDelete(this, ev.Title)) return; events.Remove(ev); Persist(); RefreshLists();
    }
    private void RefreshLists()
    {
        string selectedDate = calendarView.SelectionStart.ToString("yyyy-MM-dd"); string today = DateTime.Today.ToString("yyyy-MM-dd");
        todayList.Items.Clear(); dayList.Items.Clear();
        foreach (CalendarEvent ev in events.OrderBy(x => x.Time))
        {
            if (ev.Date == today) AddEventRow(todayList, ev);
            if (ev.Date == selectedDate) AddEventRow(dayList, ev);
        }
        calendarView.BoldedDates = events.Select(x => { DateTime d; return DateTime.TryParse(x.Date, out d) ? d : DateTime.Today; }).Distinct().ToArray();
    }
    private static void AddEventRow(ListView list, CalendarEvent ev) { ListViewItem row = new ListViewItem(new string[] { ev.Time, ev.Type, ev.Title, ev.Note }); row.Tag = ev; list.Items.Add(row); }
    private void Persist() { List<string[]> rows = new List<string[]>(); foreach (CalendarEvent ev in events) rows.Add(new string[] { ev.Id, ev.Date, ev.Title, ev.Type, ev.Time, ev.Note }); Csv.Write(path, rows); }
    private void Load() { foreach (string[] p in Csv.Read(path)) if (p.Length >= 6) events.Add(new CalendarEvent(p[0], p[1], p[2], p[3], p[4], p[5])); }
}
