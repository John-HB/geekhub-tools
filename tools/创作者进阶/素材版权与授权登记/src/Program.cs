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
    const string Tool = "素材版权与授权登记";
    const string File = "license.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox name, source, url, q;
    ComboBox lic;
    DateTimePicker from, to;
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
        Controls.Add(Kit.Label("素材名称", 16, 20, 66, 23));
        name = Kit.TextBox("", 84, 17, 180, false); Controls.Add(name);
        Controls.Add(Kit.Label("来源", 274, 20, 40, 23));
        source = Kit.TextBox("", 316, 17, 150, false); Controls.Add(source);
        Controls.Add(Kit.Label("许可类型", 476, 20, 66, 23));
        lic = Kit.ComboBox(new string[] { "自有原创", "CC0", "CC BY", "CC BY-NC", "商用授权", "平台素材库", "未知" }, 544, 17, 120); Controls.Add(lic);
        Controls.Add(Kit.Label("链接/凭证", 16, 58, 70, 23));
        url = Kit.TextBox("", 88, 55, 380, false); Controls.Add(url);
        Controls.Add(Kit.Label("授权起", 478, 58, 50, 23));
        from = Kit.DatePicker(DateTime.Today, 530, 55, 110); Controls.Add(from);
        Controls.Add(Kit.Label("止", 650, 58, 20, 23));
        to = Kit.DatePicker(DateTime.Today.AddYears(1), 672, 55, 110); Controls.Add(to);
        err = Kit.ErrorLabel(16, 92, 700); Controls.Add(err);
        Controls.Add(Kit.Button("登记素材", 16, 120, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 120, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 120, 100, (s, e) => Kit.ExportGrid(grid, "素材授权.csv")));
        q = Kit.TextBox("", 756, 123, 222, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 152, 968, 44); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 200, 968, 404, "素材", "来源", "许可", "到期日", "剩余天数", "状态");
        Controls.Add(grid);
        LoadAll();
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 6) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        int okN = 0, soon = 0, exp = 0, unk = 0;
        foreach (string[] r in rows)
        {
            DateTime end;
            DateTime.TryParse(r[4], out end);
            if (end == DateTime.MinValue) end = DateTime.Today.AddYears(10);
            int left = (end - DateTime.Today).Days;
            string st;
            if (r[3] == "未知") { st = "需核实"; unk++; }
            else if (left < 0) { st = "已过期"; exp++; }
            else if (left <= 30) { st = "即将到期"; soon++; }
            else { st = "有效"; okN++; }
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[3], end.ToString("yyyy-MM-dd"), left.ToString(), st);
        }
        stat.Text = "共 " + rows.Count + " 项素材：有效 " + okN + "，30 天内到期 " + soon + "，已过期 " + exp + "，许可未知 " + unk + "。\r\n许可未知的素材请勿商用；CC BY 类需在使用处署名作者与许可名称。";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (name.Text.Trim().Length == 0) { Kit.SetError(err, "请填写素材名称。"); return; }
        if (to.Value.Date < from.Value.Date) { Kit.SetError(err, "授权截止日不能早于起始日。"); return; }
        rows.Insert(0, new string[] { name.Text.Trim(), source.Text.Trim(), url.Text.Trim(), lic.SelectedItem.ToString(), to.Value.ToString("yyyy-MM-dd"), from.Value.ToString("yyyy-MM-dd") });
        Kit.SaveCsv(Tool, File, rows);
        name.Text = ""; url.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一项素材。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string nm = Cell(grid, idx, 0);
        if (!Kit.DeleteConfirm(nm)) return;
        for (int i = 0; i < rows.Count; i++) if (rows[i][0] == nm) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
