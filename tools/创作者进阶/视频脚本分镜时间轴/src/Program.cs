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
    const string Tool = "视频脚本分镜时间轴";
    const string File = "shots.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox no, visual, line, q;
    TextBox secs;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("镜头号", 16, 20, 50, 23));
        no = Kit.TextBox("", 68, 17, 70, false); Controls.Add(no);
        Controls.Add(Kit.Label("时长 s", 148, 20, 50, 23));
        secs = Kit.TextBox("5", 200, 17, 60, false); Controls.Add(secs);
        Controls.Add(Kit.Label("画面描述", 270, 20, 60, 23));
        visual = Kit.TextBox("", 334, 17, 330, false); Controls.Add(visual);
        Controls.Add(Kit.Label("台词/字幕", 16, 58, 66, 23));
        line = Kit.TextBox("", 84, 55, 480, false); Controls.Add(line);
        err = Kit.ErrorLabel(580, 58, 400); Controls.Add(err);
        Controls.Add(Kit.Button("添加镜头", 16, 86, 100, Add));
        Controls.Add(Kit.Button("上移", 126, 86, 70, MoveUp));
        Controls.Add(Kit.Button("下移", 206, 86, 70, MoveDown));
        Controls.Add(Kit.Button("删除选中", 286, 86, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 396, 86, 100, (s, e) => Kit.ExportGrid(grid, "分镜脚本.csv")));
        q = Kit.TextBox("", 756, 89, 222, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 118, 968, 44); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 166, 968, 454, "镜头", "时长(s)", "起点", "终点", "画面", "台词/字幕");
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
        double t = 0, total = 0;
        int n = 0;
        foreach (string[] r in rows)
        {
            double s;
            double.TryParse(r[1], out s);
            total += s;
            string start = Fmt(t), end = Fmt(t + s);
            t += s;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], s.ToString("0.#"), start, end, r[2], Kit.Get(r, 3));
            n++;
        }
        stat.Text = "共 " + rows.Count + " 个镜头（显示 " + n + "），总时长 " + Fmt(total) + "（" + total.ToString("0.#") + " 秒）；平均每镜 " +
            (rows.Count > 0 ? (total / rows.Count).ToString("0.0") + " 秒" : "—") + "。";
    }

    static string Fmt(double s)
    {
        int m = (int)(s / 60);
        double r = s - m * 60;
        return m.ToString("00") + ":" + r.ToString("00.0");
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double s;
        if (!double.TryParse(secs.Text.Trim(), out s) || s <= 0 || s > 600) { Kit.SetError(err, "时长需在 0–600 秒之间。"); return; }
        if (visual.Text.Trim().Length == 0) { Kit.SetError(err, "请填写画面描述。"); return; }
        string id = no.Text.Trim();
        if (id.Length == 0) id = (rows.Count + 1).ToString();
        rows.Add(new string[] { id, s.ToString("0.#"), visual.Text.Trim(), line.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        no.Text = ""; visual.Text = ""; line.Text = ""; secs.Text = "5";
        Refresh1();
    }

    void MoveUp(object sender, EventArgs e)
    {
        int i = Sel();
        if (i <= 0) return;
        string[] tmp = rows[i]; rows[i] = rows[i - 1]; rows[i - 1] = tmp;
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void MoveDown(object sender, EventArgs e)
    {
        int i = Sel();
        if (i < 0 || i >= rows.Count - 1) return;
        string[] tmp = rows[i]; rows[i] = rows[i + 1]; rows[i + 1] = tmp;
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    int Sel()
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一个镜头。"); return -1; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0 || idx >= rows.Count) return -1;
        string id = Cell(grid, idx, 0);
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == id) return i;
        return -1;
    }

    void Delete(object sender, EventArgs e)
    {
        int i = Sel();
        if (i < 0) return;
        if (!Kit.DeleteConfirm("镜头 " + rows[i][0])) return;
        rows.RemoveAt(i);
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
