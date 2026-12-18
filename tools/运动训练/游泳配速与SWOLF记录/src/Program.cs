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
    const string Tool = "游泳配速与SWOLF记录";
    const string File = "swim.csv";
    readonly List<string[]> rows = new List<string[]>();
    ComboBox pool;
    NumericUpDown laps, mins, secs, strokes;
    DateTimePicker day;
    Label err, res;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(940, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("日期", 16, 20, 40, 23));
        day = Kit.DatePicker(DateTime.Today, 58, 17, 110); Controls.Add(day);
        Controls.Add(Kit.Label("池长 m", 180, 20, 50, 23));
        pool = Kit.ComboBox(new string[] { "25", "50" }, 234, 17, 60); Controls.Add(pool);
        Controls.Add(Kit.Label("趟数", 306, 20, 36, 23));
        laps = Kit.Number(40, 1, 500, 0, 344, 17, 70); Controls.Add(laps);
        Controls.Add(Kit.Label("用时", 426, 20, 32, 23));
        mins = Kit.Number(30, 0, 600, 0, 462, 17, 70); Controls.Add(mins);
        Controls.Add(Kit.Label("分", 538, 20, 18, 23));
        secs = Kit.Number(0, 0, 59, 0, 558, 17, 60); Controls.Add(secs);
        Controls.Add(Kit.Label("划水次数", 630, 20, 66, 23));
        strokes = Kit.Number(700, 10, 5000, 0, 700, 17, 80); Controls.Add(strokes);
        err = Kit.ErrorLabel(16, 54, 800); Controls.Add(err);
        Controls.Add(Kit.Button("计算并保存", 16, 82, 120, Save));
        res = Kit.Label("", 150, 86, 770, 24);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        grid = Kit.Grid(16, 122, 908, 490, "日期", "距离 m", "总时间", "配速 /100m", "趟均划水", "SWOLF");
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
        foreach (string[] r in rows) Kit.GridRow(grid, r[0], r[1], r[2], r[3], r[4], r[5]);
    }

    static string Fmt(double sec)
    {
        int t = (int)Math.Round(sec);
        return (t / 60) + ":" + (t % 60).ToString("00");
    }

    void Save(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        int poolLen = int.Parse(pool.SelectedItem.ToString());
        int lapCount = (int)laps.Value;
        double total = (double)mins.Value * 60 + (double)secs.Value;
        int strokeCount = (int)strokes.Value;
        if (total <= 0) { Kit.SetError(err, "用时需大于 0。"); return; }
        double dist = (double)poolLen * lapCount;
        double pace100 = total / dist * 100;
        double strokePerLap = (double)strokeCount / lapCount;
        double swolf = total / lapCount + strokePerLap;
        string[] row = new string[] {
            day.Value.ToString("yyyy-MM-dd"), dist.ToString("0"), Fmt(total),
            Fmt(pace100), strokePerLap.ToString("0.0"), swolf.ToString("0.0") };
        rows.Insert(0, row);
        Kit.SaveCsv(Tool, File, rows);
        res.Text = "距离 " + dist.ToString("0") + " m，配速 " + Fmt(pace100) + "/100m，SWOLF " + swolf.ToString("0.0") + "（已保存）";
        Refresh1();
    }
}
