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
    NumericUpDown size;
    ComboBox grade, fit;
    Label err, res, seg;
    DataGridView grid;
    TextBox detail;

    static readonly string[] Ranges = new string[] { "0-3", ">3-6", ">6-10", ">10-18", ">18-30", ">30-50", ">50-80", ">80-120", ">120-180", ">180-250", ">250-315", ">315-400", ">400-500" };
    static readonly int[][] It = new int[][] {
        new int[] { 4, 6, 10, 14, 25, 40, 60 },
        new int[] { 5, 8, 12, 18, 30, 48, 75 },
        new int[] { 6, 9, 15, 22, 36, 58, 90 },
        new int[] { 8, 11, 18, 27, 43, 70, 110 },
        new int[] { 9, 13, 21, 33, 52, 84, 130 },
        new int[] { 11, 16, 25, 39, 62, 100, 160 },
        new int[] { 13, 19, 30, 46, 74, 120, 190 },
        new int[] { 15, 22, 35, 54, 87, 140, 220 },
        new int[] { 18, 25, 40, 63, 100, 160, 250 },
        new int[] { 20, 29, 46, 72, 115, 185, 290 },
        new int[] { 23, 32, 52, 81, 130, 210, 320 },
        new int[] { 25, 36, 57, 89, 140, 230, 360 },
        new int[] { 27, 40, 63, 97, 155, 250, 400 }
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "公差配合速查";
        Font = Kit.UiFont;
        ClientSize = new Size(820, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("基本尺寸 (mm)", 20, 22, 100, 23));
        size = Kit.Number(30, 0.1m, 500, 2, 124, 19, 90); Controls.Add(size);
        Controls.Add(Kit.Label("公差等级", 234, 22, 70, 23));
        grade = Kit.ComboBox(new string[] { "IT5", "IT6", "IT7", "IT8", "IT9", "IT10", "IT11" }, 308, 19, 90);
        grade.SelectedIndex = 2;
        grade.SelectedIndexChanged += (s, e) => Calc(null, null);
        Controls.Add(grade);
        Controls.Add(Kit.Label("配合型式", 418, 22, 70, 23));
        fit = Kit.ComboBox(new string[] { "H7/h6（间隙配合）", "H7/js6（过渡配合）", "H8/h7（间隙配合）" }, 492, 19, 200);
        fit.SelectedIndexChanged += (s, e) => Calc(null, null);
        Controls.Add(fit);
        seg = Kit.Label("", 20, 60, 780, 24); seg.ForeColor = Color.DimGray; Controls.Add(seg);
        err = Kit.ErrorLabel(20, 90, 780); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 20, 118, 100, Calc));
        res = Kit.Label("", 20, 158, 780, 30);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        grid = Kit.Grid(20, 198, 780, 200, "等级", "标准公差", "孔 H 下偏差", "孔 H 上偏差", "轴 h 上偏差", "轴 h 下偏差");
        Controls.Add(grid);
        detail = Kit.TextBox("", 20, 418, 780, true);
        detail.Height = 214;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    int RangeIndex(double d)
    {
        double[] hi = new double[] { 3, 6, 10, 18, 30, 50, 80, 120, 180, 250, 315, 400, 500 };
        for (int i = 0; i < hi.Length; i++) if (d <= hi[i]) return i;
        return -1;
    }

    void Calc(object sender, EventArgs e)
    {
        if (err == null) return;
        Kit.SetError(err, "");
        double d = (double)size.Value;
        int ri = RangeIndex(d);
        if (ri < 0) { Kit.SetError(err, "基本尺寸超出 0-500 mm 表范围。"); return; }
        int gi = grade.SelectedIndex;
        int it = It[ri][gi];
        int it7 = It[ri][2], it6 = It[ri][1], it8 = It[ri][3];
        seg.Text = "基本尺寸 " + d + " mm 属于尺寸段 " + Ranges[ri] + " mm；该段 IT5-IT11 = " + string.Join(" / ", Array.ConvertAll(It[ri], x => x.ToString())) + " μm";
        grid.Rows.Clear();
        string[] names = new string[] { "IT5", "IT6", "IT7", "IT8", "IT9", "IT10", "IT11" };
        for (int i = 0; i < 7; i++)
            Kit.GridRow(grid, names[i], It[ri][i] + " μm", "0", "+" + It[ri][i], "0", "-" + It[ri][i]);
        string body;
        if (fit.SelectedIndex == 0)
        {
            int hole = it7, shaft = it6;
            int xmax = hole + shaft, xmin = 0;
            body = "H7/h6 间隙配合：" + Environment.NewLine +
                "  孔 φ" + d + "H7：下偏差 0，上偏差 +" + hole + " μm（最大 " + (d + hole / 1000.0).ToString("0.000") + " mm）" + Environment.NewLine +
                "  轴 φ" + d + "h6：上偏差 0，下偏差 -" + shaft + " μm（最小 " + (d - shaft / 1000.0).ToString("0.000") + " mm）" + Environment.NewLine +
                "  最大间隙 " + xmax + " μm，最小间隙 " + xmin + " μm，配合公差 " + (hole + shaft) + " μm";
            res.Text = "H7/h6  最大间隙 " + xmax + " μm  最小间隙 0 μm";
        }
        else if (fit.SelectedIndex == 1)
        {
            int hole = it7, half = (int)Math.Round(it6 / 2.0);
            body = "H7/js6 过渡配合：" + Environment.NewLine +
                "  孔 φ" + d + "H7：0 / +" + hole + " μm" + Environment.NewLine +
                "  轴 φ" + d + "js6：±" + half + " μm" + Environment.NewLine +
                "  最大间隙 " + (hole + half) + " μm，最大过盈 " + half + " μm（可能出现间隙也可能出现过盈）";
            res.Text = "H7/js6  最大间隙 " + (hole + half) + " μm  最大过盈 " + half + " μm";
        }
        else
        {
            int hole = it8, shaft = it7;
            body = "H8/h7 间隙配合：" + Environment.NewLine +
                "  孔 φ" + d + "H8：0 / +" + hole + " μm" + Environment.NewLine +
                "  轴 φ" + d + "h7：0 / -" + shaft + " μm" + Environment.NewLine +
                "  最大间隙 " + (hole + shaft) + " μm，最小间隙 0 μm";
            res.Text = "H8/h7  最大间隙 " + (hole + shaft) + " μm  最小间隙 0 μm";
        }
        detail.Text = body + Environment.NewLine + Environment.NewLine +
            "查表说明：IT 值为标准公差（ISO 286 / GB/T 1800.1），单位 μm；H 为基孔制孔的下偏差 0，h 为基轴制轴的上偏差 0。" + Environment.NewLine +
            "常见用法：滑动导向 H7/g6；一般定位 H7/h6；需微量过盈定位 H7/js6；拆装频繁的间隙配合 H8/f7。" + Environment.NewLine +
            "注意：本表覆盖 0-500 mm；精密或大尺寸需查完整标准表，形位公差与表面粗糙度需另行标注。";
    }
}
