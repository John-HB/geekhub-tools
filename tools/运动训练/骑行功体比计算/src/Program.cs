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
    NumericUpDown ftp, weight;
    Label err, res;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "骑行功体比计算";
        Font = Kit.UiFont;
        ClientSize = new Size(780, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("FTP (W)", 20, 22, 70, 23));
        ftp = Kit.Number(220, 50, 600, 0, 92, 19, 100); Controls.Add(ftp);
        Controls.Add(Kit.Label("体重 (kg)", 220, 22, 70, 23));
        weight = Kit.Number(70, 35, 150, 1, 292, 19, 90); Controls.Add(weight);
        err = Kit.ErrorLabel(20, 56, 700); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 20, 84, 100, Calc));
        res = Kit.Label("", 20, 124, 740, 60);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        Controls.Add(Kit.Label("按 FTP 百分比划分的训练区间（功率）", 20, 192, 500, 23));
        grid = Kit.Grid(20, 220, 740, 300, "区间", "FTP %", "功率范围", "训练目的");
        Controls.Add(grid);
        Controls.Add(Kit.Label("参考分档（W/kg，20 分钟测试值×0.95 即为 FTP）：<2.0 入门；2.0-2.8 业余；2.9-3.5 进阶；3.6-4.4 竞赛；>4.5 精英。爬坡功率可用「功体比 × 总重 × 9.81 × 爬升速度」粗估。", 20, 532, 740, 80));
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double f = (double)ftp.Value, w = (double)weight.Value;
        double ratio = f / w;
        string band;
        if (ratio < 2.0) band = "入门";
        else if (ratio < 2.9) band = "业余";
        else if (ratio < 3.6) band = "进阶";
        else if (ratio < 4.5) band = "竞赛";
        else band = "精英";
        res.Text = "功体比 " + ratio.ToString("0.00") + " W/kg  →  " + band + "水平（FTP " + f.ToString("0") + " W / 体重 " + w.ToString("0.0") + " kg）";
        grid.Rows.Clear();
        double[] lo = new double[] { 0.0, 0.56, 0.76, 0.91, 1.06, 1.21 };
        double[] hi = new double[] { 0.55, 0.75, 0.90, 1.05, 1.20, 1.50 };
        string[] name = new string[] { "Z1 主动恢复", "Z2 耐力", "Z3 节奏", "Z4 阈值", "Z5 VO2max", "Z6 无氧" };
        string[] use = new string[] { "轻松骑、恢复", "基础耐力，占训练量主体", "甜区训练，提高耐力上限", "提升 FTP，20-40 分钟间歇", "3-8 分钟高强度间歇", "30 秒-2 分钟冲刺" };
        for (int i = 0; i < 6; i++)
            Kit.GridRow(grid, name[i], (lo[i] * 100).ToString("0") + "-" + (hi[i] * 100).ToString("0") + "%",
                (f * lo[i]).ToString("0") + "-" + (f * hi[i]).ToString("0") + " W", use[i]);
    }
}
