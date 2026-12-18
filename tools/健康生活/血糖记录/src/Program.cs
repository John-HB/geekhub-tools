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

public sealed class GlucoseReading
{
    public string Id, Date, Time, Period, Grade;
    public decimal Value;
    public DateTime Stamp { get { return DateTime.Parse(Date + " " + Time); } }
}

public sealed class MainForm : Form
{
    const string Tool = "血糖记录";
    readonly List<GlucoseReading> readings = new List<GlucoseReading>();
    readonly List<GlucoseReading> visible = new List<GlucoseReading>();
    DateTimePicker date, time;
    ComboBox period;
    NumericUpDown value;
    DataGridView grid;
    ChartPanel chart;
    Label error, summary, comparison;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "血糖记录";
        Font = Kit.UiFont;
        ClientSize = new Size(1140, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("测量记录", 18, 15, 300, 24));
        Controls.Add(Kit.Label("日期", 18, 51, 78, 23));
        date = Kit.DatePicker(DateTime.Today, 102, 48, 195); Controls.Add(date);
        Controls.Add(Kit.Label("时间", 18, 87, 78, 23));
        time = new DateTimePicker(); time.Location = new Point(102, 84); time.Size = new Size(195, 27); time.Font = Kit.UiFont;
        time.Format = DateTimePickerFormat.Time; time.ShowUpDown = true; time.Value = DateTime.Now; Controls.Add(time);
        Controls.Add(Kit.Label("测量时段", 18, 123, 78, 23));
        period = Kit.ComboBox(new string[] { "空腹", "餐后" }, 102, 120, 195); Controls.Add(period);
        Controls.Add(Kit.Label("血糖值", 18, 159, 78, 23));
        value = Kit.Number(5.6m, 1, 40, 1, 102, 156, 195); Controls.Add(value);
        Controls.Add(Kit.Label("单位：mmol/L（餐后建议记录餐后2小时）", 18, 191, 280, 35));
        error = Kit.ErrorLabel(18, 232, 280); Controls.Add(error);
        Controls.Add(Kit.Button("保存记录", 18, 270, 130, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 160, 270, 137, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 312, 130, Delete));
        Controls.Add(Kit.Button("导出 CSV", 160, 312, 137, delegate { Kit.ExportGrid(grid, "血糖记录.csv"); }));
        Label tip = Kit.Label("参考：空腹3.9～6.1、餐后2小时＜7.8 mmol/L为常见正常范围；不同人群目标不同。结果仅供参考，不能替代医生诊断或治疗方案。", 18, 360, 280, 100); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        summary = Kit.Label("", 330, 15, 785, 28); Controls.Add(summary);
        comparison = Kit.Label("", 330, 45, 785, 28); comparison.ForeColor = Color.Firebrick; Controls.Add(comparison);
        chart = new ChartPanel(); chart.Location = new Point(330, 78); chart.Size = new Size(785, 245); chart.Unit = ""; Controls.Add(chart);
        grid = Kit.Grid(330, 338, 785, 380, "编号", "日期", "时间", "时段", "血糖值", "参考提示");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        LoadData(); RefreshAll();
    }

    void LoadData()
    {
        readings.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "glucose.csv"))
        {
            GlucoseReading g = new GlucoseReading { Id = Kit.Get(r, 0), Date = Kit.Get(r, 1), Time = Kit.Get(r, 2), Period = Kit.Get(r, 3), Value = Kit.ParseDecimal(Kit.Get(r, 4)) };
            g.Grade = Classify(g.Period, g.Value); readings.Add(g);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (GlucoseReading g in readings) rows.Add(new string[] { g.Id, g.Date, g.Time, g.Period, g.Value.ToString(CultureInfo.InvariantCulture), g.Grade });
        Kit.SaveCsv(Tool, "glucose.csv", rows);
    }

    static string Classify(string p, decimal v)
    {
        if (v < 3.9m) return "偏低";
        if (p == "空腹") { if (v >= 7.0m) return "偏高"; if (v >= 6.1m) return "偏高临界"; return "正常范围"; }
        if (v >= 11.1m) return "偏高"; if (v >= 7.8m) return "偏高临界"; return "正常范围";
    }

    void RefreshAll()
    {
        visible.Clear(); visible.AddRange(readings);
        visible.Sort(delegate(GlucoseReading a, GlucoseReading b) { return a.Stamp.CompareTo(b.Stamp); });
        grid.Rows.Clear();
        decimal fs = 0, ps = 0; int fc = 0, pc = 0;
        List<double> values = new List<double>(); chart.Labels.Clear();
        foreach (GlucoseReading g in visible)
        {
            if (g.Period == "空腹") { fs += g.Value; fc++; } else { ps += g.Value; pc++; }
            values.Add((double)g.Value); chart.Labels.Add(g.Date.Substring(5) + " " + g.Time + " " + (g.Period == "空腹" ? "空" : "餐"));
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = g.Id; grid.Rows[i].Cells[1].Value = g.Date; grid.Rows[i].Cells[2].Value = g.Time;
            grid.Rows[i].Cells[3].Value = g.Period; grid.Rows[i].Cells[4].Value = g.Value; grid.Rows[i].Cells[5].Value = g.Grade;
            grid.Rows[i].Cells[4].Style.Format = "0.0";
            if (g.Grade == "偏高") grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 215, 215);
            else if (g.Grade == "偏低") grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 240, 205);
        }
        summary.Text = visible.Count == 0 ? "暂无记录" : string.Format("共 {0} 条　整体平均血糖：{1:F1} mmol/L", visible.Count, visible.Count == 0 ? 0 : (double)(fs + ps) / visible.Count);
        comparison.Text = string.Format("餐前（空腹）平均：{0}（{1} 次）　　餐后平均：{2}（{3} 次）　仅供参考", fc == 0 ? "—" : ((double)fs / fc).ToString("F1") + " mmol/L", fc, pc == 0 ? "—" : ((double)ps / pc).ToString("F1") + " mmol/L", pc);
        chart.Series.Clear();
        if (values.Count > 0) chart.Series.Add(new ChartSeries("血糖", Color.SeaGreen, values));
        chart.Invalidate();
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        decimal v = value.Value;
        if (v <= 0 || v > 40) { Kit.SetError(error, "血糖值应在合理范围内（1～40 mmol/L）。"); return; }
        GlucoseReading g = new GlucoseReading { Id = editIndex >= 0 ? readings[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Date = date.Value.ToString("yyyy-MM-dd"), Time = time.Value.ToString("HH:mm"), Period = period.Text, Value = v };
        g.Grade = Classify(g.Period, v);
        if (editIndex >= 0) readings[editIndex] = g; else readings.Add(g);
        Save(); RefreshAll(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; date.Value = DateTime.Today; time.Value = DateTime.Now; period.SelectedIndex = 0; value.Value = 5.6m; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条血糖记录。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= visible.Count || !Kit.DeleteConfirm(visible[i].Date + " " + visible[i].Time)) return;
        readings.Remove(visible[i]); Save(); RefreshAll(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= visible.Count) return;
        GlucoseReading g = visible[i]; editIndex = readings.IndexOf(g);
        DateTime d; if (DateTime.TryParse(g.Date, out d)) date.Value = d;
        DateTime t; if (DateTime.TryParse(g.Time, out t)) time.Value = DateTime.Today.Add(t.TimeOfDay);
        if (period.Items.Contains(g.Period)) period.SelectedItem = g.Period;
        value.Value = g.Value;
    }
}
