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
    ComboBox habitat;
    DataGridView grid;
    Label count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "观鸟清单";
        Font = Kit.UiFont;
        ClientSize = new Size(940, 630);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 200, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        Controls.Add(Kit.Label("生境", 280, 18, 40, 23));
        habitat = Kit.ComboBox(new string[] { "全部", "水域", "林地", "农田草地", "城市", "山地" }, 322, 15, 120);
        habitat.SelectedIndexChanged += (s, e) => Filter();
        Controls.Add(habitat);
        count = Kit.Label("", 456, 18, 460, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 50, 908, 520, "鸟种", "科属", "主要特征", "常见生境", "可见季节");
        Controls.Add(grid);
        foreach (string line in Data.Split('\n'))
        {
            string s = line.Trim();
            if (s.Length > 0) all.Add(s.Split('|'));
        }
        Filter();
        Label tip = Kit.Label("提示：为常见鸟种子集，用于入门辨识；野外观察请保持距离，不使用回放诱拍，不打扰巢区。", 16, 578, 908, 40);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        string hb = habitat.SelectedItem == null ? "全部" : habitat.SelectedItem.ToString();
        int n = 0;
        foreach (string[] r in all)
        {
            if (hb != "全部" && Kit.Get(r, 3).IndexOf(hb) < 0) continue;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 种 / 内置 " + all.Count + " 种";
    }

    const string Data =
"麻雀|雀科|体型小，棕褐带黑斑，脸颊有黑点|城市,农田草地|全年留鸟\n" +
"白头鹎|鹎科|头顶黑色、枕部白斑，腹部灰白|城市,林地|全年留鸟\n" +
"珠颈斑鸠|鸠鸽科|颈侧黑底白点斑，体灰褐|城市,农田草地|全年留鸟\n" +
"喜鹊|鸦科|黑白分明，尾长，叫声嘈杂|城市,农田草地|全年留鸟\n" +
"灰喜鹊|鸦科|头黑、背灰蓝，长尾|林地,城市|全年留鸟\n" +
"乌鸫|鸫科|全身黑（雄），喙橙黄，善鸣|城市,林地|全年留鸟\n" +
"大山雀|山雀科|头黑、颊白，腹部有黑纵纹|林地,城市|全年留鸟\n" +
"远东山雀|山雀科|似大山雀但腹部黑纹较细|林地|全年留鸟\n" +
"北红尾鸲|鹟科|雄鸟橙红腹、头顶灰，尾羽红棕|林地,城市|冬候鸟\n" +
"红胁蓝尾鸲|鹟科|雄鸟背蓝、胁部橙红|林地|迁徙过境\n" +
"白鹡鸰|鹡鸰科|黑白灰相间，尾长常上下摆动|水域,城市|全年可见\n" +
"池鹭|鹭科|繁殖期栗色头颈，飞行时白翅明显|水域|夏候鸟\n" +
"白鹭|鹭科|全身白，喙黑腿黑，繁殖期有饰羽|水域|夏候鸟\n" +
"苍鹭|鹭科|体大灰白，头有黑色冠羽|水域|冬候鸟\n" +
"夜鹭|鹭科|成鸟头顶黑、背灰，缩颈站立|水域|全年可见\n" +
"小䴙䴘|䴙䴘科|体型小，潜水，受惊常潜入水中|水域|全年可见\n" +
"绿头鸭|鸭科|雄鸟绿头白颈环，雌鸟褐色|水域|冬候鸟\n" +
"斑嘴鸭|鸭科|喙端黄斑，翼镜蓝紫|水域|冬候鸟\n" +
"普通翠鸟|翠鸟科|背蓝绿、腹橙，喙长，直线飞行|水域|全年可见\n" +
"黑水鸡|秧鸡科|体黑，额甲红，尾上翘露出白斑|水域|夏候鸟\n" +
"骨顶鸡|秧鸡科|体黑，额甲白色|水域|冬候鸟\n" +
"红嘴鸥|鸥科|喙红，冬羽头白，翼尖黑|水域|冬候鸟\n" +
"家燕|燕科|背黑蓝、喉栗红，尾深叉|城市,农田草地|夏候鸟\n" +
"金腰燕|燕科|腰橙黄，腹部纵纹细|城市,农田草地|夏候鸟\n" +
"戴胜|戴胜科|羽冠显著，喙细长下弯，体棕白横斑|农田草地,城市|夏候鸟\n" +
"灰椋鸟|椋鸟科|体灰褐，颊白，成群活动|农田草地,城市|冬候鸟\n" +
"八哥|椋鸟科|体黑，额前羽簇，翅有白斑|城市,农田草地|全年留鸟\n" +
"黑卷尾|卷尾科|全身黑，尾呈叉状，善空中捕虫|农田草地,林地|夏候鸟\n" +
"棕背伯劳|伯劳科|背棕、眼罩黑，尾长，性凶猛|农田草地|全年留鸟\n" +
"红隼|隼科|小型猛禽，悬停捕猎，雄鸟头灰|农田草地,城市|冬候鸟\n" +
"普通鵟|鹰科|中型猛禽，翼下腕斑明显|农田草地,山地|冬候鸟\n" +
"环颈雉|雉科|雄鸟羽色艳丽、颈有白环|农田草地,林地|全年留鸟\n" +
"灰胸竹鸡|雉科|体棕，胸灰，叫声连续|林地,山地|全年留鸟\n" +
"山斑鸠|鸠鸽科|翅羽鳞状斑，颈侧黑白条纹|林地,农田草地|全年留鸟\n" +
"大斑啄木鸟|啄木鸟科|黑白斑驳，尾下红，攀树干|林地,城市|全年留鸟\n" +
"灰头绿啄木鸟|啄木鸟科|体绿灰，头顶红（雄）|林地|全年留鸟\n" +
"白鹡鸰|鹡鸰科|（同前）黑白灰，尾摆动|水域,城市|全年可见\n" +
"红嘴蓝鹊|鸦科|长尾，蓝紫背，红喙，成群|林地,山地|全年留鸟\n" +
"发冠卷尾|卷尾科|体黑，头后细羽冠，尾外侧上卷|林地|夏候鸟\n" +
"寿带|王鹟科|雄鸟超长尾羽，栗红或白色型|林地|夏候鸟\n" +
"白眉姬鹟|鹟科|雄鸟黑黄，眉纹白|林地|迁徙过境\n" +
"北灰鹟|鹟科|体灰褐，站姿直立，常返回同枝|林地,城市|迁徙过境\n" +
"黄眉柳莺|柳莺科|体小，眉纹黄绿，翅有双白斑|林地,城市|迁徙过境\n" +
"棕头鸦雀|鸦雀科|体小棕红，喙短，结群钻灌丛|农田草地,林地|全年留鸟\n" +
"震旦鸦雀|鸦雀科|喙厚黄，眉纹黑，芦苇荡特有|水域|全年留鸟\n" +
"东方大苇莺|苇莺科|体棕，眉纹淡，芦苇中大声鸣唱|水域|夏候鸟\n" +
"小鸦鹃|杜鹃科|体黑褐，翼栗红，尾长|农田草地|夏候鸟\n" +
"四声杜鹃|杜鹃科|叫声四声，巢寄生|林地|夏候鸟\n" +
"树麻雀|雀科|（与麻雀近似）头顶栗褐|城市,农田草地|全年留鸟\n" +
"燕雀|燕雀科|胸橙红，背黑，翅白斑，结群|林地,农田草地|冬候鸟";
}
