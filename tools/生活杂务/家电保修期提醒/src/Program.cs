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
    const string Tool = "家电保修期提醒";
    const string File = "warranty.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox name, brand, note, q;
    DateTimePicker buy;
    NumericUpDown months;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(940, 630);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("家电名称", 16, 20, 66, 23));
        name = Kit.TextBox("", 84, 17, 150, false); Controls.Add(name);
        Controls.Add(Kit.Label("品牌型号", 246, 20, 60, 23));
        brand = Kit.TextBox("", 308, 17, 140, false); Controls.Add(brand);
        Controls.Add(Kit.Label("购买日期", 460, 20, 60, 23));
        buy = Kit.DatePicker(DateTime.Today, 524, 17, 120); Controls.Add(buy);
        Controls.Add(Kit.Label("保修月数", 656, 20, 60, 23));
        months = Kit.Number(12m, 0, 240, 0, 720, 17, 70); Controls.Add(months);
        Controls.Add(Kit.Label("备注", 16, 58, 40, 23));
        note = Kit.TextBox("", 58, 55, 300, false); Controls.Add(note);
        err = Kit.ErrorLabel(370, 58, 550); Controls.Add(err);
        Controls.Add(Kit.Button("添加家电", 16, 86, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 86, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 86, 100, (s, e) => Kit.ExportGrid(grid, "家电保修.csv")));
        q = Kit.TextBox("", 736, 89, 182, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 120, 908, 40); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 164, 908, 452, "家电", "品牌型号", "购买日期", "保修月数", "到期日", "剩余天数", "状态", "备注");
        Controls.Add(grid);
        LoadAll();
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 7) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        int inW = 0, soon = 0, over = 0;
        List<string[]> sorted = new List<string[]>(rows);
        sorted.Sort(delegate (string[] a, string[] b) { return Expire(a).CompareTo(Expire(b)); });
        foreach (string[] r in sorted)
        {
            DateTime end = Expire(r);
            int left = (end - DateTime.Today).Days;
            string st = left < 0 ? "已过保" : (left <= 30 ? "即将到期" : "保修中");
            if (left < 0) over++; else if (left <= 30) soon++; else inW++;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], r[3], end.ToString("yyyy-MM-dd"), left.ToString(), st, Kit.Get(r, 6));
        }
        stat.Text = "共 " + rows.Count + " 件家电：保修中 " + inW + "，30 天内到期 " + soon + "，已过保 " + over + "。表格按到期日升序排列。";
    }

    static DateTime Expire(string[] r)
    {
        DateTime b;
        int m;
        if (!DateTime.TryParse(Kit.Get(r, 2), out b)) b = DateTime.Today;
        if (!int.TryParse(Kit.Get(r, 3), out m)) m = 12;
        return b.AddMonths(m);
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (name.Text.Trim().Length == 0) { Kit.SetError(err, "请填写家电名称。"); return; }
        if (buy.Value.Date > DateTime.Today) { Kit.SetError(err, "购买日期不能晚于今天。"); return; }
        rows.Insert(0, new string[] { name.Text.Trim(), brand.Text.Trim(), buy.Value.ToString("yyyy-MM-dd"), ((int)months.Value).ToString(), note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        name.Text = ""; brand.Text = ""; note.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一件家电。"); return; }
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
