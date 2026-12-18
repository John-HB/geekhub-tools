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
    const string Tool = "拍摄清单与道具表";
    const string File = "shootlist.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox shot, prop, place, q;
    ComboBox done;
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
        Controls.Add(Kit.Label("镜头", 16, 20, 40, 23));
        shot = Kit.TextBox("", 58, 17, 250, false); Controls.Add(shot);
        Controls.Add(Kit.Label("道具", 320, 20, 40, 23));
        prop = Kit.TextBox("", 362, 17, 220, false); Controls.Add(prop);
        Controls.Add(Kit.Label("场地", 594, 20, 40, 23));
        place = Kit.TextBox("", 636, 17, 160, false); Controls.Add(place);
        err = Kit.ErrorLabel(16, 54, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加条目", 16, 82, 100, Add));
        Controls.Add(Kit.Button("标记完成", 126, 82, 100, Toggle));
        Controls.Add(Kit.Button("删除选中", 236, 82, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 346, 82, 100, (s, e) => Kit.ExportGrid(grid, "拍摄清单.csv")));
        q = Kit.TextBox("", 756, 85, 162, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 114, 908, 44); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 162, 908, 452, "镜头", "道具", "场地", "状态");
        Controls.Add(grid);
        done = Kit.ComboBox(new string[] { "未完成", "已完成" }, 0, 0, 100);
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
        int ok = 0, miss = 0, n = 0;
        foreach (string[] r in rows)
        {
            if (r[3] == "已完成") ok++; else miss++;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], r[3]);
            n++;
        }
        stat.Text = "共 " + rows.Count + " 条（显示 " + n + " 条）：已完成 " + ok + "，未完成 " + miss + "，完成率 " +
            (rows.Count > 0 ? (ok * 100 / rows.Count).ToString() : "0") + "%。";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (shot.Text.Trim().Length == 0) { Kit.SetError(err, "请填写镜头内容，例如「特写入水」。"); return; }
        rows.Add(new string[] { shot.Text.Trim(), prop.Text.Trim(), place.Text.Trim(), "未完成" });
        Kit.SaveCsv(Tool, File, rows);
        shot.Text = ""; prop.Text = ""; place.Text = "";
        Refresh1();
    }

    void Toggle(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string s = Cell(grid, idx, 0);
        for (int i = 0; i < rows.Count; i++)
            if (rows[i][0] == s && rows[i][1] == Cell(grid, idx, 1)) { rows[i][3] = rows[i][3] == "已完成" ? "未完成" : "已完成"; break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string s = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(s)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == s && rows[i][1] == Cell(grid, idx, 1)) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
