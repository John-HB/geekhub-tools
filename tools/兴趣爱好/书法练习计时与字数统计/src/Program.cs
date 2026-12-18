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
    const string Tool = "书法练习计时与字数统计";
    const string File = "calligraphy.csv";
    readonly List<string[]> rows = new List<string[]>();
    NumericUpDown chars, self;
    ComboBox script;
    Label clock, stat;
    Button start, stop;
    Timer timer;
    DateTime begin;
    bool running;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(880, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("字体", 20, 22, 40, 23));
        script = Kit.ComboBox(new string[] { "楷书", "行书", "隶书", "篆书", "草书", "硬笔" }, 64, 19, 110); Controls.Add(script);
        Controls.Add(Kit.Label("本次字数", 194, 22, 70, 23));
        chars = Kit.Number(60, 1, 5000, 0, 268, 19, 80); Controls.Add(chars);
        Controls.Add(Kit.Label("自评（1-5）", 366, 22, 80, 23));
        self = Kit.Number(3, 1, 5, 0, 450, 19, 70); Controls.Add(self);
        start = Kit.Button("开始练习", 540, 17, 110, StartRun); Controls.Add(start);
        stop = Kit.Button("结束并记录", 660, 17, 120, StopRun); stop.Enabled = false; Controls.Add(stop);
        clock = Kit.Label("00:00:00", 20, 70, 840, 90);
        clock.Font = new Font("Microsoft YaHei UI", 40F, FontStyle.Bold);
        clock.TextAlign = ContentAlignment.MiddleCenter;
        clock.ForeColor = Color.SaddleBrown;
        Controls.Add(clock);
        stat = Kit.Label("", 20, 170, 840, 30);
        stat.TextAlign = ContentAlignment.MiddleCenter;
        stat.ForeColor = Color.SeaGreen;
        Controls.Add(stat);
        Controls.Add(Kit.Label("历史记录", 20, 210, 200, 23));
        DataGridView grid = Kit.Grid(20, 240, 840, 360, "日期", "字体", "字数", "用时", "自评");
        grid.Name = "grid";
        Controls.Add(grid);
        rows.AddRange(Kit.LoadCsv(Tool, File));
        Refresh1(grid);
        timer = new Timer();
        timer.Interval = 1000;
        timer.Tick += (s, e) =>
        {
            TimeSpan ts = DateTime.Now - begin;
            clock.Text = ts.Hours.ToString("00") + ":" + ts.Minutes.ToString("00") + ":" + ts.Seconds.ToString("00");
        };
    }

    void Refresh1(DataGridView g)
    {
        g.Rows.Clear();
        int totalChars = 0, totalMin = 0;
        foreach (string[] r in rows)
        {
            if (r.Length < 5) continue;
            Kit.GridRow(g, r[0], r[1], r[2], r[3], r[4]);
            int c, m;
            if (int.TryParse(r[2], out c)) totalChars += c;
            if (int.TryParse(r[3], out m)) totalMin += m;
        }
        stat.Text = "累计 " + rows.Count + " 次，共 " + totalChars + " 字，" + totalMin + " 分钟";
    }

    void StartRun(object sender, EventArgs e)
    {
        begin = DateTime.Now;
        running = true;
        start.Enabled = false;
        stop.Enabled = true;
        clock.Text = "00:00:00";
        timer.Start();
    }

    void StopRun(object sender, EventArgs e)
    {
        if (!running) return;
        timer.Stop();
        running = false;
        start.Enabled = true;
        stop.Enabled = false;
        int mins = Math.Max(1, (int)Math.Round((DateTime.Now - begin).TotalMinutes));
        rows.Insert(0, new string[] { DateTime.Today.ToString("yyyy-MM-dd"), script.SelectedItem.ToString(), chars.Value.ToString("0"), mins.ToString(), self.Value.ToString("0") });
        Kit.SaveCsv(Tool, File, rows);
        DataGridView g = (DataGridView)Controls["grid"];
        Refresh1(g);
    }
}
