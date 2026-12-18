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

public sealed class MainForm : Form
{
    const string Tool = "内容发布排期表";
    const string File = "schedule.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox title, q;
    ComboBox platform, status;
    DateTimePicker day;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(980, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("平台", 16, 20, 40, 23));
        platform = Kit.ComboBox(new string[] { "小红书", "抖音", "视频号", "B站", "公众号", "知乎", "微博" }, 58, 17, 100); Controls.Add(platform);
        Controls.Add(Kit.Label("标题", 172, 20, 40, 23));
        title = Kit.TextBox("", 214, 17, 320, false); Controls.Add(title);
        Controls.Add(Kit.Label("发布日期", 548, 20, 66, 23));
        day = Kit.DatePicker(DateTime.Today, 616, 17, 120); Controls.Add(day);
        Controls.Add(Kit.Label("状态", 750, 20, 40, 23));
        status = Kit.ComboBox(new string[] { "选题中", "已定稿", "已发布" }, 792, 17, 90); Controls.Add(status);
        err = Kit.ErrorLabel(16, 54, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加排期", 16, 82, 100, Add));
        Controls.Add(Kit.Button("标记已发布", 126, 82, 110, Publish));
        Controls.Add(Kit.Button("删除选中", 246, 82, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 356, 82, 100, (s, e) => Kit.ExportGrid(grid, "发布排期.csv")));
        q = Kit.TextBox("", 756, 85, 202, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 114, 948, 44); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 162, 948, 462, "发布日期", "平台", "标题", "状态", "距今天数");
        Controls.Add(grid);
        LoadAll();
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 4) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        List<string[]> sorted = new List<string[]>(rows);
        sorted.Sort(delegate (string[] a, string[] b) { return string.CompareOrdinal(Kit.Get(a, 0), Kit.Get(b, 0)); });
        int plan = 0, draft = 0, pub = 0;
        foreach (string[] r in sorted)
        {
            string st = Kit.Get(r, 3);
            if (st == "已发布") pub++; else if (st == "已定稿") draft++; else plan++;
            DateTime d;
            string left = "—";
            if (DateTime.TryParse(r[0], out d)) left = ((d.Date - DateTime.Today).Days).ToString();
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], st, left);
        }
        stat.Text = "共 " + rows.Count + " 条排期：选题中 " + plan + "，已定稿 " + draft + "，已发布 " + pub + "。表格按发布日期升序，负数表示已过期未发布。";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (title.Text.Trim().Length == 0) { Kit.SetError(err, "请填写内容标题。"); return; }
        rows.Add(new string[] { day.Value.ToString("yyyy-MM-dd"), platform.SelectedItem.ToString(), title.Text.Trim(), status.SelectedItem.ToString() });
        Kit.SaveCsv(Tool, File, rows);
        title.Text = "";
        Refresh1();
    }

    void Publish(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条排期。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string t = Cell(grid, idx, 2);
        for (int i = 0; i < rows.Count; i++) if (rows[i][2] == t && rows[i][1] == Cell(grid, idx, 1)) { rows[i][3] = "已发布"; break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条排期。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string t = Cell(grid, idx, 2);
        if (!Kit.DeleteConfirm(t)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][2] == t && rows[i][1] == Cell(grid, idx, 1)) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
