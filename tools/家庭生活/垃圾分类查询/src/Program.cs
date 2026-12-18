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
    const string WasteData = @"苹果核|厨余垃圾
香蕉皮|厨余垃圾
橙子皮|厨余垃圾
西瓜皮|厨余垃圾
葡萄皮|厨余垃圾
草莓叶|厨余垃圾
梨核|厨余垃圾
桃核|厨余垃圾
芒果核|厨余垃圾
柠檬皮|厨余垃圾
菠萝皮|厨余垃圾
猕猴桃皮|厨余垃圾
哈密瓜皮|厨余垃圾
火龙果皮|厨余垃圾
榴莲壳|其他垃圾
椰子壳|其他垃圾
甘蔗渣|其他垃圾
玉米棒|其他垃圾
剩菜剩饭|厨余垃圾
米饭|厨余垃圾
面条|厨余垃圾
馒头|厨余垃圾
面包|厨余垃圾
糕点|厨余垃圾
饼干|厨余垃圾
坚果壳|其他垃圾
花生壳|其他垃圾
瓜子壳|其他垃圾
茶叶渣|厨余垃圾
咖啡渣|厨余垃圾
中药药渣|厨余垃圾
鸡蛋壳|厨余垃圾
鸭蛋壳|厨余垃圾
鱼骨头|厨余垃圾
鸡骨头|厨余垃圾
鸭骨头|厨余垃圾
猪骨头|其他垃圾
牛骨头|其他垃圾
大骨头|其他垃圾
虾壳|厨余垃圾
蟹壳|厨余垃圾
螺蛳壳|其他垃圾
贝类壳|其他垃圾
菜叶|厨余垃圾
菜根|厨余垃圾
果皮|厨余垃圾
果蒂|厨余垃圾
花瓣|厨余垃圾
枝叶|厨余垃圾
豆制品|厨余垃圾
豆腐|厨余垃圾
豆浆|厨余垃圾
食用油|厨余垃圾
火锅底料|厨余垃圾
过期食品|厨余垃圾
宠物饲料|厨余垃圾
猫砂|其他垃圾
报纸|可回收物
书本|可回收物
杂志|可回收物
纸箱|可回收物
快递纸箱|可回收物
瓦楞纸|可回收物
包装纸|可回收物
打印纸|可回收物
A4纸|可回收物
信封|可回收物
宣传单|可回收物
纸质包装盒|可回收物
牛奶盒|可回收物
饮料盒|可回收物
易拉罐|可回收物
铝箔|可回收物
铁罐|可回收物
金属锅|可回收物
金属勺|可回收物
金属衣架|可回收物
钥匙|可回收物
剪刀|可回收物
旧钉子|可回收物
铜线|可回收物
铁丝|可回收物
塑料瓶|可回收物
饮料瓶|可回收物
矿泉水瓶|可回收物
洗发水瓶|可回收物
洗衣液瓶|可回收物
塑料桶|可回收物
塑料盆|可回收物
塑料篮|可回收物
塑料玩具|可回收物
积木|可回收物
塑料衣架|可回收物
泡沫箱|其他垃圾
泡沫板|其他垃圾
气泡膜|可回收物
快递袋|其他垃圾
塑料袋|其他垃圾
保鲜膜|其他垃圾
保鲜袋|其他垃圾
吸管|其他垃圾
一次性杯子|其他垃圾
玻璃瓶|可回收物
玻璃杯|可回收物
碎玻璃|可回收物
镜子|其他垃圾
陶瓷碗|其他垃圾
陶瓷盘|其他垃圾
花瓶|其他垃圾
旧衣服|可回收物
床单|可回收物
窗帘|可回收物
毛巾|其他垃圾
旧鞋子|可回收物
运动鞋|可回收物
皮鞋|其他垃圾
帆布包|可回收物
背包|可回收物
毛绒玩具|可回收物
旧书桌|可回收物
旧椅子|可回收物
小家电|可回收物
电风扇|可回收物
电吹风|可回收物
电热水壶|可回收物
电饭煲|可回收物
旧手机|可回收物
充电器|可回收物
数据线|可回收物
耳机|可回收物
键盘|可回收物
鼠标|可回收物
废电池|有害垃圾
充电电池|有害垃圾
纽扣电池|有害垃圾
锂电池|有害垃圾
灯管|有害垃圾
荧光灯管|有害垃圾
节能灯|有害垃圾
水银温度计|有害垃圾
体温计|有害垃圾
血压计|有害垃圾
过期药品|有害垃圾
药片|有害垃圾
胶囊|有害垃圾
药膏|有害垃圾
药瓶|有害垃圾
消毒剂|有害垃圾
酒精|有害垃圾
碘酒|有害垃圾
油漆|有害垃圾
油漆桶|有害垃圾
油漆刷|有害垃圾
指甲油|有害垃圾
洗甲水|有害垃圾
染发剂|有害垃圾
杀虫剂|有害垃圾
农药瓶|有害垃圾
除草剂|有害垃圾
废机油|有害垃圾
润滑油|有害垃圾
机油桶|有害垃圾
相片底片|有害垃圾
X光片|有害垃圾
墨盒|有害垃圾
硒鼓|有害垃圾
碳粉盒|有害垃圾
打印机色带|其他垃圾
胶水|其他垃圾
胶带|其他垃圾
双面胶|其他垃圾
橡皮|其他垃圾
铅笔|其他垃圾
圆珠笔|其他垃圾
中性笔|其他垃圾
毛笔|其他垃圾
蜡笔|其他垃圾
油画棒|其他垃圾
尺子|其他垃圾
修正液|有害垃圾
改正带|其他垃圾
便签纸|其他垃圾
复写纸|其他垃圾
餐巾纸|其他垃圾
卫生纸|其他垃圾
厨房用纸|其他垃圾
湿纸巾|其他垃圾
纸尿裤|其他垃圾
卫生巾|其他垃圾
口罩|其他垃圾
一次性手套|其他垃圾
创可贴|其他垃圾
棉签|其他垃圾
牙签|其他垃圾
猫狗粪便|其他垃圾
烟头|其他垃圾
烟盒|其他垃圾
打火机|其他垃圾
火柴|其他垃圾
蚊香|其他垃圾
蚊香灰|其他垃圾
灰尘|其他垃圾
扫地垃圾|其他垃圾
陶瓷碎片|其他垃圾
破碗|其他垃圾
砂纸|其他垃圾
砖块|其他垃圾
碎石|其他垃圾
混凝土块|其他垃圾
旧瓷砖|其他垃圾
油漆残渣|有害垃圾";

    readonly Dictionary<string, string> db = new Dictionary<string, string>();
    TextBox search;
    ListBox searchResult;
    TextBox batch;
    ListBox batchResult;
    Label searchStatus;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "垃圾分类查询";
        Font = Kit.UiFont;
        ClientSize = new Size(1040, 680);
        StartPosition = FormStartPosition.CenterScreen;
        foreach (string line in WasteData.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] p = line.Split('|');
            if (p.Length == 2) db[p[0].Trim()] = p[1].Trim();
        }
        Controls.Add(Kit.Label("单个物品查询", 18, 15, 460, 25));
        search = Kit.TextBox("", 18, 45, 455, false); Controls.Add(search);
        search.TextChanged += delegate { SingleSearch(); };
        searchStatus = Kit.Label("", 18, 80, 455, 24); Controls.Add(searchStatus);
        searchResult = new ListBox(); searchResult.Location = new Point(18, 108); searchResult.Size = new Size(455, 220); searchResult.Font = Kit.UiFont;
        searchResult.DrawMode = DrawMode.OwnerDrawFixed; searchResult.DrawItem += ResultDraw; Controls.Add(searchResult);
        Controls.Add(Kit.Label("批量查询（每行一个，或用逗号、顿号、分号分隔）", 18, 345, 470, 24));
        batch = Kit.TextBox("", 18, 375, 455, true); batch.Height = 175; Controls.Add(batch);
        Controls.Add(Kit.Button("开始批量查询", 18, 562, 150, BatchSearch));
        Controls.Add(Kit.Button("清空", 180, 562, 110, delegate { batch.Clear(); batchResult.Items.Clear(); }));
        Label tip = Kit.Label("内置 " + db.Count + " 种常见生活垃圾。不同城市分类口径可能不同，请以当地规定为准。", 18, 608, 455, 48); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        Controls.Add(Kit.Label("批量查询结果", 510, 15, 500, 25));
        batchResult = new ListBox(); batchResult.Location = new Point(510, 45); batchResult.Size = new Size(505, 580); batchResult.Font = Kit.UiFont;
        batchResult.DrawMode = DrawMode.OwnerDrawFixed; batchResult.DrawItem += ResultDraw; Controls.Add(batchResult);
        Controls.Add(Kit.Label("分类颜色：蓝=可回收　红=有害　绿=厨余　灰=其他", 510, 630, 505, 24));
        SingleSearch();
    }

    void AddResult(ListBox box, string name, string category)
    {
        int i = box.Items.Add(name + "　→　" + category);
        Color c = Color.DimGray;
        if (category == "可回收物") c = Color.FromArgb(30, 110, 180);
        else if (category == "有害垃圾") c = Color.Firebrick;
        else if (category == "厨余垃圾") c = Color.FromArgb(30, 135, 70);
        box.Items[i] = new ColoredItem(name + "　→　" + category, c);
    }

    void ResultDraw(object sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        ColoredItem item = e.Index >= 0 ? ((ListBox)sender).Items[e.Index] as ColoredItem : null;
        Brush brush = new SolidBrush(item == null ? SystemColors.WindowText : item.Color);
        string text = item == null ? ((ListBox)sender).Items[e.Index].ToString() : item.Text;
        e.Graphics.DrawString(text, Kit.UiFont, brush, e.Bounds.X, e.Bounds.Y + 2);
        brush.Dispose();
    }

    void SingleSearch()
    {
        searchResult.Items.Clear();
        string q = search.Text.Trim();
        if (q.Length == 0) { searchStatus.Text = "输入物品名称，例如：电池、纸箱、苹果核"; return; }
        int count = 0;
        foreach (KeyValuePair<string, string> kv in db)
        {
            if (!kv.Key.Contains(q)) continue;
            AddResult(searchResult, kv.Key, kv.Value); count++;
            if (count >= 300) break;
        }
        if (count == 0) AddResult(searchResult, q, "未收录（建议按当地标准确认）");
        searchStatus.Text = "找到 " + count + " 条匹配结果";
    }

    void BatchSearch(object sender, EventArgs e)
    {
        batchResult.Items.Clear();
        if (batch.Text.Trim().Length == 0) { Kit.Info("请输入需要查询的物品。"); return; }
        string normalized = batch.Text.Replace("，", ",").Replace("、", ",").Replace("；", ",").Replace(";", ",").Replace("。", ",");
        string[] names = normalized.Split(new char[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        int found = 0, missing = 0;
        foreach (string raw in names)
        {
            string n = raw.Trim(); if (n.Length == 0) continue;
            string c;
            if (db.TryGetValue(n, out c)) found++; else { c = "未收录（建议按当地标准确认）"; missing++; }
            AddResult(batchResult, n, c);
        }
        batchResult.Items.Add(new ColoredItem("—— 统计：识别 " + found + " 项，未收录 " + missing + " 项 ——", Color.DimGray));
    }

    sealed class ColoredItem
    {
        public string Text; public Color Color;
        public ColoredItem(string text, Color color) { Text = text; Color = color; }
        public override string ToString() { return Text; }
    }
}
