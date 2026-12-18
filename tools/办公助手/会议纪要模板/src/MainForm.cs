using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class MainForm : Form
{
    private const string ToolName = "会议纪要模板";
    private readonly TextBox subject, attendees, topics, conclusions, preview;
    private readonly DateTimePicker time; private readonly DataGridView actionGrid; private readonly Label error;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1120; Height = 780; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("填写会议要素和行动项，生成主题明确、结论可追踪的规范会议纪要。"); head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill; SplitterSafety.Set(split, 610); split.Panel1MinSize = 480; split.Panel2MinSize = 400;
 Panel left = split.Panel1; left.Padding = new Padding(12);
        actionGrid = new DataGridView(); actionGrid.Dock = DockStyle.Fill; actionGrid.AllowUserToAddRows = false; actionGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        actionGrid.Columns.Add("task", "任务"); actionGrid.Columns.Add("owner", "负责人"); actionGrid.Columns.Add("due", "截止日期"); actionGrid.Columns.Add("status", "状态");
        LayoutSafety.FillLastColumn(actionGrid);
        actionGrid.Columns[0].FillWeight = 45; actionGrid.Columns[1].FillWeight = 18; actionGrid.Columns[2].FillWeight = 20; actionGrid.Columns[3].FillWeight = 17;
        actionGrid.RowTemplate.Height = 28; left.Controls.Add(actionGrid);
        Label actionTitle = Theme.Label("行动项"); actionTitle.Dock = DockStyle.Top; actionTitle.Height = 26; left.Controls.Add(actionTitle);
        AddArea(left, "会议结论", out conclusions, 95); AddArea(left, "议题与讨论要点", out topics, 120);
        FlowLayoutPanel basic = new FlowLayoutPanel(); basic.Dock = DockStyle.Top; basic.Height = 82;
        basic.Controls.Add(Theme.Label("会议主题")); subject = Theme.Input(false); subject.Width = 430; subject.Name = "会议主题"; basic.Controls.Add(subject);
        basic.Controls.Add(Theme.Label("会议时间")); time = new DateTimePicker(); time.Width = 175; time.Format = DateTimePickerFormat.Custom; time.CustomFormat = "yyyy-MM-dd HH:mm"; basic.Controls.Add(time);
        basic.Controls.Add(Theme.Label("参会人")); attendees = Theme.Input(false); attendees.Width = 430; attendees.Name = "参会人"; basic.Controls.Add(attendees); left.Controls.Add(basic);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 44;
        actions.Controls.Add(Theme.Button("新增行动项", delegate { actionGrid.Rows.Add("", "", "", "未开始"); }));
        actions.Controls.Add(Theme.Button("删除行动项", delegate { if (actionGrid.SelectedRows.Count > 0 && OfficeUi.ConfirmDelete(this, "所选行动项")) actionGrid.Rows.Remove(actionGrid.SelectedRows[0]); else if (actionGrid.SelectedRows.Count == 0) OfficeUi.Error(error, "请先选择行动项。"); }));
        left.Controls.Add(actions);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 24; left.Controls.Add(error);
 Panel right = split.Panel2; right.Padding = new Padding(12); Label p = Theme.Label("会议纪要预览"); p.Dock = DockStyle.Top; p.Height = 28; right.Controls.Add(p);
        preview = Theme.Input(true); preview.Dock = DockStyle.Fill; preview.ReadOnly = true; preview.BackColor = Color.White; right.Controls.Add(preview);
        FlowLayoutPanel rightActions = new FlowLayoutPanel(); rightActions.Dock = DockStyle.Bottom; rightActions.Height = 46;
        rightActions.Controls.Add(Theme.Button("生成纪要", Generate));
        rightActions.Controls.Add(Theme.Button("复制", delegate { Theme.Copy(preview.Text, this); }));
        rightActions.Controls.Add(Theme.Button("保存", delegate { if (OfficeUi.SaveText(ToolName, "会议纪要_" + time.Value.ToString("yyyyMMdd") + ".txt", preview.Text, this)) OfficeUi.Error(error, "已保存。"); }));
        right.Controls.Add(rightActions); preview.BringToFront(); Controls.Add(split);
        split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }
    private void AddArea(Panel panel, string title, out TextBox box, int height)
    {
        box = Theme.Input(true); box.Dock = DockStyle.Top; box.Height = height; box.Name = title; panel.Controls.Add(box);
        Label label = Theme.Label(title); label.Dock = DockStyle.Top; label.Height = 25; panel.Controls.Add(label);
    }
    private void Generate(object sender, EventArgs e)
    {
        if (!OfficeUi.Required(error, subject, attendees, topics, conclusions)) return;
        if (actionGrid.Rows.Count == 0) { OfficeUi.Error(error, "请至少添加一条行动项，便于会后跟进。"); return; }
        foreach (DataGridViewRow row in actionGrid.Rows)
            if (string.IsNullOrWhiteSpace(Convert.ToString(row.Cells[0].Value)) || string.IsNullOrWhiteSpace(Convert.ToString(row.Cells[1].Value)) || string.IsNullOrWhiteSpace(Convert.ToString(row.Cells[2].Value))) { OfficeUi.Error(error, "行动项的任务、负责人和截止日期不能为空。"); return; }
        StringBuilder sb = new StringBuilder(); sb.AppendLine("会议纪要"); sb.AppendLine("一、会议主题"); sb.AppendLine(subject.Text.Trim());
        sb.AppendLine(); sb.AppendLine("二、会议时间"); sb.AppendLine(time.Value.ToString("yyyy-MM-dd HH:mm"));
        sb.AppendLine(); sb.AppendLine("三、参会人员"); sb.AppendLine(attendees.Text.Trim());
        sb.AppendLine(); sb.AppendLine("四、议题与讨论要点"); AppendSection(sb, topics.Text);
        sb.AppendLine(); sb.AppendLine("五、会议结论"); AppendSection(sb, conclusions.Text);
        sb.AppendLine(); sb.AppendLine("六、行动项"); int i = 0;
        foreach (DataGridViewRow row in actionGrid.Rows) sb.AppendLine((++i) + ". " + Convert.ToString(row.Cells[0].Value) + "｜负责人：" + Convert.ToString(row.Cells[1].Value) + "｜截止：" + Convert.ToString(row.Cells[2].Value) + "｜状态：" + Convert.ToString(row.Cells[3].Value));
        sb.AppendLine(); sb.AppendLine("七、下次会议安排"); sb.AppendLine("（待定）");
        preview.Text = sb.ToString(); OfficeUi.Error(error, "");
    }
    private static void AppendSection(StringBuilder sb, string text) { string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'); int i = 0; foreach (string line in lines) if (!string.IsNullOrWhiteSpace(line)) sb.AppendLine((++i) + ". " + line.Trim()); }
}
