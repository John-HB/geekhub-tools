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
    const string Tool = "搬家箱清单与分房打包";
    const string File = "boxes.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox box, content, q;
    ComboBox room, fragile, loaded;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(980, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("箱号", 16, 20, 40, 23));
        box = Kit.TextBox("", 58, 17, 90, false); Controls.Add(box);
        Controls.Add(Kit.Label("房间", 158, 20, 40, 23));
        room = Kit.ComboBox(new string[] { "客厅", "主卧", "次卧", "厨房", "卫生间", "书房", "阳台", "杂物" }, 200, 17, 100); Controls.Add(room);
        Controls.Add(Kit.Label("内容物", 310, 20, 50, 23));
        content = Kit.TextBox("", 362, 17, 300, false); Controls.Add(content);
        Controls.Add(Kit.Label("易碎", 672, 20, 40, 23));
        fragile = Kit.ComboBox(new string[] { "否", "是" }, 714, 17, 70); Controls.Add(fragile);
        Controls.Add(Kit.Label("装车", 794, 20, 40, 23));
        loaded = Kit.ComboBox(new string[] { "未装车", "已装车" }, 836, 17, 100); Controls.Add(loaded);
        err = Kit.ErrorLabel(16, 56, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加箱", 16, 84, 100, Add));
        Controls.Add(Kit.Button("切换装车", 126, 84, 100, Toggle));
        Controls.Add(Kit.Button("删除选中", 236, 84, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 346, 84, 100, (s, e) => Kit.ExportGrid(grid, "搬家箱清单.csv")));
        q = Kit.TextBox("", 756, 87, 202, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 118, 948, 44); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 166, 948, 454, "箱号", "房间", "内容物", "易碎", "装车状态");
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
        Dictionary<string, int> byRoom = new Dictionary<string, int>();
        int loadedN = 0, fragileN = 0, n = 0;
        foreach (string[] r in rows)
        {
            if (!byRoom.ContainsKey(r[1])) byRoom[r[1]] = 0;
            byRoom[r[1]]++;
            if (r[4] == "已装车") loadedN++;
            if (r[3] == "是") fragileN++;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], r[3], r[4]);
            n++;
        }
        List<string> parts = new List<string>();
        foreach (KeyValuePair<string, int> kv in byRoom) parts.Add(kv.Key + " " + kv.Value + " 箱");
        stat.Text = "共 " + rows.Count + " 箱（显示 " + n + " 箱），已装车 " + loadedN + " 箱，未装 " + (rows.Count - loadedN) + " 箱；易碎品 " + fragileN + " 箱。\r\n分房：" + string.Join("、", parts.ToArray());
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string b = box.Text.Trim();
        if (b.Length == 0) { Kit.SetError(err, "请填写箱号，例如 A01。"); return; }
        if (content.Text.Trim().Length == 0) { Kit.SetError(err, "请填写箱内主要物品。"); return; }
        foreach (string[] r in rows) if (r[0] == b) { Kit.SetError(err, "箱号 " + b + " 已存在，请换一个。"); return; }
        rows.Insert(0, new string[] { b, room.SelectedItem.ToString(), content.Text.Trim(), fragile.SelectedItem.ToString(), loaded.SelectedItem.ToString() });
        Kit.SaveCsv(Tool, File, rows);
        box.Text = ""; content.Text = "";
        Refresh1();
    }

    void Toggle(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一箱。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string b = Cell(grid, idx, 0);
        for (int i = 0; i < rows.Count; i++)
            if (rows[i][0] == b) { rows[i][4] = rows[i][4] == "已装车" ? "未装车" : "已装车"; break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一箱。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string b = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(b)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == b) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
