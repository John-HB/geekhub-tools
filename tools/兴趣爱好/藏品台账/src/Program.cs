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
    const string Tool = "藏品台账";
    const string File = "collection.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox name, year, price, value, q;
    ComboBox kind, cond;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(960, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("品类", 16, 20, 40, 23));
        kind = Kit.ComboBox(new string[] { "邮票", "钱币", "卡牌", "模型", "书画", "陶瓷", "其他" }, 60, 17, 100); Controls.Add(kind);
        Controls.Add(Kit.Label("名称", 176, 20, 40, 23));
        name = Kit.TextBox("", 220, 17, 220, false); Controls.Add(name);
        Controls.Add(Kit.Label("年份", 452, 20, 40, 23));
        year = Kit.TextBox("", 496, 17, 90, false); Controls.Add(year);
        Controls.Add(Kit.Label("品相", 598, 20, 40, 23));
        cond = Kit.ComboBox(new string[] { "绝品", "上品", "中品", "下品", "残次" }, 642, 17, 90); Controls.Add(cond);
        Controls.Add(Kit.Label("购入价", 16, 58, 60, 23));
        price = Kit.TextBox("0", 80, 55, 100, false); Controls.Add(price);
        Controls.Add(Kit.Label("当前估值", 194, 58, 70, 23));
        value = Kit.TextBox("0", 268, 55, 100, false); Controls.Add(value);
        err = Kit.ErrorLabel(382, 58, 400); Controls.Add(err);
        Controls.Add(Kit.Button("添加藏品", 16, 88, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 88, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 88, 100, (s, e) => Kit.ExportGrid(grid, "藏品台账.csv")));
        TextBox search = Kit.TextBox("", 740, 91, 204, false); search.TextChanged += (s, e) => Refresh1(); q = search; Controls.Add(q);
        stat = Kit.Label("", 16, 126, 928, 24); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 156, 928, 488, "品类", "名称", "年份", "品相", "购入价", "当前估值", "升值率");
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
        double cost = 0, val = 0;
        int n = 0;
        foreach (string[] r in rows)
        {
            double p, v;
            double.TryParse(r[4], out p);
            double.TryParse(r[5], out v);
            cost += p; val += v;
            string rate = p > 0 ? ((v - p) / p * 100).ToString("0.0") + "%" : "—";
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], r[3], p.ToString("0.00"), v.ToString("0.00"), rate);
            n++;
        }
        stat.Text = "共 " + rows.Count + " 件（显示 " + n + " 件）；总投入 " + cost.ToString("0.00") + " 元，总估值 " + val.ToString("0.00") +
            " 元，整体升值率 " + (cost > 0 ? ((val - cost) / cost * 100).ToString("0.0") + "%" : "—");
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (name.Text.Trim().Length == 0) { Kit.SetError(err, "请填写藏品名称。"); return; }
        double p, v;
        double.TryParse(price.Text.Trim(), out p);
        double.TryParse(value.Text.Trim(), out v);
        rows.Insert(0, new string[] { kind.SelectedItem.ToString(), name.Text.Trim(), year.Text.Trim(), cond.SelectedItem.ToString(), p.ToString("0.00"), v.ToString("0.00") });
        Kit.SaveCsv(Tool, File, rows);
        name.Text = ""; year.Text = ""; price.Text = "0"; value.Text = "0";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一件藏品。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string nm = grid.Rows[idx].Cells[1].Value == null ? "" : grid.Rows[idx].Cells[1].Value.ToString();
        if (!Kit.DeleteConfirm(nm)) return;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i][1] == nm && rows[i][0] == (grid.Rows[idx].Cells[0].Value == null ? "" : grid.Rows[idx].Cells[0].Value.ToString())) { rows.RemoveAt(i); break; }
        }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }
}
