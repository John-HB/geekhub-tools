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
    const string Tool = "情绪日记";
    const string File = "mood.csv";
    readonly List<string[]> rows = new List<string[]>();
    DateTimePicker day;
    ComboBox mood;
    NumericUpDown level;
    TextBox eventText, thought, q;
    DataGridView grid;
    Label err, stat;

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
        day = Kit.DatePicker(DateTime.Today, 58, 17, 120); Controls.Add(day);
        Controls.Add(Kit.Label("情绪", 194, 20, 40, 23));
        mood = Kit.ComboBox(new string[] { "开心", "平静", "焦虑", "烦躁", "低落", "疲惫" }, 236, 17, 100); Controls.Add(mood);
        Controls.Add(Kit.Label("强度", 350, 20, 40, 23));
        level = Kit.Number(5, 1, 10, 0, 392, 17, 70); Controls.Add(level);
        Controls.Add(Kit.Label("触发事件", 480, 20, 66, 23));
        eventText = Kit.TextBox("", 548, 17, 396, false); Controls.Add(eventText);
        Controls.Add(Kit.Label("当时的想法", 16, 56, 90, 23));
        thought = Kit.TextBox("", 110, 53, 834, false); Controls.Add(thought);
        err = Kit.ErrorLabel(16, 88, 700); Controls.Add(err);
        Controls.Add(Kit.Button("记录", 16, 116, 90, Add));
        Controls.Add(Kit.Button("删除选中", 116, 116, 90, Delete));
        Controls.Add(Kit.Button("导出 CSV", 216, 116, 90, (s, e) => Kit.ExportGrid(grid, "情绪日记.csv")));
        q = Kit.TextBox("", 700, 119, 244, false);
        q.TextChanged += (s, e) => Refresh1();
        Controls.Add(q);
        stat = Kit.Label("", 16, 152, 920, 24); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 182, 928, 480, "日期", "情绪", "强度", "触发事件", "当时的想法");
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
        Dictionary<string, int> count = new Dictionary<string, int>();
        double sum = 0;
        int n = 0;
        foreach (string[] r in rows)
        {
            if (!count.ContainsKey(r[1])) count[r[1]] = 0;
            count[r[1]]++;
            double lv;
            if (double.TryParse(r[2], out lv)) { sum += lv; n++; }
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], r[3], r[4]);
        }
        string top = "—";
        int max = 0;
        foreach (KeyValuePair<string, int> kv in count) if (kv.Value > max) { max = kv.Value; top = kv.Key + "×" + kv.Value; }
        stat.Text = "共 " + rows.Count + " 条记录；平均强度 " + (n > 0 ? (sum / n).ToString("0.0") : "—") + "；最高频情绪 " + top;
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (eventText.Text.Trim().Length == 0) { Kit.SetError(err, "请至少写一句触发事件，便于回溯。"); return; }
        string[] row = new string[] { day.Value.ToString("yyyy-MM-dd"), mood.SelectedItem.ToString(), level.Value.ToString("0"), eventText.Text.Trim(), thought.Text.Trim() };
        rows.Insert(0, row);
        Kit.SaveCsv(Tool, File, rows);
        eventText.Text = ""; thought.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条记录。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0 || idx >= rows.Count) return;
        if (!Kit.DeleteConfirm(rows[idx][0] + " " + rows[idx][1])) return;
        rows.RemoveAt(idx);
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
