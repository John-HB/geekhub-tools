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
    const string Tool = "水电燃气用量对比";
    const string File = "utility.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox month, q;
    ComboBox type, unitPrice;
    TextBox usage, amount;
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
        Controls.Add(Kit.Label("类型", 164, 20, 40, 23));
        type = Kit.ComboBox(new string[] { "电", "水", "燃气", "热力" }, 206, 17, 90); Controls.Add(type);
        Controls.Add(Kit.Label("用量", 310, 20, 40, 23));
        usage = Kit.TextBox("0", 352, 17, 90, false); Controls.Add(usage);
        Controls.Add(Kit.Label("单位", 452, 20, 40, 23));
        unitPrice = Kit.ComboBox(new string[] { "kWh", "吨", "m³", "GJ" }, 492, 17, 80); Controls.Add(unitPrice);
        Controls.Add(Kit.Label("金额", 586, 20, 40, 23));
        amount = Kit.TextBox("0", 628, 17, 90, false); Controls.Add(amount);
        err = Kit.ErrorLabel(730, 20, 200); Controls.Add(err);
        Controls.Add(Kit.Button("记录用量", 16, 56, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 56, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 56, 100, (s, e) => Kit.ExportGrid(grid, "水电燃气.csv")));
        q = Kit.TextBox("", 736, 59, 182, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 92, 908, 60); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 158, 908, 462, "月份", "类型", "用量", "单位", "金额", "单价");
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
        foreach (string[] r in rows)
        {
            string u = Kit.Get(r, 3);
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            double use, amt;
            double.TryParse(r[2], out use);
            double.TryParse(r[4], out amt);
            Kit.GridRow(grid, r[0], r[1], use.ToString("0.##"), u, amt.ToString("0.00"), (use > 0 ? (amt / use).ToString("0.000") : "—"));
        }
        List<string> lines = new List<string>();
        string[] types = new string[] { "电", "水", "燃气", "热力" };
        foreach (string t in types)
        {
            List<string[]> list = new List<string[]>();
            foreach (string[] r in rows) if (r[1] == t) list.Add(r);
            if (list.Count == 0) continue;
            list.Sort(delegate (string[] a, string[] b) { return string.CompareOrdinal(b[0], a[0]); });
            double cur, prev;
            double.TryParse(list[0][2], out cur);
            string cmp = "";
            if (list.Count > 1)
            {
                double.TryParse(list[1][2], out prev);
                if (prev > 0) cmp = "，环比 " + ((cur - prev) / prev * 100).ToString("+0.0;-0.0") + "%";
                else cmp = "";
            }
            lines.Add(t + " " + list[0][0] + "：" + cur.ToString("0.##") + " " + Kit.Get(list[0], 3) + cmp);
        }
        double total = 0;
        foreach (string[] r in rows)
        {
            double a;
            if (double.TryParse(r[4], out a)) total += a;
        }
        stat.Text = "共 " + rows.Count + " 条记录，累计费用 " + total.ToString("0.00") + " 元。\r\n最新一期：" + (lines.Count > 0 ? string.Join("；", lines.ToArray()) : "暂无数据");
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string m = month.Text.Trim();
        if (m.Length != 7 || m[4] != '-') { Kit.SetError(err, "月份格式 2026-11"); return; }
        double u, a;
        if (!double.TryParse(usage.Text.Trim(), out u) || u <= 0) { Kit.SetError(err, "用量需大于 0"); return; }
        if (!double.TryParse(amount.Text.Trim(), out a) || a < 0) { Kit.SetError(err, "金额无效"); return; }
        string t = type.SelectedItem.ToString();
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == m && rows[i][1] == t) rows.RemoveAt(i);
        rows.Insert(0, new string[] { m, t, u.ToString("0.##"), unitPrice.SelectedItem.ToString(), a.ToString("0.00") });
        Kit.SaveCsv(Tool, File, rows);
        usage.Text = "0"; amount.Text = "0";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先选择一行"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string label = Cell(grid, idx, 0) + " " + Cell(grid, idx, 1);
        if (!Kit.DeleteConfirm(label)) return;
        string m = Cell(grid, idx, 0), t = Cell(grid, idx, 1);
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == m && rows[i][1] == t) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
