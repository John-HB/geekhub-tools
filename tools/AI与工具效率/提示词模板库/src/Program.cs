using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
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
    const string Tool = "提示词模板库";
    const string File = "prompts.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox nm, tmpl, q;
    DataGridView grid;
    Label err;
    TextBox preview;
    TextBox vars;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(1060, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("模板名称", 16, 20, 66, 23));
        nm = Kit.TextBox("", 84, 17, 200, false); Controls.Add(nm);
        err = Kit.ErrorLabel(300, 20, 740); Controls.Add(err);
        Controls.Add(Kit.Label("模板内容（用 {变量} 占位）", 16, 54, 220, 23));
        tmpl = Kit.TextBox("", 16, 80, 600, true);
        tmpl.Height = 180;
        tmpl.ScrollBars = ScrollBars.Vertical;
        Controls.Add(tmpl);
        Controls.Add(Kit.Button("保存模板", 16, 272, 100, Save));
        Controls.Add(Kit.Button("删除选中", 126, 272, 100, Delete));
        Controls.Add(Kit.Button("载入选中", 236, 272, 100, Load));
        Controls.Add(Kit.Button("导出 CSV", 346, 272, 100, (s, e) => Kit.ExportGrid(grid, "提示词模板.csv")));
        Controls.Add(Kit.Label("搜索", 636, 80, 40, 23));
        q = Kit.TextBox("", 678, 77, 362, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        Controls.Add(Kit.Label("变量取值（每行 变量=值）", 636, 112, 200, 23));
        vars = Kit.TextBox("", 636, 138, 404, true);
        vars.Height = 122;
        vars.ScrollBars = ScrollBars.Vertical;
        vars.TextChanged += (s, e) => Fill();
        Controls.Add(vars);
        grid = Kit.Grid(16, 310, 440, 340, "模板名称", "变量数");
        Controls.Add(grid);
        preview = Kit.TextBox("", 470, 310, 570, true);
        preview.Height = 340;
        preview.ScrollBars = ScrollBars.Vertical;
        Controls.Add(preview);
        Label tip = Kit.Label("说明：模板用花括号占位，如「请以{语气}改写这段{类型}文案」；在右上填写变量后，下方实时显示填充结果，可全选复制。", 16, 652, 1024, 24);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        LoadAll();
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 2) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        foreach (string[] r in rows)
        {
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], Count(r[1]).ToString());
        }
        Fill();
    }

    static List<string> Count(string t)
    {
        List<string> list = new List<string>();
        int i = 0;
        while (i < t.Length)
        {
            int a = t.IndexOf('{', i);
            if (a < 0) break;
            int b = t.IndexOf('}', a + 1);
            if (b < 0) break;
            string v = t.Substring(a + 1, b - a - 1).Trim();
            if (v.Length > 0 && !list.Contains(v)) list.Add(v);
            i = b + 1;
        }
        return list;
    }

    void Fill()
    {
        string t = tmpl.Text;
        if (t.Trim().Length == 0) { preview.Text = ""; return; }
        Dictionary<string, string> map = new Dictionary<string, string>();
        foreach (string line in vars.Text.Replace("\r\n", "\n").Split('\n'))
        {
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
        }
        StringBuilder sb = new StringBuilder(t);
        foreach (string k in Count(t))
        {
            string v;
            if (map.ContainsKey(k)) v = map[k]; else v = "{" + k + "}";
            sb.Replace("{" + k + "}", v);
        }
        preview.Text = sb.ToString();
    }

    void Save(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (nm.Text.Trim().Length == 0) { Kit.SetError(err, "请填写模板名称。"); return; }
        if (tmpl.Text.Trim().Length == 0) { Kit.SetError(err, "请填写模板内容。"); return; }
        bool replaced = false;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == nm.Text.Trim()) { rows[i][1] = tmpl.Text; replaced = true; break; }
        if (!replaced) rows.Insert(0, new string[] { nm.Text.Trim(), tmpl.Text });
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
        Kit.Info(replaced ? "同名模板已更新。" : "模板已保存。");
    }

    void Load(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在列表中选择一个模板。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string name = Cell(grid, idx, 0);
        foreach (string[] r in rows) if (r[0] == name) { nm.Text = r[0]; tmpl.Text = r[1]; break; }
        StringBuilder sb = new StringBuilder();
        foreach (string k in Count(tmpl.Text)) sb.AppendLine(k + "=");
        vars.Text = sb.ToString();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在列表中选择一个模板。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string name = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(name)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == name) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
