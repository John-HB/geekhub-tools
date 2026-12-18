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
    const string Tool = "钓鱼装备与渔获记录";
    const string File = "catches.csv";
    readonly List<string[]> rows = new List<string[]>();
    DateTimePicker day;
    TextBox spot, species, weight, rod, bait, weather, q;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(1000, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("日期", 16, 20, 40, 23));
        day = Kit.DatePicker(DateTime.Today, 58, 17, 110); Controls.Add(day);
        Controls.Add(Kit.Label("钓点", 180, 20, 40, 23));
        spot = Kit.TextBox("", 224, 17, 150, false); Controls.Add(spot);
        Controls.Add(Kit.Label("鱼种", 386, 20, 40, 23));
        species = Kit.TextBox("", 430, 17, 110, false); Controls.Add(species);
        Controls.Add(Kit.Label("重量 kg", 552, 20, 60, 23));
        weight = Kit.TextBox("0", 616, 17, 70, false); Controls.Add(weight);
        Controls.Add(Kit.Label("竿组", 268, 58, 40, 23));
        rod = Kit.TextBox("", 312, 55, 130, false); Controls.Add(rod);
        Controls.Add(Kit.Label("饵料", 456, 58, 40, 23));
        bait = Kit.TextBox("", 500, 55, 120, false); Controls.Add(bait);
        Controls.Add(Kit.Label("天气/潮", 634, 58, 60, 23));
        weather = Kit.TextBox("", 698, 55, 130, false); Controls.Add(weather);
        err = Kit.ErrorLabel(16, 92, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加渔获", 16, 120, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 120, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 120, 100, (s, e) => Kit.ExportGrid(grid, "渔获记录.csv")));
        q = Kit.TextBox("", 760, 123, 220, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 156, 964, 24); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 186, 968, 458, "日期", "钓点", "鱼种", "重量 kg", "竿组", "饵料", "天气/潮");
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
        double total = 0, max = 0;
        Dictionary<string, int> sp = new Dictionary<string, int>();
        foreach (string[] r in rows)
        {
            double w;
            if (double.TryParse(r[3], out w)) { total += w; if (w > max) max = w; }
            if (!sp.ContainsKey(r[2])) sp[r[2]] = 0;
            sp[r[2]]++;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], r[3], r[4], r[5], r[6]);
        }
        string best = "—";
        int bestN = 0;
        foreach (KeyValuePair<string, int> kv in sp) if (kv.Value > bestN) { bestN = kv.Value; best = kv.Key + "×" + kv.Value; }
        stat.Text = "共 " + rows.Count + " 次渔获，总重 " + total.ToString("0.00") + " kg，最大 " + max.ToString("0.00") + " kg；出现最多：" + best;
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (species.Text.Trim().Length == 0) { Kit.SetError(err, "请填写鱼种。"); return; }
        double w;
        if (!double.TryParse(weight.Text.Trim(), out w)) w = 0;
        rows.Insert(0, new string[] { day.Value.ToString("yyyy-MM-dd"), spot.Text.Trim(), species.Text.Trim(), w.ToString("0.00"), rod.Text.Trim(), bait.Text.Trim(), weather.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        species.Text = ""; weight.Text = "0"; bait.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条记录。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string label = grid.Rows[idx].Cells[0].Value + " " + grid.Rows[idx].Cells[2].Value;
        if (!Kit.DeleteConfirm(label)) return;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i][0] == (grid.Rows[idx].Cells[0].Value == null ? "" : grid.Rows[idx].Cells[0].Value.ToString())
                && rows[i][2] == (grid.Rows[idx].Cells[2].Value == null ? "" : grid.Rows[idx].Cells[2].Value.ToString())
                && rows[i][3] == (grid.Rows[idx].Cells[3].Value == null ? "" : grid.Rows[idx].Cells[3].Value.ToString()))
            { rows.RemoveAt(i); break; }
        }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
