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

public sealed class CutPart
{
    public string Id, Name, Wood;
    public decimal Length, Width, Thickness;
    public int Quantity;
    public decimal Area { get { return Length * Width * Quantity / 1000000m; } }
    public decimal Volume { get { return Length * Width * Thickness * Quantity / 1000000000m; } }
}

public sealed class MainForm : Form
{
    const string Tool = "木工下料清单";
    readonly List<CutPart> parts = new List<CutPart>();
    TextBox partName, wood;
    NumericUpDown length, width, thickness, quantity;
    DataGridView grid;
    Label error, summary, woodSummary;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "木工下料清单";
        Font = Kit.UiFont;
        ClientSize = new Size(1120, 720);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("项目部件", 18, 15, 310, 24));
        Controls.Add(Kit.Label("名称", 18, 51, 80, 23));
        partName = Kit.TextBox("", 105, 48, 215, false); Controls.Add(partName);
        Controls.Add(Kit.Label("长(mm)", 18, 87, 80, 23));
        length = Kit.Number(600, 0.1m, 100000, 1, 105, 84, 215); Controls.Add(length);
        Controls.Add(Kit.Label("宽(mm)", 18, 123, 80, 23));
        width = Kit.Number(400, 0.1m, 100000, 1, 105, 120, 215); Controls.Add(width);
        Controls.Add(Kit.Label("厚(mm)", 18, 159, 80, 23));
        thickness = Kit.Number(18, 0.1m, 10000, 1, 105, 156, 215); Controls.Add(thickness);
        Controls.Add(Kit.Label("数量", 18, 195, 80, 23));
        quantity = Kit.Number(1, 1, 100000, 0, 105, 192, 215); Controls.Add(quantity);
        Controls.Add(Kit.Label("木料", 18, 231, 80, 23));
        wood = Kit.TextBox("松木指接板", 105, 228, 215, false); Controls.Add(wood);
        error = Kit.ErrorLabel(18, 270, 320); Controls.Add(error);
        Controls.Add(Kit.Button("保存部件", 18, 308, 150, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 180, 308, 140, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 350, 150, Delete));
        Controls.Add(Kit.Button("导出下料单", 180, 350, 140, delegate { Kit.ExportGrid(grid, "木工下料单.csv"); }));
        Label tip = Kit.Label("面积和体积按净尺寸汇总，不含切割损耗、胶缝、封边和板材采购余量。实际下料请预留加工余量。", 18, 402, 320, 70); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        summary = Kit.Label("", 365, 15, 730, 32); summary.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); Controls.Add(summary);
        grid = Kit.Grid(365, 55, 730, 390, "编号", "部件", "长mm", "宽mm", "厚mm", "数量", "木料", "面积m²", "体积m³");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        Controls.Add(Kit.Label("按木料汇总", 365, 458, 730, 24));
        woodSummary = Kit.Label("", 365, 486, 730, 185); Controls.Add(woodSummary);
        LoadData(); RefreshGrid();
    }

    void LoadData()
    {
        parts.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "cut_parts.csv"))
        {
            CutPart p = new CutPart { Id = Kit.Get(r, 0), Name = Kit.Get(r, 1), Length = Kit.ParseDecimal(Kit.Get(r, 2)), Width = Kit.ParseDecimal(Kit.Get(r, 3)), Thickness = Kit.ParseDecimal(Kit.Get(r, 4)), Quantity = (int)Kit.ParseDecimal(Kit.Get(r, 5)), Wood = Kit.Get(r, 6) };
            parts.Add(p);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (CutPart p in parts) rows.Add(new string[] { p.Id, p.Name, p.Length.ToString(CultureInfo.InvariantCulture), p.Width.ToString(CultureInfo.InvariantCulture), p.Thickness.ToString(CultureInfo.InvariantCulture), p.Quantity.ToString(CultureInfo.InvariantCulture), p.Wood });
        Kit.SaveCsv(Tool, "cut_parts.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        decimal area = 0, volume = 0; Dictionary<string, decimal[]> byWood = new Dictionary<string, decimal[]>();
        foreach (CutPart p in parts)
        {
            area += p.Area; volume += p.Volume;
            if (!byWood.ContainsKey(p.Wood)) byWood[p.Wood] = new decimal[3];
            byWood[p.Wood][0] += p.Area; byWood[p.Wood][1] += p.Volume; byWood[p.Wood][2] += p.Quantity;
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = p.Id; grid.Rows[i].Cells[1].Value = p.Name; grid.Rows[i].Cells[2].Value = p.Length; grid.Rows[i].Cells[3].Value = p.Width;
            grid.Rows[i].Cells[4].Value = p.Thickness; grid.Rows[i].Cells[5].Value = p.Quantity; grid.Rows[i].Cells[6].Value = p.Wood; grid.Rows[i].Cells[7].Value = p.Area; grid.Rows[i].Cells[8].Value = p.Volume;
            grid.Rows[i].Cells[7].Style.Format = "0.0000"; grid.Rows[i].Cells[8].Style.Format = "0.000000";
        }
        summary.Text = string.Format("共 {0} 种部件　净用料面积：{1:F4} m²　净用料体积：{2:F6} m³", parts.Count, area, volume);
        List<string> lines = new List<string>();
        foreach (KeyValuePair<string, decimal[]> kv in byWood) lines.Add(string.Format("{0}：面积 {1:F4} m²，体积 {2:F6} m³，共 {3} 件", kv.Key, kv.Value[0], kv.Value[1], (int)kv.Value[2]));
        woodSummary.Text = lines.Count == 0 ? "暂无下料数据。" : string.Join(Environment.NewLine, lines.ToArray());
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (partName.Text.Trim().Length == 0) { Kit.SetError(error, "请输入部件名称。"); return; }
        if (length.Value <= 0 || width.Value <= 0 || thickness.Value <= 0) { Kit.SetError(error, "长、宽、厚必须大于 0。"); return; }
        if (wood.Text.Trim().Length == 0) { Kit.SetError(error, "请输入木料名称。"); return; }
        CutPart p = new CutPart { Id = editIndex >= 0 ? parts[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Name = partName.Text.Trim(), Length = length.Value, Width = width.Value, Thickness = thickness.Value, Quantity = (int)quantity.Value, Wood = wood.Text.Trim() };
        if (editIndex >= 0) parts[editIndex] = p; else parts.Add(p);
        Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; partName.Clear(); length.Value = 600; width.Value = 400; thickness.Value = 18; quantity.Value = 1; wood.Text = "松木指接板"; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条部件记录。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= parts.Count || !Kit.DeleteConfirm(parts[i].Name)) return;
        parts.RemoveAt(i); Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= parts.Count) return;
        CutPart p = parts[i]; editIndex = i;
        partName.Text = p.Name; length.Value = p.Length; width.Value = p.Width; thickness.Value = p.Thickness; quantity.Value = p.Quantity; wood.Text = p.Wood;
    }
}
