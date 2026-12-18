using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class LogRecord
{
    public string Date, Content, Tag; public decimal Hours;
    public LogRecord(string date, string content, decimal hours, string tag) { Date = date; Content = content; Hours = hours; Tag = tag; }
}

internal sealed class MainForm : Form
{
    private const string ToolName = "工作日志";
    private readonly List<LogRecord> records = new List<LogRecord>();
    private readonly string dataPath = Store.PathFor(ToolName, "records.csv");
    private readonly DateTimePicker date; private readonly TextBox content, tag, search; private readonly NumericUpDown hours;
    private readonly ListView list; private readonly Label error, summary; private int editIndex = -1;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1040; Height = 740; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("记录工作内容、耗时和标签，自动汇总日/周时长并支持搜索与 CSV 导出。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        Panel entry = new Panel(); entry.Dock = DockStyle.Top; entry.Height = 104; entry.Padding = new Padding(10, 6, 10, 6);
        FlowLayoutPanel row = new FlowLayoutPanel(); row.Dock = DockStyle.Top; row.Height = 45;
        row.Controls.Add(Theme.Label("日期")); date = new DateTimePicker(); date.Width = 125; row.Controls.Add(date);
        row.Controls.Add(Theme.Label("耗时(h)")); hours = new NumericUpDown(); hours.Minimum = 0; hours.Maximum = 24; hours.DecimalPlaces = 1; hours.Increment = 0.5M; hours.Width = 65; row.Controls.Add(hours);
        row.Controls.Add(Theme.Label("标签")); tag = Theme.Input(false); tag.Width = 130; tag.Name = "标签"; row.Controls.Add(tag); entry.Controls.Add(row);
        content = Theme.Input(false); content.Dock = DockStyle.Bottom; content.Height = 28; content.Name = "工作内容"; entry.Controls.Add(content);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 24; entry.Controls.Add(error); Controls.Add(entry);
        Panel toolbar = new FlowLayoutPanel(); toolbar.Dock = DockStyle.Top; toolbar.Height = 48; toolbar.Padding = new Padding(8, 5, 8, 5);
        search = Theme.Input(false); search.Location = new Point(8, 9); search.Width = 280; search.TextChanged += delegate { Refresh(); }; toolbar.Controls.Add(search);
        toolbar.Controls.Add(Theme.Button("新增", delegate { ClearInput(); })); toolbar.Controls.Add(Theme.Button("保存/更新", SaveRecord));
        toolbar.Controls.Add(Theme.Button("删除", DeleteRecord)); toolbar.Controls.Add(Theme.Button("导出 CSV", Export)); Controls.Add(toolbar);
        list = new ListView(); list.Dock = DockStyle.Fill; list.View = View.Details; list.FullRowSelect = true; list.GridLines = true;
        list.Columns.Add("日期", 110); list.Columns.Add("内容", 470); list.Columns.Add("耗时", 80); list.Columns.Add("标签", 150);
        LayoutSafety.FillLastColumn(list);
        list.SelectedIndexChanged += delegate { LoadSelected(); }; Controls.Add(list);
        summary = Theme.Label(""); summary.Dock = DockStyle.Bottom; summary.Height = 68; summary.Padding = new Padding(10, 6, 10, 6); summary.TextAlign = ContentAlignment.MiddleLeft; Controls.Add(summary);
head.BringToFront(); // 修正停靠顺序
entry.BringToFront(); // 修正停靠顺序
toolbar.BringToFront(); // 修正停靠顺序
list.BringToFront(); // 修正停靠顺序
        list.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        Load(); Refresh();
    }
    private void SaveRecord(object sender, EventArgs e)
    {
        if (!OfficeUi.Required(error, content)) return;
        if (hours.Value <= 0) { OfficeUi.Error(error, "耗时必须大于 0 小时。"); return; }
        string d = date.Value.ToString("yyyy-MM-dd"); LogRecord r = new LogRecord(d, content.Text.Trim(), hours.Value, tag.Text.Trim());
        if (editIndex >= 0 && editIndex < records.Count) records[editIndex] = r; else records.Add(r);
        Persist(); Refresh(); ClearInput(); OfficeUi.Error(error, "日志已保存。");
    }
    private void DeleteRecord(object sender, EventArgs e)
    {
        if (list.SelectedItems.Count == 0) { OfficeUi.Error(error, "请先选择一条日志。"); return; }
        int index = (int)list.SelectedItems[0].Tag;
        if (!OfficeUi.ConfirmDelete(this, records[index].Content)) return;
        records.RemoveAt(index); Persist(); Refresh(); ClearInput(); OfficeUi.Error(error, "日志已删除。");
    }
    private void ClearInput() { content.Clear(); hours.Value = 1; tag.Clear(); editIndex = -1; }
    private void LoadSelected()
    {
        if (list.SelectedItems.Count == 0) return; int index = (int)list.SelectedItems[0].Tag; LogRecord r = records[index];
        DateTime d; if (DateTime.TryParse(r.Date, out d)) date.Value = d; content.Text = r.Content; hours.Value = r.Hours; tag.Text = r.Tag; editIndex = index;
    }
    private void Refresh()
    {
        string key = search.Text.Trim().ToLowerInvariant(); list.BeginUpdate(); list.Items.Clear();
        foreach (LogRecord r in records)
        {
            if (key.Length > 0 && (r.Content + " " + r.Tag).ToLowerInvariant().IndexOf(key) < 0) continue;
            ListViewItem row = new ListViewItem(new string[] { r.Date, r.Content, r.Hours.ToString("0.0"), r.Tag }); row.Tag = records.IndexOf(r); list.Items.Add(row);
        }
        list.EndUpdate(); DateTime selected = date.Value; decimal day = records.Where(x => x.Date == selected.ToString("yyyy-MM-dd")).Sum(x => x.Hours);
        DateTime monday = OfficeUi.Monday(selected); decimal week = records.Where(x => { DateTime d; return DateTime.TryParse(x.Date, out d) && d >= monday && d < monday.AddDays(7); }).Sum(x => x.Hours);
        int count = records.Count(x => { DateTime d; return DateTime.TryParse(x.Date, out d) && d >= monday && d < monday.AddDays(7); });
        summary.Text = "当日合计：" + day.ToString("0.0") + " 小时    本周合计：" + week.ToString("0.0") + " 小时    本周记录：" + count + " 条    总记录：" + records.Count + " 条";
    }
    private void Persist()
    {
        List<string[]> rows = new List<string[]>(); foreach (LogRecord r in records) rows.Add(new string[] { r.Date, r.Content, r.Hours.ToString("0.0"), r.Tag }); Csv.Write(dataPath, rows);
    }
    private void Load() { foreach (string[] p in Csv.Read(dataPath)) { if (p.Length < 4) continue; decimal h; if (decimal.TryParse(p[2], out h)) records.Add(new LogRecord(p[0], p[1], h, p[3])); } }
    private void Export(object sender, EventArgs e)
    {
        List<string[]> rows = new List<string[]>(); rows.Add(new string[] { "日期", "工作内容", "耗时(h)", "标签" });
        foreach (LogRecord r in records) rows.Add(new string[] { r.Date, r.Content, r.Hours.ToString("0.0"), r.Tag });
        if (OfficeUi.SaveCsv(ToolName, "工作日志.csv", OfficeUi.BuildCsv(rows), this)) OfficeUi.Error(error, "已导出。");
    }
}
