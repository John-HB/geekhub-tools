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

public sealed class BpReading
{
    public string Id, Date, Time, Grade;
    public int Systolic, Diastolic, Heart;
    public DateTime Stamp { get { return DateTime.Parse(Date + " " + Time); } }
}

public sealed class MainForm : Form
{
    const string Tool = "血压记录";
    readonly List<BpReading> readings = new List<BpReading>();
    readonly List<BpReading> visible = new List<BpReading>();
    DateTimePicker date, time;
    NumericUpDown systolic, diastolic, heart;
    DataGridView grid;
    ChartPanel chart;
    Label error, summary, latest;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "血压记录";
        Font = Kit.UiFont;
        ClientSize = new Size(1140, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("测量记录", 18, 15, 300, 24));
        Controls.Add(Kit.Label("日期", 18, 51, 78, 23));
        date = Kit.DatePicker(DateTime.Today, 102, 48, 195); Controls.Add(date);
        Controls.Add(Kit.Label("时间", 18, 87, 78, 23));
        time = new DateTimePicker(); time.Location = new Point(102, 84); time.Size = new Size(195, 27); time.Font = Kit.UiFont;
        time.Format = DateTimePickerFormat.Time; time.ShowUpDown = true; time.Value = DateTime.Now; Controls.Add(time);
        Controls.Add(Kit.Label("收缩压", 18, 123, 78, 23));
        systolic = Kit.Number(120, 60, 260, 0, 102, 120, 195); Controls.Add(systolic);
        Controls.Add(Kit.Label("舒张压", 18, 159, 78, 23));
        diastolic = Kit.Number(80, 30, 180, 0, 102, 156, 195); Controls.Add(diastolic);
        Controls.Add(Kit.Label("心率", 18, 195, 78, 23));
        heart = Kit.Number(75, 30, 220, 0, 102, 192, 195); Controls.Add(heart);
        Controls.Add(Kit.Label("单位：mmHg；心率：次/分", 18, 226, 280, 22));
        error = Kit.ErrorLabel(18, 255, 280); Controls.Add(error);
        Controls.Add(Kit.Button("保存记录", 18, 293, 130, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 160, 293, 137, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 335, 130, Delete));
        Controls.Add(Kit.Button("导出 CSV", 160, 335, 137, delegate { Kit.ExportGrid(grid, "血压记录.csv"); }));
        Label tip = Kit.Label("分级参考常用成人血压标准：正常＜120/80；正常高值120～139或80～89；1级140～159或90～99；2级≥160或≥100；3级≥180或≥120。结果仅供参考，不能替代医生诊断。", 18, 386, 280, 120); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        summary = Kit.Label("", 330, 15, 785, 28); Controls.Add(summary);
        latest = Kit.Label("", 330, 45, 785, 28); latest.ForeColor = Color.Firebrick; Controls.Add(latest);
        chart = new ChartPanel(); chart.Location = new Point(330, 78); chart.Size = new Size(785, 245); chart.Unit = ""; Controls.Add(chart);
        grid = Kit.Grid(330, 338, 785, 380, "编号", "日期", "时间", "收缩压", "舒张压", "心率", "参考分级");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        LoadData(); RefreshAll();
    }

    void LoadData()
    {
        readings.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "bp.csv"))
        {
            BpReading b = new BpReading { Id = Kit.Get(r, 0), Date = Kit.Get(r, 1), Time = Kit.Get(r, 2), Systolic = (int)Kit.ParseDecimal(Kit.Get(r, 3)), Diastolic = (int)Kit.ParseDecimal(Kit.Get(r, 4)), Heart = (int)Kit.ParseDecimal(Kit.Get(r, 5)) };
            b.Grade = Classify(b.Systolic, b.Diastolic); readings.Add(b);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (BpReading b in readings) rows.Add(new string[] { b.Id, b.Date, b.Time, b.Systolic.ToString(CultureInfo.InvariantCulture), b.Diastolic.ToString(CultureInfo.InvariantCulture), b.Heart.ToString(CultureInfo.InvariantCulture), b.Grade });
        Kit.SaveCsv(Tool, "bp.csv", rows);
    }

    static string Classify(int s, int d)
    {
        if (s >= 180 || d >= 120) return "3级（重度升高）";
        if (s >= 160 || d >= 100) return "2级（中度升高）";
        if (s >= 140 || d >= 90) return "1级（轻度升高）";
        if (s >= 120 || d >= 80) return "正常高值";
        if (s < 90 || d < 60) return "偏低";
        return "正常";
    }

    void RefreshAll()
    {
        visible.Clear(); visible.AddRange(readings);
        visible.Sort(delegate(BpReading a, BpReading b) { return a.Stamp.CompareTo(b.Stamp); });
        grid.Rows.Clear();
        double ss = 0, dd = 0, hh = 0;
        foreach (BpReading b in visible)
        {
            ss += b.Systolic; dd += b.Diastolic; hh += b.Heart;
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = b.Id; grid.Rows[i].Cells[1].Value = b.Date; grid.Rows[i].Cells[2].Value = b.Time;
            grid.Rows[i].Cells[3].Value = b.Systolic; grid.Rows[i].Cells[4].Value = b.Diastolic; grid.Rows[i].Cells[5].Value = b.Heart; grid.Rows[i].Cells[6].Value = b.Grade;
            if (b.Grade.Contains("3级") || b.Grade.Contains("2级")) grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 215, 215);
            else if (b.Grade.Contains("1级")) grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 236, 210);
        }
        summary.Text = visible.Count == 0 ? "暂无记录" : string.Format("共 {0} 条　平均血压：{1:F0}/{2:F0} mmHg　平均心率：{3:F0} 次/分", visible.Count, ss / visible.Count, dd / visible.Count, hh / visible.Count);
        if (visible.Count == 0) { latest.Text = "暂无分级结果。"; chart.Series.Clear(); chart.Labels.Clear(); chart.Invalidate(); return; }
        BpReading last = visible[visible.Count - 1];
        latest.Text = string.Format("最近一次（{0} {1}）：{2}/{3} mmHg，{4}。仅供参考，异常或不适请就医。", last.Date, last.Time, last.Systolic, last.Diastolic, last.Grade);
        List<double> sv = new List<double>(), dv = new List<double>(); chart.Labels.Clear();
        foreach (BpReading b in visible) { sv.Add(b.Systolic); dv.Add(b.Diastolic); chart.Labels.Add(b.Date.Substring(5) + " " + b.Time); }
        chart.Series.Clear(); chart.Series.Add(new ChartSeries("收缩压", Color.Firebrick, sv)); chart.Series.Add(new ChartSeries("舒张压", Color.SteelBlue, dv)); chart.Invalidate();
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        int s = (int)systolic.Value, d = (int)diastolic.Value, h = (int)heart.Value;
        if (s < 60 || s > 260 || d < 30 || d > 180) { Kit.SetError(error, "请输入合理范围内的收缩压和舒张压。"); return; }
        if (d >= s) { Kit.SetError(error, "舒张压通常应低于收缩压，请检查输入。"); return; }
        if (h < 30 || h > 220) { Kit.SetError(error, "请输入 30～220 次/分的心率。"); return; }
        BpReading b = new BpReading { Id = editIndex >= 0 ? readings[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Date = date.Value.ToString("yyyy-MM-dd"), Time = time.Value.ToString("HH:mm"), Systolic = s, Diastolic = d, Heart = h };
        b.Grade = Classify(s, d);
        if (editIndex >= 0) readings[editIndex] = b; else readings.Add(b);
        Save(); RefreshAll(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; date.Value = DateTime.Today; time.Value = DateTime.Now; systolic.Value = 120; diastolic.Value = 80; heart.Value = 75; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条血压记录。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= visible.Count || !Kit.DeleteConfirm(visible[i].Date + " " + visible[i].Time)) return;
        readings.Remove(visible[i]); Save(); RefreshAll(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= visible.Count) return;
        BpReading b = visible[i]; editIndex = readings.IndexOf(b);
        DateTime d; if (DateTime.TryParse(b.Date, out d)) date.Value = d;
        DateTime t; if (DateTime.TryParse(b.Time, out t)) time.Value = DateTime.Today.Add(t.TimeOfDay);
        systolic.Value = b.Systolic; diastolic.Value = b.Diastolic; heart.Value = b.Heart;
    }
}
