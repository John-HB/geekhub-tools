using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class TodoItem
{
    public string Id, Title, Priority, Due, Tag, Note; public bool Done;
    public TodoItem(string id, string title, string priority, string due, string tag, string note, bool done) { Id=id; Title=title; Priority=priority; Due=due; Tag=tag; Note=note; Done=done; }
}

internal sealed class MainForm : Form
{
    private const string ToolName = "待办清单";
    private readonly List<TodoItem> items = new List<TodoItem>();
    private readonly string path = Store.PathFor(ToolName, "todo.csv");
    private readonly TextBox title, tag, note, search; private readonly ComboBox priority, sort; private readonly DateTimePicker due;
    private readonly DataGridView grid; private readonly Label error; private int editIndex = -1;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1080; Height = 760; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("管理任务、优先级和截止日，支持完成勾选、排序、搜索与持久化。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        Panel entry = new Panel(); entry.Dock = DockStyle.Top; entry.Height = 142; entry.Padding = new Padding(10, 6, 10, 6);
        FlowLayoutPanel row1 = new FlowLayoutPanel(); row1.Dock = DockStyle.Top; row1.Height = 44;
        row1.Controls.Add(Theme.Label("任务")); title = Theme.Input(false); title.Width = 360; title.Name = "任务标题"; row1.Controls.Add(title);
        row1.Controls.Add(Theme.Label("优先级")); priority = new ComboBox(); priority.Width = 80; priority.DropDownStyle = ComboBoxStyle.DropDownList; priority.Items.AddRange(new object[] { "高", "中", "低" }); priority.SelectedIndex = 1; row1.Controls.Add(priority);
        row1.Controls.Add(Theme.Label("截止日")); due = new DateTimePicker(); due.Width = 125; due.ShowCheckBox = true; row1.Controls.Add(due);
        row1.Controls.Add(Theme.Label("标签")); tag = Theme.Input(false); tag.Width = 130; row1.Controls.Add(tag); entry.Controls.Add(row1);
        FlowLayoutPanel row2 = new FlowLayoutPanel(); row2.Dock = DockStyle.Top; row2.Height = 45;
        row2.Controls.Add(Theme.Label("备注")); note = Theme.Input(false); note.Width = 510; row2.Controls.Add(note);
        row2.Controls.Add(Theme.Button("新增", Add)); row2.Controls.Add(Theme.Button("更新", Update)); row2.Controls.Add(Theme.Button("删除", Delete)); entry.Controls.Add(row2);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 25; entry.Controls.Add(error); Controls.Add(entry);
        Panel toolbar = new Panel(); toolbar.Dock = DockStyle.Top; toolbar.Height = 48; toolbar.Padding = new Padding(8, 5, 8, 5);
        search = Theme.Input(false); search.Location = new Point(8, 9); search.Width = 280; search.TextChanged += delegate { Refresh(); }; toolbar.Controls.Add(search);
        toolbar.Controls.Add(Theme.Label("排序")); sort = new ComboBox(); sort.Width = 150; sort.DropDownStyle = ComboBoxStyle.DropDownList; sort.Items.AddRange(new object[] { "优先级", "截止日", "标题" }); sort.SelectedIndex = 0;
        sort.SelectedIndexChanged += delegate { Refresh(); }; sort.Location = new Point(340, 7); toolbar.Controls.Add(sort); Controls.Add(toolbar);
        grid = new DataGridView(); grid.Dock = DockStyle.Fill; grid.AllowUserToAddRows = false; grid.AllowUserToResizeRows = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        DataGridViewCheckBoxColumn doneColumn = new DataGridViewCheckBoxColumn(); doneColumn.Name = "done"; doneColumn.HeaderText = "完成"; doneColumn.FillWeight = 8; grid.Columns.Add(doneColumn);
        grid.Columns.Add("title", "任务"); grid.Columns.Add("priority", "优先级"); grid.Columns.Add("due", "截止日"); grid.Columns.Add("tag", "标签"); grid.Columns.Add("note", "备注");
        LayoutSafety.FillLastColumn(grid);
        grid.Columns[1].FillWeight = 30; grid.Columns[2].FillWeight = 10; grid.Columns[3].FillWeight = 14; grid.Columns[4].FillWeight = 15; grid.Columns[5].FillWeight = 23;
        grid.RowTemplate.Height = 32; grid.SelectionChanged += delegate { LoadSelected(); };
        grid.CurrentCellDirtyStateChanged += delegate { if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit); };
        grid.CellValueChanged += delegate { if (grid.CurrentCell != null && grid.CurrentCell.ColumnIndex == 0 && grid.CurrentRow != null && grid.CurrentRow.Tag is TodoItem) { ((TodoItem)grid.CurrentRow.Tag).Done = Convert.ToBoolean(grid.CurrentCell.Value); Persist(); Refresh(); } };
        Controls.Add(grid); Label hint = Theme.Label("提示：直接勾选“完成”即可保存；删除记录前会再次确认。"); hint.Dock = DockStyle.Bottom; hint.Height = 28; Controls.Add(hint);
head.BringToFront(); // 修正停靠顺序
entry.BringToFront(); // 修正停靠顺序
toolbar.BringToFront(); // 修正停靠顺序
grid.BringToFront(); // 修正停靠顺序
        grid.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        Load(); Refresh();
    }
    private void Add(object s, EventArgs e) { if (!OfficeUi.Required(error, title)) return; items.Add(ReadInput(Guid.NewGuid().ToString("N"), false)); Persist(); Refresh(); ClearInput(); }
    private void Update(object s, EventArgs e)
    {
        if (!OfficeUi.Required(error, title)) return;
        if (editIndex < 0 || editIndex >= items.Count) { OfficeUi.Error(error, "请先选择要更新的任务。"); return; }
        bool done = items[editIndex].Done; items[editIndex] = ReadInput(items[editIndex].Id, done); Persist(); Refresh(); ClearInput();
    }
    private void Delete(object s, EventArgs e)
    {
        if (editIndex < 0 || editIndex >= items.Count) { OfficeUi.Error(error, "请先选择要删除的任务。"); return; }
        if (!OfficeUi.ConfirmDelete(this, items[editIndex].Title)) return; items.RemoveAt(editIndex); Persist(); Refresh(); ClearInput();
    }
    private TodoItem ReadInput(string id, bool done) { return new TodoItem(id, title.Text.Trim(), priority.Text, due.Checked ? due.Value.ToString("yyyy-MM-dd") : "", tag.Text.Trim(), note.Text.Trim(), done); }
    private void ClearInput() { title.Clear(); tag.Clear(); note.Clear(); priority.SelectedIndex = 1; due.Checked = false; editIndex = -1; }
    private void LoadSelected()
    {
        if (grid.SelectedRows.Count == 0) return; TodoItem t = grid.SelectedRows[0].Tag as TodoItem; if (t == null) return;
        editIndex = items.IndexOf(t); title.Text = t.Title; tag.Text = t.Tag; note.Text = t.Note; priority.SelectedItem = t.Priority;
        DateTime d; if (DateTime.TryParse(t.Due, out d)) { due.Value = d; due.Checked = true; } else due.Checked = false;
    }
    private int Rank(string p) { return p == "高" ? 0 : p == "中" ? 1 : 2; }
    private void Refresh()
    {
        string key = search.Text.Trim().ToLowerInvariant(); List<TodoItem> view = items.Where(x => key.Length == 0 || (x.Title + " " + x.Tag + " " + x.Note).ToLowerInvariant().Contains(key)).ToList();
        if (sort.Text == "优先级") view = view.OrderBy(x => x.Done).ThenBy(x => Rank(x.Priority)).ThenBy(x => x.Due).ToList();
        else if (sort.Text == "截止日") view = view.OrderBy(x => x.Done).ThenBy(x => string.IsNullOrEmpty(x.Due) ? "9999" : x.Due).ToList();
        else view = view.OrderBy(x => x.Done).ThenBy(x => x.Title).ToList();
        grid.Rows.Clear();
        foreach (TodoItem t in view) { int i = grid.Rows.Add(t.Done, t.Title, t.Priority, t.Due, t.Tag, t.Note); grid.Rows[i].Tag = t; if (t.Done) { for (int c = 1; c < grid.Columns.Count; c++) grid.Rows[i].Cells[c].Style.ForeColor = Color.Gray; } }
    }
    private void Persist() { List<string[]> rows = new List<string[]>(); foreach (TodoItem t in items) rows.Add(new string[] { t.Id, t.Title, t.Priority, t.Due, t.Tag, t.Note, t.Done ? "1" : "0" }); Csv.Write(path, rows); }
    private void Load() { foreach (string[] p in Csv.Read(path)) if (p.Length >= 7) items.Add(new TodoItem(p[0], p[1], p[2], p[3], p[4], p[5], p[6] == "1")); }
}
