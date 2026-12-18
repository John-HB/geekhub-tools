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
    const string Tool = "员工排班表";
    const string File = "shift.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox staff, q;
    ComboBox shift;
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
        ClientSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("员工", 16, 20, 40, 23));
        staff = Kit.TextBox("", 58, 17, 140, false); Controls.Add(staff);
        Controls.Add(Kit.Label("日期", 208, 20, 40, 23));
        day = Kit.DatePicker(DateTime.Today, 250, 17, 120); Controls.Add(day);
        Controls.Add(Kit.Label("班次", 380, 20, 40, 23));
        shift = Kit.ComboBox(new string[] { "早班 08-16", "中班 12-20", "晚班 16-24", "全天", "休息" }, 422, 17, 120); Controls.Add(shift);
        err = Kit.ErrorLabel(16, 54, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加排班", 16, 82, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 82, 100, Delete));
        Controls.Add(Kit.Button("复制到明天", 236, 82, 110, CopyNext));
        Controls.Add(Kit.Button("导出 CSV", 356, 82, 100, (s, e) => Kit.ExportGrid(grid, "排班表.csv")));
        q = Kit.TextBox("", 736, 85, 162, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 114, 888, 44); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 162, 888, 442, "员工", "日期", "班次", "工时(h)");
        Controls.Add(grid);
        LoadAll();
    }

    static double Hours(string s)
    {
        if (s.StartsWith("早") || s.StartsWith("中") || s.StartsWith("晚")) return 8;
        if (s == "全天") return 12;
        return 0;
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 3) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        List<string[]> sorted = new List<string[]>(rows);
        sorted.Sort(delegate (string[] a, string[] b) { return string.CompareOrdinal(Kit.Get(a, 1), Kit.Get(b, 1)); });
        Dictionary<string, double> per = new Dictionary<string, double>();
        double total = 0;
        foreach (string[] r in sorted)
        {
            double h = Hours(r[2]);
            total += h;
            if (!per.ContainsKey(r[0])) per[r[0]] = 0;
            per[r[0]] += h;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], h.ToString("0"));
        }
        List<string> parts = new List<string>();
        foreach (KeyValuePair<string, double> kv in per) parts.Add(kv.Key + " " + kv.Value.ToString("0") + "h");
        stat.Text = "共 " + rows.Count + " 条排班，总工时 " + total.ToString("0") + " 小时。\r\n按人工时：" + (parts.Count > 0 ? string.Join("、", parts.ToArray()) : "暂无");
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (staff.Text.Trim().Length == 0) { Kit.SetError(err, "请填写员工姓名。"); return; }
        string d = day.Value.ToString("yyyy-MM-dd");
        foreach (string[] r in rows)
            if (r[0] == staff.Text.Trim() && r[1] == d) { Kit.SetError(err, "该员工当天已有排班，请先删除后再添加。"); return; }
        rows.Add(new string[] { staff.Text.Trim(), d, shift.SelectedItem.ToString() });
        Kit.SaveCsv(Tool, File, rows);
        staff.Text = "";
        Refresh1();
    }

    void CopyNext(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string d = day.Value.ToString("yyyy-MM-dd");
        string nd = day.Value.AddDays(1).ToString("yyyy-MM-dd");
        int n = 0;
        foreach (string[] r in rows)
        {
            if (r[1] != d) continue;
            bool dup = false;
            foreach (string[] x in rows) if (x[0] == r[0] && x[1] == nd) dup = true;
            if (dup) continue;
            rows.Add(new string[] { r[0], nd, r[2] });
            n++;
        }
        if (n == 0) { Kit.SetError(err, "当天没有可复制的排班（或明天已有排班）。"); return; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
        Kit.Info("已复制 " + n + " 条排班到 " + nd);
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条排班。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string s = Cell(grid, idx, 0), d = Cell(grid, idx, 1);
        if (!Kit.DeleteConfirm(s + " " + d)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == s && rows[i][1] == d) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
