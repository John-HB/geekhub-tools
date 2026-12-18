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
    NumericUpDown age, hrMax, hrRest, manual;
    ComboBox formula, mode;
    Label err;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "心率区间计算";
        Font = Kit.UiFont;
        ClientSize = new Size(760, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("最大心率来源", 20, 22, 100, 23));
        mode = Kit.ComboBox(new string[] { "按年龄估算", "手动输入实测值" }, 126, 19, 180);
        mode.SelectedIndexChanged += (s, e) => Sync();
        Controls.Add(mode);
        Controls.Add(Kit.Label("年龄", 330, 22, 40, 23));
        age = Kit.Number(30, 10, 100, 0, 374, 19, 70); Controls.Add(age);
        Controls.Add(Kit.Label("估算公式", 20, 60, 80, 23));
        formula = Kit.ComboBox(new string[] { "Tanaka：208 - 0.7×年龄", "经典：220 - 年龄", "Gulati（女性）：206 - 0.88×年龄" }, 104, 57, 300);
        Controls.Add(formula);
        Controls.Add(Kit.Label("实测最大心率", 20, 98, 100, 23));
        manual = Kit.Number(185, 100, 230, 0, 126, 95, 80); manual.Enabled = false; Controls.Add(manual);
        Controls.Add(Kit.Label("静息心率", 240, 98, 80, 23));
        hrRest = Kit.Number(60, 30, 120, 0, 324, 95, 80); Controls.Add(hrRest);
        err = Kit.ErrorLabel(20, 132, 700); Controls.Add(err);
        Controls.Add(Kit.Button("计算区间", 20, 160, 120, Calc));
        grid = Kit.Grid(20, 206, 720, 300, "区间", "强度（%HRR）", "心率下限", "心率上限", "训练目的");
        Controls.Add(grid);
        Controls.Add(Kit.Label("说明：Karvonen 法心率 = 静息心率 + 强度% ×（最大心率 - 静息心率）。估算公式值仅为参考，实测值更可靠；服药（如 β 受体阻滞剂）会显著影响心率，请遵医嘱。", 20, 516, 720, 110));
        Sync();
        Calc(null, null);
    }

    void Sync()
    {
        manual.Enabled = mode.SelectedIndex == 1;
        age.Enabled = mode.SelectedIndex == 0;
        formula.Enabled = mode.SelectedIndex == 0;
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double max;
        if (mode.SelectedIndex == 1) max = (double)manual.Value;
        else if (formula.SelectedIndex == 1) max = 220 - (double)age.Value;
        else if (formula.SelectedIndex == 2) max = 206 - 0.88 * (double)age.Value;
        else max = 208 - 0.7 * (double)age.Value;
        double rest = (double)hrRest.Value;
        if (max <= rest + 10) { Kit.SetError(err, "最大心率应明显高于静息心率，请检查输入。"); grid.Rows.Clear(); return; }
        double[] lo = new double[] { 0.5, 0.6, 0.7, 0.8, 0.9 };
        double[] hi = new double[] { 0.6, 0.7, 0.8, 0.9, 1.0 };
        string[] name = new string[] { "Z1 恢复", "Z2 有氧", "Z3 节奏", "Z4 阈值", "Z5 最大" };
        string[] purpose = new string[] { "热身、恢复、排酸", "基础耐力、燃脂、长距离", "提高有氧能力、马拉松配速", "提升乳酸阈值、10K 配速", "速度与无氧耐力，短间歇" };
        grid.Rows.Clear();
        for (int i = 0; i < 5; i++)
        {
            int a = (int)Math.Round(rest + lo[i] * (max - rest));
            int b = (int)Math.Round(rest + hi[i] * (max - rest));
            Kit.GridRow(grid, name[i], (lo[i] * 100) + "-" + (hi[i] * 100) + "%", a + " bpm", b + " bpm", purpose[i]);
        }
        Kit.GridRow(grid, "估算最大心率", "—", ((int)Math.Round(max)) + " bpm", "储备心率 " + ((int)Math.Round(max - rest)) + " bpm", "用于对照手表数值是否偏差过大");
    }
}
