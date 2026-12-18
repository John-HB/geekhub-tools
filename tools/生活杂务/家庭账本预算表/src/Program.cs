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
    const string Tool = "家庭账本预算表";
    const string File = "budget.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox month, note, q;
    ComboBox cat;
    TextBox budget, actual;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(940, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("月份", 16, 20, 40, 23));
        month = Kit.TextBox(DateTime.Today.ToString("yyyy-MM"), 58, 17, 90, false); Controls.Add(month);
        Controls.Add(Kit.Label("分类", 164, 20, 40, 23));
        cat = Kit.ComboBox(new string[] { "餐饮", "交通", "居住", "日用", "娱乐", "医疗", "教育", "人情", "其他" }, 208, 17, 100); Controls.Add(cat);
        Controls.Add(Kit.Label("预算", 324, 20, 40, 23));
        budget = Kit.TextBox("0", 368, 17, 100, false); Controls.Add(budget);
        Controls.Add(Kit.Label("实际", 484, 20, 40, 23));
        actual = Kit.TextBox("0", 528, 17, 100, false); Controls.Add(actual);
        Controls.Add(Kit.Label("备注", 644, 20, 40, 23));
        note = Kit.TextBox("", 688, 17, 230, false); Controls.Add(note);
        err = Kit.ErrorLabel(16, 56, 700); Controls.Add(err);
        Controls.Add(Kit.Button("记录一笔", 16, 84, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 84, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 84, 100, (s, e) => Kit.ExportGrid(grid, "家庭预算.csv")));
        q = Kit.TextBox("", 736, 87, 182, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 118, 908, 40); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 162, 908, 462, "月份", "分类", "预算", "实际", "差额", "执行率", "备注");
        Controls.Add(grid);
        LoadAll();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 6) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        double tb = 0, ta = 0;
        Dictionary<string, double> byCat = new Dictionary<string, double>();
        foreach (string[] r in rows)
        {
            double b, a;
            double.TryParse(r[2], out b);
            double.TryParse(r[3], out a);
            tb += b; ta += a;
            if (!byCat.ContainsKey(r[1])) byCat[r[1]] = 0;
            byCat[r[1]] += a;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], b.ToString("0.00"), a.ToString("0.00"), (b - a).ToString("0.00"),
                (b > 0 ? (a / b * 100).ToString("0") + "%" : "—"), Kit.Get(r, 5));
        }
        string top = "—";
        double topV = -1;
        foreach (KeyValuePair<string, double> kv in byCat) if (kv.Value > topV) { topV = kv.Value; top = kv.Key; }
        stat.Text = "共 " + rows.Count + " 条记录；总预算 " + tb.ToString("0.00") + " 元，总支出 " + ta.ToString("0.00") +
            " 元，结余 " + (tb - ta).ToString("0.00") + " 元（" + (tb > 0 ? (ta / tb * 100).ToString("0") + "% 已用" : "—") + "）；支出最高分类：" + top;
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string m = month.Text.Trim();
        if (m.Length != 7 || m[4] != '-') { Kit.SetError(err, "月份请按 2026-11 的格式填写。"); return; }
        double b, a;
        double.TryParse(budget.Text.Trim(), out b);
        double.TryParse(actual.Text.Trim(), out a);
        if (b < 0 || a < 0) { Kit.SetError(err, "金额不能为负数。"); return; }
        rows.Insert(0, new string[] { m, cat.SelectedItem.ToString(), b.ToString("0.00"), a.ToString("0.00"), note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        note.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条记录。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string label = Cell(grid, idx, 0) + " " + Cell(grid, idx, 1);
        if (!Kit.DeleteConfirm(label)) return;
        string m = Cell(grid, idx, 0), c = Cell(grid, idx, 1);
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == m && rows[i][1] == c) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
