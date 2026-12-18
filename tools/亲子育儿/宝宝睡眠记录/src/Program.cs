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

public sealed class SleepRecord
{
    public string Id, Sleep, Wake, Quality;
    public double Hours { get { return (DateTime.Parse(Wake) - DateTime.Parse(Sleep)).TotalHours; } }
}

public sealed class MainForm : Form
{
    const string Tool = "宝宝睡眠记录";
    readonly List<SleepRecord> records = new List<SleepRecord>();
    readonly List<SleepRecord> visible = new List<SleepRecord>();
    DateTimePicker sleep, wake;
    ComboBox quality;
    DataGridView grid;
    BarPanel chart;
    Label error, summary;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "宝宝睡眠记录";
        Font = Kit.UiFont;
        ClientSize = new Size(1120, 720);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("睡眠记录", 18, 15, 300, 24));
        Controls.Add(Kit.Label("入睡时间", 18, 51, 78, 23));
        sleep = new DateTimePicker(); sleep.Location = new Point(102, 48); sleep.Size = new Size(205, 27); sleep.Font = Kit.UiFont;
        sleep.Format = DateTimePickerFormat.Custom; sleep.CustomFormat = "yyyy-MM-dd HH:mm"; sleep.ShowUpDown = true; sleep.Value = DateTime.Today.AddHours(21); Controls.Add(sleep);
        Controls.Add(Kit.Label("醒来时间", 18, 87, 78, 23));
        wake = new DateTimePicker(); wake.Location = new Point(102, 84); wake.Size = new Size(205, 27); wake.Font = Kit.UiFont;
        wake.Format = DateTimePickerFormat.Custom; wake.CustomFormat = "yyyy-MM-dd HH:mm"; wake.ShowUpDown = true; wake.Value = DateTime.Today.AddDays(1).AddHours(7); Controls.Add(wake);
        Controls.Add(Kit.Label("睡眠质量", 18, 123, 78, 23));
        quality = Kit.ComboBox(new string[] { "很好", "一般", "易醒", "较差" }, 102, 120, 205); Controls.Add(quality);
        error = Kit.ErrorLabel(18, 160, 290); Controls.Add(error);
        Controls.Add(Kit.Button("保存记录", 18, 198, 135, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 165, 198, 142, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 240, 135, Delete));
        Label tip = Kit.Label("跨夜睡眠请选择次日日期。日均睡眠按入睡日期归属统计，周柱状图显示最近8周平均时长。睡眠建议因年龄而异，请结合儿科医生意见。", 18, 290, 290, 100); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        summary = Kit.Label("", 335, 15, 760, 28); Controls.Add(summary);
        chart = new BarPanel(); chart.Location = new Point(335, 48); chart.Size = new Size(760, 260); chart.Unit = "h"; Controls.Add(chart);
        grid = Kit.Grid(335, 323, 760, 350, "编号", "入睡时间", "醒来时间", "睡眠质量", "时长(小时)");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        LoadData(); RefreshAll();
    }

    void LoadData()
    {
        records.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "sleep.csv"))
        {
            SleepRecord s = new SleepRecord { Id = Kit.Get(r, 0), Sleep = Kit.Get(r, 1), Wake = Kit.Get(r, 2), Quality = Kit.Get(r, 3) };
            records.Add(s);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (SleepRecord s in records) rows.Add(new string[] { s.Id, s.Sleep, s.Wake, s.Quality });
        Kit.SaveCsv(Tool, "sleep.csv", rows);
    }

    void RefreshAll()
    {
        visible.Clear(); visible.AddRange(records);
        visible.Sort(delegate(SleepRecord a, SleepRecord b) { return DateTime.Parse(a.Sleep).CompareTo(DateTime.Parse(b.Sleep)); });
        grid.Rows.Clear();
        foreach (SleepRecord s in visible)
        {
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = s.Id; grid.Rows[i].Cells[1].Value = s.Sleep; grid.Rows[i].Cells[2].Value = s.Wake;
            grid.Rows[i].Cells[3].Value = s.Quality; grid.Rows[i].Cells[4].Value = s.Hours; grid.Rows[i].Cells[4].Style.Format = "0.00";
            if (s.Quality == "较差") grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
        }
        DateTime today = DateTime.Today;
        Dictionary<string, double> daily = new Dictionary<string, double>();
        foreach (SleepRecord s in visible)
        {
            string day = DateTime.Parse(s.Sleep).ToString("yyyy-MM-dd");
            if (!daily.ContainsKey(day)) daily[day] = 0;
            daily[day] += s.Hours;
        }
        double sum7 = 0, sum30 = 0; int count7 = 0, count30 = 0;
        Dictionary<string, List<double>> weeks = new Dictionary<string, List<double>>();
        foreach (KeyValuePair<string, double> kv in daily)
        {
            DateTime st = DateTime.Parse(kv.Key);
            int days = (today - st.Date).Days;
            if (days >= 0 && days < 7) { sum7 += kv.Value; count7++; }
            if (days >= 0 && days < 30) { sum30 += kv.Value; count30++; }
            string key = Kit.Monday(st);
            if (!weeks.ContainsKey(key)) weeks[key] = new List<double>();
            weeks[key].Add(kv.Value);
        }
        summary.Text = string.Format("近7天日均（有记录日）：{0} 小时（{1} 天）　　近30天日均：{2} 小时（{3} 天）", count7 == 0 ? "—" : (sum7 / count7).ToString("F2"), count7, count30 == 0 ? "—" : (sum30 / count30).ToString("F2"), count30);
        chart.Labels.Clear(); chart.Values.Clear();
        DateTime thisMonday = DateTime.Parse(Kit.Monday(today));
        for (int w = 7; w >= 0; w--)
        {
            DateTime monday = thisMonday.AddDays(-7 * w); string key = monday.ToString("yyyy-MM-dd");
            double avg = 0; List<double> list;
            if (weeks.TryGetValue(key, out list)) { foreach (double v in list) avg += v; if (list.Count > 0) avg /= list.Count; }
            chart.Labels.Add(monday.ToString("M/d")); chart.Values.Add(avg);
        }
        chart.Invalidate();
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (wake.Value <= sleep.Value) { Kit.SetError(error, "醒来时间必须晚于入睡时间；跨夜请选择次日日期。"); return; }
        double hours = (wake.Value - sleep.Value).TotalHours;
        if (hours > 24) { Kit.SetError(error, "单次睡眠时长不能超过 24 小时，请检查时间。"); return; }
        if (hours < 0.05) { Kit.SetError(error, "睡眠时长过短，请检查输入。"); return; }
        SleepRecord s = new SleepRecord { Id = editIndex >= 0 ? records[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Sleep = sleep.Value.ToString("yyyy-MM-dd HH:mm"), Wake = wake.Value.ToString("yyyy-MM-dd HH:mm"), Quality = quality.Text };
        if (editIndex >= 0) records[editIndex] = s; else records.Add(s);
        Save(); RefreshAll(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; sleep.Value = DateTime.Today.AddHours(21); wake.Value = DateTime.Today.AddDays(1).AddHours(7); quality.SelectedIndex = 0; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条睡眠记录。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= visible.Count || !Kit.DeleteConfirm(visible[i].Sleep)) return;
        records.Remove(visible[i]); Save(); RefreshAll(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= visible.Count) return;
        SleepRecord s = visible[i]; editIndex = records.IndexOf(s);
        sleep.Value = DateTime.Parse(s.Sleep); wake.Value = DateTime.Parse(s.Wake);
        if (quality.Items.Contains(s.Quality)) quality.SelectedItem = s.Quality;
    }
}
