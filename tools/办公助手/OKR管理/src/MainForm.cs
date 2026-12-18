using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class KrRecord { public string Id, Title; public int Progress; public KrRecord(string id, string title, int progress) { Id=id; Title=title; Progress=progress; } }
internal sealed class Objective { public string Id, Title, Deadline; public List<KrRecord> Results = new List<KrRecord>(); }

internal sealed class MainForm : Form
{
    private const string ToolName = "OKR管理";
    private readonly List<Objective> objectives = new List<Objective>();
    private readonly string path = Store.PathFor(ToolName, "okr.csv");
    private readonly ListView objectiveList, krList;
    private readonly TextBox objectiveTitle, krTitle; private readonly Label errorBox; private readonly NumericUpDown progress; private readonly DateTimePicker deadline;
    private readonly Label overall; private int selected = -1, editKr = -1;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1080; Height = 740; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("目标 Objective 与关键结果 Key Results 管理；整体完成度按全部 KR 进度平均计算。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill; SplitterSafety.Set(split, 440); split.Panel1MinSize = 350; split.Panel2MinSize = 500;
        objectiveList = new ListView(); objectiveList.Dock = DockStyle.Fill; objectiveList.View = View.Details; objectiveList.FullRowSelect = true; objectiveList.GridLines = true;
        objectiveList.Columns.Add("目标", 260); objectiveList.Columns.Add("截止日", 100); objectiveList.Columns.Add("完成度", 70);
        objectiveList.SelectedIndexChanged += delegate { SelectObjective(); }; split.Panel1.Controls.Add(objectiveList);
 Panel right = split.Panel2; right.Padding = new Padding(12);
        overall = Theme.Label("整体完成度：0%"); overall.Dock = DockStyle.Top; overall.Height = 34; overall.Font = new Font(Theme.UiFont.FontFamily, 12F, FontStyle.Bold); overall.ForeColor = Theme.Accent; right.Controls.Add(overall);
        FlowLayoutPanel objRow = new FlowLayoutPanel(); objRow.Dock = DockStyle.Top; objRow.Height = 43;
        objRow.Controls.Add(Theme.Label("目标")); objectiveTitle = Theme.Input(false); objectiveTitle.Width = 260; objectiveTitle.Name = "目标名称"; objRow.Controls.Add(objectiveTitle);
        objRow.Controls.Add(Theme.Label("截止")); deadline = new DateTimePicker(); deadline.Width = 125; objRow.Controls.Add(deadline); right.Controls.Add(objRow);
        FlowLayoutPanel objActions = new FlowLayoutPanel(); objActions.Dock = DockStyle.Top; objActions.Height = 42;
        objActions.Controls.Add(Theme.Button("新增目标", AddObjective)); objActions.Controls.Add(Theme.Button("更新目标", UpdateObjective)); objActions.Controls.Add(Theme.Button("删除目标", DeleteObjective)); right.Controls.Add(objActions);
        krList = new ListView(); krList.Dock = DockStyle.Fill; krList.View = View.Details; krList.FullRowSelect = true; krList.GridLines = true;
        krList.Columns.Add("关键结果", 380); krList.Columns.Add("进度", 80); krList.SelectedIndexChanged += delegate { SelectKr(); }; right.Controls.Add(krList);
        LayoutSafety.FillLastColumn(krList);
        LayoutSafety.FillLastColumn(objectiveList);
        FlowLayoutPanel krRow = new FlowLayoutPanel(); krRow.Dock = DockStyle.Bottom; krRow.Height = 48;
        krRow.Controls.Add(Theme.Label("KR")); krTitle = Theme.Input(false); krTitle.Width = 300; krTitle.Name = "关键结果"; krRow.Controls.Add(krTitle);
        krRow.Controls.Add(Theme.Label("%")); progress = new NumericUpDown(); progress.Minimum = 0; progress.Maximum = 100; progress.Width = 62; krRow.Controls.Add(progress); right.Controls.Add(krRow);
        FlowLayoutPanel krActions = new FlowLayoutPanel(); krActions.Dock = DockStyle.Bottom; krActions.Height = 44;
        krActions.Controls.Add(Theme.Button("新增 KR", AddKr)); krActions.Controls.Add(Theme.Button("更新 KR", UpdateKr)); krActions.Controls.Add(Theme.Button("删除 KR", DeleteKr)); right.Controls.Add(krActions);
        errorBox = Theme.Label(""); errorBox.Dock = DockStyle.Bottom; errorBox.Height = 26; right.Controls.Add(errorBox);
krList.BringToFront(); // 修正停靠顺序
        Controls.Add(split); Load(); RefreshObjectives(); if (objectives.Count > 0) { selected = 0; RefreshObjectives(); SelectObjective(); }
        split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }
    private Objective Current { get { return selected >= 0 && selected < objectives.Count ? objectives[selected] : null; } }
    private void AddObjective(object s, EventArgs e)
    {
        if (!OfficeUi.Required(errorBox, objectiveTitle)) return; objectives.Add(new Objective { Id = Guid.NewGuid().ToString("N"), Title = objectiveTitle.Text.Trim(), Deadline = deadline.Value.ToString("yyyy-MM-dd") });
        Persist(); RefreshObjectives(); selected = objectives.Count - 1; RefreshObjectives(); SelectObjective();
    }
    private void UpdateObjective(object s, EventArgs e)
    {
        if (!OfficeUi.Required(errorBox, objectiveTitle) || Current == null) { if (Current == null) OfficeUi.Error(errorBox, "请先选择一个目标。"); return; }
        Current.Title = objectiveTitle.Text.Trim(); Current.Deadline = deadline.Value.ToString("yyyy-MM-dd"); Persist(); RefreshObjectives(); SelectObjective();
    }
    private void DeleteObjective(object s, EventArgs e)
    {
        Objective o = Current; if (o == null) { OfficeUi.Error(errorBox, "请先选择一个目标。"); return; }
        if (!OfficeUi.ConfirmDelete(this, o.Title)) return; objectives.Remove(o); selected = -1; Persist(); RefreshObjectives(); ClearObjective(); RefreshKrs();
    }
    private void AddKr(object s, EventArgs e)
    {
        if (!OfficeUi.Required(errorBox, krTitle) || Current == null) { if (Current == null) OfficeUi.Error(errorBox, "请先选择一个目标。"); return; }
        Current.Results.Add(new KrRecord(Guid.NewGuid().ToString("N"), krTitle.Text.Trim(), (int)progress.Value)); Persist(); RefreshKrs(); RefreshObjectives();
    }
    private void UpdateKr(object s, EventArgs e)
    {
        if (!OfficeUi.Required(errorBox, krTitle) || Current == null) { return; }
        if (editKr < 0 || editKr >= Current.Results.Count) { OfficeUi.Error(errorBox, "请先选择一条 KR。"); return; }
        Current.Results[editKr].Title = krTitle.Text.Trim(); Current.Results[editKr].Progress = (int)progress.Value; Persist(); RefreshKrs(); RefreshObjectives();
    }
    private void DeleteKr(object s, EventArgs e)
    {
        if (Current == null || editKr < 0 || editKr >= Current.Results.Count) { OfficeUi.Error(errorBox, "请先选择一条 KR。"); return; }
        if (!OfficeUi.ConfirmDelete(this, Current.Results[editKr].Title)) return; Current.Results.RemoveAt(editKr); editKr = -1; Persist(); RefreshKrs(); RefreshObjectives();
    }
    private void RefreshObjectives()
    {
        objectiveList.BeginUpdate(); objectiveList.Items.Clear();
        foreach (Objective o in objectives)
        {
            int avg = o.Results.Count == 0 ? 0 : (int)Math.Round(o.Results.Average(x => x.Progress));
            ListViewItem row = new ListViewItem(new string[] { o.Title, o.Deadline, avg + "%" }); row.Tag = objectives.IndexOf(o); objectiveList.Items.Add(row);
        }
        objectiveList.EndUpdate();
        int all = objectives.Sum(o => o.Results.Count); int total = objectives.Sum(o => o.Results.Sum(x => x.Progress));
        overall.Text = "整体完成度：" + (all == 0 ? 0 : Math.Round((double)total / all, 1)).ToString("0.0") + "%    目标数：" + objectives.Count + "    KR 数：" + all;
    }
    private void SelectObjective()
    {
        if (objectiveList.SelectedItems.Count == 0) { selected = -1; ClearObjective(); RefreshKrs(); return; }
        selected = (int)objectiveList.SelectedItems[0].Tag; Objective o = Current; objectiveTitle.Text = o.Title;
        DateTime d; if (DateTime.TryParse(o.Deadline, out d)) deadline.Value = d; editKr = -1; RefreshKrs();
    }
    private void ClearObjective() { objectiveTitle.Clear(); krTitle.Clear(); editKr = -1; }
    private void RefreshKrs()
    {
        krList.BeginUpdate(); krList.Items.Clear();
        if (Current != null) foreach (KrRecord k in Current.Results) { ListViewItem row = new ListViewItem(new string[] { k.Title, k.Progress + "%" }); row.Tag = Current.Results.IndexOf(k); krList.Items.Add(row); }
        krList.EndUpdate();
    }
    private void SelectKr() { if (Current == null || krList.SelectedItems.Count == 0) { editKr = -1; return; } editKr = (int)krList.SelectedItems[0].Tag; KrRecord k = Current.Results[editKr]; krTitle.Text = k.Title; progress.Value = k.Progress; }
    private void Persist()
    {
        List<string[]> rows = new List<string[]>();
        foreach (Objective o in objectives) { rows.Add(new string[] { "O", o.Id, o.Title, o.Deadline }); foreach (KrRecord k in o.Results) rows.Add(new string[] { "K", o.Id, k.Id, k.Title, k.Progress.ToString() }); }
        Csv.Write(path, rows);
    }
    private void Load()
    {
        Dictionary<string, Objective> map = new Dictionary<string, Objective>(); List<string[]> krs = new List<string[]>();
        foreach (string[] p in Csv.Read(path))
        {
            if (p.Length < 4) continue;
            if (p[0] == "O") { Objective o = new Objective { Id = p[1], Title = p[2], Deadline = p[3] }; objectives.Add(o); map[o.Id] = o; }
            else if (p[0] == "K" && p.Length >= 6) krs.Add(p);
        }
        foreach (string[] p in krs) { Objective o; int n; if (map.TryGetValue(p[1], out o) && int.TryParse(p[5], out n)) o.Results.Add(new KrRecord(p[2], p[3], Math.Max(0, Math.Min(100, n)))); }
    }
}
