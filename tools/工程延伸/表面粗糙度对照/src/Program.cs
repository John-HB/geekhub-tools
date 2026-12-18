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
    readonly List<string[]> all = new List<string[]>();
    TextBox q;
    DataGridView grid;
    Label count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "表面粗糙度对照";
        Font = Kit.UiFont;
        ClientSize = new Size(940, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 300, 18, 600, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        Controls.Add(Kit.Label("可按 Ra 值或加工方法搜索（如 1.6、磨削）", 16, 46, 600, 23));
        grid = Kit.Grid(16, 74, 908, 480, "Ra (μm)", "Rz 参考", "Rmax 参考", "RMS 参考", "典型加工方法", "适用场合");
        Controls.Add(grid);
        foreach (string line in Data.Split('\n'))
        {
            string s = line.Trim();
            if (s.Length > 0) all.Add(s.Split('|'));
        }
        Filter();
        Label tip = Kit.Label("说明：Rz 约为 Ra 的 4-6 倍、Rmax 约为 6-8 倍、RMS 约为 1.1×Ra，均为经验换算，验收应以图纸标注的参数与标准为准。", 16, 564, 908, 50);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        int n = 0;
        foreach (string[] r in all)
        {
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 档";
    }

    const string Data =
"0.012|0.05-0.08|0.1|0.013|超精研、镜面研磨|量块、光学镜面、精密轴承滚道\n" +
"0.025|0.1-0.16|0.2|0.028|精研、研磨|精密量具、液压阀芯\n" +
"0.05|0.2-0.32|0.4|0.055|研磨、超精车|精密配合面、密封面\n" +
"0.1|0.4-0.63|0.8|0.11|精磨、珩磨|精密轴承位、气缸内壁\n" +
"0.2|0.8-1.25|1.6|0.22|磨削、精车（金刚石刀）|一般配合面、导轨\n" +
"0.4|1.6-2.5|3.2|0.44|精车、精铣、磨削|轴颈、齿轮齿面\n" +
"0.8|3.2-5|6.3|0.88|精车、精铣、铰孔|一般配合面、定位面\n" +
"1.6|6.3-10|12.5|1.76|车削、铣削、钻孔（精）|非配合面、普通结构件\n" +
"3.2|12.5-20|25|3.5|普通车铣、钻孔|一般机加工面、支架\n" +
"6.3|25-40|50|6.9|粗车、粗铣、锯切|非加工要求面\n" +
"12.5|50-80|100|13.8|粗车、粗铣、火焰切割|焊接结构件表面\n" +
"25|100-160|200|27.5|铸造（砂型）、锻造|毛坯面、非接触面\n" +
"50|200-320|400|55|砂型铸造粗糙面、气割|不需加工的部位";
}
