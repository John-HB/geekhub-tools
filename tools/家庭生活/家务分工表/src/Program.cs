using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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

public sealed class Chore
{
    public string Id, Name, Owner, Frequency, DoneWeek;
    public bool Done;
}

public sealed class MainForm : Form
{
    const string Tool = "家务分工表";
    readonly List<Chore> chores = new List<Chore>();
    readonly List<string> members = new List<string>();
    TextBox memberInput, taskInput;
    ListBox memberList;
    ComboBox owner, frequency;
    DataGridView grid;
    Label error, stats, detail;
    bool loading = true;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "家务分工表";
        Font = Kit.UiFont;
        ClientSize = new Size(1060, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("家庭成员", 18, 15, 300, 24));
        memberInput = Kit.TextBox("", 18, 44, 165, false); Controls.Add(memberInput);
        Controls.Add(Kit.Button("添加成员", 192, 42, 110, AddMember));
        memberList = new ListBox(); memberList.Location = new Point(18, 88); memberList.Size = new Size(284, 100); memberList.Font = Kit.UiFont; Controls.Add(memberList);
        Controls.Add(Kit.Button("删除成员", 18, 196, 120, DeleteMember));

        Controls.Add(Kit.Label("家务任务", 18, 246, 300, 24));
        Controls.Add(Kit.Label("任务", 18, 282, 65, 23));
        taskInput = Kit.TextBox("", 88, 279, 214, false); Controls.Add(taskInput);
        Controls.Add(Kit.Label("负责人", 18, 318, 65, 23));
        owner = Kit.ComboBox(new string[0], 88, 315, 214); Controls.Add(owner);
        Controls.Add(Kit.Label("频率", 18, 354, 65, 23));
        frequency = Kit.ComboBox(new string[] { "每天", "每周", "每月" }, 88, 351, 214); Controls.Add(frequency);
        error = Kit.ErrorLabel(18, 391, 284); Controls.Add(error);
        Controls.Add(Kit.Button("添加任务", 18, 430, 130, AddTask));
        Controls.Add(Kit.Button("删除选中任务", 160, 430, 142, DeleteTask));
        Label tip = Kit.Label("勾选“本周完成”后自动保存；每周一自动开始新一轮统计。", 18, 480, 284, 55); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        stats = Kit.Label("", 330, 18, 705, 30); stats.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); Controls.Add(stats);
        detail = Kit.Label("", 330, 53, 705, 45); Controls.Add(detail);
        grid = Kit.Grid(330, 104, 705, 505, "编号", "任务", "负责人", "频率", "本周完成");
        grid.ReadOnly = false;
        grid.Columns[0].Visible = false;
        grid.Columns.RemoveAt(4);
        DataGridViewCheckBoxColumn check = new DataGridViewCheckBoxColumn();
        check.Name = "本周完成"; check.HeaderText = "本周完成"; check.Width = 100; check.FillWeight = 100; check.ReadOnly = false;
        grid.Columns.Add(check);
        LayoutSafety.FillLastColumn(grid);
        for (int c = 0; c < grid.Columns.Count; c++) if (c != 4) grid.Columns[c].ReadOnly = true;
        grid.CellValueChanged += GridCellValueChanged;
        Controls.Add(grid);

        LoadData(); RefreshMembers(); RefreshGrid(); loading = false;
    }

    string Week { get { return Kit.Monday(DateTime.Today); } }

    void LoadData()
    {
        members.Clear();
        foreach (string s in Kit.ReadLines(Tool, "members.txt")) if (s.Trim().Length > 0) members.Add(s.Trim());
        if (members.Count == 0) members.Add("我");
        chores.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "chores.csv"))
        {
            Chore c = new Chore { Id = Kit.Get(r, 0), Name = Kit.Get(r, 1), Owner = Kit.Get(r, 2), Frequency = Kit.Get(r, 3), DoneWeek = Kit.Get(r, 4), Done = Kit.Get(r, 5) == "1" };
            chores.Add(c);
        }
    }

    void SaveMembers() { Kit.WriteText(Tool, "members.txt", string.Join(Environment.NewLine, members.ToArray()) + Environment.NewLine); }

    void SaveChores()
    {
        List<string[]> rows = new List<string[]>();
        foreach (Chore c in chores) rows.Add(new string[] { c.Id, c.Name, c.Owner, c.Frequency, c.DoneWeek, c.Done ? "1" : "0" });
        Kit.SaveCsv(Tool, "chores.csv", rows);
    }

    void RefreshMembers()
    {
        memberList.Items.Clear(); owner.Items.Clear();
        foreach (string m in members) { memberList.Items.Add(m); owner.Items.Add(m); }
        if (owner.Items.Count > 0) owner.SelectedIndex = 0;
    }

    void RefreshGrid()
    {
        loading = true;
        grid.Rows.Clear();
        int done = 0;
        Dictionary<string, int[]> byOwner = new Dictionary<string, int[]>();
        foreach (Chore c in chores)
        {
            bool currentDone = c.Done && c.DoneWeek == Week;
            if (currentDone) done++;
            if (!byOwner.ContainsKey(c.Owner)) byOwner[c.Owner] = new int[2];
            byOwner[c.Owner][0]++; if (currentDone) byOwner[c.Owner][1]++;
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = c.Id; grid.Rows[i].Cells[1].Value = c.Name; grid.Rows[i].Cells[2].Value = members.Contains(c.Owner) ? c.Owner : "未分配";
            grid.Rows[i].Cells[3].Value = c.Frequency; grid.Rows[i].Cells[4].Value = currentDone;
            if (currentDone) grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(232, 246, 233);
        }
        double rate = chores.Count == 0 ? 0 : (double)done / chores.Count * 100;
        stats.Text = string.Format("本周（{0} 起）完成率：{1:F1}%　已完成 {2} / {3} 项", Week, rate, done, chores.Count);
        List<string> lines = new List<string>();
        foreach (KeyValuePair<string, int[]> kv in byOwner) lines.Add(string.Format("{0}：{1}/{2}", kv.Key, kv.Value[1], kv.Value[0]));
        detail.Text = lines.Count == 0 ? "暂无分工任务。" : string.Join("　", lines.ToArray());
        loading = false;
    }

    void AddMember(object sender, EventArgs e)
    {
        string m = memberInput.Text.Trim();
        if (m.Length == 0) { Kit.SetError(error, "请输入成员名称。"); return; }
        if (members.Contains(m)) { Kit.SetError(error, "该成员已存在。"); return; }
        members.Add(m); SaveMembers(); RefreshMembers(); owner.SelectedItem = m; memberInput.Clear(); Kit.SetError(error, "");
    }

    void DeleteMember(object sender, EventArgs e)
    {
        if (memberList.SelectedIndex < 0) { Kit.SetError(error, "请先选择成员。"); return; }
        string m = memberList.SelectedItem.ToString();
        if (!Kit.DeleteConfirm(m)) return;
        members.Remove(m); SaveMembers(); RefreshMembers(); RefreshGrid();
    }

    void AddTask(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (taskInput.Text.Trim().Length == 0) { Kit.SetError(error, "请输入家务任务。"); return; }
        if (owner.SelectedItem == null) { Kit.SetError(error, "请先添加家庭成员。"); return; }
        chores.Add(new Chore { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Name = taskInput.Text.Trim(), Owner = owner.SelectedItem.ToString(), Frequency = frequency.Text, DoneWeek = "", Done = false });
        SaveChores(); RefreshGrid(); taskInput.Clear();
    }

    void DeleteTask(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条任务。"); return; }
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= chores.Count || !Kit.DeleteConfirm(chores[row].Name)) return;
        chores.RemoveAt(row); SaveChores(); RefreshGrid();
    }

    void GridCellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        if (loading || e.RowIndex < 0 || e.ColumnIndex != 4 || e.RowIndex >= chores.Count) return;
        object v = grid.Rows[e.RowIndex].Cells[4].Value;
        bool done = v != null && Convert.ToBoolean(v);
        chores[e.RowIndex].Done = done; chores[e.RowIndex].DoneWeek = done ? Week : "";
        SaveChores(); RefreshGrid();
    }
}
