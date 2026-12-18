using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace WorldHolidays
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
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "世界节日查询", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class Holiday
    {
        public  string Name { get; set; }
        public int Month;
        public int Day;
        public  string Region { get; set; }
        public  string Description { get; set; }
        public string Date { get { return Month.ToString("00") + "-" + Day.ToString("00"); } }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly ComboBox month = new ComboBox();
        private readonly ComboBox region = new ComboBox();
        private readonly TextBox search = new TextBox();
        private readonly DataGridView table = new DataGridView();
        private readonly Label count = new Label();
        private readonly Label error = new Label();
        private readonly List<Holiday> holidays = Parse();

        private const string Data = @"元旦|1|1|国际|公历新年，许多国家以此作为新年第一天。
世界湿地日|2|2|国际|关注湿地生态与生物多样性保护。
世界癌症日|2|4|国际|提升癌症防治意识，倡导科学健康生活。
国际母语日|2|21|国际|促进语言文化多样性与母语教育。
世界社会公正日|2|20|国际|关注社会公平、消除贫困与歧视。
国际妇女节|3|8|国际|纪念妇女在经济、政治和社会等领域的贡献。
世界肾脏日|3|第二个星期四|国际|提升慢性肾脏病防治意识。
世界睡眠日|3|21|国际|关注睡眠健康与睡眠障碍。
世界森林日|3|21|国际|关注森林保护与可持续发展。
世界水日|3|22|国际|倡导珍惜与合理利用淡水资源。
世界气象日|3|23|国际|纪念世界气象组织成立，关注天气气候。
世界结核病防治日|3|24|国际|提高结核病防治与早期发现意识。
世界戏剧日|3|27|国际|庆祝戏剧艺术与文化表达。
国际诺鲁孜节|3|21|国际|庆祝春分与新年，体现多元文化。
世界自闭症关注日|4|2|国际|增进对孤独症谱系群体的理解与接纳。
国际地雷行动日|4|4|国际|关注地雷危害与清除行动。
世界卫生日|4|7|国际|纪念世卫组织成立，关注全球公共卫生。
非洲日|4|25|非洲|庆祝非洲团结与发展。
世界地球日|4|22|国际|倡导环境保护与可持续发展。
世界读书日|4|23|国际|鼓励阅读与保护知识产权。
世界实验动物日|4|24|国际|关注实验动物福利与科研伦理。
世界免疫周|4|最后一周|国际|推广疫苗接种与疾病预防。
国际劳动节|5|1|国际|纪念劳动者权益与工人运动。
世界哮喘日|5|第一个星期二|国际|提升哮喘防治意识。
世界红十字日|5|8|国际|纪念红十字运动创始人亨利·杜南。
国际护士节|5|12|国际|纪念现代护理学奠基人南丁格尔。
国际家庭日|5|15|国际|关注家庭福祉与社会支持。
世界电信日|5|17|国际|纪念国际电信联盟成立。
国际博物馆日|5|18|国际|促进博物馆社会教育与文化交流。
世界生物多样性日|5|22|国际|关注生物多样性保护。
世界无烟日|5|31|国际|倡导无烟环境与烟草危害防治。
世界环境日|6|5|国际|联合国推动环境保护行动的重要节日。
世界海洋日|6|8|国际|关注海洋生态与可持续利用。
世界无偿献血日|6|14|国际|感谢献血者并倡导自愿无偿献血。
世界防治荒漠化日|6|17|国际|关注土地退化与荒漠化治理。
世界难民日|6|20|国际|关注难民处境与国际人道援助。
国际奥林匹克日|6|23|国际|纪念现代奥林匹克运动诞生。
联合国宪章日|6|26|国际|纪念《联合国宪章》签署。
国际热带日|6|29|国际|关注热带地区可持续发展。
国际合作社日|7|第一个星期六|国际|肯定合作社对社会经济发展的贡献。
世界人口日|7|11|国际|关注人口与发展议题。
世界青年技能日|7|15|国际|促进青年职业技能发展。
纳尔逊·曼德拉国际日|7|18|国际|纪念曼德拉并倡导和平与自由。
世界肝炎日|7|28|国际|提升病毒性肝炎防治意识。
国际友谊日|7|30|国际|促进人与人、民族与国家之间的友谊。
世界母乳喂养周|8|第一周|国际|倡导母乳喂养与母婴健康。
国际青年日|8|12|国际|关注青年参与和社会发展。
世界摄影日|8|19|国际|纪念摄影术诞生，分享影像文化。
国际人道主义日|8|19|国际|向人道主义工作者致敬。
世界蚊子日|8|20|国际|提升蚊媒疾病防治意识。
国际肖邦日|9|?不固定|国际?欧洲|纪念肖邦诞辰，日期并非固定。
世界清洁日|9|第三个星期六|国际|动员公众清洁环境与社区。
国际和平日|9|21|国际|倡导停火、和平与非暴力。
世界旅游日|9|27|国际|促进负责任和可持续旅游。
世界心脏日|9|29|国际|提升心血管疾病防治意识。
国际老年人日|10|1|国际|关注老年人权益与老龄化社会。
世界动物日|10|4|国际|倡导动物福利与人与动物和谐共处。
世界教师日|10|5|国际|表彰教师对教育发展的贡献。
世界视力日|10|第二个星期四|国际|关注眼健康与视力障碍。
世界精神卫生日|10|10|国际|提升心理健康意识，减少歧视。
国际减灾日|10|13|国际|增强灾害风险防范与韧性。
世界标准日|10|14|国际|纪念国际标准化组织成立。
世界粮食日|10|16|国际|关注粮食安全与消除饥饿。
国际消除贫困日|10|17|国际|推动全球减贫与社会公平。
联合国日|10|24|国际|纪念《联合国宪章》生效。
世界城市日|10|31|国际|关注可持续城市化与城市治理。
万圣节|10|31|美洲|欧美传统节日，儿童常装扮参加活动。
世界糖尿病日|11|14|国际|提升糖尿病防治与健康管理意识。
世界宽容日|11|16|国际|倡导尊重、理解与包容。
世界儿童日|11|20|国际|关注儿童权利、福祉与参与。
世界道路交通事故受害者纪念日|11|第三个星期日|国际|纪念交通事故受害者并推动道路安全。
感恩节|11|第四个星期四|美洲|美国、加拿大等地感谢收获与团聚的传统节日。
国际消除家庭暴力日|11|25|国际|呼吁消除针对妇女等群体的家庭暴力。
世界艾滋病日|12|1|国际|提高艾滋病防治意识，减少歧视。
国际残疾人日|12|3|国际|促进残障人士权益与社会包容。
国际民航日|12|7|国际|纪念国际民航组织成立。
国际人权日|12|10|国际|纪念《世界人权宣言》通过。
国际山岳日|12|11|国际|关注山地生态与山区可持续发展。
国际移徙者日|12|18|国际|关注移民权利与安全有序迁徙。
圣诞节|12|25|欧洲|纪念耶稣诞生，也是许多国家的重要文化节日。
节礼日|12|26|欧洲|圣诞节次日，英国等地传统节日。
新年夜|12|31|国际|公历一年最后一天，迎接新年。
春节|1|农历正月初一|中国|中国及华人地区最重要的传统节日之一。
元宵节|2|农历正月十五|中国|赏灯、猜灯谜、吃元宵或汤圆。
龙抬头|3|农历二月初二|中国|传统节日，部分地区有理发祈福习俗。
清明节|4|公历4月4日至6日|中国|祭扫先人、踏青与缅怀逝者。
端午节|6|农历五月初五|中国|赛龙舟、吃粽子，纪念屈原。
七夕节|8|农历七月初七|中国|源于牛郎织女传说，今常称中国情人节。
中元节|8|农历七月十五|中国|部分地区祭祖与追思先人的传统节日。
中秋节|9|农历八月十五|中国|赏月、吃月饼，象征团圆。
重阳节|10|农历九月初九|中国|登高、敬老，现也作为老年节。
腊八节|1|农历十二月初八|中国|喝腊八粥，准备迎接春节。
小年|1|农历腊月廿三/廿四|中国|祭灶、扫尘，开始春节准备。
元旦假期|1|1|中国|中国法定节假日，通常放假一天。
植树节|3|12|中国|倡导植树造林与绿化环境。
中国青年节|5|4|中国|纪念五四运动，弘扬青年精神。
国际儿童节|6|1|中国|儿童节日，各地常开展庆祝活动。
中国共产党建党纪念日|7|1|中国|纪念中国共产党成立。
中国教师节|9|10|中国|表彰教师，倡导尊师重教。
国庆节|10|1|中国|纪念中华人民共和国成立。
中国人民抗日战争胜利纪念日|9|3|中国|纪念抗日战争胜利，铭记历史。
南京大屠杀死难者国家公祭日|12|13|中国|悼念南京大屠杀死难者，珍爱和平。
烈士纪念日|9|30|中国|缅怀烈士，弘扬烈士精神。
全国爱眼日|6|6|中国|提高公众爱眼护眼意识。
全国爱牙日|9|20|中国|普及口腔健康知识。
全国消防日|11|9|中国|提升消防安全意识与自救能力。
全国法制宣传日|12|4|中国|开展宪法与法治宣传教育。
香港特别行政区成立纪念日|7|1|中国|纪念香港特别行政区成立。
澳门特别行政区成立纪念日|12|20|中国|纪念澳门特别行政区成立。
日本成人日|1|第二个星期一|日本|庆祝年满成年，鼓励青年承担社会责任。
日本建国纪念日|2|11|日本|纪念日本建国，表达爱国情感。
日本樱花祭|3|春分前后|日本|赏樱活动，日期随开花情况变化。
日本昭和日|4|29|日本|昭和天皇生日，现为日本法定节假日。
日本儿童节|5|5|日本|祝愿儿童健康成长。
日本海之日|7|第三个星期一|日本|感谢海洋恩惠并祝愿海洋国家日本。
日本敬老日|9|第三个星期一|日本|尊敬老人，祝福长寿。
日本文化日|11|3|日本|热爱自由与和平，促进文化发展。
韩国新年|1|农历正月初一|韩国|韩国重要传统节日，祭祖与家庭团聚。
韩国三一节|3|1|韩国|纪念1919年独立运动。
韩国儿童节|5|5|韩国|为儿童设立，家长常陪伴出游。
韩国光复节|8|15|韩国|纪念1945年朝鲜半岛解放。
韩国韩文日|10|9|韩国|纪念世宗大王创制韩文。
印度共和日|1|26|印度|纪念印度宪法生效与共和国成立。
印度独立日|8|15|印度|纪念1947年摆脱英国殖民统治。
印度排灯节|10|农历差异|印度|光明节，迎接光明、繁荣与吉祥。
泰国宋干节|4|13至15日|泰国|泰历新年，以泼水庆祝。
泰国国王日|12|5|泰国|纪念已故普密蓬国王诞辰。
越南雄王节|4|农历三月初十|越南|祭拜雄王，缅怀民族始祖。
新加坡国庆日|8|9|新加坡|纪念1965年新加坡独立。
马来西亚独立日|8|31|马来西亚|纪念1957年马来亚联合邦独立。
印度尼西亚独立日|8|17|印度尼西亚|纪念1945年宣布独立。
菲律宾独立日|6|12|菲律宾|纪念1898年宣布脱离西班牙统治。
美国独立日|7|4|美国|纪念《独立宣言》通过。
美国阵亡将士纪念日|5|最后一个星期一|美国|悼念战争中牺牲的军人。
美国劳动节|9|第一个星期一|美国|向劳动者致敬，标志夏季结束。
美国马丁·路德·金纪念日|1|第三个星期一|美国|纪念民权运动领袖马丁·路德·金。
美国总统日|2|第三个星期一|美国|纪念华盛顿等历任总统。
加拿大国庆日|7|1|加拿大|纪念1867年加拿大联邦成立。
加拿大感恩节|10|第二个星期一|加拿大|感谢丰收与生活恩惠。
墨西哥独立日|9|16|墨西哥|纪念1810年独立运动开始。
墨西哥亡灵节|11|1至2日|墨西哥|纪念逝者，融合原住民与天主教传统。
巴西狂欢节|2|复活节前47天|巴西|盛大街头音乐与舞蹈庆祝活动。
巴西独立日|9|7|巴西|纪念1822年宣布脱离葡萄牙独立。
阿根廷独立日|7|9|阿根廷|纪念1816年独立。
智利国庆日|9|18|智利|纪念1810年独立运动开始。
圣帕特里克节|3|17|爱尔兰|爱尔兰文化节日，绿色与三叶草是标志。
英国女王官方生日|6|第二个星期六|英国|君主官方生日庆典（日期以当年安排为准）。
法国国庆日|7|14|法国|纪念1789年攻占巴士底狱。
法国劳动节|5|1|法国|五一劳动节，传统上互赠铃兰。
德国统一日|10|3|德国|纪念1990年两德统一。
意大利解放日|4|25|意大利|纪念1945年解放与反法西斯胜利。
西班牙国庆日|10|12|西班牙|纪念1492年抵达美洲及国家文化。
荷兰国王节|4|27|荷兰|橙色主题庆祝国王生日。
瑞士国庆日|8|1|瑞士|纪念1291年联邦雏形建立。
瑞典仲夏节|6|夏至周末|瑞典|庆祝夏至，花环与民族舞蹈是特色。
俄罗斯胜利日|5|9|俄罗斯|纪念苏联卫国战争胜利。
俄罗斯国庆日|6|12|俄罗斯|纪念俄罗斯联邦国家主权宣言。
希腊独立日|3|25|希腊|纪念1821年独立战争开始。
波兰独立日|11|11|波兰|纪念1918年恢复独立。
土耳其共和国日|10|29|土耳其|纪念1923年共和国成立。
埃及七月革命日|7|23|埃及|纪念1952年七月革命。
南非自由日|4|27|南非|纪念1994年首次民主选举。
非洲日|5|25|非洲|纪念1963年非洲统一组织成立。
加纳独立日|3|6|非洲|纪念1957年独立。
尼日利亚独立日|10|1|非洲|纪念1960年独立。
肯尼亚独立日|12|12|非洲|纪念1963年独立。
澳大利亚日|1|26|澳大利亚|纪念1788年第一舰队抵达悉尼港。
澳新军团日|4|25|澳大利亚|纪念一战加里波利战役阵亡将士。
新西兰怀唐伊日|2|6|新西兰|纪念1840年《怀唐伊条约》签署。";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "世界节日查询"; ClientSize = new Size(940, 660);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(760, 540);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "世界节日查询", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "内置 100+ 世界、国际及国家地区节日；农历和浮动节日显示文字日期。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            month.DropDownStyle = ComboBoxStyle.DropDownList; month.Location = new Point(25, 90); month.Width = 100;
            month.Items.Add("全部月份"); for (int i = 1; i <= 12; i++) month.Items.Add(i + " 月"); month.SelectedIndex = 0; Controls.Add(month);
            region.DropDownStyle = ComboBoxStyle.DropDownList; region.Location = new Point(140, 90); region.Width = 140;
            region.Items.AddRange(new object[] { "全部地区", "国际", "中国", "日本", "韩国", "印度", "泰国", "越南", "新加坡", "马来西亚", "印度尼西亚", "菲律宾", "美国", "加拿大", "墨西哥", "巴西", "阿根廷", "智利", "爱尔兰", "英国", "法国", "德国", "意大利", "西班牙", "荷兰", "瑞士", "瑞典", "俄罗斯", "希腊", "波兰", "土耳其", "埃及", "非洲", "南非", "澳大利亚" }); region.SelectedIndex = 0; Controls.Add(region);
            search.Location = new Point(300, 90); search.Width = 330; search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; Controls.Add(search);
            var query = MakeButton("查询", 650, 87, 100, 34); query.Click += (s, e) => Filter();
            var copy = MakeButton("复制结果", 765, 87, 110, 34); copy.Click += CopyResults;
            month.SelectedIndexChanged += (s, e) => Filter(); region.SelectedIndexChanged += (s, e) => Filter(); search.TextChanged += (s, e) => Filter();

            table.Location = new Point(25, 140); table.Size = new Size(890, 440); table.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            table.AutoGenerateColumns = false; table.ReadOnly = true; table.AllowUserToAddRows = false; table.Font = uiFont;
            table.SelectionMode = DataGridViewSelectionMode.FullRowSelect; table.RowHeadersVisible = false;
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "节日名称", DataPropertyName = "Name", Width = 230 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "日期", DataPropertyName = "Date", Width = 155 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "国家/地区", DataPropertyName = "Region", Width = 145 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "简介", DataPropertyName = "Description", Width = 350 });
            LayoutSafety.FillLastColumn(table);
            Controls.Add(table); table.DataSource = holidays;
            count.Dock = DockStyle.Bottom; count.Height = 28; count.Padding = new Padding(25, 4, 0, 0); Controls.Add(count);
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(27, 604); Controls.Add(error);
            Filter();
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private static List<Holiday> Parse()
        {
            var list = new List<Holiday>();
            foreach (var line in Data.Split(new[] { "\\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = line.Trim().Split('|'); if (p.Length < 5) continue;
                int m; if (!int.TryParse(p[1], out m)) continue;
                list.Add(new Holiday { Name = p[0], Month = m, Day = int.TryParse(p[2], out int d) ? d : 1, Region = p[3], Description = p[4] });
            }
            return list;
        }

        private void Filter()
        {
            int selectedMonth = month.SelectedIndex;
            string r = region.SelectedItem == null ? "全部地区" : region.SelectedItem.ToString();
            string keyword = search.Text.Trim();
            var result = holidays.Where(h => (selectedMonth <= 0 || h.Month == selectedMonth) &&
                (r == "全部地区" || h.Region.Split('?', '/').Contains(r)) &&
                (keyword.Length == 0 || h.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 || h.Description.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)).OrderBy(h => h.Month).ThenBy(h => h.Day).ToList();
            table.DataSource = result; count.Text = string.Format("共找到 {0} 个节日（内置 {1} 条）", result.Count, holidays.Count);
        }

        private void CopyResults(object sender, EventArgs e)
        {
            var rows = table.DataSource as List<Holiday>;
            if (rows == null || rows.Count == 0) { error.Text = "当前没有可复制的查询结果。"; return; }
            var text = string.Join("\r\n", rows.Select(h => h.Name + " | " + h.Date + " | " + h.Region + " | " + h.Description));
            try { Clipboard.SetText(text); error.ForeColor = Color.DarkGreen; error.Text = "已复制 " + rows.Count + " 条结果。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
