using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace PinyinMark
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
        RichTextBox _rtf;
        CheckBox _chkTone;
        Label _lblStat;

        // 常用汉字读音表（最常用 ~460 字，多音字取最常用读音；格式：字+拼音数字调+逗号）
        const string DATA =
            "的di5,一yi1,是shi4,了le5,我wo3,不bu4,人ren2,在zai4,他ta1,有you3,这zhe4,上shang4,们men5,来lai2,到dao4,时shi2,大da4,地di4,为wei4,子zi3,zhong1,中zhong1,你ni3,说shuo1,生sheng1,国guo2,年nian2,zhuo5,着zhe5,就jiu4,那na4,和he2,要yao4,她ta1,出chu1,也ye3,得de5,里li3,后hou4,自zi4,以yi3,hui4,会hui4,家jia1,ke3,可ke3,xia4,下xia4,er2,而er2,过guo4,tian1,天qu4,去qu4,neng2,能neng2,dui4,对dui4,xiao3,小xiao3,duo1,多duo1,ran2,然ran2,yu2,于yu2,xin1,心xin1,xue2,学xue2,me5,么me5,zhi1,之zhi1,都dou1,好hao3,kan4,看kan4,qi3,起qi3,fa1,发fa1,dang1,当dang1,mei2,没mei2,cheng2,成cheng2,zhi3,只zhi3,ru2,如ru2,shi4,事shi4,ba3,把ba3,hai2,还hai2,yong4,用yong4,di4,第di4,yang4,样yang4,dao4,道dao4,xiang3,想xiang3,zuo4,作zuo4,zhong3,种zhong3,kai1,开kai1,mei3,美mei3,zong3,总zong3,cong2,从cong2,wu2,无wu2,qing2,情qing2,ji3,己ji3,mian4,面mian4,zui4,最zui4,nv3,女nv3,dan4,但dan4,xian4,现xian4,qian2,前qian2,xie1,些xie1,suo3,所suo3,tong2,同tong2,ri4,日ri4,shou3,手you3,又you4,又you4,xing2,行xing2,yi4,意yi4,dong4,动dong4,fang1,方fang1,qi1,期qi1,ta1,它ta1,tou2,头tou2,jing1,经jing1,chang2,长chang2,er2,儿er2,hui2,回hui2,wei4,位wei4,分fen1,爱ai4,老lao3,yin1,因yin1,hen3,很hen3,gei3,给gei3,ming2,名ming2,fa3,法fa3,jian1,间jian1,si1,斯si1,zhi1,知zhi1,shi4,世shi4,shen2,什shen2,liang3,两liang3,ci4,次ci4,shi3,使shi3,shen1,身shen1,zhe3,者zhe3,bei4,被bei4,gao1,高gao1,yi3,已yi3,qin1,亲qin1,qi2,其qi2,jin4,进jin4,ci3,此ci3,hua4,话hua4,chang2,常chang2,yu3,与yu3,huo2,活huo2,zheng4,正zheng4,gan3,感gan3,jian4,见jian4,ming2,明ming2,wen4,问wen4,li4,力li4,li3,理li3,er3,尔er3,dian3,点dian3,wen2,文wen2,ji3,几ji3,ding4,定ding4,ben3,本ben3,gong1,公gong1,te4,特te4,zuo4,做zuo4,wai4,外wai4,hai2,孩hai2,xiang1,相xiang1,xi1,西xi1,guo3,果guo3,zou3,走zou3,jiang1,将jiang1,yue4,月yue4,shi2,十shi2,shi2,实shi2,xiang4,向xiang4,sheng1,声sheng1,che1,车che1,quan2,全quan2,xin4,信xin4,zhong4,重zhong4,san1,三san1,ji1,机ji1,gong1,工gong1,wu4,物wu4,qi4,气qi4,mei3,每mei3,bing4,并bing4,bie2,别bie2,zhen1,真zhen1,da3,打da3,tai4,太tai4,xin1,新xin1,bi3,比bi3,cai2,才cai2,bian4,便bian4,fu1,夫fu1,zai4,再zai4,shu1,书shu1,bu4,部bu4,shui3,水shui3,xiang4,像xiang4,yan3,眼yan3,deng3,等deng3,ti3,体ti3,que4,却que4,jia1,加jia1,dian4,电dian4,zhu3,主zhu3,jie4,界jie4,men2,门men2,li4,利li4,hai3,海hai3,shou4,受shou4,ting1,听ting1,biao3,表biao3,de2,德de2,shao3,少shao3,ke4,克ke4,dai4,代dai4,yuan2,员yuan2,xu3,许xu3,xian1,先xian1,kou3,口kou3,you2,由you2,si3,死si3,an1,安an1,xie3,写xie3,xing4,性xing4,ma3,马ma3,guang1,光guang1,bai2,白bai2,huo4,或huo4,zhu4,住zhu4,nan2,难nan2,wang4,望wang4,jiao4,教jiao4,ming4,命ming4,hua1,花hua1,jie2,结jie2,le4,乐le4,se4,色se4,geng4,更geng4,la1,拉la1,dong1,东dong1,shen2,神shen2,ji4,记ji4,chu3,处chu3,rang4,让rang4,mu3,母mu3,fu4,父fu4,ying1,应ying1,zhi2,直zhi2,zi4,字zi4,chang3,场chang3,ping2,平ping2,bao4,报bao4,you3,友you3,guan1,关guan1,fang4,放fang4,zhi4,至zhi4,zhang1,张zhang1,ren4,认ren4,jie1,接jie1,gao4,告gao4,ru4,入ru4,xiao4,笑xiao4,nei4,内nei4,ying1,英ying1,jun1,军jun1,hou4,候hou4,min2,民min2,sui4,岁sui4,wang3,往wang3,he2,何he2,du4,度du4,shan1,山shan1,jue2,觉jue2,lu4,路lu4,dai4,带dai4,wan4,万wan4,nan2,男nan2,bian1,边bian1,feng1,风feng1,jie3,解jie3,jiao4,叫jiao4,ren4,任ren4,jin1,金jin1,kuai4,快kuai4,yuan2,原yuan2,chi1,吃chi1,ma1,妈ma1,bian4,变bian4,tong1,通tong1,shi1,师shi1,li4,立li4,xiang4,象xiang4,shu4,数shu4,si4,四si4,shi1,失shi1,man3,满man3,zhan4,战zhan4,yuan3,远yuan3,ge2,格ge2,shi4,士shi4,yin1,音yin1,qing1,轻qing1,mu4,目mu4,tiao2,条tiao2,ne5,呢ne5,bing4,病bing4,shi3,始shi3,da2,达da2,jiu3,九jiu3,wan2,完wan2,zen3,怎zen3,yan2,研yan2,lv4,绿lv4,jin1,今jin1,zhu4,注zhu4,bu4,布bu4,hen3,很hen3,bu4,步bu4,liang4,量liang4,jian4,件jian4,di3,底di3,bao3,保bao3,jin3,紧jin3,ding4,订ding4,li4,丽li4,zhao3,找zhao3,zi1,资zi1,shu4,树shu4,zhan4,站zhan4,yan2,严yan2,huo4,活huo4,chi1,持chi1,ming2,明ming2,zhi3,指zhi3,jiu2,九jiu3,ce4,测ce4,shou1,收shou1,gai3,改gai3,kuang4,况kuang4,zhuang1,装zhuang1,bei1,备bei1,li4,例li4,zhi4,制zhi4,lian2,连lian2,ji2,及ji2,fei1,非fei1,qiu2,求qiu2,wu2,无wu2,shen1,深shen1,hua2,化hua2,zhan3,展zhan3,shi1,施shi1,ying1,应ying1,ji4,技ji4,shu4,术shu4,ren4,任ren4,wu4,务wu4,tao4,套tao4,ri4,日ri4,qi1,期qi1,guan3,管guan3,bei4,被bei4,ti2,提ti2,gong4,供gong4,jue2,决jue2,ding4,定ding4,ji4,系ji4,ji2,集ji2,zhi4,至zhi4,shao3,少shao3,que4,确que4,ji4,记ji4,lu4,录lu4,shu1,输shu1,chu1,出chu1,ru4,入ru4,men2,门men2,hao4,号hao4,ma3,码ma3,pin3,品pin3,lei4,类lei4,ge4,各ge4,xiang1,项xiang1,can1,参can1,jia1,价jia1,ge2,格ge2,you4,优you4,hui4,惠hui4,mian3,免mian3,dan1,单dan1,shuang1,双shuang1,gou4,购gou4,wu2,物wu4,liu2,流liu2,cheng2,程cheng2,pai2,排pai2,cha2,查cha2,fen1,分fen1,pei4,配pei4,song1,送song1,qu3,取qu3,tui2,推tui2,jie1,接jie1,shou1,收shou1,fu4,付fu4,kuan3,款kuan3,wan2,完wan2,cheng2,成cheng2,shi4,试shi4,yong4,用yong4,ti4,体ti4,yan4,验yan4,he2,合he2,ge2,格ge2,tong2,同tong2,yi4,意yi4,jian4,见jian4,lian2,联lian2,xi1,系xi1,tong3,统tong3,wang3,网wang3,zhan4,站zhan4,she4,设she4,ji4,计ji4,gou4,构gou4,jian1,建jian1,li4,立li4,shi2,时shi2,jian1,间jian1,ri4,日ri4,yue4,月yue4,nian2,年nian2,hao4,号hao4,ke4,课ke4,ti2,题ti2,da2,答da2,an4,案an4,wen2,文wen2,zhang1,章zhang1,节jie2,du4,读du4,xie3,写xie3,ting1,听ting1,shuo1,说shuo1,kan4,看kan4,xiang3,想xiang3,zuo4,做zuo4,ren2,人ren2,sheng1,声sheng1,se4,色se4,wei4,位wei4,zhi4,置zhi4,qu1,区qu1,cheng2,城cheng2,shi4,市shi4,jia1,家jia1,xiang1,乡xiang1,cun1,村cun1,gong1,公gong1,yuan2,园yuan2,xiao4,校xiao4,ban1,班ban1,shi2,时shi2,ke4,课ke4,wai4,外wai4,shang4,上shang4,xia4,下xia4,zuo3,左zuo3,you4,右you4,qian2,前qian2,hou4,后hou4,dong1,东dong1,xi1,西xi1,nan2,南nan2,bei3,北bei3,gaol1,高gao1,di1,低di1,chang2,长chang2,duan3,短duan3,kuai4,快kuai4,man4,慢man4,xin1,新xin1,jiu4,旧jiu4,duo1,多duo1,shao3,少shao3,hao3,好hao3,huai4,坏huai4,da4,大da4,xiao3,小xiao3,chang2,常chang2,fei1,非fei1,tong4,同tong4,yi4,异yi4,re4,热re4,leng3,冷leng3,gan1,干gan1,shi1,湿shi1,qing1,轻qing1,zhong4,重zhong4,shen1,深shen1,qian2,浅qian2,yuan2,圆yuan2,fang1,方fang1,jian1,尖jian1,tun2,吞tun1,吐tu3,han2,含han2,chang1,唱chang1,ge1,歌ge1,wu3,舞wu3,xi4,戏xi4,wan2,玩wan2,xiang1,香xiang1,wei4,味wei4,suan1,酸suan1,tian2,甜tian2,ku3,苦ku3,la4,辣la4,xian1,咸xian2,咸xian2,rou4,肉rou4,yu2,鱼yu2,ji1,鸡ji1,niu2,牛niu2,yang2,羊yang2,ma3,马ma3,gou3,狗gou3,mao1,猫mao1,niao3,鸟niao3,chong2,虫chong2,shu3,鼠shu3,hu3,虎hu3,gui4,龟gui1,龟gui1,ban4,办ban4,fa3,法fa3,shi4,事shi4,qing2,情qing2,li3,理li3,guan3,管guan3,xu1,需xu1,yao4,要yao4,ying1,应ying1,gai1,该gai1,bi4,必bi4,xu3,须xu1,ken3,肯ken3,neng2,能neng2,ke3,可ke3,hui4,会hui4,gan4,敢gan4,yuan4,愿yuan4,xu3,许xu3,jin4,禁jin4,zhi3,止zhi3,bi4,避bi4,mian3,免mian3,liu2,留liu2,cun2,存cun2,qu3,取qu3,diu1,丢diu1,huan2,还huan2,jie4,借jie4,hai2,还hai2,gei3,给gei3,shou1,收shou1,na2,拿na2,fang4,放fang4,dai4,带dai4,song1,送song1,ji4,寄ji4,zhao3,找zhao3,shi1,失shi1,de2,得de2,ji4,记ji4,wang4,忘wang4,xiang3,想xiang3,zhi1,知zhi1,dong4,懂dong3,懂dong3,wen2,问wen2,da2,答da2,shuo1,说shuo1,jiang3,讲jiang3,ting1,听ting1,kan4,看kan4,du2,读du2,xie3,写xie3,bei1,背bei4,背bei4,chao1,抄chao1,gai3,改gai3,xiu1,修xiu1,jian4,建jian4,zao4,造zao4,po4,破po4,huai4,坏huai4,he2,合he2,chai1,拆chai1,lie4,列lie4,zu3,组zu3,dui4,队dui4,ji2,集ji2,he2,合he2,ban4,伴ban4,peng2,朋peng2,you3,友you3,qin1,亲qin1,ai4,爱ai4,hen4,恨hen4,xin1,心xin1,xi3,喜xi3,nu4,怒nu4,ai1,哀ai1,le4,乐le4,kong3,恐kong3,jing4,惧ju4,jing1,惊jing1,xi3,喜xi3,you1,忧you1,chou2,愁chou2,fan4,烦fan4,nao3,恼nao3,ku1,哭ku1,xiao4,笑xiao4,han3,喊han3,hu1,呼hu1,ming2,鸣ming2,ting1,听ting1,wen2,闻wen2,chang2,尝chang2,wen4,问wen4,kan4,看kan4,mo4,摸mo4,wo1,握wo1,ti2,提ti2,tui2,推tui2,la1,拉la1,pao4,跑pao3,跑pao3,duan4,断duan4,lian2,连lian2,ji1,击ji1,da3,打da3,tui1,推tui1,la1,拉la1,ban3,搬ban3,ta2,踏ta1,tang2,躺tang3,躺tang3,zhan4,站zhan4,shui4,睡shui4,xing3,醒xing3,zuo4,坐zuo4,chi1,吃chi1,he1,喝he1,chuan1,穿chuan1,xi3,洗xi3,shua1,刷shua1,mai3,买mai3,mai4,卖mai4,ji1,机ji1,shou3,手shou3,jiao1,交jiao1,huan4,换huan4,men2,门men2,chuang1,窗chuang1,chuang2,床chuang2,fang2,房fang2,che1,车che1,chuan2,船chuan2,fei1,飞fei1,lun2,轮lun2,dao4,到dao4,li2,离li2,jin4,进jin4,tui4,退tui4,qi3,起qi3,luo4,落luo4,sheng1,升sheng1,jiang4,降jiang4,fei1,飞fei1,luo4,落luo4,dao4,到dao4,cong2,从cong2,gen1,跟gen1,chao2,朝chao2,xiang4,向xiang4,wang3,往wang3,zhi2,直zhi2,wan1,弯wan1,qu1,曲qu1,kuan1,宽kuan1,zhai1,窄zhai3,窄zhai3,hou2,厚hou4,厚hou4,bo2,薄bao2,薄bao2,shen1,深shen1,qian2,浅qian2,yuan2,远yuan3,远yuan3,jin4,近jin4,zuo3,左zuo3,you4,右you4,nei4,内nei4,wai4,外wai4,qian2,前qian2,hou4,后hou4,shang4,上shang4,xia4,下xia4,zhong1,中zhong1,li3,里li3,bian1,边bian1,pang2,旁pang2,zhij1,直zhi2,直zhi2,jiu4,就jiu4,cai2,才cai2,zhi3,只zhi3,quan2,全quan2,ban4,半ban4,shuang1,双shuang1,dan1,单dan1,du2,独du2,hu4,互hu4,xiang1,相xiang1,bi3,比bi3,he2,和he2,cha1,差cha1,si4,似si4,xiang4,像xiang4,fang3,仿fang3,zhao1,照zhao4,照zhao4,dui4,对dui4,cuo4,错cuo4,dui4,队dui4";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "拼音标注";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(860, 560);

            var top = new Panel { Dock = DockStyle.Top, Height = 74, Padding = new Padding(8) };
            _txtInput = new TextBox { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, Font = new Font("Microsoft YaHei UI", 11F), Text = "今天天气很好，我们一起去公园散步。" };
            var btnRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 4, 0, 0) };
            _chkTone = new CheckBox { Text = "带声调（ā á ǎ à）", AutoSize = true, Checked = true, Padding = new Padding(2, 6, 0, 0) };
            var btnMark = new Button { Text = "标 注", Width = 80, Height = 28, BackColor = Color.FromArgb(70, 130, 220), ForeColor = Color.White };
            var btnCopy = new Button { Text = "复制结果", Width = 90, Height = 28 };
            btnRow.Controls.AddRange(new Control[] { _chkTone, btnMark, btnCopy });
            top.Controls.Add(_txtInput);
            top.Controls.Add(btnRow);
            btnRow.BringToFront();

            _rtf = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White, Font = new Font("Microsoft YaHei UI", 12F) };
            var lblMid = new Label { Dock = DockStyle.Top, Height = 22, Text = "标注结果（上：原文，下：拼音）：", ForeColor = Color.Gray };
            _lblStat = new Label { Dock = DockStyle.Bottom, Height = 24, ForeColor = Color.FromArgb(40, 90, 160), Text = "覆盖常用字 ~450 个，未覆盖的汉字按原字显示" };

            Controls.Add(_rtf);
            Controls.Add(lblMid);
            Controls.Add(_lblStat);
            Controls.Add(top);
            lblMid.BringToFront();

            btnMark.Click += (s, e) => Mark();
            btnCopy.Click += (s, e) => { if (_rtf.Text.Length > 0) { Clipboard.SetText(_rtf.Text); MessageBox.Show("已复制", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); } };
            Mark();
        }

        static Dictionary<char, string> LoadDict()
        {
            var dict = new Dictionary<char, string>();
            foreach (var item in DATA.Split(','))
            {
                if (item.Length < 3) continue;
                char zi = item[0];
                string py = item.Substring(1).Trim();
                if (!dict.ContainsKey(zi)) dict[zi] = py;
            }
            return dict;
        }

        static readonly Dictionary<char, string> Marks = new Dictionary<char, string>
        {
            {'a',"āáǎà"},{'e',"ēéěè"},{'i',"īíǐì"},{'o',"ōóǒò"},{'u',"ūúǔù"},{'v',"ǖǘǚǜ"},{'ü',"ǖǘǚǜ"}
        };

        static string ApplyTone(string py)
        {
            if (py.Length == 0 || !char.IsDigit(py[py.Length - 1])) return py;
            int tone = py[py.Length - 1] - '0';
            string basePy = py.Substring(0, py.Length - 1);
            if (tone < 1 || tone > 4) return basePy.Replace('v', 'ü');
            string lower = basePy.ToLowerInvariant();
            int idx = -1;
            if (lower.IndexOf('a') >= 0) idx = basePy.IndexOf('a');
            else if (lower.IndexOf('e') >= 0) idx = basePy.IndexOf('e');
            else if (lower.IndexOf("ou") >= 0) idx = basePy.IndexOf('o');
            else
            {
                for (int i = basePy.Length - 1; i >= 0; i--)
                {
                    char c = char.ToLowerInvariant(basePy[i]);
                    if (c == 'i' || c == 'o' || c == 'u' || c == 'v' || c == 'ü') { idx = i; break; }
                }
            }
            if (idx < 0) return basePy.Replace('v', 'ü');
            char ch = basePy[idx];
            string table;
            if (!Marks.TryGetValue(char.ToLowerInvariant(ch), out table)) return basePy.Replace('v', 'ü');
            char marked = table[tone - 1];
            if (char.IsUpper(ch)) marked = char.ToUpperInvariant(marked);
            return basePy.Substring(0, idx) + marked + basePy.Substring(idx + 1);
        }

        void Mark()
        {
            var dict = LoadDict();
            string text = _txtInput.Text;
            var sbTop = new StringBuilder();
            var sbPy = new StringBuilder();
            int total = 0, covered = 0;
            foreach (char c in text)
            {
                sbTop.Append(c);
                if (c >= 0x4E00 && c <= 0x9FFF)
                {
                    total++;
                    string py;
                    if (dict.TryGetValue(c, out py))
                    {
                        covered++;
                        string shown = _chkTone.Checked ? ApplyTone(py) : py.TrimEnd('1','2','3','4','5').Replace('v', 'ü');
                        sbPy.Append(shown);
                    }
                    else
                    {
                        sbPy.Append('□');
                    }
                }
                else if (c == '\r' || c == '\n') { sbPy.Append(c); }
                else sbPy.Append(' ');
            }
            // 上下两行对照（行内换行同步）
            _rtf.Clear();
            _rtf.SelectionColor = Color.FromArgb(40, 40, 40);
            _rtf.AppendText(text.TrimEnd('\r', '\n'));
            _rtf.AppendText("\n");
            _rtf.SelectionColor = Color.FromArgb(40, 90, 160);
            _rtf.SelectionFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            _rtf.AppendText(sbPy.ToString());
            _lblStat.Text = string.Format("汉字总数 {0}，已标注 {1}，未覆盖 {2}（□ 显示）", total, covered, total - covered);
        }
    }
}
