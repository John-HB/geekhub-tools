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
    const string Tool = "感恩三件事打卡";
    const string File = "thanks.csv";
    readonly List<string[]> rows = new List<string[]>();
    DateTimePicker day;
    TextBox t1, t2, t3;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(900, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("日期", 16, 20, 40, 23));
        day = Kit.DatePicker(DateTime.Today, 58, 17, 120); Controls.Add(day);
        Controls.Add(Kit.Label("今天值得记下的三件小事（写完点保存）", 196, 20, 400, 23));
        t1 = Kit.TextBox("", 16, 52, 860, false); Controls.Add(t1);
        t2 = Kit.TextBox("", 16, 86, 860, false); Controls.Add(t2);
        t3 = Kit.TextBox("", 16, 120, 860, false); Controls.Add(t3);
        err = Kit.ErrorLabel(16, 154, 700); Controls.Add(err);
        Controls.Add(Kit.Button("保存打卡", 16, 182, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 182, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 182, 100, (s, e) => Kit.ExportGrid(grid, "感恩打卡.csv")));
        stat = Kit.Label("", 350, 186, 520, 23); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 218, 868, 400, "日期", "第一件", "第二件", "第三件");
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
        foreach (string[] r in rows) Kit.GridRow(grid, r[0], r[1], r[2], r[3]);
        // 连续打卡天数：从今天或最近一天往前数
        List<DateTime> days = new List<DateTime>();
        foreach (string[] r in rows)
        {
            DateTime d;
            if (DateTime.TryParse(r[0], out d) && !days.Contains(d.Date)) days.Add(d.Date);
        }
        days.Sort();
        int streak = 0;
        if (days.Count > 0 && (DateTime.Today - days[days.Count - 1]).TotalDays <= 1)
        {
            streak = 1;
            for (int i = days.Count - 1; i > 0; i--)
            {
                if ((days[i] - days[i - 1]).TotalDays == 1) streak++;
                else break;
            }
        }
        stat.Text = "累计打卡 " + days.Count + " 天，当前连续 " + streak + " 天";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (t1.Text.Trim().Length == 0 && t2.Text.Trim().Length == 0 && t3.Text.Trim().Length == 0)
        {
            Kit.SetError(err, "至少写一件，哪怕很小。");
            return;
        }
        string d = day.Value.ToString("yyyy-MM-dd");
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i][0] == d)
            {
                if (!Kit.DeleteConfirm("覆盖 " + d + " 已有记录")) return;
                rows.RemoveAt(i);
                break;
            }
        }
        rows.Insert(0, new string[] { d, t1.Text.Trim(), t2.Text.Trim(), t3.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        t1.Text = ""; t2.Text = ""; t3.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条记录。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0 || idx >= rows.Count) return;
        if (!Kit.DeleteConfirm(rows[idx][0])) return;
        rows.RemoveAt(idx);
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
