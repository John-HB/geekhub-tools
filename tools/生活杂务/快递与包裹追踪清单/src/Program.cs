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
    const string Tool = "快递与包裹追踪清单";
    const string File = "parcels.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox no, goods, note, q;
    ComboBox carrier, status;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(980, 630);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("运单号", 16, 20, 50, 23));
        no = Kit.TextBox("", 68, 17, 180, false); Controls.Add(no);
        Controls.Add(Kit.Label("承运商", 256, 20, 50, 23));
        carrier = Kit.ComboBox(new string[] { "顺丰", "京东", "中通", "圆通", "韵达", "申通", "邮政", "极兔", "德邦", "其他" }, 308, 17, 90); Controls.Add(carrier);
        Controls.Add(Kit.Label("商品", 408, 20, 40, 23));
        goods = Kit.TextBox("", 450, 17, 200, false); Controls.Add(goods);
        Controls.Add(Kit.Label("状态", 660, 20, 40, 23));
        status = Kit.ComboBox(new string[] { "待发货", "已发货", "运输中", "派送中", "已签收", "异常" }, 702, 17, 100); Controls.Add(status);
        Controls.Add(Kit.Label("备注", 16, 58, 40, 23));
        note = Kit.TextBox("", 58, 55, 400, false); Controls.Add(note);
        err = Kit.ErrorLabel(470, 58, 460); Controls.Add(err);
        Controls.Add(Kit.Button("添加包裹", 16, 86, 100, Add));
        Controls.Add(Kit.Button("标记已签收", 126, 86, 110, MarkDone));
        Controls.Add(Kit.Button("删除选中", 246, 86, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 356, 86, 100, (s, e) => Kit.ExportGrid(grid, "快递清单.csv")));
        q = Kit.TextBox("", 756, 89, 162, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 120, 948, 40); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 164, 948, 452, "运单号", "承运商", "商品", "状态", "备注");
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
        int open = 0, done = 0, bad = 0;
        foreach (string[] r in rows)
        {
            string st = Kit.Get(r, 3);
            if (st == "已签收") done++; else if (st == "异常") bad++; else open++;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], st, Kit.Get(r, 4));
        }
        stat.Text = "共 " + rows.Count + " 个包裹：在途/待收 " + open + "，已签收 " + done + "，异常 " + bad + "。运单号建议完整粘贴，便于搜索。";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string n = no.Text.Trim();
        if (n.Length < 6) { Kit.SetError(err, "请填写至少 6 位的运单号。"); return; }
        foreach (string[] r in rows) if (r[0] == n) { Kit.SetError(err, "该运单号已在清单中。"); return; }
        rows.Insert(0, new string[] { n, carrier.SelectedItem.ToString(), goods.Text.Trim(), status.SelectedItem.ToString(), note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        no.Text = ""; goods.Text = ""; note.Text = "";
        Refresh1();
    }

    void MarkDone(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一个包裹。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string n = Cell(grid, idx, 0);
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == n) { rows[i][3] = "已签收"; break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一个包裹。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string n = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(n)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == n) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
