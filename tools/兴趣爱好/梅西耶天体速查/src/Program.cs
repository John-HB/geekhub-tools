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
    ComboBox season;
    DataGridView grid;
    Label count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "梅西耶天体速查";
        Font = Kit.UiFont;
        ClientSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 200, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        Controls.Add(Kit.Label("最佳季节", 280, 18, 70, 23));
        season = Kit.ComboBox(new string[] { "全部", "春", "夏", "秋", "冬" }, 354, 15, 100);
        season.SelectedIndexChanged += (s, e) => Filter();
        Controls.Add(season);
        count = Kit.Label("", 470, 18, 440, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 50, 888, 500, "编号", "名称", "类型", "视星等", "最佳季节", "观测提示");
        Controls.Add(grid);
        foreach (string line in Data.Split('\n'))
        {
            string s = line.Trim();
            if (s.Length > 0) all.Add(s.Split('|'));
        }
        Filter();
        Label tip = Kit.Label("说明：视星等为近似值；括号内为常用中文名。双筒可见 M31/M42/M45 等亮天体，其余建议 80mm 以上口径。", 16, 558, 888, 46);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        string sn = season.SelectedItem == null ? "全部" : season.SelectedItem.ToString();
        int n = 0;
        foreach (string[] r in all)
        {
            if (sn != "全部" && Kit.Get(r, 4) != sn) continue;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 个 / 内置 " + all.Count + " 个常用目标";
    }

    const string Data =
"M1|蟹状星云|超新星遗迹|8.4|冬|金牛座，小望远镜呈模糊斑\n" +
"M2|—|球状星团|6.5|秋|宝瓶座，需较高倍率\n" +
"M3|—|球状星团|6.2|春|猎犬座，中小口径可分辨边缘星\n" +
"M4|—|球状星团|5.9|夏|天蝎座，松散易分解\n" +
"M5|—|球状星团|6.7|夏|巨蛇座，结构紧密\n" +
"M6|蝴蝶星团|疏散星团|4.2|夏|天蝎座，双筒即见\n" +
"M7|托勒密星团|疏散星团|3.3|夏|天蝎座，肉眼可见模糊团\n" +
"M8|礁湖星云|发射星云|6.0|夏|人马座，双筒可见云气\n" +
"M11|野鸭星团|疏散星团|6.3|夏|盾牌座，密集星团\n" +
"M13|武仙座大球状星团|球状星团|5.8|夏|武仙座，北半球最佳球状星团\n" +
"M16|鹰状星云|发射星云|6.4|夏|巨蛇座，需窄带滤镜拍摄\n" +
"M17|欧米伽星云|发射星云|6.0|夏|人马座，明亮条状云气\n" +
"M20|三叶星云|发射星云|6.3|夏|人马座，需滤镜突出红色\n" +
"M22|—|球状星团|5.1|夏|人马座，极亮\n" +
"M27|哑铃星云|行星状星云|7.5|秋|狐狸座，双筒呈小圆斑\n" +
"M31|仙女座星系|旋涡星系|3.4|秋|仙女座，肉眼可见，双筒最佳\n" +
"M32|—|椭圆星系|8.1|秋|M31 旁伴星系\n" +
"M33|三角座星系|旋涡星系|5.7|秋|三角座，表面亮度低需暗夜\n" +
"M35|—|疏散星团|5.3|冬|双子座，双筒可见\n" +
"M36|—|疏散星团|6.3|冬|御夫座\n" +
"M37|—|疏散星团|6.2|冬|御夫座，密集\n" +
"M38|—|疏散星团|7.4|冬|御夫座\n" +
"M42|猎户座大星云|发射星云|4.0|冬|猎户座，肉眼可见\n" +
"M43|—|发射星云|9.0|冬|M42 旁小星云\n" +
"M44|蜂巢星团|疏散星团|3.7|春|巨蟹座，肉眼可见\n" +
"M45|昴星团（七姐妹）|疏散星团|1.6|冬|金牛座，肉眼极明显\n" +
"M51|涡状星系|旋涡星系|8.4|春|猎犬座，需 150mm 以上\n" +
"M57|环状星云|行星状星云|8.8|夏|天琴座，小圆环\n" +
"M63|向日葵星系|旋涡星系|8.6|春|猎犬座\n" +
"M64|黑眼星系|旋涡星系|8.5|春|后发座\n" +
"M65|狮子座三重星系之一|旋涡星系|9.3|春|狮子座\n" +
"M66|狮子座三重星系之一|旋涡星系|8.9|春|狮子座\n" +
"M76|小哑铃星云|行星状星云|10.1|秋|英仙座，需较大口径\n" +
"M78|—|反射星云|8.3|冬|猎户座\n" +
"M81|波德星系|旋涡星系|6.9|春|大熊座，与 M82 同框\n" +
"M82|雪茄星系|不规则星系|8.4|春|大熊座，星暴星系\n" +
"M83|南风车星系|旋涡星系|7.5|春|长蛇座\n" +
"M92|—|球状星团|6.4|夏|武仙座\n" +
"M97|猫头鹰星云|行星状星云|9.9|春|大熊座\n" +
"M101|风车星系|旋涡星系|7.9|春|大熊座，表面亮度低\n" +
"M104|草帽星系|旋涡星系|8.0|春|室女座，侧向薄盘\n" +
"M106|—|旋涡星系|8.4|春|猎犬座\n" +
"M110|—|椭圆星系|8.9|秋|M31 旁伴星系";
}
