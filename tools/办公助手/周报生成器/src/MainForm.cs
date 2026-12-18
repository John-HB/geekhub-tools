using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class MainForm : Form
{
    private const string ToolName = "周报生成器";
    private readonly DateTimePicker start, end;
    private readonly TextBox author, done, results, risks, next;
    private readonly TextBox preview;
    private readonly Label error;
    private readonly string draftPath = Store.PathFor(ToolName, "draft.txt");
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = ToolName; Width = 1080; Height = 780; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        Label head = Theme.Label("填写本周工作内容，自动生成结构完整、可直接发送的周报。"); head.Dock = DockStyle.Top; head.Height = 34;
        head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill; SplitterSafety.Set(split, 540); split.Panel1MinSize = 430; split.Panel2MinSize = 420;
 Panel left = split.Panel1; left.Padding = new Padding(12); left.AutoScroll = true;
        FlowLayoutPanel row = new FlowLayoutPanel(); row.Dock = DockStyle.Top; row.Height = 40;
        row.Controls.Add(Theme.Label("开始日期")); start = new DateTimePicker(); start.Width = 125; row.Controls.Add(start);
        row.Controls.Add(Theme.Label("结束日期")); end = new DateTimePicker(); end.Width = 125; row.Controls.Add(end);
        DateTime today = DateTime.Today; start.Value = OfficeUi.Monday(today); end.Value = start.Value.AddDays(6);
        row.Controls.Add(Theme.Label("姓名")); author = Theme.Input(false); author.Width = 130; author.Name = "姓名（可选）"; row.Controls.Add(author); left.Controls.Add(row);
        AddField(left, "本周完成事项（每行一项）", out done); AddField(left, "数据成果（尽量量化）", out results);
        AddField(left, "问题与风险（没有可写“无”）", out risks); AddField(left, "下周工作计划（每行一项）", out next);
        error = Theme.Label(""); error.Dock = DockStyle.Bottom; error.Height = 24; left.Controls.Add(error);
 Panel right = split.Panel2; right.Padding = new Padding(12);
        Label previewTitle = Theme.Label("周报预览"); previewTitle.Dock = DockStyle.Top; previewTitle.Height = 30; right.Controls.Add(previewTitle);
        preview = Theme.Input(true); preview.Dock = DockStyle.Fill; preview.ReadOnly = true; preview.BackColor = Color.White; right.Controls.Add(preview);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 46;
        actions.Controls.Add(Theme.Button("生成周报", delegate { Generate(); })); actions.Controls.Add(Theme.Button("复制", delegate { Theme.Copy(preview.Text, this); }));
        actions.Controls.Add(Theme.Button("保存", delegate { if (OfficeUi.SaveText(ToolName, "周报_" + end.Value.ToString("yyyyMMdd") + ".txt", preview.Text, this)) error.Text = "已保存。"; }));
        right.Controls.Add(actions); Controls.Add(split);
        split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        LoadDraft(); Generate();
    }
    private void AddField(Panel panel, string title, out TextBox box)
    {
        Label label = Theme.Label(title); label.Dock = DockStyle.Top; label.Height = 25; panel.Controls.Add(label);
        box = Theme.Input(true); box.Dock = DockStyle.Top; box.Height = 96; box.Margin = new Padding(0); box.Name = title.Replace("（每行一项）", ""); panel.Controls.Add(box);
label.BringToFront(); // 修正停靠顺序
box.BringToFront(); // 修正停靠顺序
        box.TextChanged += delegate { OfficeUi.Error(error, ""); SaveDraft(); };
    }
    private void SaveDraft()
    {
        try { File.WriteAllText(draftPath, string.Join("\r\n---SECTION---\r\n", new string[] { author.Text, done.Text, results.Text, risks.Text, next.Text }), new UTF8Encoding(false)); }
        catch { }
    }
    private void LoadDraft()
    {
        if (!File.Exists(draftPath)) return;
        try { string[] p = File.ReadAllText(draftPath, Encoding.UTF8).Split(new string[] { "\r\n---SECTION---\r\n", "\n---SECTION---\n" }, StringSplitOptions.None);
            author.Text = p.Length > 0 ? p[0] : ""; done.Text = p.Length > 1 ? p[1] : ""; results.Text = p.Length > 2 ? p[2] : "";
            risks.Text = p.Length > 3 ? p[3] : ""; next.Text = p.Length > 4 ? p[4] : "";
        } catch { }
    }
    private void Generate()
    {
        if (end.Value < start.Value) { OfficeUi.Error(error, "结束日期不能早于开始日期。"); return; }
        if (string.IsNullOrWhiteSpace(done.Text) || string.IsNullOrWhiteSpace(next.Text)) { OfficeUi.Error(error, "请至少填写本周完成事项和下周计划。"); return; }
        if (string.IsNullOrWhiteSpace(results.Text)) results.Text = "暂无量化数据，下一步将完善统计口径。";
        if (string.IsNullOrWhiteSpace(risks.Text)) risks.Text = "暂无重大风险。";
        OfficeUi.Error(error, "");
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("工作周报"); sb.AppendLine("汇报周期：" + start.Value.ToString("yyyy-MM-dd") + " 至 " + end.Value.ToString("yyyy-MM-dd"));
        if (!string.IsNullOrWhiteSpace(author.Text)) sb.AppendLine("汇报人：" + author.Text.Trim());
        sb.AppendLine(); sb.AppendLine("一、本周完成事项");
        AppendLines(sb, done.Text); sb.AppendLine(); sb.AppendLine("二、数据成果"); AppendLines(sb, results.Text);
        sb.AppendLine(); sb.AppendLine("三、问题与风险"); AppendLines(sb, risks.Text);
        sb.AppendLine(); sb.AppendLine("四、下周工作计划"); AppendLines(sb, next.Text);
        sb.AppendLine(); sb.AppendLine("五、需要协调与支持"); sb.AppendLine("（请根据实际情况补充，如无请删除本项。）");
        preview.Text = sb.ToString(); SaveDraft();
    }
    private static void AppendLines(StringBuilder sb, string text)
    {
        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        int n = 0; foreach (string line in lines) if (!string.IsNullOrWhiteSpace(line)) sb.AppendLine((++n) + ". " + line.Trim());
        if (n == 0) sb.AppendLine("无");
    }
}
