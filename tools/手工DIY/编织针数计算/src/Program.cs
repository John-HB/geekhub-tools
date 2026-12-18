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

public sealed class KnitRecord
{
    public string Id, Date;
    public double TargetWidth, TargetHeight;
    public int Stitches, Rows, RepeatStitches, RepeatRows;
}

public sealed class MainForm : Form
{
    const string Tool = "编织针数计算";
    readonly List<KnitRecord> history = new List<KnitRecord>();
    NumericUpDown sampleWidth, sampleHeight, sampleStitches, sampleRows, targetWidth, targetHeight, repeatStitches, repeatRows;
    Label error, result, gauge;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "编织针数计算";
        Font = Kit.UiFont;
        ClientSize = new Size(1080, 670);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("样片参数", 18, 15, 300, 24));
        Controls.Add(Kit.Label("样片宽(cm)", 18, 51, 110, 23));
        sampleWidth = Kit.Number(10, 0.1m, 1000, 2, 135, 48, 145); Controls.Add(sampleWidth);
        Controls.Add(Kit.Label("样片高(cm)", 18, 87, 110, 23));
        sampleHeight = Kit.Number(10, 0.1m, 1000, 2, 135, 84, 145); Controls.Add(sampleHeight);
        Controls.Add(Kit.Label("样片针数", 18, 123, 110, 23));
        sampleStitches = Kit.Number(20, 1, 10000, 0, 135, 120, 145); Controls.Add(sampleStitches);
        Controls.Add(Kit.Label("样片行数", 18, 159, 110, 23));
        sampleRows = Kit.Number(24, 1, 10000, 0, 135, 156, 145); Controls.Add(sampleRows);
        gauge = Kit.Label("", 18, 195, 300, 42); gauge.ForeColor = Color.DimGray; Controls.Add(gauge);
        Controls.Add(Kit.Label("成品尺寸", 18, 248, 300, 24));
        Controls.Add(Kit.Label("成品宽(cm)", 18, 284, 110, 23));
        targetWidth = Kit.Number(40, 0.1m, 1000, 2, 135, 281, 145); Controls.Add(targetWidth);
        Controls.Add(Kit.Label("成品高(cm)", 18, 320, 110, 23));
        targetHeight = Kit.Number(60, 0.1m, 1000, 2, 135, 317, 145); Controls.Add(targetHeight);
        Controls.Add(Kit.Label("花样针数循环", 18, 356, 110, 23));
        repeatStitches = Kit.Number(0, 0, 1000, 0, 135, 353, 145); Controls.Add(repeatStitches);
        Controls.Add(Kit.Label("花样行数循环", 18, 392, 110, 23));
        repeatRows = Kit.Number(0, 0, 1000, 0, 135, 389, 145); Controls.Add(repeatRows);
        Controls.Add(Kit.Label("循环填 0 表示不对齐", 18, 420, 300, 22));
        error = Kit.ErrorLabel(18, 450, 300); Controls.Add(error);
        Controls.Add(Kit.Button("计算并保存", 18, 488, 145, Calculate));
        Controls.Add(Kit.Button("删除选中", 175, 488, 105, Delete));
        result = Kit.Label("", 18, 535, 300, 90); result.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); result.ForeColor = Color.SeaGreen; Controls.Add(result);

        Controls.Add(Kit.Label("计算记录", 345, 15, 710, 24));
        Label tip = Kit.Label("按比例换算：成品针数 = 样片针数 × 成品宽 ÷ 样片宽。先试织确认密度；起针建议向上对齐完整花样循环，行数可按需向下取整。", 345, 45, 710, 55); tip.ForeColor = Color.DimGray; Controls.Add(tip);
        grid = Kit.Grid(345, 105, 710, 520, "编号", "日期", "成品宽cm", "成品高cm", "起针数", "行数", "针循环", "行循环");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        LoadData(); RefreshGrid(); ShowGauge(null, EventArgs.Empty);
    }

    void LoadData()
    {
        history.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "knitting_history.csv"))
        {
            KnitRecord k = new KnitRecord { Id = Kit.Get(r, 0), Date = Kit.Get(r, 1), TargetWidth = (double)Kit.ParseDecimal(Kit.Get(r, 2)), TargetHeight = (double)Kit.ParseDecimal(Kit.Get(r, 3)), Stitches = (int)Kit.ParseDecimal(Kit.Get(r, 4)), Rows = (int)Kit.ParseDecimal(Kit.Get(r, 5)), RepeatStitches = (int)Kit.ParseDecimal(Kit.Get(r, 6)), RepeatRows = (int)Kit.ParseDecimal(Kit.Get(r, 7)) };
            history.Add(k);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (KnitRecord k in history) rows.Add(new string[] { k.Id, k.Date, k.TargetWidth.ToString(CultureInfo.InvariantCulture), k.TargetHeight.ToString(CultureInfo.InvariantCulture), k.Stitches.ToString(CultureInfo.InvariantCulture), k.Rows.ToString(CultureInfo.InvariantCulture), k.RepeatStitches.ToString(CultureInfo.InvariantCulture), k.RepeatRows.ToString(CultureInfo.InvariantCulture) });
        Kit.SaveCsv(Tool, "knitting_history.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        for (int i = history.Count - 1; i >= 0; i--)
        {
            KnitRecord k = history[i]; int row = grid.Rows.Add();
            grid.Rows[row].Cells[0].Value = k.Id; grid.Rows[row].Cells[1].Value = k.Date; grid.Rows[row].Cells[2].Value = k.TargetWidth; grid.Rows[row].Cells[3].Value = k.TargetHeight;
            grid.Rows[row].Cells[4].Value = k.Stitches; grid.Rows[row].Cells[5].Value = k.Rows; grid.Rows[row].Cells[6].Value = k.RepeatStitches; grid.Rows[row].Cells[7].Value = k.RepeatRows;
        }
    }

    void ShowGauge(object sender, EventArgs e)
    {
        if (sampleWidth.Value <= 0 || sampleHeight.Value <= 0) { gauge.Text = "样片尺寸必须大于 0。"; return; }
        gauge.Text = string.Format("密度：{0:F2} 针/10cm　{1:F2} 行/10cm", (double)sampleStitches.Value / (double)sampleWidth.Value * 10, (double)sampleRows.Value / (double)sampleHeight.Value * 10);
    }

    static int AlignUp(int n, int repeat) { return repeat > 0 ? ((n + repeat - 1) / repeat) * repeat : n; }
    static int AlignDown(int n, int repeat) { return repeat > 0 ? (n / repeat) * repeat : n; }

    void Calculate(object sender, EventArgs e)
    {
        Kit.SetError(error, ""); result.Text = "";
        if (sampleWidth.Value <= 0 || sampleHeight.Value <= 0 || targetWidth.Value <= 0 || targetHeight.Value <= 0) { Kit.SetError(error, "样片和成品尺寸必须大于 0。"); return; }
        if (sampleStitches.Value <= 0 || sampleRows.Value <= 0) { Kit.SetError(error, "样片针数和行数必须大于 0。"); return; }
        int rawStitches = (int)Math.Round((double)sampleStitches.Value * (double)targetWidth.Value / (double)sampleWidth.Value, MidpointRounding.AwayFromZero);
        int rawRows = (int)Math.Round((double)sampleRows.Value * (double)targetHeight.Value / (double)sampleHeight.Value, MidpointRounding.AwayFromZero);
        int rs = (int)repeatStitches.Value, rr = (int)repeatRows.Value;
        int stitches = AlignUp(rawStitches, rs), rows = rr > 0 && rawRows >= rr ? AlignDown(rawRows, rr) : rawRows;
        string stitchTip = rs == 0 ? "未设置花样循环" : string.Format("已向上对齐 {0} 针循环（原算 {1} 针）", rs, rawStitches);
        string rowTip = rr == 0 ? "未设置花样循环" : rawRows < rr ? "原算行数不足一个完整循环，保留原算行数" : string.Format("已向下对齐 {0} 行循环（原算 {1} 行）", rr, rawRows);
        result.Text = string.Format("建议起针：{0} 针{1}建议编织：{2} 行{3}{4}", stitches, Environment.NewLine, rows, Environment.NewLine, stitchTip + "；" + rowTip);
        history.Add(new KnitRecord { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Date = DateTime.Today.ToString("yyyy-MM-dd"), TargetWidth = (double)targetWidth.Value, TargetHeight = (double)targetHeight.Value, Stitches = stitches, Rows = rows, RepeatStitches = rs, RepeatRows = rr });
        Save(); RefreshGrid();
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条计算记录。"); return; }
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= history.Count) return;
        KnitRecord k = history[history.Count - 1 - row];
        if (!Kit.DeleteConfirm(k.Date + " 编织计算")) return;
        history.Remove(k); Save(); RefreshGrid();
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= history.Count) return;
        KnitRecord k = history[history.Count - 1 - row];
        targetWidth.Value = (decimal)k.TargetWidth; targetHeight.Value = (decimal)k.TargetHeight; repeatStitches.Value = k.RepeatStitches; repeatRows.Value = k.RepeatRows;
    }
}
