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
    const string Tool = "进销存简易台账";
    const string File = "stock.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox sku, nm, q, note, qty, price;
    ComboBox dir;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(1040, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("商品编码", 16, 20, 66, 23));
        sku = Kit.TextBox("", 84, 17, 110, false); Controls.Add(sku);
        Controls.Add(Kit.Label("商品名称", 204, 20, 66, 23));
        nm = Kit.TextBox("", 272, 17, 180, false); Controls.Add(nm);
        Controls.Add(Kit.Label("出入库", 462, 20, 50, 23));
        dir = Kit.ComboBox(new string[] { "入库", "出库" }, 514, 17, 80); Controls.Add(dir);
        Controls.Add(Kit.Label("数量", 604, 20, 40, 23));
        qty = Kit.TextBox("1", 646, 17, 70, false); Controls.Add(qty);
        Controls.Add(Kit.Label("单价", 726, 20, 40, 23));
        price = Kit.TextBox("0", 768, 17, 80, false); Controls.Add(price);
        Controls.Add(Kit.Label("备注", 16, 58, 40, 23));
        note = Kit.TextBox("", 58, 55, 380, false); Controls.Add(note);
        err = Kit.ErrorLabel(450, 58, 560); Controls.Add(err);
        Controls.Add(Kit.Button("记录流水", 16, 86, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 86, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 86, 100, (s, e) => Kit.ExportGrid(grid, "进销存流水.csv")));
        q = Kit.TextBox("", 796, 89, 222, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 118, 1008, 60); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 186, 1008, 456, "编码", "商品", "出入库", "数量", "单价", "金额", "日期", "备注");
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
        Dictionary<string, double> bal = new Dictionary<string, double>();
        Dictionary<string, double> lastP = new Dictionary<string, double>();
        Dictionary<string, string> names = new Dictionary<string, string>();
        foreach (string[] r in rows)
        {
            double q2, p2;
            double.TryParse(r[3], out q2);
            double.TryParse(r[4], out p2);
            if (!bal.ContainsKey(r[0])) { bal[r[0]] = 0; names[r[0]] = r[1]; }
            bal[r[0]] += r[2] == "入库" ? q2 : -q2;
            lastP[r[0]] = p2;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], q2.ToString("0.##"), p2.ToString("0.00"), (q2 * p2).ToString("0.00"), Kit.Get(r, 5), Kit.Get(r, 6));
        }
        List<string> parts = new List<string>();
        double val = 0;
        int low = 0;
        foreach (KeyValuePair<string, double> kv in bal)
        {
            double p2;
            lastP.TryGetValue(kv.Key, out p2);
            val += kv.Value * p2;
            if (kv.Value <= 0) low++;
            parts.Add(names[kv.Key] + " " + kv.Value.ToString("0.##"));
        }
        stat.Text = "流水 " + rows.Count + " 条，在库 " + bal.Count + " 种，按最近单价估算库存金额 " + val.ToString("0.00") + " 元，零/负库存 " + low + " 种。\r\n" +
            "结存：" + (parts.Count > 0 ? string.Join("、", parts.ToArray()) : "暂无");
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string s = sku.Text.Trim();
        if (s.Length == 0) { Kit.SetError(err, "请填写商品编码。"); return; }
        if (nm.Text.Trim().Length == 0) { Kit.SetError(err, "请填写商品名称。"); return; }
        double q2, p2;
        if (!double.TryParse(qty.Text.Trim(), out q2) || q2 <= 0) { Kit.SetError(err, "数量需大于 0。"); return; }
        if (!double.TryParse(price.Text.Trim(), out p2) || p2 < 0) { Kit.SetError(err, "单价无效。"); return; }
        rows.Insert(0, new string[] { s, nm.Text.Trim(), dir.SelectedItem.ToString(), q2.ToString("0.##"), p2.ToString("0.00"), DateTime.Today.ToString("yyyy-MM-dd"), note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        qty.Text = "1"; note.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条流水。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string s = Cell(grid, idx, 0), d = Cell(grid, idx, 6), n2 = Cell(grid, idx, 3);
        if (!Kit.DeleteConfirm(s + " " + n2 + " " + d)) return;
        for (int i = 0; i < rows.Count; i++)
            if (rows[i][0] == s && rows[i][5] == d && rows[i][3] == n2 && rows[i][2] == Cell(grid, idx, 2)) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
