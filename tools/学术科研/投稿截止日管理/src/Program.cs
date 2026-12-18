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
    const string Tool = "投稿截止日管理";
    const string File = "submissions.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox name, url;
    DateTimePicker due;
    ComboBox kind, status;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(960, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("期刊 / 会议", 16, 20, 80, 23));
        name = Kit.TextBox("", 100, 17, 200, false); Controls.Add(name);
        Controls.Add(Kit.Label("类型", 314, 20, 36, 23));
        kind = Kit.ComboBox(new string[] { "期刊", "会议", "专刊" }, 354, 17, 90); Controls.Add(kind);
        Controls.Add(Kit.Label("截止日", 456, 20, 46, 23));
        due = Kit.DatePicker(DateTime.Today.AddDays(30), 504, 17, 120); Controls.Add(due);
        Controls.Add(Kit.Label("状态", 636, 20, 36, 23));
        status = Kit.ComboBox(new string[] { "待投稿", "准备中", "已投出", "已录用", "已拒稿" }, 676, 17, 100); Controls.Add(status);
        Controls.Add(Kit.Label("官网", 16, 58, 32, 23));
        url = Kit.TextBox("", 52, 55, 400, false); Controls.Add(url);
        err = Kit.ErrorLabel(16, 90, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加", 16, 118, 90, Add));
        Controls.Add(Kit.Button("更新状态", 116, 118, 90, Update));
        Controls.Add(Kit.Button("删除选中", 216, 118, 90, Delete));
        Controls.Add(Kit.Button("导出 CSV", 316, 118, 90, (s, e) => Kit.ExportGrid(grid, "投稿清单.csv")));
        stat = Kit.Label("", 420, 122, 520, 23); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 156, 928, 454, "期刊 / 会议", "类型", "截止日", "剩余天数", "状态", "官网");
        grid.CellFormatting += Colorize;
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
        int soon = 0, overdue = 0;
        foreach (string[] r in rows)
        {
            DateTime d;
            DateTime.TryParse(Kit.Get(r, 2), out d);
            int left = d == DateTime.MinValue ? 0 : (int)(d.Date - DateTime.Today).TotalDays;
            string st = Kit.Get(r, 4);
            if (st == "待投稿" || st == "准备中")
            {
                if (left < 0) overdue++;
                else if (left <= 7) soon++;
            }
            Kit.GridRow(grid, r[0], r[1], r[2], (st == "已投出" || st == "已录用" || st == "已拒稿") ? "—" : left + " 天", st, Kit.Get(r, 5));
        }
        stat.Text = "共 " + rows.Count + " 项；7 天内截止 " + soon + " 项，已逾期 " + overdue + " 项";
    }

    void Colorize(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != 3) return;
        string v = e.Value == null ? "" : e.Value.ToString();
        int d;
        if (v.EndsWith("天") && int.TryParse(v.Replace(" 天", ""), out d))
            e.CellStyle.ForeColor = d < 0 ? Color.Firebrick : (d <= 7 ? Color.DarkOrange : Color.DarkGreen);
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (name.Text.Trim().Length == 0) { Kit.SetError(err, "请填写期刊或会议名称。"); return; }
        rows.Add(new string[] { name.Text.Trim(), kind.SelectedItem.ToString(), due.Value.ToString("yyyy-MM-dd"), "", status.SelectedItem.ToString(), url.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        name.Text = ""; url.Text = "";
        Refresh1();
    }

    void Update(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一项。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0 || idx >= rows.Count) return;
        rows[idx][4] = status.SelectedItem.ToString();
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一项。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0 || idx >= rows.Count) return;
        if (!Kit.DeleteConfirm(rows[idx][0])) return;
        rows.RemoveAt(idx);
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
