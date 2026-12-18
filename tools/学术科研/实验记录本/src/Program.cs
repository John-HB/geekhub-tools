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
    const string Tool = "实验记录本";
    const string File = "records.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox project, cond, result, q;
    TextBox steps;
    DateTimePicker date;
    DataGridView grid;
    Label err, count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(960, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("日期", 16, 20, 40, 23));
        date = Kit.DatePicker(DateTime.Today, 60, 17, 120); Controls.Add(date);
        Controls.Add(Kit.Label("项目", 196, 20, 40, 23));
        project = Kit.TextBox("", 240, 17, 180, false); Controls.Add(project);
        Controls.Add(Kit.Label("实验条件", 436, 20, 70, 23));
        cond = Kit.TextBox("", 510, 17, 200, false); Controls.Add(cond);
        Controls.Add(Kit.Label("结果摘要", 726, 20, 70, 23));
        result = Kit.TextBox("", 796, 17, 148, false); Controls.Add(result);
        Controls.Add(Kit.Label("步骤 / 观察", 16, 58, 90, 23));
        steps = Kit.TextBox("", 110, 55, 834, true); steps.Height = 62; Controls.Add(steps);
        err = Kit.ErrorLabel(16, 122, 700); Controls.Add(err);
        Controls.Add(Kit.Button("保存记录", 16, 152, 110, Add));
        Controls.Add(Kit.Button("删除选中", 136, 152, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 246, 152, 100, (s, e) => Kit.ExportGrid(grid, "实验记录.csv")));
        q = Kit.TextBox("", 600, 155, 230, false);
        q.TextChanged += (s, e) => Refresh1();
        Controls.Add(q);
        count = Kit.Label("", 16, 192, 920, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 220, 928, 440, "日期", "项目", "实验条件", "结果摘要", "步骤 / 观察");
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
        int n = 0;
        foreach (string[] r in rows)
        {
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 条记录（数据保存在本机 GeekHubTools 目录）";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (project.Text.Trim().Length == 0) { Kit.SetError(err, "请填写项目名称。"); return; }
        if (steps.Text.Trim().Length == 0) { Kit.SetError(err, "请填写步骤或观察记录。"); return; }
        rows.Insert(0, new string[] {
            date.Value.ToString("yyyy-MM-dd"), project.Text.Trim(), cond.Text.Trim(),
            result.Text.Trim(), steps.Text.Trim().Replace("\r\n", " / ").Replace("\n", " / ") });
        Kit.SaveCsv(Tool, File, rows);
        steps.Text = ""; result.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条记录。"); return; }
        string id = grid.SelectedRows[0].Cells[0].Value + " " + grid.SelectedRows[0].Cells[1].Value;
        if (!Kit.DeleteConfirm(id)) return;
        int idx = grid.SelectedRows[0].Index;
        string key = grid.Rows[idx].Cells[0].Value + "|" + grid.Rows[idx].Cells[1].Value + "|" + grid.Rows[idx].Cells[4].Value;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i][0] + "|" + rows[i][1] + "|" + rows[i][4] == key) { rows.RemoveAt(i); break; }
        }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
