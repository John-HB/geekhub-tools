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
    ComboBox cat;
    DataGridView grid;
    Label count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "垃圾分类速查";
        Font = Kit.UiFont;
        ClientSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索物品", 16, 18, 70, 23));
        q = Kit.TextBox("", 90, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        Controls.Add(Kit.Label("类别", 330, 18, 40, 23));
        cat = Kit.ComboBox(new string[] { "全部", "可回收物", "有害垃圾", "厨余垃圾", "其他垃圾" }, 372, 15, 110);
        cat.SelectedIndexChanged += (s, e) => Filter();
        Controls.Add(cat);
        count = Kit.Label("", 500, 18, 380, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 50, 868, 508, "物品", "类别", "投放要点");
        Controls.Add(grid);
        foreach (string line in Data.Split('\n'))
        {
            string s = line.Trim();
            if (s.Length > 0) all.Add(s.Split('|'));
        }
        Filter();
        Label tip = Kit.Label("提示：各地分类细则略有差异（如上海干湿垃圾、北京厨余垃圾），具体以当地城管部门公布目录为准。", 16, 564, 868, 40);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        string c = cat.SelectedItem == null ? "全部" : cat.SelectedItem.ToString();
        int n = 0;
        foreach (string[] r in all)
        {
            if (c != "全部" && r[1] != c) continue;
            if (key.Length > 0 && (r[0] + r[2]).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "命中 " + n + " 项 / 内置 " + all.Count + " 项";
    }

    const string Data =
"塑料饮料瓶|可回收物|倒空内容物、压扁，瓶盖可一并投放\n" +
"玻璃酒瓶|可回收物|去除瓶盖与残留液，轻放避免破碎\n" +
"易拉罐|可回收物|压扁后投放，勿混入厨余\n" +
"纸箱|可回收物|拆平捆扎，胶带尽量撕除\n" +
"报纸书刊|可回收物|保持干燥，不要用塑料袋包裹\n" +
"旧衣物|可回收物|干净可捐赠，破损投可回收或旧衣回收箱\n" +
"废旧手机|可回收物|建议走正规回收渠道，先清空数据\n" +
"充电宝|有害垃圾|含锂电，单独投有害垃圾或交回收点\n" +
"废电池（纽扣/充电）|有害垃圾|勿投入普通垃圾桶，投有害垃圾箱\n" +
"荧光灯管|有害垃圾|含汞，轻拿轻放，勿打碎\n" +
"过期药品|有害垃圾|连包装一起投有害垃圾箱\n" +
"废油漆桶|有害垃圾|密封后投有害垃圾，勿倒入下水道\n" +
"杀虫剂罐|有害垃圾|排空后投有害垃圾，远离火源\n" +
"水银温度计|有害垃圾|破碎后勿用手直接接触，装瓶密封\n" +
"果皮果核|厨余垃圾|沥干水分，去除塑料袋\n" +
"剩菜剩饭|厨余垃圾|沥干汤水，包装另行投放\n" +
"茶叶渣咖啡渣|厨余垃圾|可直接投厨余，沥干更佳\n" +
"鸡蛋壳|厨余垃圾|无需冲洗，沥干投放\n" +
"鱼骨小骨头|厨余垃圾|大骨头属其他垃圾，注意区分\n" +
"过期食品（去包装）|厨余垃圾|先拆包装，包装按材质分类\n" +
"花卉绿植|厨余垃圾|少量可投厨余，大件枝条属其他垃圾\n" +
"餐巾纸|其他垃圾|纸巾遇水即溶，不可回收\n" +
"卫生巾/纸尿裤|其他垃圾|密封后投放\n" +
"一次性餐具|其他垃圾|油污重难以回收，投其他垃圾\n" +
"陶瓷碎片|其他垃圾|包裹后投放，避免划伤清运人员\n" +
"烟头|其他垃圾|确认熄灭后投放\n" +
"猫砂|其他垃圾|密封后投放\n" +
"宠物粪便|其他垃圾|装袋密封投放\n" +
"创可贴棉签|其他垃圾|装袋后投放\n" +
"大骨头|其他垃圾|质地坚硬，难降解\n" +
"榴莲壳椰子壳|其他垃圾|坚硬难破碎\n" +
"旧毛巾|其他垃圾|纤维混杂，一般不回收\n" +
"镜子|其他垃圾|含镀层，不属可回收玻璃\n" +
"化妆刷|其他垃圾|材质混合\n" +
"泡沫快餐盒|其他垃圾|油污污染后不可回收\n" +
"塑料袋（脏污）|其他垃圾|干净且无油污的可投可回收\n" +
"快递包装气泡膜|可回收物|干净无胶带时可回收，脏污投其他\n" +
"牛奶盒（利乐）|可回收物|冲洗压扁后投放\n" +
"玻璃杯|其他垃圾|多为耐热玻璃，与瓶罐不同\n" +
"旧鞋|其他垃圾|破损严重投其他，成色好可捐赠\n" +
"手机充电线|可回收物|电子线材可回收，勿剪断\n" +
"键盘鼠标|可回收物|电子废弃物回收点\n" +
"白炽灯泡|其他垃圾|不含汞，投其他垃圾\n" +
"LED 灯泡|其他垃圾|电子元件少，投其他垃圾\n" +
"过期化妆品|其他垃圾|瓶身可回收，内容物倒空\n" +
"指甲油|有害垃圾|含溶剂，密封投有害垃圾\n" +
"消毒液瓶|有害垃圾|残留化学液体，密封投放\n" +
"口罩|其他垃圾|普通口罩密封投放\n" +
"一次性手套|其他垃圾|材质轻薄难回收\n" +
"保鲜膜|其他垃圾|污染后不可回收\n" +
"锡纸|其他垃圾|油污铝箔难回收\n" +
"月饼盒（铁）|可回收物|去除内衬塑料\n" +
"旧家具|其他垃圾|大件需预约清运，不可随意堆放\n" +
"旧家电|可回收物|大件预约回收，勿自行拆解\n" +
"建筑垃圾|其他垃圾|须联系物业单独清运\n" +
"油漆刷|其他垃圾|干固后投其他垃圾\n" +
"灭蚊灯|可回收物|含电子元件，走电子回收\n" +
"花盆（陶）|其他垃圾|整只难回收，破碎后包裹投放";
}
