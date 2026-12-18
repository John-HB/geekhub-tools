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

public sealed class Asset
{
    public string Id, Name, Category, BuyDate, Note;
    public decimal BuyPrice, Value;
}

public sealed class MainForm : Form
{
    const string Tool = "家庭资产清单";
    readonly List<Asset> assets = new List<Asset>();
    TextBox name, note;
    ComboBox category;
    DateTimePicker buyDate;
    NumericUpDown buyPrice, value;
    DataGridView grid;
    Label error, summary, categorySummary;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "家庭资产清单";
        Font = Kit.UiFont;
        ClientSize = new Size(1100, 700);
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(Kit.Label("录入资产", 18, 15, 280, 25));
        Controls.Add(Kit.Label("名称", 18, 52, 80, 23));
        name = Kit.TextBox("", 105, 49, 220, false); Controls.Add(name);
        Controls.Add(Kit.Label("类别", 18, 88, 80, 23));
        category = Kit.ComboBox(new string[] { "房产", "车辆", "电子", "收藏", "其他" }, 105, 85, 220); Controls.Add(category);
        Controls.Add(Kit.Label("购入日期", 18, 124, 80, 23));
        buyDate = Kit.DatePicker(DateTime.Today, 105, 121, 220); Controls.Add(buyDate);
        Controls.Add(Kit.Label("购入价（元）", 18, 160, 80, 23));
        buyPrice = Kit.Number(0, 0, 1000000000000m, 2, 105, 157, 220); Controls.Add(buyPrice);
        Controls.Add(Kit.Label("现值（元）", 18, 196, 80, 23));
        value = Kit.Number(0, 0, 1000000000000m, 2, 105, 193, 220); Controls.Add(value);
        Controls.Add(Kit.Label("备注", 18, 232, 80, 23));
        note = Kit.TextBox("", 105, 229, 220, true); Controls.Add(note);
        error = Kit.ErrorLabel(18, 328, 307); Controls.Add(error);
        Controls.Add(Kit.Button("保存资产", 18, 365, 145, AddOrUpdate));
        Controls.Add(Kit.Button("清空表单", 174, 365, 151, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 407, 145, Delete));
        Controls.Add(Kit.Button("导出 CSV", 174, 407, 151, delegate { Kit.ExportGrid(grid, "家庭资产清单.csv"); }));
        Label tip = Kit.Label("提示：现值用于总资产统计；数据仅保存在本机。", 18, 454, 307, 45);
        tip.ForeColor = Color.DimGray; Controls.Add(tip);

        grid = Kit.Grid(350, 45, 725, 425, "编号", "名称", "类别", "购入日期", "购入价", "现值", "备注");
        grid.SelectionChanged += GridSelectionChanged;
        Controls.Add(grid);
        summary = Kit.Label("", 350, 482, 725, 28);
        summary.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        Controls.Add(summary);
        categorySummary = Kit.Label("", 350, 516, 725, 120);
        Controls.Add(categorySummary);
        LoadData();
        RefreshGrid();
    }

    void LoadData()
    {
        assets.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "assets.csv"))
        {
            Asset a = new Asset();
            a.Id = Kit.Get(r, 0); a.Name = Kit.Get(r, 1); a.Category = Kit.Get(r, 2);
            a.BuyDate = Kit.Get(r, 3); a.BuyPrice = Kit.ParseDecimal(Kit.Get(r, 4));
            a.Value = Kit.ParseDecimal(Kit.Get(r, 5)); a.Note = Kit.Get(r, 6);
            assets.Add(a);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (Asset a in assets) rows.Add(new string[] { a.Id, a.Name, a.Category, a.BuyDate, a.BuyPrice.ToString(CultureInfo.InvariantCulture), a.Value.ToString(CultureInfo.InvariantCulture), a.Note });
        Kit.SaveCsv(Tool, "assets.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        decimal total = 0, bought = 0;
        Dictionary<string, decimal> sums = new Dictionary<string, decimal>();
        foreach (Asset a in assets)
        {
            total += a.Value; bought += a.BuyPrice;
            if (!sums.ContainsKey(a.Category)) sums[a.Category] = 0;
            sums[a.Category] += a.Value;
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = a.Id;
            grid.Rows[i].Cells[1].Value = a.Name;
            grid.Rows[i].Cells[2].Value = a.Category;
            grid.Rows[i].Cells[3].Value = a.BuyDate;
            grid.Rows[i].Cells[4].Value = a.BuyPrice;
            grid.Rows[i].Cells[5].Value = a.Value;
            grid.Rows[i].Cells[6].Value = a.Note;
            grid.Rows[i].Cells[4].Style.Format = "N2";
            grid.Rows[i].Cells[5].Style.Format = "N2";
        }
        summary.Text = string.Format("资产 {0} 项　购入总价：{1}　现值总资产：{2}　估算增减：{3}", assets.Count, Kit.Money(bought), Kit.Money(total), Kit.Money(total - bought));
        List<string> lines = new List<string>();
        lines.Add("分类占比（按现值）");
        foreach (KeyValuePair<string, decimal> kv in sums)
        {
            double p = total == 0 ? 0 : (double)kv.Value / (double)total * 100;
            lines.Add(string.Format("　{0}：{1}（{2:F1}%）", kv.Key, Kit.Money(kv.Value), p));
        }
        categorySummary.Text = string.Join(Environment.NewLine, lines.ToArray());
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (name.Text.Trim().Length == 0) { Kit.SetError(error, "请输入资产名称。"); return; }
        if (buyPrice.Value < 0 || value.Value < 0) { Kit.SetError(error, "金额不能为负数。"); return; }
        Asset a = new Asset();
        a.Id = editIndex >= 0 && editIndex < assets.Count ? assets[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8);
        a.Name = name.Text.Trim(); a.Category = category.Text; a.BuyDate = buyDate.Value.ToString("yyyy-MM-dd");
        a.BuyPrice = buyPrice.Value; a.Value = value.Value; a.Note = note.Text.Trim();
        if (editIndex >= 0 && editIndex < assets.Count) assets[editIndex] = a; else assets.Add(a);
        Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; name.Clear(); note.Clear(); category.SelectedIndex = 0;
        buyDate.Value = DateTime.Today; buyPrice.Value = 0; value.Value = 0; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条资产记录。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= assets.Count) return;
        if (!Kit.DeleteConfirm(assets[i].Name)) return;
        assets.RemoveAt(i); Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= assets.Count) return;
        Asset a = assets[i]; editIndex = i;
        name.Text = a.Name;
        if (category.Items.Contains(a.Category)) category.SelectedItem = a.Category;
        DateTime d; if (DateTime.TryParse(a.BuyDate, out d)) buyDate.Value = d;
        buyPrice.Value = a.BuyPrice; value.Value = a.Value; note.Text = a.Note;
    }
}
