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
        Text = "轴承型号选型速查";
        Font = Kit.UiFont;
        ClientSize = new Size(880, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 240, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 320, 18, 540, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        Controls.Add(Kit.Label("可按型号、内径、类型搜索（如 6205、25、深沟球）", 16, 46, 600, 23));
        grid = Kit.Grid(16, 74, 848, 500, "型号", "类型", "内径 d", "外径 D", "宽度 B", "备注");
        Controls.Add(grid);
        foreach (string line in Data.Split('\n'))
        {
            string s = line.Trim();
            if (s.Length > 0) all.Add(s.Split('|'));
        }
        Filter();
        Label tip = Kit.Label("说明：表中为常用规格的尺寸，额定载荷与极限转速请以厂商样本为准；带后缀（2RS/ZZ/C3）表示密封或游隙差异，尺寸相同。", 16, 584, 848, 40);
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
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 个常用规格";
    }

    const string Data =
"6000|深沟球|10|26|8|超轻系列\n" +
"6001|深沟球|12|28|8|\n" +
"6002|深沟球|15|32|9|\n" +
"6003|深沟球|17|35|10|\n" +
"6004|深沟球|20|42|12|\n" +
"6005|深沟球|25|47|12|\n" +
"6006|深沟球|30|55|13|\n" +
"6007|深沟球|35|62|14|\n" +
"6008|深沟球|40|68|15|\n" +
"6200|深沟球|10|30|9|轻系列\n" +
"6201|深沟球|12|32|10|\n" +
"6202|深沟球|15|35|11|\n" +
"6203|深沟球|17|40|12|\n" +
"6204|深沟球|20|47|14|电机最常用\n" +
"6205|深沟球|25|52|15|\n" +
"6206|深沟球|30|62|16|\n" +
"6207|深沟球|35|72|17|\n" +
"6208|深沟球|40|80|18|\n" +
"6209|深沟球|45|85|19|\n" +
"6210|深沟球|50|90|20|\n" +
"6300|深沟球|10|35|11|中系列\n" +
"6302|深沟球|17|47|14|\n" +
"6304|深沟球|20|52|15|\n" +
"6305|深沟球|25|62|17|\n" +
"6306|深沟球|30|72|19|\n" +
"6307|深沟球|35|80|21|\n" +
"6308|深沟球|40|90|23|\n" +
"6309|深沟球|45|100|25|\n" +
"6310|深沟球|50|110|27|\n" +
"30204|圆锥滚子|20|47|15.25|单列，成对使用\n" +
"30205|圆锥滚子|25|52|16.25|\n" +
"30206|圆锥滚子|30|62|17.25|\n" +
"30207|圆锥滚子|35|72|18.25|\n" +
"30208|圆锥滚子|40|80|19.75|\n" +
"32005|圆锥滚子|25|47|15|\n" +
"32006|圆锥滚子|30|55|17|\n" +
"32007|圆锥滚子|35|62|18|\n" +
"22205|调心滚子|25|52|18|可补偿轴挠曲\n" +
"22206|调心滚子|30|62|20|\n" +
"22208|调心滚子|40|80|23|\n" +
"51104|推力球|20|35|10|单向推力\n" +
"51105|推力球|25|42|11|\n" +
"51106|推力球|30|47|11|\n" +
"NU204|圆柱滚子|20|47|14|不可承受轴向力\n" +
"NU205|圆柱滚子|25|52|15|\n" +
"NU206|圆柱滚子|30|62|16|\n" +
"6900|薄壁深沟球|10|22|6|空间受限\n" +
"6901|薄壁深沟球|12|24|6|\n" +
"6902|薄壁深沟球|15|28|7|\n" +
"6904|薄壁深沟球|20|37|9|";
}
