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
    const string Tool = "保养周期提醒";
    const string File = "maint.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox item, kmLast, kmInterval, months, q;
    DateTimePicker dateLast;
    DataGridView grid;
    Label err, stat;
    NumericUpDown currentKm;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("当前里程 km", 16, 20, 80, 23));
        currentKm = Kit.Number(30000m, 0, 1000000, 0, 100, 17, 90); Controls.Add(currentKm);
        Controls.Add(Kit.Label("保养项目", 202, 20, 66, 23));
        item = Kit.TextBox("", 270, 17, 170, false); Controls.Add(item);
        Controls.Add(Kit.Label("上次里程", 450, 20, 66, 23));
        kmLast = Kit.TextBox("0", 518, 17, 80, false); Controls.Add(kmLast);
        Controls.Add(Kit.Label("间隔 km", 606, 20, 60, 23));
        kmInterval = Kit.TextBox("5000", 668, 17, 70, false); Controls.Add(kmInterval);
        Controls.Add(Kit.Label("间隔月", 746, 20, 50, 23));
        months = Kit.TextBox("6", 798, 17, 60, false); Controls.Add(months);
        Controls.Add(Kit.Label("上次日期", 16, 58, 66, 23));
        dateLast = Kit.DatePicker(DateTime.Today.AddMonths(-5), 84, 55, 120); Controls.Add(dateLast);
        err = Kit.ErrorLabel(216, 58, 560); Controls.Add(err);
        Controls.Add(Kit.Button("添加项目", 16, 86, 100, Add));
        Controls.Add(Kit.Button("重置为今天", 126, 86, 110, Reset));
        Controls.Add(Kit.Button("删除选中", 246, 86, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 356, 86, 100, (s, e) => Kit.ExportGrid(grid, "保养周期.csv")));
        q = Kit.TextBox("", 796, 89, 188, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 118, 968, 44); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 166, 968, 458, "项目", "上次里程", "间隔km", "上次日期", "间隔月", "剩余km", "剩余天", "状态");
        Controls.Add(grid);
        LoadAll();
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 5) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        double cur = (double)currentKm.Value;
        int over = 0, soon = 0, ok = 0;
        foreach (string[] r in rows)
        {
            double kl, ki, mm;
            double.TryParse(r[1], out kl);
            double.TryParse(r[2], out ki);
            double.TryParse(r[4], out mm);
            DateTime dl;
            DateTime.TryParse(r[3], out dl);
            double leftKm = kl + ki - cur;
            double leftDay = dl.AddMonths((int)mm).Subtract(DateTime.Today).TotalDays;
            string st;
            if (leftKm <= 0 || leftDay <= 0) { st = "已到期"; over++; }
            else if (leftKm <= 500 || leftDay <= 30) { st = "临近"; soon++; }
            else { st = "正常"; ok++; }
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], kl.ToString("0"), ki.ToString("0"), dl.ToString("yyyy-MM-dd"), mm.ToString("0"), leftKm.ToString("0"), leftDay.ToString("0"), st);
        }
        stat.Text = "共 " + rows.Count + " 项保养：正常 " + ok + "，临近（500 km 或 30 天内）" + soon + "，已到期 " + over + "。";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (item.Text.Trim().Length == 0) { Kit.SetError(err, "请填写保养项目。"); return; }
        double kl, ki, mm;
        if (!double.TryParse(kmLast.Text.Trim(), out kl)) kl = 0;
        if (!double.TryParse(kmInterval.Text.Trim(), out ki) || ki <= 0) ki = 5000;
        if (!double.TryParse(months.Text.Trim(), out mm) || mm <= 0) mm = 6;
        foreach (string[] r in rows) if (r[0] == item.Text.Trim()) { Kit.SetError(err, "该项目已存在，请先删除或换名。"); return; }
        rows.Add(new string[] { item.Text.Trim(), kl.ToString("0"), ki.ToString("0"), dateLast.Value.ToString("yyyy-MM-dd"), mm.ToString("0") });
        Kit.SaveCsv(Tool, File, rows);
        item.Text = "";
        Refresh1();
    }

    void Reset(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一项保养。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string nm = Cell(grid, idx, 0);
        for (int i = 0; i < rows.Count; i++)
            if (rows[i][0] == nm) { rows[i][1] = ((double)currentKm.Value).ToString("0"); rows[i][3] = DateTime.Today.ToString("yyyy-MM-dd"); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
        Kit.Info("已将「" + nm + "」的上次保养重置为当前里程与今天。");
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一项保养。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string nm = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(nm)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == nm) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
