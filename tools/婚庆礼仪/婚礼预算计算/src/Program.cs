using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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

public sealed class BudgetItem
{
    public string Id, Name, Category;
    public decimal Planned, Actual;
}

public sealed class MainForm : Form
{
    const string Tool = "婚礼预算计算";
    readonly List<BudgetItem> items = new List<BudgetItem>();
    TextBox itemName;
    ComboBox category;
    NumericUpDown totalBudget, planned, actual;
    DataGridView grid;
    Label error, summary, warning, shares;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "婚礼预算计算";
        Font = Kit.UiFont;
        ClientSize = new Size(1100, 720);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("预算与分项", 18, 15, 330, 24));
        Controls.Add(Kit.Label("总预算", 18, 51, 85, 23));
        totalBudget = Kit.Number(100000, 0, 100000000, 2, 110, 48, 200); Controls.Add(totalBudget);
        Controls.Add(Kit.Button("保存总预算", 18, 87, 150, SaveTotalBudget));
        Controls.Add(Kit.Label("分项名称", 18, 138, 85, 23));
        itemName = Kit.TextBox("", 110, 135, 200, false); Controls.Add(itemName);
        Controls.Add(Kit.Label("预算类别", 18, 174, 85, 23));
        category = Kit.ComboBox(new string[] { "场地", "婚纱摄影", "婚庆布置", "礼服", "首饰", "酒席", "蜜月", "婚戒", "跟妆", "司仪", "婚车", "喜糖伴手礼", "其他" }, 110, 171, 200); Controls.Add(category);
        Controls.Add(Kit.Label("计划金额", 18, 210, 85, 23));
        planned = Kit.Number(0, 0, 100000000, 2, 110, 207, 200); Controls.Add(planned);
        Controls.Add(Kit.Label("实际金额", 18, 246, 85, 23));
        actual = Kit.Number(0, 0, 100000000, 2, 110, 243, 200); Controls.Add(actual);
        Controls.Add(Kit.Label("单位：元", 18, 276, 290, 22));
        error = Kit.ErrorLabel(18, 305, 292); Controls.Add(error);
        Controls.Add(Kit.Button("保存分项", 18, 343, 140, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 170, 343, 140, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 385, 140, Delete));
        Controls.Add(Kit.Button("导出 CSV", 170, 385, 140, delegate { Kit.ExportGrid(grid, "婚礼预算.csv"); }));
        Label tip = Kit.Label("占比按实际金额计算；实际金额为0时可按计划金额查看占比。数据仅保存在本机。", 18, 438, 292, 60); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        summary = Kit.Label("", 335, 15, 740, 30); summary.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); Controls.Add(summary);
        warning = Kit.Label("", 335, 50, 740, 36); warning.ForeColor = Color.Firebrick; Controls.Add(warning);
        grid = Kit.Grid(335, 92, 740, 365, "编号", "分项", "类别", "计划金额", "实际金额", "差额", "占比");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        Controls.Add(Kit.Label("分类占比", 335, 470, 740, 24));
        shares = Kit.Label("", 335, 498, 740, 175); Controls.Add(shares);
        LoadData(); RefreshGrid();
    }

    void LoadData()
    {
        items.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "budget_items.csv"))
        {
            BudgetItem b = new BudgetItem { Id = Kit.Get(r, 0), Name = Kit.Get(r, 1), Category = Kit.Get(r, 2), Planned = Kit.ParseDecimal(Kit.Get(r, 3)), Actual = Kit.ParseDecimal(Kit.Get(r, 4)) };
            items.Add(b);
        }
        string[] lines = Kit.ReadLines(Tool, "budget_total.txt");
        if (lines.Length > 0) totalBudget.Value = Kit.ParseDecimal(lines[0]);
    }

    void SaveTotalBudget(object sender, EventArgs e)
    {
        Kit.WriteText(Tool, "budget_total.txt", totalBudget.Value.ToString(CultureInfo.InvariantCulture));
        RefreshGrid(); Kit.Info("总预算已保存。");
    }

    void SaveItems()
    {
        List<string[]> rows = new List<string[]>();
        foreach (BudgetItem b in items) rows.Add(new string[] { b.Id, b.Name, b.Category, b.Planned.ToString(CultureInfo.InvariantCulture), b.Actual.ToString(CultureInfo.InvariantCulture) });
        Kit.SaveCsv(Tool, "budget_items.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        decimal plan = 0, spend = 0;
        Dictionary<string, decimal> byCat = new Dictionary<string, decimal>();
        foreach (BudgetItem b in items)
        {
            plan += b.Planned; spend += b.Actual;
            decimal basis = b.Actual != 0 ? b.Actual : b.Planned;
            if (!byCat.ContainsKey(b.Category)) byCat[b.Category] = 0;
            byCat[b.Category] += basis;
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = b.Id; grid.Rows[i].Cells[1].Value = b.Name; grid.Rows[i].Cells[2].Value = b.Category;
            grid.Rows[i].Cells[3].Value = b.Planned; grid.Rows[i].Cells[4].Value = b.Actual; grid.Rows[i].Cells[5].Value = b.Actual - b.Planned;
            grid.Rows[i].Cells[6].Value = spend + plan == 0 ? 0 : (double)basis / (double)(spend + plan);
            grid.Rows[i].Cells[3].Style.Format = "N2"; grid.Rows[i].Cells[4].Style.Format = "N2"; grid.Rows[i].Cells[5].Style.Format = "N2"; grid.Rows[i].Cells[6].Style.Format = "0.0%";
            if (b.Actual > b.Planned && b.Planned > 0) grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 225, 225);
        }
        decimal basisTotal = 0; foreach (decimal v in byCat.Values) basisTotal += v;
        for (int r = 0; r < grid.Rows.Count; r++) grid.Rows[r].Cells[6].Value = basisTotal == 0 ? 0 : (double)((decimal)grid.Rows[r].Cells[4].Value != 0 ? (decimal)grid.Rows[r].Cells[4].Value : (decimal)grid.Rows[r].Cells[3].Value) / (double)basisTotal;
        summary.Text = string.Format("总预算：{0}　计划合计：{1}　实际合计：{2}　预算余额：{3}", Kit.Money(totalBudget.Value), Kit.Money(plan), Kit.Money(spend), Kit.Money(totalBudget.Value - spend));
        if (spend > totalBudget.Value) warning.Text = string.Format("实际支出已超总预算 {0}。", Kit.Money(spend - totalBudget.Value));
        else if (plan > totalBudget.Value) warning.Text = string.Format("计划金额已超过总预算 {0}，建议调整分项。", Kit.Money(plan - totalBudget.Value));
        else warning.Text = string.Format("当前实际支出未超过总预算，剩余额度 {0}。", Kit.Money(totalBudget.Value - spend));
        List<string> lines = new List<string>();
        foreach (KeyValuePair<string, decimal> kv in byCat) lines.Add(string.Format("{0}：{1}（{2:F1}%）", kv.Key, Kit.Money(kv.Value), basisTotal == 0 ? 0 : (double)kv.Value / (double)basisTotal * 100));
        shares.Text = lines.Count == 0 ? "暂无分项数据。" : string.Join("　", lines.ToArray());
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (itemName.Text.Trim().Length == 0) { Kit.SetError(error, "请输入分项名称。"); return; }
        BudgetItem b = new BudgetItem { Id = editIndex >= 0 ? items[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Name = itemName.Text.Trim(), Category = category.Text, Planned = planned.Value, Actual = actual.Value };
        if (editIndex >= 0) items[editIndex] = b; else items.Add(b);
        SaveItems(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; itemName.Clear(); category.SelectedIndex = 0; planned.Value = 0; actual.Value = 0; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条预算分项。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= items.Count || !Kit.DeleteConfirm(items[i].Name)) return;
        items.RemoveAt(i); SaveItems(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= items.Count) return;
        BudgetItem b = items[i]; editIndex = i;
        itemName.Text = b.Name; if (category.Items.Contains(b.Category)) category.SelectedItem = b.Category;
        planned.Value = b.Planned; actual.Value = b.Actual;
    }
}
