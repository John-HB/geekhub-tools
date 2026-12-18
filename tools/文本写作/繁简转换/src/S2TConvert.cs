using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace S2TConvert
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class MainForm : Form
    {
        TextBox _txtInput;
        TextBox _txtOutput;
        Label _lblStat;
        CheckBox _chkS2T;

        // 简→繁对照表：每两个字符一对（简体字 + 繁体字），共 ~420 对高频字
        const string PAIRS =
            "爱愛碍礙袄襖罢罷摆擺败敗办辦帮幫宝寶报報币幣边邊变變标標宾賓补補参參惨慘灿燦苍蒼层層尝嘗" +
            "长長偿償厂廠车車彻徹尘塵陈陳称稱惩懲迟遲冲衝丑醜础礎处處传傳疮瘡闯闖创創纯純词詞辞辭从從" +
            "丛叢凑湊窜竄错錯达達带帶贷貸单單担擔胆膽弹彈当當党黨挡擋导導岛島祷禱灯燈邓鄧敌敵涤滌递遞" +
            "点點电電淀澱东東动動栋棟冻凍斗鬥独獨读讀赌賭镀鍍断斷缎緞队隊对對吨噸顿頓夺奪堕墮讹訛儿兒" +
            "尔爾饵餌罚罰阀閥发發饭飯访訪纺紡飞飛废廢费費坟墳奋奮粪糞丰豐风風冯馮凤鳳妇婦复復盖蓋赶趕" +
            "纲綱钢鋼岗崗个個给給巩鞏沟溝构構购購够夠蛊蠱顾顧剮剮关關观觀馆館惯慣贯貫广廣归歸龟龜规規" +
            "贵貴刽劊辊輥锅鍋国國过過韩韓汉漢号號阂閡鹤鶴贺賀横橫轰轟红紅后後壶壺护護沪滬华華划劃画畫" +
            "话話怀懷坏壞欢歡环環还還缓緩换換唤喚挥揮辉輝汇匯会會讳諱贿賄秽穢阔闊获獲货貨祸禍击擊机機" +
            "积積饥饑讥譏极極级級挤擠几幾蓟薊剂劑济濟计計记記际際继繼纪紀价價驾駕歼殲监監坚堅笺箋艰艱" +
            "拣揀检檢硷鹼见見荐薦贱賤剑劍键鍵溅濺舰艦将將浆漿奖獎讲講酱醬胶膠阶階疖癤洁潔结結节節诫誡" +
            "届屆紧緊谨謹进進尽盡劲勁惊驚经經茎莖径徑静靜竞競净淨旧舊剧劇惧懼据據觉覺绝絕军軍钧鈞开開" +
            "凯凱颗顆壳殼课課垦墾恳懇抠摳库庫裤褲夸誇块塊亏虧扩擴阑闌兰蘭拦攔栏欄烂爛览覽劳勞捞撈涝澇" +
            "乐乐类類泪淚篱籬离離里裡礼禮丽麗厉厲励勵历歷隶隸帘簾联聯莲蓮连連怜憐练練炼煉粮糧谅諒辆輛" +
            "疗療辽遼猎獵临臨邻鄰鳞鱗灵靈岭嶺领領刘劉龙龍聋聾拢攏陇隴楼樓娄婁芦蘆卢盧炉爐陆陸虏虜录錄" +
            "虑慮滤濾绿綠峦巒乱亂抢搶论論萝蘿罗羅络絡骆駱妈媽马馬骂罵吗嗎买買卖賣迈邁麦麥脉脈瞒瞞蛮蠻" +
            "满滿谩謾猫貓么麼门門闷悶们們梦夢谜謎弥彌觅覓绵綿缅緬庙廟灭滅悯憫鸣鳴铭銘谋謀亩畝纳納难難" +
            "挠撓脑腦恼惱闹鬧内內拟擬腻膩酿釀鸟鳥聂聶宁寧拧擰农農浓濃疟瘧盘盤赔賠喷噴鹏鵬骗騙飘飘频頻" +
            "贫貧苹蘋凭憑评評泼潑铺鋪仆僕朴樸谱譜齐齊骑騎岂豈启啟弃棄气氣迁遷牵牽铅鉛浅淺谴譴枪槍强強" +
            "抢搶桥橋乔喬侨僑窍竅窃竊亲親轻輕倾傾请請庆慶琼瓊穷窮趋趨区區驱驅龋齲权權劝勸却卻让讓扰擾" +
            "绕繞热熱认認韧韌荣榮绒絨软軟锐銳闰閏润潤洒灑萨薩赛賽伞傘丧喪骚騷涩澀杀殺纱紗筛篩晒曬删刪" +
            "陕陝伤傷赏賞烧燒绍紹设設绅紳审審肾腎声聲胜勝圣聖师師时时湿濕实實诗詩试試势勢视視适適释釋" +
            "饰飾寿壽兽獸书書属屬术術树樹竖豎帅帥双雙谁誰顺順说說硕碩丝絲松鬆苏蘇诉訴虽雖随隨岁歲孙孫" +
            "损損缩縮琐瑣锁鎖台臺态態摊攤贪貪谈談坛壇叹嘆汤湯烫燙涛濤讨討腾騰誊謄体體条條铁鐵厅廳听聽" +
            "烃烴铜銅统統头頭图圖涂塗团團颓頹蜕蛻脱脫驮馱洼窪弯彎万万网網韦韋违違围圍为為维維伟偉伪偽" +
            "卫衛谓謂温溫闻聞问問稳穩务務雾霧误誤牺犧习習戏戲细細虾蝦峡峽侠俠狭狹吓嚇鲜鮮纤纖咸鹹显顯" +
            "险險现現献獻县縣宪憲线線乡鄉详詳响響项項萧蕭销銷晓曉啸嘯协協挟挾携攜胁脅谐諧写寫泻瀉谢謝" +
            "兴興锈鏽选選学學询詢寻尋训訓讯訊逊遜压壓哑啞亚亞严嚴颜顏阎閻艳艷厌厭砚硯谚諺验驗阳陽杨楊" +
            "养養样樣痒癢谣謠药藥爷爺页頁业業叶葉医醫义義亿億忆憶议議异異阴陰银銀隐隱应應婴嬰缨纓樱櫻" +
            "鹰鷹营營蝇蠅赢贏颖穎忧憂优優犹猶邮郵铀鈾诱誘与與屿嶼语語誉譽预預驭馭鸳鴛渊淵园園员員圆圆" +
            "缘緣远遠愿願约約跃躍钥鑰悦悅阅閱云雲运運韵韻杂雜灾災载載赞讚脏臟凿鑿枣棗责責择擇则則泽澤" +
            "贼賊赠贈扎紮铡鍘闸閘诈詐斋齋债債战戰张張涨漲帐帳账賬针針侦偵诊診镇鎮阵陣挣掙争爭帜幟郑鄭" +
            "证證织織职職执執纸紙挚摯掷擲质質钟鐘终終种种众眾昼晝皱皺骤驟猪豬诸諸烛燭嘱囑瞩矚铸鑄筑築" +
            "专專转轉赚賺桩樁装裝壮壯状狀锥錐谆諄准準浊濁兹茲资資渍漬踪蹤综綜总總纵縱邹鄒组組钻鑽";

        Dictionary<char, char> _s2t = new Dictionary<char, char>();
        Dictionary<char, char> _t2s = new Dictionary<char, char>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "繁简转换";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 560);
            for (int i = 0; i + 1 < PAIRS.Length; i += 2)
            {
                if (!_s2t.ContainsKey(PAIRS[i])) _s2t[PAIRS[i]] = PAIRS[i + 1];
                if (!_t2s.ContainsKey(PAIRS[i + 1])) _t2s[PAIRS[i + 1]] = PAIRS[i];
            }

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 8, 0, 0) };
            _chkS2T = new CheckBox { Text = "简 → 繁（不勾选则繁 → 简）", AutoSize = true, Checked = true, Padding = new Padding(0, 6, 0, 0) };
            var btnRun = new Button { Text = "转 换", Width = 80, Height = 27, BackColor = Color.FromArgb(70, 130, 220), ForeColor = Color.White };
            var btnSwap = new Button { Text = "结果↑回填", Width = 90, Height = 27 };
            var btnOpen = new Button { Text = "打开文件", Width = 80, Height = 27 };
            var btnSave = new Button { Text = "保存结果", Width = 80, Height = 27 };
            top.Controls.AddRange(new Control[] { _chkS2T, btnRun, btnSwap, btnOpen, btnSave });

            _txtInput = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Microsoft YaHei UI", 11F), Text = "简体中文转换成繁体中文，注意个别词汇需要人工校对。" };
            _txtOutput = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Microsoft YaHei UI", 11F), ReadOnly = true, BackColor = Color.White };
            _lblStat = new Label { Dock = DockStyle.Bottom, Height = 24, ForeColor = Color.FromArgb(40, 90, 160), Text = "内置 " + _s2t.Count + " 组单字映射" };

            var split = new SplitContainer { Dock = DockStyle.Fill };
            split.Panel1.Controls.Add(_txtInput);
            split.Panel2.Controls.Add(_txtOutput);

            Controls.Add(split);
            Controls.Add(top);
            Controls.Add(_lblStat);
            _lblStat.BringToFront();

            btnRun.Click += (s, e) => Run();
            btnSwap.Click += (s, e) => _txtInput.Text = _txtOutput.Text;
            btnOpen.Click += (s, e) => Open();
            btnSave.Click += (s, e) => Save();
            Run();
        }

        void Run()
        {
            var map = _chkS2T.Checked ? _s2t : _t2s;
            string text = _txtInput.Text;
            var sb = new StringBuilder(text.Length);
            int converted = 0;
            foreach (char c in text)
            {
                char t;
                if (map.TryGetValue(c, out t)) { sb.Append(t); converted++; }
                else sb.Append(c);
            }
            _txtOutput.Text = sb.ToString();
            _lblStat.Text = string.Format("转换完成：替换 {0} 字 / 总 {1} 字（其余为通用字形）", converted, text.Length);
        }

        void Open()
        {
            using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt;*.md|全部|*.*" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var bytes = File.ReadAllBytes(dlg.FileName);
                    try { _txtInput.Text = new UTF8Encoding(false, true).GetString(bytes); }
                    catch { _txtInput.Text = Encoding.GetEncoding("GB18030").GetString(bytes); }
                    Run();
                }
                catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
            }
        }

        void Save()
        {
            using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try { File.WriteAllText(dlg.FileName, _txtOutput.Text, new UTF8Encoding(false)); MessageBox.Show("已保存：" + dlg.FileName, "完成"); }
                catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message, "错误"); }
            }
        }
    }
}
