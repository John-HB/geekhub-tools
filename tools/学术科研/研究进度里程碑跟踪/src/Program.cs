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
    const string Tool = "研究进度里程碑跟踪";
    const string File = "milestones.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox name, note;
    DateTimePicker due;
    ComboBox status;
    DataGridView grid;
    Label err, sum;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(940, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("里程碑", 16, 20, 50, 23));
        name = Kit.TextBox("", 70, 17, 220, false); Controls.Add(name);
        Controls.Add(Kit.Label("截止日", 306, 20, 50, 23));
        due = Kit.DatePicker(DateTime.Today.AddDays(14), 360, 17, 120); Controls.Add(due);
        Controls.Add(Kit.Label("状态", 496, 20, 40, 23));
        status = Kit.ComboBox(new string[] { "未开始", "进行中", "已完成" }, 540, 17, 100); Controls.Add(status);
        Controls.Add(Kit.Label("备注", 656, 20, 40, 23));
        note = Kit.TextBox("", 700, 17, 220, false); Controls.Add(note);
        err = Kit.ErrorLabel(16, 50, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加里程碑", 16, 80, 110, Add));
        Controls.Add(Kit.Button("更新状态", 136, 80, 100, Update));
        Controls.Add(Kit.Button("删除选中", 246, 80, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 356, 80, 100, (s, e) => Kit.ExportGrid(grid, "研究进度.csv")));
        sum = Kit.Label("", 470, 84, 450, 23); sum.ForeColor = Color.DimGray; Controls.Add(sum);
        grid = Kit.Grid(16, 120, 908, 490, "里程碑", "截止日", "状态", "剩余天数", "备注");
        grid.CellFormatting += Colorize;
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
        int done = 0, over = 0;
        foreach (string[] r in rows)
        {
            DateTime d;
            DateTime.TryParse(Kit.Get(r, 1), out d);
            int left = d == DateTime.MinValue ? 0 : (int)(d.Date - DateTime.Today).TotalDays;
            if (Kit.Get(r, 2) == "已完成") done++;
            else if (left < 0) over++;
            Kit.GridRow(grid, r[0], r[1], r[2], (Kit.Get(r, 2) == "已完成" ? "—" : left + " 天"), Kit.Get(r, 4));
        }
        sum.Text = "共 " + rows.Count + " 项，已完成 " + done + "，逾期未完成 " + over;
    }

    void Colorize(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != 3) return;
        string v = e.Value == null ? "" : e.Value.ToString();
        if (v.EndsWith("天"))
        {
            int d;
            if (int.TryParse(v.Replace(" 天", ""), out d))
            {
                if (d < 0) e.CellStyle.ForeColor = Color.Firebrick;
                else if (d <= 3) e.CellStyle.ForeColor = Color.DarkOrange;
                else e.CellStyle.ForeColor = Color.DarkGreen;
            }
        }
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (name.Text.Trim().Length == 0) { Kit.SetError(err, "请填写里程碑名称。"); return; }
        rows.Add(new string[] { name.Text.Trim(), due.Value.ToString("yyyy-MM-dd"), status.SelectedItem.ToString(), "", note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        name.Text = ""; note.Text = "";
        Refresh1();
    }

    void Update(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一项。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0 || idx >= rows.Count) return;
        rows[idx][2] = status.SelectedItem.ToString();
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
