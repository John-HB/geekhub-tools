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
    TextBox q, grams;
    ComboBox group;
    DataGridView grid;
    Label count, calc;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "食物热量速查";
        Font = Kit.UiFont;
        ClientSize = new Size(940, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索食物", 16, 18, 70, 23));
        q = Kit.TextBox("", 90, 15, 200, false); q.TextChanged += (s, e) => Filter(); Controls.Add(q);
        Controls.Add(Kit.Label("类别", 306, 18, 40, 23));
        group = Kit.ComboBox(new string[] { "全部", "主食", "肉蛋", "水产", "蔬果", "乳品", "豆类", "坚果", "零食饮品", "调味油脂" }, 348, 15, 120);
        group.SelectedIndexChanged += (s, e) => Filter(); Controls.Add(group);
        Controls.Add(Kit.Label("换算克数 g", 490, 18, 80, 23));
        grams = Kit.TextBox("100", 574, 15, 70, false); grams.TextChanged += (s, e) => Filter(); Controls.Add(grams);
        count = Kit.Label("", 660, 18, 260, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 50, 908, 480, "食物", "类别", "热量 kcal/100g", "热量 kcal/" + "份", "蛋白质 g", "脂肪 g", "碳水 g");
        Controls.Add(grid);
        calc = Kit.Label("", 16, 540, 908, 24); calc.ForeColor = Color.SeaGreen; calc.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); Controls.Add(calc);
        Label tip = Kit.Label("数据为常见品种近似值（生重、可食部），烹饪方式不同差异较大；油炸、红烧通常比清蒸高 50–120%。", 16, 570, 908, 46);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        foreach (string line in Data.Split('\n'))
        {
            string s = line.Trim();
            if (s.Length > 0) all.Add(s.Split('|'));
        }
        Filter();
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        string g = group.SelectedItem == null ? "全部" : group.SelectedItem.ToString();
        double gm;
        if (!double.TryParse(grams.Text.Trim(), out gm) || gm <= 0) gm = 100;
        int n = 0;
        double kcal = 0;
        foreach (string[] r in all)
        {
            if (g != "全部" && r[1] != g) continue;
            if (key.Length > 0 && r[0].IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            double k100;
            double.TryParse(r[2], out k100);
            double portion = k100 * gm / 100.0;
            if (n == 0) kcal = portion;
            Kit.GridRow(grid, r[0], r[1], k100.ToString("0"), portion.ToString("0"), Kit.Get(r, 3), Kit.Get(r, 4), Kit.Get(r, 5));
            n++;
        }
        count.Text = "命中 " + n + " 项 / 内置 " + all.Count + " 项";
        if (n > 0) calc.Text = "首个结果按 " + gm.ToString("0") + " g 计约 " + kcal.ToString("0") + " kcal（表中第 4 列为换算值）";
        else calc.Text = "未找到匹配食物，换个关键词试试（如「鸡胸」「香蕉」）";
    }

    const string Data =
