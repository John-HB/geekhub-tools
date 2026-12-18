using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class VersionRecord { public string Id, Document, Version, Date, Author, Note; public VersionRecord(string id, string d, string v, string date, string a, string n) { Id=id; Document=d; Version=v; Date=date; Author=a; Note=n; } }

internal sealed class MainForm : Form
{
    private const string ToolName = "文档版本记录";
    private readonly List<VersionRecord> records = new List<VersionRecord>();
    private readonly string path = Store.PathFor(ToolName, "versions.csv");
    private readonly TextBox document, version, author, note, search; private readonly DateTimePicker date; private readonly ListView list; private readonly Label error, stats; private int editIndex = -1;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1060; Height = 740; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("记录文档版本、修改人及说明，按文档和时间形成版本时间线并支持导出。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        Panel entry = new Panel(); entry.Dock = DockStyle.Top; entry.Height = 144; entry.Padding = new Padding(10, 6, 10, 6);
        FlowLayoutPanel row1 = new FlowLayoutPanel(); row1.Dock = DockStyle.Top; row1.Height = 44;
        row1.Controls.Add(Theme.Label("文档名")); document = Theme.Input(false); document.Width = 250; document.Name = "文档名"; row1.Controls.Add(document);
        row1.Controls.Add(Theme.Label("版本号")); version = Theme.Input(false); version.Width = 90; version.Name = "版本号"; row1.Controls.Add(version);
        row1.Controls.Add(Theme.Label("日期")); date = new DateTimePicker(); date.Width = 125; row1.Controls.Add(date);
        row1.Controls.Add(Theme.Label("修改人")); author = Theme.Input(false); author.Width = 120; author.Name = "修改人"; row1.Controls.Add(author); entry.Controls.Add(row1);
        FlowLayoutPanel row2 = new FlowLayoutPanel(); row2.Dock = DockStyle.Top; row2.Height = 45;
        row2.Controls.Add(Theme.Label("说明")); note = Theme.Input(false); note.Width = 480; note.Name = "修改说明"; row2.Controls.Add(note);
        row2.Controls.Add(Theme.Button("新增", Add)); row2.Controls.Add(Theme.Button("更新", Update)); row2.Controls.Add(Theme.Button("删除", Delete)); row2.Controls.Add(Theme.Button("导出", Export)); entry.Controls.Add(row2);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 25; entry.Controls.Add(error); Controls.Add(entry);
        Panel toolbar = new Panel(); toolbar.Dock = DockStyle.Top; toolbar.Height = 45; toolbar.Padding = new Padding(8, 5, 8, 5);
        search = Theme.Input(false); search.Location = new Point(8, 8); search.Width = 320; search.TextChanged += delegate { Refresh(); }; toolbar.Controls.Add(search); Controls.Add(toolbar);
        list = new ListView(); list.Dock = DockStyle.Fill; list.View = View.Details; list.FullRowSelect = true; list.GridLines = true;
        list.Columns.Add("文档", 190); list.Columns.Add("版本", 80); list.Columns.Add("日期", 105); list.Columns.Add("修改人", 95); list.Columns.Add("修改说明", 430);
        LayoutSafety.FillLastColumn(list);
        list.SelectedIndexChanged += delegate { LoadSelected(); }; Controls.Add(list);
        list.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        stats = Theme.Label(""); stats.Dock = DockStyle.Bottom; stats.Height = 30; Controls.Add(stats); Load(); Refresh();
head.BringToFront(); // 修正停靠顺序
entry.BringToFront(); // 修正停靠顺序
toolbar.BringToFront(); // 修正停靠顺序
list.BringToFront(); // 修正停靠顺序
    }
    private void Add(object s, EventArgs e) { if (!Validate(error, document, version, author, note)) return; records.Add(new VersionRecord(Guid.NewGuid().ToString("N"), document.Text.Trim(), version.Text.Trim(), date.Value.ToString("yyyy-MM-dd"), author.Text.Trim(), note.Text.Trim())); Persist(); Refresh(); Clear(); }
    private void Update(object s, EventArgs e)
    {
        if (!Validate(error, document, version, author, note)) return;
        if (editIndex < 0 || editIndex >= records.Count) { OfficeUi.Error(error, "请先选择要更新的版本记录。"); return; }
        records[editIndex] = new VersionRecord(records[editIndex].Id, document.Text.Trim(), version.Text.Trim(), date.Value.ToString("yyyy-MM-dd"), author.Text.Trim(), note.Text.Trim()); Persist(); Refresh(); Clear();
    }
    private void Delete(object s, EventArgs e)
    {
        if (editIndex < 0 || editIndex >= records.Count) { OfficeUi.Error(error, "请先选择要删除的版本记录。"); return; }
        if (!OfficeUi.ConfirmDelete(this, records[editIndex].Document + " " + records[editIndex].Version)) return; records.RemoveAt(editIndex); Persist(); Refresh(); Clear();
    }
    private static bool Validate(Label error, params TextBox[] boxes) { return OfficeUi.Required(error, boxes); }
    private void Clear() { document.Clear(); version.Clear(); author.Clear(); note.Clear(); editIndex = -1; }
    private void LoadSelected() { if (list.SelectedItems.Count == 0) return; int i = (int)list.SelectedItems[0].Tag; VersionRecord r = records[i]; editIndex = i; document.Text = r.Document; version.Text = r.Version; author.Text = r.Author; note.Text = r.Note; DateTime d; if (DateTime.TryParse(r.Date, out d)) date.Value = d; }
    private void Refresh()
    {
        string key = search.Text.Trim().ToLowerInvariant(); list.BeginUpdate(); list.Items.Clear();
        foreach (VersionRecord r in records.Where(x => key.Length == 0 || (x.Document + " " + x.Version + " " + x.Author + " " + x.Note).ToLowerInvariant().Contains(key)).OrderBy(x => x.Document).ThenByDescending(x => x.Date))
        { ListViewItem row = new ListViewItem(new string[] { r.Document, r.Version, r.Date, r.Author, r.Note }); row.Tag = records.IndexOf(r); list.Items.Add(row); }
        list.EndUpdate(); stats.Text = "文档数：" + records.Select(x => x.Document).Distinct().Count() + "    版本记录：" + records.Count + "    显示：" + list.Items.Count;
    }
    private void Persist() { List<string[]> rows = new List<string[]>(); foreach (VersionRecord r in records) rows.Add(new string[] { r.Id, r.Document, r.Version, r.Date, r.Author, r.Note }); Csv.Write(path, rows); }
    private void Load() { foreach (string[] p in Csv.Read(path)) if (p.Length >= 6) records.Add(new VersionRecord(p[0], p[1], p[2], p[3], p[4], p[5])); }
    private void Export(object s, EventArgs e)
    {
        List<string[]> rows = new List<string[]>(); rows.Add(new string[] { "文档名", "版本号", "修改日期", "修改人", "修改说明" }); foreach (VersionRecord r in records.OrderBy(x => x.Document).ThenByDescending(x => x.Date)) rows.Add(new string[] { r.Document, r.Version, r.Date, r.Author, r.Note });
        if (OfficeUi.SaveCsv(ToolName, "文档版本记录.csv", OfficeUi.BuildCsv(rows), this)) OfficeUi.Error(error, "已导出。");
    }
}
