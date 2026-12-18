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
    const string Tool = "正念冥想计时";
    const string File = "sessions.csv";
    NumericUpDown minutes;
    ComboBox bell;
    Label clock, hint, stat;
    Button start, pause, stop;
    Timer timer;
    int totalSec, leftSec;
    bool running;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(760, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("时长（分钟）", 20, 22, 90, 23));
        minutes = Kit.Number(10, 1, 120, 0, 116, 19, 90); Controls.Add(minutes);
        Controls.Add(Kit.Label("视觉提示间隔", 240, 22, 100, 23));
        bell = Kit.ComboBox(new string[] { "每 1 分钟", "每 5 分钟", "全程无提示" }, 344, 19, 140); Controls.Add(bell);
        start = Kit.Button("开始", 20, 62, 110, StartRun); Controls.Add(start);
        pause = Kit.Button("暂停", 140, 62, 100, PauseRun); pause.Enabled = false; Controls.Add(pause);
        stop = Kit.Button("结束并记录", 250, 62, 120, StopRun); stop.Enabled = false; Controls.Add(stop);
        clock = Kit.Label("00:00", 20, 120, 720, 120);
        clock.Font = new Font("Microsoft YaHei UI", 56F, FontStyle.Bold);
        clock.TextAlign = ContentAlignment.MiddleCenter;
        clock.ForeColor = Color.SteelBlue;
        Controls.Add(clock);
        hint = Kit.Label("准备好后点「开始」。结束时记得点「结束并记录」，才会累计打卡。", 20, 250, 720, 40);
        hint.TextAlign = ContentAlignment.MiddleCenter;
        hint.ForeColor = Color.DimGray;
        Controls.Add(hint);
        stat = Kit.Label("", 20, 300, 720, 30);
        stat.TextAlign = ContentAlignment.MiddleCenter;
        stat.ForeColor = Color.SeaGreen;
        Controls.Add(stat);
        Controls.Add(Kit.Label("提示：坐姿自然，注意力放在呼吸上；走神时只需轻轻带回，不必评判自己。本工具只用文字与数字提示，不发声。", 20, 350, 720, 80));
        timer = new Timer();
        timer.Interval = 1000;
        timer.Tick += Tick;
        ShowTotal();
    }

    void ShowTotal()
    {
        int days = 0, mins = 0;
        HashSet<string> seen = new HashSet<string>();
        foreach (string[] r in Kit.LoadCsv(Tool, File))
        {
            if (r.Length < 2) continue;
            int v;
            if (int.TryParse(r[1], out v)) mins += v;
            if (seen.Add(r[0])) days++;
        }
        stat.Text = "累计打卡 " + days + " 天，共 " + mins + " 分钟";
    }

    void StartRun(object sender, EventArgs e)
    {
        totalSec = (int)minutes.Value * 60;
        leftSec = totalSec;
        running = true;
        start.Enabled = false;
        pause.Enabled = true;
        stop.Enabled = true;
        clock.Text = Fmt(leftSec);
        hint.Text = "进行中：把注意力放到呼吸上。";
        timer.Start();
    }

    void PauseRun(object sender, EventArgs e)
    {
        if (running) { timer.Stop(); running = false; pause.Text = "继续"; hint.Text = "已暂停。"; }
        else { timer.Start(); running = true; pause.Text = "暂停"; hint.Text = "进行中：把注意力放到呼吸上。"; }
    }

    void Tick(object sender, EventArgs e)
    {
        leftSec--;
        if (leftSec < 0) leftSec = 0;
        clock.Text = Fmt(leftSec);
        if (bell.SelectedIndex == 0 && leftSec > 0 && leftSec % 60 == 0) hint.Text = "已过 " + (totalSec - leftSec) / 60 + " 分钟，回到呼吸。";
        if (bell.SelectedIndex == 1 && leftSec > 0 && leftSec % 300 == 0) hint.Text = "已过 " + (totalSec - leftSec) / 60 + " 分钟，检查一下身体是否放松。";
        if (leftSec <= 0)
        {
            timer.Stop();
            running = false;
            pause.Enabled = false;
            start.Enabled = true;
            hint.Text = "时间到。慢慢睁眼，活动一下肩颈。";
            clock.Text = "00:00";
        }
    }

    void StopRun(object sender, EventArgs e)
    {
        timer.Stop();
        running = false;
        pause.Enabled = false;
        pause.Text = "暂停";
        start.Enabled = true;
        int doneMin = (totalSec - leftSec) / 60;
        if (doneMin <= 0) { hint.Text = "不足 1 分钟，未记录。"; clock.Text = Fmt(Math.Max(0, leftSec)); return; }
        List<string[]> rows = Kit.LoadCsv(Tool, File);
        rows.Insert(0, new string[] { DateTime.Today.ToString("yyyy-MM-dd"), doneMin.ToString(), minutes.Value.ToString("0") });
        Kit.SaveCsv(Tool, File, rows);
        hint.Text = "已记录本次 " + doneMin + " 分钟。";
        clock.Text = "00:00";
        leftSec = 0;
        ShowTotal();
    }

    static string Fmt(int sec)
    {
        if (sec < 0) sec = 0;
        return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
    }
}
