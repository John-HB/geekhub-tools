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
    const string Tool = "焦虑想法记录与重构";
    const string File = "reframe.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox scene, thought, support, against, alt;
    DataGridView grid;
    Label err, count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(920, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("情境（发生了什么）", 16, 18, 150, 23));
        scene = Kit.TextBox("", 16, 44, 888, false); Controls.Add(scene);
        Controls.Add(Kit.Label("自动想法（心里冒出的那句话）", 16, 80, 220, 23));
        thought = Kit.TextBox("", 16, 106, 888, false); Controls.Add(thought);
        Controls.Add(Kit.Label("支持这个想法的证据", 16, 142, 160, 23));
        support = Kit.TextBox("", 16, 168, 888, false); Controls.Add(support);
        Controls.Add(Kit.Label("反对这个想法的证据", 16, 204, 160, 23));
        against = Kit.TextBox("", 16, 230, 888, false); Controls.Add(against);
        Controls.Add(Kit.Label("更平衡的替代想法", 16, 266, 160, 23));
        alt = Kit.TextBox("", 16, 292, 888, false); Controls.Add(alt);
        err = Kit.ErrorLabel(16, 328, 800); Controls.Add(err);
        Controls.Add(Kit.Button("保存这条记录", 16, 356, 120, Add));
        Controls.Add(Kit.Button("删除选中", 146, 356, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 256, 356, 100, (s, e) => Kit.ExportGrid(grid, "焦虑想法记录.csv")));
        count = Kit.Label("", 370, 360, 534, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 394, 888, 290, "日期", "情境", "自动想法", "支持证据", "反对证据", "替代想法");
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
        foreach (string[] r in rows) Kit.GridRow(grid, r[0], r[1], r[2], r[3], r[4], r[5]);
        count.Text = "共 " + rows.Count + " 条记录，数据保存在本机";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (thought.Text.Trim().Length == 0) { Kit.SetError(err, "请先写下当时的那句自动想法。"); return; }
        if (alt.Text.Trim().Length == 0) { Kit.SetError(err, "请填写替代想法，哪怕只是一句更温和的版本。"); return; }
        rows.Insert(0, new string[] {
            DateTime.Today.ToString("yyyy-MM-dd"), scene.Text.Trim(), thought.Text.Trim(),
            support.Text.Trim(), against.Text.Trim(), alt.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        scene.Text = ""; thought.Text = ""; support.Text = ""; against.Text = ""; alt.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条记录。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0 || idx >= rows.Count) return;
        if (!Kit.DeleteConfirm(rows[idx][2])) return;
        rows.RemoveAt(idx);
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
