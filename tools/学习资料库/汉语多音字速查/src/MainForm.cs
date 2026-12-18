using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GeekHubTools;

internal static class Data
{
    public static List<RefItem> Load()
    {
        string raw =
        "常用字\t行\txíng：步行、行走；háng：银行、行列；hàng：树行子\t注意“行伍”读 háng，“道行”旧读 dào héng。\n" +
        "常用字\t长\tcháng：长短、长江；zhǎng：长大、校长\t“长子”读 zhǎng zǐ，“长进”读 zhǎng jìn。\n" +
        "常用字\t重\tzhòng：重量、重要；chóng：重复、重新\t“重阳”读 chóng yáng，“重孙”读 chóng sūn。\n" +
        "常用字\t还\thái：还有、还是；huán：归还、偿还\t“还原”读 huán yuán，“还原剂”也读 huán。\n" +
        "常用字\t得\tdé：得到、得分；de：跑得快；děi：得努力\t轻声 de 用于补语，“非得”读 fēi děi。\n" +
        "常用字\t地\tdì：土地、地球；de：慢慢地走\t轻声 de 是结构助词，不读 dì。\n" +
        "常用字\t的\tde：我的书；dí：的确；dì：目的\t“的确”读 dí què，“目的”读 mù dì。\n" +
        "常用字\t着\tzhe：看着、笑着；zhuó：着陆、着想；zháo：着急、着火\t“着落”读 zhuó luò，“高着儿”读 gāo zhāo er。\n" +
        "常用字\t了\tle：吃了饭；liǎo：了解、了结\t“了解”读 liǎo jiě，“一目了然”读 yī mù liǎo rán。\n" +
        "常用字\t都\tdōu：都是；dū：首都、都市\t“都城”读 dū chéng，“都督”读 dū du。\n" +
        "常用字\t为\twéi：作为、成为；wèi：为了、因为\t“为人师表”读 wéi，“为民服务”读 wèi。\n" +
        "常用字\t会\thuì：会议、学会；kuài：会计\t“财会”读 cái kuài，“会计”读 kuài jì。\n" +
        "常用字\t数\tshù：数字、数学；shǔ：数落、数数；shuò：数见不鲜\t“数落”读 shǔ luo，“数见不鲜”读 shuò jiàn bù xiān。\n" +
        "常用字\t说\tshuō：说话；shuì：游说；yuè：同“悦”\t“说服”规范读 shuō fú，“游说”读 yóu shuì。\n" +
        "常用字\t教\tjiào：教育、教师；jiāo：教书、教给\t“教书”读 jiāo shū，“因材施教”读 yīn cái shī jiào。\n" +
        "常用字\t好\thǎo：好坏；hào：爱好、好奇\t“爱好”读 ài hào，“好逸恶劳”读 hào yì wù láo。\n" +
        "常用字\t难\tnán：困难；nàn：灾难、难民\t“难过”读 nán guò，“难友”读 nàn yǒu。\n" +
        "常用字\t便\tbiàn：方便；pián：便宜\t“便宜”读 pián yi，“大腹便便”读 dà fù pián pián。\n" +
        "常用字\t假\tjiǎ：真假；jià：放假、假期\t“放假”读 fàng jià，“假公济私”读 jiǎ gōng jì sī。\n" +
        "常用字\t处\tchǔ：处理、处分；chù：到处、相处\t“相处”读 xiāng chǔ，“处所”读 chù suǒ。\n" +
        "常用字\t传\tchuán：传播；zhuàn：传记、水浒传\t“自传”读 zì zhuàn，“传说”读 chuán shuō。\n" +
        "常用字\t转\tzhuǎn：转身；zhuàn：转动；zhuǎi：转文\t“转动”可读 zhuàn dòng，“转圈”读 zhuàn quān。\n" +
        "常用字\t种\tzhǒng：种子；zhòng：种地；chóng：姓\t“种地”读 zhòng dì，“种姓”读 zhǒng xìng。\n" +
        "常用字\t空\tkōng：天空；kòng：空白、空闲\t“空白”读 kòng bái，“空闲”读 kòng xián。\n" +
        "常用字\t间\tjiān：中间；jiàn：间隔、间接\t“间隔”读 jiàn gé，“间谍”读 jiàn dié。\n" +
        "常用字\t分\tfēn：分开；fèn：本分、过分\t“本分”读 běn fèn，“分外”读 fèn wài。\n" +
        "常用字\t觉\tjué：感觉；jiào：睡觉\t“睡觉”读 shuì jiào，“觉醒”读 jué xǐng。\n" +
        "常用字\t角\tjiǎo：角度；jué：角色\t“角色”读 jué sè，“主角”读 zhǔ jué。\n" +
        "常用字\t卷\tjuǎn：卷起；juàn：试卷、书卷\t“卷子”可读 juǎn zi，“试卷”读 shì juàn。\n" +
        "常用字\t藏\tcáng：收藏；zàng：西藏、宝藏\t“西藏”读 Xī zàng，“宝藏”读 bǎo zàng。\n" +
        "常用字\t盛\tshèng：盛开；chéng：盛饭\t“盛饭”读 chéng fàn，“盛器”读 chéng qì。\n" +
        "常用字\t累\tlèi：劳累；lěi：积累；léi：果实累累\t“果实累累”读 guǒ shí léi léi，“积累”读 jī lěi。\n" +
        "常用字\t强\tqiáng：强大；qiǎng：勉强；jiàng：倔强\t“勉强”读 miǎn qiǎng，“倔强”读 jué jiàng。\n" +
        "常用字\t和\thé：和平；hè：附和；huó：和面；huò：和稀泥\t“附和”读 fù hè，“和面”读 huó miàn。\n" +
        "常用字\t差\tchā：差别；chà：差不多；chāi：出差；cī：参差\t“出差”读 chū chāi，“参差不齐”读 cēn cī bù qí。\n" +
        "常用字\t薄\tbáo：薄纸；bó：单薄；bò：薄荷\t“薄弱”读 bó ruò，“薄荷”读 bò he。\n" +
        "常用字\t挨\tāi：挨着；ái：挨打\t“挨打”读 ái dǎ，“挨家挨户”读 āi jiā āi hù。\n" +
        "常用字\t背\tbèi：背书；bēi：背包、背负\t“背包”读 bēi bāo，“背债”读 bēi zhài。\n" +
        "常用字\t奔\tbēn：奔跑；bèn：投奔\t“投奔”读 tóu bèn，“奔向”读 bēn xiàng。\n" +
        "常用字\t屏\tpíng：屏幕；bǐng：屏气、屏息\t“屏息”读 bǐng xī，“屏风”读 píng fēng。\n" +
        "常用字\t剥\tbō：剥夺；bāo：剥皮\t“剥皮”口语常读 bāo pí，“剥削”读 bō xuē。\n" +
        "常用字\t泊\tbó：停泊；pō：湖泊、血泊\t“停泊”读 tíng bó，“湖泊”读 hú pō。\n" +
        "常用字\t称\tchēng：称呼；chèn：称职、匀称\t“称职”读 chèn zhí，“匀称”读 yún chèn。\n" +
        "常用字\t乘\tchéng：乘车；shèng：千乘之国\t“千乘”读 qiān shèng，“上乘”读 shàng chèng。\n" +
        "常用字\t冲\tchōng：冲突；chòng：冲劲、冲着\t“冲着”读 chòng zhe，“冲击”读 chōng jī。\n" +
        "常用字\t臭\tchòu：臭味；xiù：无声无臭\t“无声无臭”读 wú shēng wú xiù。\n" +
        "常用字\t畜\tchù：牲畜；xù：畜牧、畜养\t“畜牧”读 xù mù，“畜生”读 chù sheng。\n" +
        "常用字\t创\tchuàng：创造；chuāng：创伤、重创\t“重创”读 zhòng chuāng，“创业”读 chuàng yè。\n" +
        "常用字\t答\tdá：回答；dā：答应、答理\t“答应”读 dā ying，“答案”读 dá àn。\n" +
        "常用字\t大\tdà：大小；dài：大夫、大王\t“大夫”可读 dà fū 或 dài fu，“大王”读 dài wáng。\n" +
        "常用字\t逮\tdǎi：逮住；dài：逮捕\t“逮捕”读 dài bǔ，“逮老鼠”口语读 dǎi。\n" +
        "常用字\t担\tdān：担心；dàn：担子、重担\t“担子”读 dàn zi，“担心”读 dān xīn。\n" +
        "常用字\t弹\tdàn：子弹；tán：弹琴、弹性\t“弹琴”读 tán qín，“炮弹”读 pào dàn。\n" +
        "常用字\t当\tdāng：当时；dàng：恰当、当铺\t“当铺”读 dàng pù，“上当”读 shàng dàng。\n" +
        "常用字\t倒\tdǎo：摔倒；dào：倒退、倒水\t“倒水”读 dào shuǐ，“倒霉”读 dǎo méi。\n" +
        "常用字\t提\ttí：提高；dī：提防\t“提防”读 dī fang，“提炼”读 tí liàn。\n" +
        "常用字\t调\ttiáo：调整；diào：调查、声调\t“调查”读 diào chá，“调和”读 tiáo hé。\n" +
        "常用字\t供\tgōng：提供；gòng：供词、供品\t“提供”读 tí gōng，“供认”读 gòng rèn。\n" +
        "常用字\t给\tgěi：送给；jǐ：供给、给予\t“给予”读 jǐ yǔ，“给以”读 gěi yǐ。\n" +
        "常用字\t更\tgèng：更加；gēng：更改、三更\t“三更”读 sān gēng，“更夫”读 gēng fū。\n" +
        "常用字\t骨\tgǔ：骨头；gū：花骨朵、骨碌\t“花骨朵”读 huā gū duo，“骨碌”读 gū lu。\n" +
        "常用字\t冠\tguān：帽子；guàn：冠军、冠心病\t“冠军”读 guàn jūn，“衣冠”读 yī guān。\n" +
        "常用字\t观\tguān：观看；guàn：道观、楼观\t“道观”读 dào guàn，“壮观”读 zhuàng guān。\n" +
        "常用字\t横\théng：横向；hèng：蛮横、横财\t“蛮横”读 mán hèng，“横竖”读 héng shù。\n" +
        "常用字\t哄\thōng：哄堂大笑；hǒng：哄骗；hòng：起哄\t“哄骗”读 hǒng piàn，“起哄”读 qǐ hòng。\n" +
        "常用字\t划\thuá：划船；huà：计划、划分\t“计划”读 jì huà，“划算”读 huá suàn。\n" +
        "常用字\t奇\tqí：奇怪；jī：奇数\t“奇数”读 jī shù，“奇妙”读 qí miào。\n" +
        "常用字\t系\txì：关系；jì：系鞋带\t“系鞋带”读 jì xié dài，“系统”读 xì tǒng。\n" +
        "常用字\t夹\tjiā：夹住；jiá：夹袄；gā：夹肢窝\t“夹袄”读 jiá ǎo，“夹肢窝”读 gā zhi wo。\n" +
        "常用字\t济\tjì：经济；jǐ：济南、济济一堂\t“济南”读 Jǐ nán，“济济一堂”读 jǐ jǐ yì táng。\n" +
        "常用字\t嚼\tjiáo：嚼碎；jué：咀嚼；jiào：倒嚼\t“咀嚼”读 jǔ jué，“倒嚼”读 dǎo jiào。\n" +
        "常用字\t校\txiào：学校；jiào：校对、校准\t“校对”读 jiào duì，“校准”读 jiào zhǔn。\n" +
        "常用字\t解\tjiě：解决；jiè：押解；xiè：姓\t“押解”读 yā jiè，“解数”读 xiè shù。\n" +
        "常用字\t禁\tjìn：禁止；jīn：禁受、弱不禁风\t“禁受”读 jīn shòu，“弱不禁风”读 ruò bù jīn fēng。\n" +
        "常用字\t尽\tjìn：尽力；jǐn：尽管、尽量\t“尽管”读 jǐn guǎn，“尽力”读 jìn lì。\n" +
        "常用字\t劲\tjìn：使劲；jìng：劲敌、强劲\t“劲敌”读 jìng dí，“干劲”读 gàn jìn。\n" +
        "常用字\t龟\tguī：乌龟；jūn：龟裂；qiū：龟兹\t“龟裂”读 jūn liè，“龟兹”读 Qiū cí。\n" +
        "常用字\t看\tkàn：看见；kān：看守、看门\t“看守”读 kān shǒu，“看家”读 kān jiā。\n" +
        "常用字\t壳\tké：蛋壳；qiào：地壳、金蝉脱壳\t“地壳”读 dì qiào，“金蝉脱壳”读 jīn chán tuō qiào。\n" +
        "常用字\t落\tluò：落下；lào：落枕；là：丢三落四\t“落枕”读 lào zhěn，“丢三落四”读 diu sān là sì。\n" +
        "常用字\t乐\tlè：快乐；yuè：音乐\t“乐器”读 yuè qì，“乐意”读 lè yì。\n" +
        "常用字\t俩\tliǎ：两个人；liǎng：伎俩\t“伎俩”读 jì liǎng，“哥俩”读 gē liǎ。\n" +
        "常用字\t露\tlù：露水；lòu：露脸、露面\t“露面”读 lòu miàn，“暴露”读 bào lù。\n" +
        "常用字\t绿\tlǜ：绿色；lù：绿林、鸭绿江\t“绿林”读 lù lín，“鸭绿江”读 Yā lù jiāng。\n" +
        "常用字\t脉\tmài：脉搏；mò：含情脉脉\t“含情脉脉”读 hán qíng mò mò，“山脉”读 shān mài。\n" +
        "常用字\t闷\tmèn：烦闷；mēn：闷热\t“闷热”读 mēn rè，“苦闷”读 kǔ mèn。\n" +
        "常用字\t蒙\tméng：启蒙；mēng：蒙骗；měng：蒙古\t“蒙古”读 Měng gǔ，“蒙骗”读 mēng piàn。\n" +
        "常用字\t磨\tmó：磨刀；mò：石磨、磨坊\t“磨坊”读 mò fáng，“磨练”读 mó liàn。\n" +
        "常用字\t宁\tníng：安宁；nìng：宁可\t“宁可”读 nìng kě，“宁静”读 níng jìng。\n" +
        "常用字\t胖\tpàng：肥胖；pán：心广体胖\t“心广体胖”读 xīn guǎng tǐ pán。\n" +
        "常用字\t炮\tpào：大炮；páo：炮制；bāo：炮羊肉\t“炮制”读 páo zhì，“炮羊肉”读 bāo yáng ròu。\n" +
        "常用字\t喷\tpēn：喷泉；pèn：喷香\t“喷香”口语读 pèn xiāng。\n" +
        "常用字\t片\tpiàn：照片；piān：唱片\t“唱片”读 chàng piān，“片段”读 piàn duàn。\n" +
        "常用字\t漂\tpiāo：漂浮；piǎo：漂白；piào：漂亮\t“漂亮”读 piào liang，“漂白”读 piǎo bái。\n" +
        "常用字\t朴\tpǔ：朴素；pò：朴刀；piáo：姓\t“朴刀”读 pō dāo，“朴姓”常见读 Pǔ。\n" +
        "常用字\t铺\tpū：铺路；pù：店铺\t“铺路”读 pū lù，“当铺”读 dàng pù。\n" +
        "常用字\t曲\tqū：弯曲；qǔ：歌曲\t“曲线”读 qū xiàn，“曲调”读 qǔ diào。\n" +
        "常用字\t圈\tquān：圆圈；juàn：猪圈；juān：圈起来\t“圈起来”读 juān qǐ lái，“羊圈”读 yáng juàn。\n" +
        "常用字\t辟\tbì：复辟；pì：开辟、精辟\t“复辟”读 fù bì，“辟谣”读 pì yáo。\n" +
        "常用字\t拗\tǎo：拗断；ào：拗口；niù：执拗\t“拗口”读 ào kǒu，“执拗”读 zhí niù。\n" +
        "常用字\t咽\tyàn：咽下；yān：咽喉；yè：呜咽\t“吞咽”读 tūn yàn，“哽咽”读 gěng yè。\n" +
        "常用字\t殷\tyīn：殷切、殷实；yān：殷红；yǐn：殷其雷\t“殷红”读 yān hóng，“殷勤”读 yīn qín。\n" +
        "常用字\t载\tzài：装载、载重；zǎi：记载、三年五载\t“记载”读 jì zǎi，“载歌载舞”读 zài gē zài wǔ。\n";
        List<RefItem> result = new List<RefItem>();
        foreach (string line in raw.Split('\n'))
        {
            string[] p = line.Split('\t');
            if (p.Length < 4) continue;
            result.Add(new RefItem(p[0], p[1], p[2], p[3]));
        }
        return result;
    }
}

internal sealed class MainForm : ReferenceForm
{
    public MainForm() : base("汉语多音字速查", "汉语多音字速查", "常见多音字的不同读音与组词", Data.Load()) { try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { } UiSkin.Skin(this); }
}