"米饭（熟）|主食|116|2.6|0.3|25.9\n" +
"馒头|主食|223|7.0|1.1|47.0\n" +
"白粥|主食|46|1.1|0.3|9.9\n" +
"全麦面包|主食|246|9.0|3.5|42.0\n" +
"煮面条（熟）|主食|110|3.9|0.4|22.8\n" +
"燕麦片（干）|主食|377|15.0|6.7|66.0\n" +
"红薯|主食|99|1.1|0.2|24.7\n" +
"玉米（鲜）|主食|112|4.0|1.2|22.8\n" +
"土豆（蒸）|主食|77|2.0|0.1|17.2\n" +
"意大利面（熟）|主食|158|5.8|0.9|31.0\n" +
"鸡胸肉（生）|肉蛋|118|24.6|2.0|0.6\n" +
"鸡腿肉（去皮）|肉蛋|146|19.0|7.5|0.0\n" +
"牛腱肉|肉蛋|125|20.0|4.2|1.2\n" +
"猪里脊|肉蛋|155|20.2|7.9|0.7\n" +
"五花肉|肉蛋|395|14.0|37.0|0.0\n" +
"羊肉（瘦）|肉蛋|118|20.5|3.9|0.2\n" +
"鸡蛋|肉蛋|144|13.3|8.8|1.5\n" +
"鸭蛋|肉蛋|180|12.6|13.0|3.1\n" +
"鸡胸肉（水煮）|肉蛋|133|27.0|2.5|0.0\n" +
"火腿肠|肉蛋|212|14.0|10.0|15.6\n" +
"三文鱼|水产|139|17.2|7.8|0.0\n" +
"带鱼|水产|127|17.7|4.9|3.1\n" +
"虾仁|水产|93|18.6|0.8|2.8\n" +
"鲈鱼|水产|105|18.6|3.4|0.0\n" +
"巴沙鱼|水产|89|15.0|3.0|0.0\n" +
"生蚝|水产|73|10.9|1.5|6.2\n" +
"西兰花|蔬果|36|4.1|0.6|4.3\n" +
"菠菜|蔬果|28|2.6|0.3|4.5\n" +
"生菜|蔬果|15|1.3|0.3|2.0\n" +
"番茄|蔬果|20|0.9|0.2|4.0\n" +
"黄瓜|蔬果|16|0.8|0.2|2.9\n" +
"胡萝卜|蔬果|39|1.0|0.2|8.8\n" +
"苹果|蔬果|53|0.2|0.2|13.5\n" +
"香蕉|蔬果|93|1.4|0.2|22.0\n" +
"蓝莓|蔬果|57|0.7|0.3|14.5\n" +
"葡萄|蔬果|44|0.5|0.2|10.3\n" +
"西瓜|蔬果|31|0.6|0.1|7.5\n" +
"牛油果|蔬果|161|2.0|15.3|7.4\n" +
"牛奶（全脂）|乳品|65|3.3|3.6|4.9\n" +
"脱脂牛奶|乳品|34|3.4|0.2|5.0\n" +
"酸奶（原味）|乳品|72|3.2|2.7|9.3\n" +
"希腊酸奶|乳品|97|9.0|5.0|3.6\n" +
"奶酪|乳品|328|25.0|24.0|3.5\n" +
"北豆腐|豆类|116|12.2|4.8|3.0\n" +
"内酯豆腐|豆类|50|5.0|2.5|3.3\n" +
"黄豆（干）|豆类|390|35.0|16.0|34.0\n" +
"豆浆（无糖）|豆类|31|3.0|1.6|1.2\n" +
"鹰嘴豆（熟）|豆类|164|8.9|2.6|27.0\n" +
"花生（炒）|坚果|589|24.0|48.0|21.0\n" +
"核桃|坚果|646|14.9|58.8|19.1\n" +
"杏仁|坚果|578|21.2|50.6|21.6\n" +
"腰果|坚果|553|18.2|43.9|30.2\n" +
"瓜子（葵花籽）|坚果|606|22.6|52.8|17.3\n" +
"薯片|零食饮品|536|7.0|34.0|53.0\n" +
"巧克力（牛奶）|零食饮品|535|7.7|29.7|59.4\n" +
"可乐|零食饮品|43|0.0|0.0|10.6\n" +
"奶茶（全糖）|零食饮品|90|1.0|2.5|16.0\n" +
"啤酒|零食饮品|32|0.3|0.0|3.0\n" +
"方便面|零食饮品|472|9.5|21.1|61.0\n" +
"食用油|调味油脂|899|0.0|99.9|0.0\n" +
"橄榄油|调味油脂|899|0.0|99.9|0.0\n" +
"白砂糖|调味油脂|400|0.0|0.0|99.9\n" +
"酱油|调味油脂|63|5.6|0.1|10.1\n" +
"蛋黄酱|调味油脂|680|1.0|75.0|1.0";
}
