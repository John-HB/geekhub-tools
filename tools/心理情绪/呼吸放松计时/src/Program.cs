using System;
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
    const string Tool = "呼吸放松计时";
    ComboBox pattern;
    NumericUpDown cycles;
    Label phase, countdown, done;
    Button start, stop;
    Timer timer;
    int[][] phases = new int[0][];
    string[] phaseNames = new string[0];
    int idx, left, cycle, total;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("节律", 20, 22, 40, 23));
        pattern = Kit.ComboBox(new string[] { "箱式呼吸 4-4-4-4", "4-7-8 助眠呼吸", "缓慢呼吸 4-6", "均匀呼吸 5-5" }, 66, 19, 240);
        pattern.SelectedIndexChanged += (s, e) => Reset();
        Controls.Add(pattern);
        Controls.Add(Kit.Label("轮数", 330, 22, 40, 23));
        cycles = Kit.Number(6, 1, 60, 0, 374, 19, 70); Controls.Add(cycles);
        start = Kit.Button("开始", 20, 64, 110, StartRun);
        Controls.Add(start);
        stop = Kit.Button("停止", 140, 64, 110, (s, e) => StopRun("已手动停止。"));
        stop.Enabled = false;
        Controls.Add(stop);
        phase = Kit.Label("准备就绪", 20, 130, 720, 60);
        phase.Font = new Font("Microsoft YaHei UI", 26F, FontStyle.Bold);
        phase.TextAlign = ContentAlignment.MiddleCenter;
        phase.ForeColor = Color.SteelBlue;
        Controls.Add(phase);
        countdown = Kit.Label("—", 20, 200, 720, 120);
        countdown.Font = new Font("Microsoft YaHei UI", 64F, FontStyle.Bold);
        countdown.TextAlign = ContentAlignment.MiddleCenter;
        countdown.ForeColor = Color.DarkSlateGray;
        Controls.Add(countdown);
        done = Kit.Label("", 20, 340, 720, 60);
        done.TextAlign = ContentAlignment.MiddleCenter;
        done.ForeColor = Color.SeaGreen;
        Controls.Add(done);
        Controls.Add(Kit.Label("用法：吸气用鼻、呼气用口或鼻，全程不憋气到不适；出现头晕请立即停止并恢复自然呼吸。本工具只用文字与数字提示，不发声。", 20, 412, 720, 90));
        timer = new Timer();
        timer.Interval = 1000;
        timer.Tick += Tick;
        Reset();
    }

    void Reset()
    {
        timer.Stop();
        start.Enabled = true; stop.Enabled = false;
        phase.Text = "准备就绪";
        countdown.Text = "—";
        done.Text = "";
        int[][] p;
        string[] names;
        if (pattern.SelectedIndex == 1) { p = new int[][] { new int[] { 4, 7, 8 } }; names = new string[] { "吸气", "屏息", "呼气" }; }
        else if (pattern.SelectedIndex == 2) { p = new int[][] { new int[] { 4, 6 } }; names = new string[] { "吸气", "呼气" }; }
        else if (pattern.SelectedIndex == 3) { p = new int[][] { new int[] { 5, 5 } }; names = new string[] { "吸气", "呼气" }; }
        else { p = new int[][] { new int[] { 4, 4, 4, 4 } }; names = new string[] { "吸气", "屏息", "呼气", "屏息" }; }
        phases = p; phaseNames = names;
    }

    void StartRun(object sender, EventArgs e)
    {
        Reset();
        total = (int)cycles.Value;
        cycle = 1; idx = 0; left = phases[0][0];
        start.Enabled = false; stop.Enabled = true;
        done.Text = "";
        ShowPhase();
        timer.Start();
    }

    void ShowPhase()
    {
        phase.Text = "第 " + cycle + " / " + total + " 轮 · " + phaseNames[idx];
        countdown.Text = left.ToString();
    }

    void Tick(object sender, EventArgs e)
    {
        left--;
        if (left <= 0)
        {
            idx++;
            if (idx >= phases[0].Length)
            {
                idx = 0;
                cycle++;
                if (cycle > total) { StopRun("完成 " + total + " 轮呼吸放松，起身活动一下。"); return; }
            }
            left = phases[0][idx];
        }
        ShowPhase();
    }

    void StopRun(string message)
    {
        timer.Stop();
        start.Enabled = true; stop.Enabled = false;
        phase.Text = "已结束";
        countdown.Text = "—";
        done.Text = message;
    }
}
