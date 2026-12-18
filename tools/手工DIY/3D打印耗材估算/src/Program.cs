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

public sealed class PrintRecord
{
    public string Id, Date, Mode, Material;
    public double Density, Weight, Volume, Cost, Infill, Wall, Price;
}

public sealed class MainForm : Form
{
    const string Tool = "3D打印耗材估算";
    readonly List<PrintRecord> history = new List<PrintRecord>();
    ComboBox material;
    NumericUpDown weight, volume, infill, wall, price;
    Label error, weightResult, volumeResult;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "3D打印耗材估算";
        Font = Kit.UiFont;
        ClientSize = new Size(1080, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("材料与工艺参数", 18, 15, 315, 24));
        Controls.Add(Kit.Label("材料", 18, 51, 90, 23));
        material = Kit.ComboBox(new string[] { "PLA（1.24 g/cm³）", "PETG（1.27 g/cm³）", "ABS（1.04 g/cm³）" }, 115, 48, 215); Controls.Add(material);
        Controls.Add(Kit.Label("填充率", 18, 87, 90, 23));
        infill = Kit.Number(20, 0, 100, 1, 115, 84, 215); Controls.Add(infill);
        Controls.Add(Kit.Label("壁厚", 18, 123, 90, 23));
        wall = Kit.Number(1.2m, 0.1m, 20, 2, 115, 120, 215); Controls.Add(wall);
        Controls.Add(Kit.Label("单价/kg", 18, 159, 90, 23));
        price = Kit.Number(60, 0, 100000, 2, 115, 156, 215); Controls.Add(price);
        Controls.Add(Kit.Label("模型重量(g)", 18, 208, 90, 23));
        weight = Kit.Number(100, 0.01m, 1000000, 2, 115, 205, 215); Controls.Add(weight);
        Controls.Add(Kit.Button("由重量估算", 18, 245, 145, FromWeight));
        weightResult = Kit.Label("", 18, 288, 315, 68); weightResult.ForeColor = Color.SeaGreen; Controls.Add(weightResult);
        Controls.Add(Kit.Label("模型体积(cm³)", 18, 370, 90, 23));
        volume = Kit.Number(80, 0.01m, 10000000, 2, 115, 367, 215); Controls.Add(volume);
        Controls.Add(Kit.Button("由体积反算", 18, 407, 145, FromVolume));
        volumeResult = Kit.Label("", 18, 450, 315, 68); volumeResult.ForeColor = Color.SeaGreen; Controls.Add(volumeResult);
        Controls.Add(Kit.Button("删除选中", 18, 525, 145, Delete));
        Controls.Add(Kit.Button("导出 CSV", 175, 525, 155, delegate { Kit.ExportGrid(grid, "3D打印耗材估算.csv"); }));
        error = Kit.ErrorLabel(18, 570, 315); Controls.Add(error);
        Label tip = Kit.Label("填充率和壁厚用于记录工艺参数；由实测重量或模型体积反推时，它们不直接改变质量和成本。估算不含支撑、废料、失败重打及损耗。", 18, 608, 315, 72); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        Controls.Add(Kit.Label("估算记录", 360, 15, 695, 24));
        grid = Kit.Grid(360, 45, 695, 610, "编号", "日期", "方式", "材料", "密度", "重量g", "体积cm³", "成本元", "填充%", "壁厚mm", "单价/kg");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        LoadData(); RefreshGrid();
    }

    double Density()
    {
        string m = material.Text;
        if (m.StartsWith("PETG")) return 1.27;
        if (m.StartsWith("ABS")) return 1.04;
        return 1.24;
    }

    string MaterialName() { return material.Text.Split('（')[0]; }

    void LoadData()
    {
        history.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "print_history.csv"))
        {
            PrintRecord p = new PrintRecord
            {
                Id = Kit.Get(r, 0), Date = Kit.Get(r, 1), Mode = Kit.Get(r, 2), Material = Kit.Get(r, 3),
                Density = (double)Kit.ParseDecimal(Kit.Get(r, 4)), Weight = (double)Kit.ParseDecimal(Kit.Get(r, 5)),
                Volume = (double)Kit.ParseDecimal(Kit.Get(r, 6)), Cost = (double)Kit.ParseDecimal(Kit.Get(r, 7)),
                Infill = (double)Kit.ParseDecimal(Kit.Get(r, 8)), Wall = (double)Kit.ParseDecimal(Kit.Get(r, 9)),
                Price = (double)Kit.ParseDecimal(Kit.Get(r, 10))
            };
            history.Add(p);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (PrintRecord p in history) rows.Add(new string[] { p.Id, p.Date, p.Mode, p.Material, p.Density.ToString(CultureInfo.InvariantCulture), p.Weight.ToString(CultureInfo.InvariantCulture), p.Volume.ToString(CultureInfo.InvariantCulture), p.Cost.ToString(CultureInfo.InvariantCulture), p.Infill.ToString(CultureInfo.InvariantCulture), p.Wall.ToString(CultureInfo.InvariantCulture), p.Price.ToString(CultureInfo.InvariantCulture) });
        Kit.SaveCsv(Tool, "print_history.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        for (int i = history.Count - 1; i >= 0; i--)
        {
            PrintRecord p = history[i]; int row = grid.Rows.Add();
            grid.Rows[row].Cells[0].Value = p.Id; grid.Rows[row].Cells[1].Value = p.Date; grid.Rows[row].Cells[2].Value = p.Mode; grid.Rows[row].Cells[3].Value = p.Material;
            grid.Rows[row].Cells[4].Value = p.Density; grid.Rows[row].Cells[5].Value = p.Weight; grid.Rows[row].Cells[6].Value = p.Volume; grid.Rows[row].Cells[7].Value = p.Cost;
            grid.Rows[row].Cells[8].Value = p.Infill; grid.Rows[row].Cells[9].Value = p.Wall; grid.Rows[row].Cells[10].Value = p.Price;
            grid.Rows[row].Cells[7].Style.Format = "N2";
        }
    }

    bool ValidateInputs()
    {
        Kit.SetError(error, "");
        if (infill.Value < 0 || infill.Value > 100) { Kit.SetError(error, "填充率应在 0～100% 之间。"); return false; }
        if (wall.Value <= 0) { Kit.SetError(error, "壁厚必须大于 0。"); return false; }
        if (price.Value < 0) { Kit.SetError(error, "单价不能为负数。"); return false; }
        return true;
    }

    void AddHistory(string mode, double w, double v, double cost)
    {
        history.Add(new PrintRecord { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Mode = mode, Material = MaterialName(), Density = Density(), Weight = w, Volume = v, Cost = cost, Infill = (double)infill.Value, Wall = (double)wall.Value, Price = (double)price.Value });
        Save(); RefreshGrid();
    }

    void FromWeight(object sender, EventArgs e)
    {
        if (!ValidateInputs()) return;
        if (weight.Value <= 0) { Kit.SetError(error, "模型重量必须大于 0。"); return; }
        double d = Density(), w = (double)weight.Value, v = w / d, cost = w / 1000.0 * (double)price.Value;
        weightResult.Text = string.Format("材料体积：{0:F2} cm³{1}估算重量：{2:F2} g{1}材料成本：{3:F2} 元", v, Environment.NewLine, w, cost);
        AddHistory("重量→体积", w, v, cost);
    }

    void FromVolume(object sender, EventArgs e)
    {
        if (!ValidateInputs()) return;
        if (volume.Value <= 0) { Kit.SetError(error, "模型体积必须大于 0。"); return; }
        double d = Density(), v = (double)volume.Value, w = v * d, cost = w / 1000.0 * (double)price.Value;
        volumeResult.Text = string.Format("估算重量：{0:F2} g{1}材料体积：{2:F2} cm³{1}材料成本：{3:F2} 元", w, Environment.NewLine, v, cost);
        AddHistory("体积→重量", w, v, cost);
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条估算记录。"); return; }
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= history.Count) return;
        PrintRecord p = history[history.Count - 1 - row];
        if (!Kit.DeleteConfirm(p.Date + " " + p.Material)) return;
        history.Remove(p); Save(); RefreshGrid();
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= history.Count) return;
        PrintRecord p = history[history.Count - 1 - row];
        string prefix = p.Material;
        for (int i = 0; i < material.Items.Count; i++) if (material.Items[i].ToString().StartsWith(prefix)) material.SelectedIndex = i;
        infill.Value = (decimal)p.Infill; wall.Value = (decimal)p.Wall; price.Value = (decimal)p.Price; weight.Value = (decimal)p.Weight; volume.Value = (decimal)p.Volume;
    }
}
