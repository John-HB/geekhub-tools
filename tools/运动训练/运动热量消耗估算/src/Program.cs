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
    static readonly string[] Names = new string[] {
        "走路 4 km/h", "快走 5.5 km/h", "跑步 8 km/h", "跑步 10 km/h", "跑步 12 km/h",
        "骑行 16 km/h（通勤）", "骑行 20 km/h", "骑行 25 km/h+", "游泳 自由泳中等", "跳绳",
        "爬楼梯", "椭圆机", "划船机中等", "力量训练（器械）", "力量训练（大重量）",
        "瑜伽 哈他", "普拉提", "羽毛球", "篮球", "足球",
        "乒乓球", "网球 单打", "爬山", "广场舞", "太极"
    };
    static readonly double[] Mets = new double[] { 3.0, 4.3, 8.3, 9.8, 11.8, 6.8, 8.0, 10.0, 7.0, 12.3, 8.8, 5.0, 7.0, 3.5, 6.0, 2.5, 3.0, 5.5, 6.5, 7.0, 4.0, 7.3, 6.0, 5.5, 3.0 };

    ComboBox act;
    NumericUpDown weight, mins;
    Label err, res;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "运动热量消耗估算";
        Font = Kit.UiFont;
        ClientSize = new Size(780, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("运动项目", 20, 22, 70, 23));
        act = Kit.ComboBox(Names, 94, 19, 250); act.SelectedIndexChanged += (s, e) => Calc(null, null); Controls.Add(act);
        Controls.Add(Kit.Label("体重 (kg)", 366, 22, 70, 23));
        weight = Kit.Number(65, 25, 250, 1, 440, 19, 90); Controls.Add(weight);
        Controls.Add(Kit.Label("时长 (分钟)", 20, 60, 90, 23));
        mins = Kit.Number(45, 1, 1000, 0, 114, 57, 90); Controls.Add(mins);
        err = Kit.ErrorLabel(20, 92, 700); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 20, 120, 100, Calc));
        res = Kit.Label("", 20, 160, 740, 56);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        Controls.Add(Kit.Label("同一时长下不同项目的消耗对比", 20, 224, 500, 23));
        grid = Kit.Grid(20, 252, 740, 360, "项目", "MET", "消耗 kcal", "相当于米饭（200 kcal/碗）");
        Controls.Add(grid);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double w = (double)weight.Value;
        double m = (double)mins.Value;
        double met = Mets[act.SelectedIndex];
        double kcal = met * 3.5 * w / 200.0 * m;
        res.Text = Names[act.SelectedIndex] + " " + m.ToString("0") + " 分钟 ≈ " + kcal.ToString("0") + " kcal" +
            "（MET " + met.ToString("0.0") + "，约 " + (kcal / 200).ToString("0.00") + " 碗米饭）";
        grid.Rows.Clear();
        for (int i = 0; i < Names.Length; i++)
        {
            double k = Mets[i] * 3.5 * w / 200.0 * m;
            Kit.GridRow(grid, Names[i], Mets[i].ToString("0.0"), k.ToString("0"), (k / 200).ToString("0.00"));
        }
    }
}
