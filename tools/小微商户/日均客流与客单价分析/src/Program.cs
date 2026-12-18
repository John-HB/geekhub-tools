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
    const string Tool = "日均客流与客单价分析";
    const string File = "traffic.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox q;
    DateTimePicker day;
    NumericUpDown guests, revenue, cost;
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
        Controls.Add(Kit.Label("日期", 16, 20, 40, 23));
        day = Kit.DatePicker(DateTime.Today, 58, 17, 120); Controls.Add(day);
        Controls.Add(Kit.Label("客流(人)", 190, 20, 66, 23));
        guests = Kit.Number(100m, 1, 100000, 0, 258, 17, 80); Controls.Add(guests);
        Controls.Add(Kit.Label("营业额", 350, 20, 50, 23));
        revenue = Kit.Number(3000m, 0, 10000000, 2, 402, 17, 100); Controls.Add(revenue);
        Controls.Add(Kit.Label("成本", 514, 20, 40, 23));
        cost = Kit.Number(1800m, 0, 10000000, 2, 556, 17, 100); Controls.Add(cost);
        err = Kit.ErrorLabel(668, 20, 250); Controls.Add(err);
        Controls.Add(Kit.Button("记录当日", 16, 56, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 56, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 56, 100, (s, e) => Kit.ExportGrid(grid, "客流分析.csv")));
        q = Kit.TextBox("", 736, 59, 182, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 90, 908, 60); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 156, 908, 468, "日期", "客流", "营业额", "客单价", "成本", "毛利", "毛利率");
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
        sorted.Sort(delegate (string[] a, string[] b) { return string.CompareOrdinal(Kit.Get(b, 0), Kit.Get(a, 0)); });
        double g = 0, rv = 0, c = 0;
        int n = 0;
        foreach (string[] r in sorted)
        {
            double g2, r2, c2;
            double.TryParse(r[1], out g2);
            double.TryParse(r[2], out r2);
            double.TryParse(r[3], out c2);
            g += g2; rv += r2; c += c2; n++;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], g2.ToString("0"), r2.ToString("0.00"), (g2 > 0 ? (r2 / g2).ToString("0.00") : "—"),
                c2.ToString("0.00"), (r2 - c2).ToString("0.00"), (r2 > 0 ? ((r2 - c2) / r2 * 100).ToString("0.0") + "%" : "—"));
        }
        string trend = "";
        if (sorted.Count >= 2)
        {
            double r0, r1, g0, g1;
            double.TryParse(sorted[0][2], out r0);
            double.TryParse(sorted[1][2], out r1);
            double.TryParse(sorted[0][1], out g0);
            double.TryParse(sorted[1][1], out g1);
            if (r1 > 0) trend = "，营业额环比 " + ((r0 - r1) / r1 * 100).ToString("+0.0;-0.0") + "%";
            if (g1 > 0) trend += "，客流环比 " + ((g0 - g1) / g1 * 100).ToString("+0.0;-0.0") + "%";
        }
        stat.Text = "共 " + n + " 天数据：日均客流 " + (n > 0 ? (g / n).ToString("0") : "0") + " 人，日均营业额 " + (n > 0 ? (rv / n).ToString("0.00") : "0") +
            " 元，平均客单价 " + (g > 0 ? (rv / g).ToString("0.00") : "—") + " 元，平均毛利率 " + (rv > 0 ? ((rv - c) / rv * 100).ToString("0.0") + "%" : "—") + "。" + trend;
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string d = day.Value.ToString("yyyy-MM-dd");
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == d) rows.RemoveAt(i);
        rows.Add(new string[] { d, ((int)guests.Value).ToString(), ((double)revenue.Value).ToString("0.00"), ((double)cost.Value).ToString("0.00") });
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一天的数据。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string d = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(d)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == d) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
