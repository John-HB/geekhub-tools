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
    const string Tool = "油耗与油费记录";
    const string File = "fuel.csv";
    readonly List<string[]> rows = new List<string[]>();
    DateTimePicker day;
    TextBox odo, liters, price, q;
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
        Controls.Add(Kit.Label("总里程 km", 190, 20, 76, 23));
        odo = Kit.TextBox("0", 268, 17, 110, false); Controls.Add(odo);
        Controls.Add(Kit.Label("加油量 L", 390, 20, 70, 23));
        liters = Kit.TextBox("0", 462, 17, 100, false); Controls.Add(liters);
        Controls.Add(Kit.Label("单价 元/L", 574, 20, 76, 23));
        price = Kit.TextBox("7.8", 652, 17, 90, false); Controls.Add(price);
        err = Kit.ErrorLabel(752, 20, 180); Controls.Add(err);
        Controls.Add(Kit.Button("记录加油", 16, 56, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 56, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 56, 100, (s, e) => Kit.ExportGrid(grid, "油耗记录.csv")));
        q = Kit.TextBox("", 736, 59, 182, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 90, 908, 60); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 156, 908, 468, "日期", "总里程", "加油量", "单价", "金额", "区间油耗 L/100km");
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
        double lastOdo = -1, totalL = 0, totalKm = 0, totalCost = 0;
        double sum = 0;
        int n = 0;
        foreach (string[] r in sorted)
        {
            double o, l, p;
            double.TryParse(r[1], out o);
            double.TryParse(r[2], out l);
            double.TryParse(r[3], out p);
            totalL += l;
            totalCost += l * p;
            string fc = "—";
            if (lastOdo >= 0 && o > lastOdo)
            {
                double km = o - lastOdo;
                totalKm += km;
                double f = l / km * 100;
                sum += l; n++;
                fc = f.ToString("0.0");
            }
            lastOdo = o;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], o.ToString("0"), l.ToString("0.00"), p.ToString("0.00"), (l * p).ToString("0.00"), fc);
        }
        double avg = totalKm > 0 ? sum / totalKm * 100 : 0;
        stat.Text = "记录 " + rows.Count + " 次加油，累计 " + totalL.ToString("0.0") + " L，" + totalCost.ToString("0.00") + " 元，累计行驶 " + totalKm.ToString("0") +
            " km，平均油耗 " + avg.ToString("0.0") + " L/100km，每公里油费约 " + (totalKm > 0 ? (totalCost / totalKm).ToString("0.00") : "—") + " 元。";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double o, l, p;
        if (!double.TryParse(odo.Text.Trim(), out o) || o <= 0) { Kit.SetError(err, "总里程无效"); return; }
        if (!double.TryParse(liters.Text.Trim(), out l) || l <= 0) { Kit.SetError(err, "加油量无效"); return; }
        if (!double.TryParse(price.Text.Trim(), out p) || p <= 0) { Kit.SetError(err, "单价无效"); return; }
        string d = day.Value.ToString("yyyy-MM-dd");
        foreach (string[] r in rows) if (r[0] == d && r[1] == o.ToString("0")) { Kit.SetError(err, "同日同里程已记录"); return; }
        rows.Add(new string[] { d, o.ToString("0"), l.ToString("0.00"), p.ToString("0.00") });
        Kit.SaveCsv(Tool, File, rows);
        liters.Text = "0";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条记录"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string d = Cell(grid, idx, 0), o = Cell(grid, idx, 1);
        if (!Kit.DeleteConfirm(d + " " + o + " km")) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == d && rows[i][1] == o) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
