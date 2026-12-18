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
    const string Tool = "家庭物品存放位置索引";
    const string File = "index.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox item, box, note, q;
    ComboBox room;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(940, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("物品名称", 16, 20, 66, 23));
        item = Kit.TextBox("", 84, 17, 220, false); Controls.Add(item);
        Controls.Add(Kit.Label("所在房间", 316, 20, 66, 23));
        room = Kit.ComboBox(new string[] { "客厅", "卧室", "厨房", "卫生间", "阳台", "书房", "储物间", "车库", "其他" }, 384, 17, 100); Controls.Add(room);
        Controls.Add(Kit.Label("箱/柜/格", 496, 20, 70, 23));
        box = Kit.TextBox("", 568, 17, 150, false); Controls.Add(box);
        Controls.Add(Kit.Label("备注", 16, 58, 40, 23));
        note = Kit.TextBox("", 58, 55, 400, false); Controls.Add(note);
        err = Kit.ErrorLabel(470, 58, 460); Controls.Add(err);
        Controls.Add(Kit.Button("登记物品", 16, 86, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 86, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 86, 100, (s, e) => Kit.ExportGrid(grid, "物品索引.csv")));
        q = Kit.TextBox("", 716, 89, 202, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 120, 908, 40); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 164, 908, 442, "物品名称", "房间", "箱/柜/格", "备注");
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
        Dictionary<string, int> byRoom = new Dictionary<string, int>();
        int n = 0;
        foreach (string[] r in rows)
        {
            if (!byRoom.ContainsKey(r[1])) byRoom[r[1]] = 0;
            byRoom[r[1]]++;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], Kit.Get(r, 3));
            n++;
        }
        List<string> parts = new List<string>();
        foreach (KeyValuePair<string, int> kv in byRoom) parts.Add(kv.Key + " " + kv.Value);
        stat.Text = "共登记 " + rows.Count + " 件（显示 " + n + " 件）；分布：" + string.Join("、", parts.ToArray());
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (item.Text.Trim().Length == 0) { Kit.SetError(err, "请填写物品名称。"); return; }
        if (box.Text.Trim().Length == 0) { Kit.SetError(err, "请填写箱号或柜格，便于以后查找。"); return; }
        rows.Insert(0, new string[] { item.Text.Trim(), room.SelectedItem.ToString(), box.Text.Trim(), note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        item.Text = ""; box.Text = ""; note.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一件物品。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string nm = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(nm)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == nm && rows[i][1] == Cell(grid, idx, 1)) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
