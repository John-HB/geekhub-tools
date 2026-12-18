using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AreaCodes
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }
        private static void ShowError(Exception ex)
        {
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "电话区号查询", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class Entry
    {
        public  string Kind { get; set; }
        public  string Province { get; set; }
        public  string Name { get; set; }
        public  string Code { get; set; }
        public  string Note { get; set; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly ComboBox scope = new ComboBox();
        private readonly TextBox search = new TextBox();
        private readonly DataGridView table = new DataGridView();
        private readonly Label count = new Label();
        private readonly Label error = new Label();
        private readonly List<Entry> all = Parse();

        private const string China = @"北京|北京市|010|直辖市
天津|天津市|022|直辖市
上海|上海市|021|直辖市
重庆|重庆市|023|直辖市
河北|石家庄|0311|省会
河北|唐山|0315|
河北|秦皇岛|0335|
河北|邯郸|0310|
河北|邢台|0319|
河北|保定|0312|
河北|张家口|0313|
河北|承德|0314|
河北|沧州|0317|
河北|廊坊|0316|
河北|衡水|0318|
山西|太原|0351|省会
山西|大同|0352|
山西|阳泉|0353|
山西|长治|0355|
山西|晋城|0356|
山西|朔州|0349|
山西|晋中|0354|
山西|运城|0359|
山西|忻州|0350|
山西|临汾|0357|
山西|吕梁|0358|
内蒙古|呼和浩特|0471|省会
内蒙古|包头|0472|
内蒙古|乌海|0473|
内蒙古|赤峰|0476|
内蒙古|通辽|0475|
内蒙古|鄂尔多斯|0477|
内蒙古|呼伦贝尔|0470|
内蒙古|巴彦淖尔|0478|
内蒙古|乌兰察布|0474|
辽宁|沈阳|024|省会
辽宁|大连|0411|
辽宁|鞍山|0412|
辽宁|抚顺|0413|
辽宁|本溪|0414|
辽宁|丹东|0415|
辽宁|锦州|0416|
辽宁|营口|0417|
辽宁|阜新|0418|
辽宁|辽阳|0419|
辽宁|盘锦|0427|
辽宁|铁岭|0410|
辽宁|朝阳|0421|
辽宁|葫芦岛|0429|
吉林|长春|0431|省会
吉林|吉林市|0432|
吉林|四平|0434|
吉林|辽源|0437|
吉林|通化|0435|
吉林|白山|0439|
吉林|松原|0438|
吉林|白城|0436|
吉林|延边|0433|
黑龙江|哈尔滨|0451|省会
黑龙江|齐齐哈尔|0452|
黑龙江|鸡西|0467|
黑龙江|鹤岗|0468|
黑龙江|双鸭山|0469|
黑龙江|大庆|0459|
黑龙江|伊春|0458|
黑龙江|佳木斯|0454|
黑龙江|七台河|0464|
黑龙江|牡丹江|0453|
黑龙江|黑河|0456|
黑龙江|绥化|0455|
黑龙江|大兴安岭|0457|
江苏|南京|025|省会
江苏|无锡|0510|
江苏|徐州|0516|
江苏|常州|0519|
江苏|苏州|0512|
江苏|南通|0513|
江苏|连云港|0518|
江苏|淮安|0517|
江苏|盐城|0515|
江苏|扬州|0514|
江苏|镇江|0511|
江苏|泰州|0523|
江苏|宿迁|0527|
浙江|杭州|0571|省会
浙江|宁波|0574|
浙江|温州|0577|
浙江|嘉兴|0573|
浙江|湖州|0572|
浙江|绍兴|0575|
浙江|金华|0579|
浙江|衢州|0570|
浙江|舟山|0580|
浙江|台州|0576|
浙江|丽水|0578|
安徽|合肥|0551|省会
安徽|芜湖|0553|
安徽|蚌埠|0552|
安徽|淮南|0554|
安徽|马鞍山|0555|
安徽|淮北|0561|
安徽|铜陵|0562|
安徽|安庆|0556|
安徽|黄山|0559|
安徽|滁州|0550|
安徽|阜阳|0558|
安徽|宿州|0557|
安徽|六安|0564|
安徽|亳州|0558|
安徽|池州|0566|
安徽|宣城|0563|
福建|福州|0591|省会
福建|厦门|0592|
福建|莆田|0594|
福建|三明|0598|
福建|泉州|0595|
福建|漳州|0596|
福建|南平|0599|
福建|龙岩|0597|
福建|宁德|0593|
江西|南昌|0791|省会
江西|景德镇|0798|
江西|萍乡|0799|
江西|九江|0792|
江西|新余|0790|
江西|鹰潭|0701|
江西|赣州|0797|
江西|吉安|0796|
江西|宜春|0795|
江西|抚州|0794|
江西|上饶|0793|
山东|济南|0531|省会
山东|青岛|0532|
山东|淄博|0533|
山东|枣庄|0632|
山东|东营|0546|
山东|烟台|0535|
山东|潍坊|0536|
山东|济宁|0537|
山东|泰安|0538|
山东|威海|0631|
山东|日照|0633|
山东|临沂|0539|
山东|德州|0534|
山东|聊城|0635|
山东|滨州|0543|
山东|菏泽|0530|
河南|郑州|0371|省会
河南|开封|0378|
河南|洛阳|0379|
河南|平顶山|0375|
河南|安阳|0372|
河南|鹤壁|0392|
河南|新乡|0373|
河南|焦作|0391|
河南|濮阳|0393|
河南|许昌|0374|
河南|漯河|0395|
河南|三门峡|0398|
河南|南阳|0377|
河南|商丘|0370|
河南|信阳|0376|
河南|周口|0394|
河南|驻马店|0396|
湖北|武汉|027|省会
湖北|黄石|0714|
湖北|十堰|0719|
湖北|宜昌|0717|
湖北|襄阳|0710|
湖北|鄂州|0711|
湖北|荆门|0724|
湖北|孝感|0712|
湖北|荆州|0716|
湖北|黄冈|0713|
湖北|咸宁|0715|
湖北|随州|0722|
湖北|恩施|0718|
湖南|长沙|0731|省会
湖南|株洲|0733|
湖南|湘潭|0732|
湖南|衡阳|0734|
湖南|邵阳|0739|
湖南|岳阳|0730|
湖南|常德|0736|
湖南|张家界|0744|
湖南|益阳|0737|
湖南|郴州|0735|
湖南|永州|0746|
湖南|怀化|0745|
湖南|娄底|0738|
湖南|湘西|0743|
广东|广州|020|省会
广东|韶关|0751|
广东|深圳|0755|
广东|珠海|0756|
广东|汕头|0754|
广东|佛山|0757|
广东|江门|0750|
广东|湛江|0759|
广东|茂名|0668|
广东|肇庆|0758|
广东|惠州|0752|
广东|梅州|0753|
广东|汕尾|0660|
广东|河源|0762|
广东|阳江|0662|
广东|清远|0763|
广东|东莞|0769|
广东|中山|0760|
广东|潮州|0768|
广东|揭阳|0663|
广东|云浮|0766|
广西|南宁|0771|省会
广西|柳州|0772|
广西|桂林|0773|
广西|梧州|0774|
广西|北海|0779|
广西|防城港|0770|
广西|钦州|0777|
广西|贵港|0775|
广西|玉林|0775|
广西|百色|0776|
广西|贺州|0774|
广西|河池|0778|
广西|来宾|0772|
广西|崇左|0771|
海南|海口|0898|省会
海南|三亚|0899|
海南|儋州|0898|
海南|琼海|0898|
四川|成都|028|省会
四川|自贡|0813|
四川|攀枝花|0812|
四川|泸州|0830|
四川|德阳|0838|
四川|绵阳|0816|
四川|广元|0839|
四川|遂宁|0825|
四川|内江|0832|
四川|乐山|0833|
四川|南充|0817|
四川|眉山|028|
四川|宜宾|0831|
四川|广安|0826|
四川|达州|0818|
四川|雅安|0835|
四川|巴中|0827|
四川|资阳|028|
四川|阿坝|0837|
四川|甘孜|0836|
四川|凉山|0834|
贵州|贵阳|0851|省会
贵州|六盘水|0858|
贵州|遵义|0852|
贵州|安顺|0853|
贵州|毕节|0857|
贵州|铜仁|0856|
贵州|黔东南|0855|
贵州|黔南|0854|
贵州|黔西南|0859|
云南|昆明|0871|省会
云南|曲靖|0874|
云南|玉溪|0877|
云南|保山|0875|
云南|昭通|0870|
云南|丽江|0888|
云南|普洱|0879|
云南|临沧|0883|
云南|大理|0872|
云南|西双版纳|0691|
云南|德宏|0692|
西藏|拉萨|0891|省会
西藏|日喀则|0892|
西藏|昌都|0895|
西藏|林芝|0894|
西藏|山南|0893|
西藏|那曲|0896|
陕西|西安|029|省会
陕西|铜川|0919|
陕西|宝鸡|0917|
陕西|咸阳|029|
陕西|渭南|0913|
陕西|延安|0911|
陕西|汉中|0916|
陕西|榆林|0912|
陕西|安康|0915|
陕西|商洛|0914|
甘肃|兰州|0931|省会
甘肃|嘉峪关|0937|
甘肃|金昌|0935|
甘肃|白银|0943|
甘肃|天水|0938|
甘肃|武威|0935|
甘肃|张掖|0936|
甘肃|平凉|0933|
甘肃|酒泉|0937|
甘肃|庆阳|0934|
甘肃|定西|0932|
甘肃|陇南|0939|
甘肃|临夏|0930|
甘肃|甘南|0941|
青海|西宁|0971|省会
青海|海东|0972|
青海|格尔木|0979|
青海|玉树|0976|
青海|果洛|0975|
宁夏|银川|0951|省会
宁夏|石嘴山|0952|
宁夏|吴忠|0953|
宁夏|固原|0954|
宁夏|中卫|0955|
新疆|乌鲁木齐|0991|省会
新疆|克拉玛依|0990|
新疆|吐鲁番|0995|
新疆|哈密|0902|
新疆|昌吉|0994|
新疆|博尔塔拉|0909|
新疆|库尔勒|0996|
新疆|阿克苏|0997|
新疆|喀什|0998|
新疆|和田|0903|
新疆|伊犁|0999|
新疆|塔城|0901|
新疆|阿勒泰|0906|
香港|香港|00852|境外号码，拨号时通常省略前导0
澳门|澳门|00853|境外号码
台湾|台北|00886|境外号码，手机通常不以区号拨号";

        private const string World = @"中国大陆|86|北京 010、上海 021、广州 020|国际接入码 00
中国香港|852|香港|00852
中国澳门|853|澳门|00853
中国台湾|886|台北 02|手机拨号通常不需要城市区号
美国|1|纽约 212、洛杉矶 213、芝加哥 312|全国统一国家码
加拿大|1|多伦多 416、温哥华 604|与北美编号计划共享
英国|44|伦敦 20、曼彻斯特 161|国内拨号通常以 0 开头
法国|33|巴黎 01、里昂 04|国际拨号去掉国内前导0
德国|49|柏林 30、慕尼黑 089|国际拨号去掉国内前导0
意大利|39|罗马 06、米兰 02|城市区号保留前导0
西班牙|34|马德里 91、巴塞罗那 93|
葡萄牙|351|里斯本 21、波尔图 22|
荷兰|31|阿姆斯特丹 20、鹿特丹 10|
比利时|32|布鲁塞尔 02、安特卫普 03|
瑞士|41|苏黎世 44、日内瓦 22|
奥地利|43|维也纳 01、萨尔茨堡 0662|
瑞典|46|斯德哥尔摩 08、哥德堡 031|
挪威|47|奥斯陆 22、卑尔根 55|
丹麦|45|哥本哈根 33、奥胡斯 86|
芬兰|358|赫尔辛基 09、坦佩雷 03|
波兰|48|华沙 22、克拉科夫 12|
捷克|420|布拉格 02、布尔诺 05|
匈牙利|36|布达佩斯 01、德布勒森 52|
希腊|30|雅典 21、塞萨洛尼基 2310|
俄罗斯|7|莫斯科 495、圣彼得堡 812|与哈萨克斯坦共享+7
乌克兰|380|基辅 44、利沃夫 32|
土耳其|90|伊斯坦布尔 212、安卡拉 312|欧洲/亚洲两侧区号不同
爱尔兰|353|都柏林 01、科克 021|
苏格兰|44|爱丁堡 131、格拉斯哥 141|英国组成部分
阿联酋|971|迪拜 04、阿布扎比 02|
沙特阿拉伯|966|利雅得 011、吉达 012|
卡塔尔|974|多哈 04|
科威特|965|科威特城 22|
以色列|972|特拉维夫 03、耶路撒冷 02|
伊朗|98|德黑兰 021、设拉子 071|
印度|91|德里 011、孟买 022、班加罗尔 080|
巴基斯坦|92|卡拉奇 021、拉合尔 042|
孟加拉国|880|达卡 02|
斯里兰卡|94|科伦坡 011|
尼泊尔|977|加德满都 01|
新加坡|65|新加坡|无城市区号
马来西亚|60|吉隆坡 03、槟城 04|
印度尼西亚|62|雅加达 021、泗水 031|
泰国|66|曼谷 02、清迈 053|
越南|84|河内 024、胡志明市 028|
菲律宾|63|马尼拉 02、宿务 032|
柬埔寨|855|金边 023、暹粒 063|
老挝|856|万象 021、琅勃拉邦 071|
缅甸|95|仰光 01、曼德勒 02|
澳大利亚|61|悉尼 02、墨尔本 03|国内手机拨号以0开头
新西兰|64|奥克兰 09、惠灵顿 04|国内手机拨号以0开头
日本|81|东京 03、大阪 06、京都 075|国际拨号去掉国内前导0
韩国|82|首尔 02、釜山 051|国际拨号去掉国内前导0
埃及|20|开罗 02、亚历山大 03|
南非|27|约翰内斯堡 011、开普敦 021|
肯尼亚|254|内罗毕 20、蒙巴萨 41|
尼日利亚|234|拉各斯 01、阿布贾 09|
加纳|233|阿克拉 030|
摩洛哥|212|拉巴特 037、卡萨布兰卡 052|
墨西哥|52|墨西哥城 55、瓜达拉哈拉 33|
巴西|55|圣保罗 011、里约 021|部分城市使用区号
阿根廷|54|布宜诺斯艾利斯 011|手机国际拨号通常加9
智利|56|圣地亚哥 02|
秘鲁|51|利马 01|
哥伦比亚|57|波哥大 601|2022年后固定电话区号调整
委内瑞拉|58|加拉加斯 212|
古巴|53|哈瓦那 07|";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "电话区号查询"; ClientSize = new Size(960, 650);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(780, 520);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "电话区号查询", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "离线查询中国主要城市区号和国际主要国家拨号代码。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            scope.DropDownStyle = ComboBoxStyle.DropDownList; scope.Location = new Point(25, 88); scope.Width = 120; scope.Items.AddRange(new object[] { "全部", "中国城市", "国际国家" }); scope.SelectedIndex = 0; Controls.Add(scope);
            search.Location = new Point(165, 88); search.Width = 420; search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; Controls.Add(search);
            var copy = MakeButton("复制选中", 700, 85, 115, 34); copy.Click += CopySelected;
            var copyAll = MakeButton("复制全部结果", 830, 85, 120, 34); copyAll.Click += CopyAll;
            scope.SelectedIndexChanged += (s, e) => Filter(); search.TextChanged += (s, e) => Filter();

            table.Location = new Point(25, 140); table.Size = new Size(925, 440); table.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            table.AutoGenerateColumns = false; table.ReadOnly = true; table.AllowUserToAddRows = false; table.Font = uiFont;
            table.SelectionMode = DataGridViewSelectionMode.FullRowSelect; table.RowHeadersVisible = false;
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "类型", DataPropertyName = "Kind", Width = 100 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "省份/国家", DataPropertyName = "Province", Width = 140 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "城市/主要区域", DataPropertyName = "Name", Width = 230 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "区号/国家码", DataPropertyName = "Code", Width = 145 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "主要区号/说明", DataPropertyName = "Note", Width = 290 });
            LayoutSafety.FillLastColumn(table);
            Controls.Add(table);
            count.Dock = DockStyle.Bottom; count.Height = 28; count.Padding = new Padding(25, 4, 0, 0); Controls.Add(count);
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(27, 604); Controls.Add(error);
            Filter();
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private static List<Entry> Parse()
        {
            var list = new List<Entry>();
            foreach (var line in China.Split('\n'))
            {
                var p = line.Trim().Split('|'); if (p.Length < 3) continue;
                list.Add(new Entry { Kind = "中国城市", Province = p[0], Name = p[1], Code = p[2], Note = p.Length > 3 ? p[3] : "" });
            }
            foreach (var line in World.Split('\n'))
            {
                var p = line.Trim().Split('|'); if (p.Length < 3) continue;
                list.Add(new Entry { Kind = "国际国家", Province = p[0], Name = p[2], Code = "+" + p[1], Note = p.Length > 3 ? p[3] : "国家码 +" + p[1] });
            }
            return list;
        }

        private void Filter()
        {
            string key = search.Text.Trim(); string s = scope.SelectedItem.ToString();
            var rows = all.Where(e => (s == "全部" || e.Kind == s) && (key.Length == 0 || e.Province.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 || e.Name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 || e.Code.Contains(key) || e.Note.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            table.DataSource = rows; count.Text = string.Format("共 {0} 条（中国城市 {1}，国际国家/地区 {2}）", rows.Count, rows.Count(x => x.Kind == "中国城市"), rows.Count(x => x.Kind == "国际国家"));
        }

        private void CopyRows(IEnumerable<Entry> rows, string action)
        {
            var list = rows.ToList();
            if (list.Count == 0) { error.Text = "没有可复制的区号记录。"; return; }
            string text = string.Join("\r\n", list.Select(e => e.Kind + " | " + e.Province + " | " + e.Name + " | " + e.Code + " | " + e.Note));
            try { Clipboard.SetText(text); error.ForeColor = Color.DarkGreen; error.Text = "已" + action + list.Count + " 条记录。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

        private void CopySelected(object sender, EventArgs e)
        {
            var rows = table.SelectedRows.Cast<DataGridViewRow>().Select(r => r.DataBoundItem as Entry).Where(x => x != null);
            CopyRows(rows, "复制");
        }

        private void CopyAll(object sender, EventArgs e)
        {
            var rows = table.DataSource as List<Entry>; CopyRows(rows ?? new List<Entry>(), "复制全部");
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
