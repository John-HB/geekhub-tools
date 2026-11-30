using System;
using System.Collections.Generic;
using System.IO;

namespace LanguageLookup
{
    public static class Data
    {
        public static readonly ToolConfig Config = new ToolConfig
        {
            Title = "汉语拼音表",
            FolderName = "汉语拼音表",
            Hint = "可搜索声母、韵母或完整音节，如 zhuang",
            CategoryLabel = "类别",
            ColumnTitles = new string[] { "拼音 / 声调", "发音要点", "类别" },
            ColumnWidths = new int[] { 160, 360, 130 },
            FieldLabels = new string[] { "发音要点", "例字 / 例词", "学习提示" },
            ShowCategoryTabs = true,
            CategoryTabs = new string[] { "全部", "声母", "韵母", "整体认读音节", "声调", "常用音节" },
            PrimaryFilterLabel = "",
            SecondaryFilterLabel = ""
        };

        public static Entry[] Load()
        {
            const string raw = @"b|声母|双唇闭合，气流冲开，不送气。|玻 bō；八 bā；班 bān|与 p 对比，b 不送气
p|声母|双唇闭合，气流较强地冲开，送气。|坡 pō；怕 pà；盘 pán|可放纸片感受明显气流
m|声母|双唇闭合，气流从鼻腔通过。|摸 mō；妈 mā；门 mén|发音时声带振动
f|声母|上齿接触下唇，气流从唇齿间摩擦通过。|佛 fó；发 fā；风 fēng|不要读成英语 h
d|声母|舌尖抵住上齿龈，气流冲开，不送气。|得 dé；大 dà；东 dōng|与 t 对比，d 不送气
t|声母|舌尖抵住上齿龈，气流冲开，送气。|特 tè；他 tā；天 tiān|可放纸片感受明显气流
n|声母|舌尖抵住上齿龈，气流从鼻腔通过。|讷 nè；拿 ná；南 nán|发音时声带振动
l|声母|舌尖抵住上齿龈，气流从舌头两侧通过。|勒 lè；拉 lā；林 lín|注意与 n 的鼻腔共鸣区别
g|声母|舌根抬起抵住软腭，气流冲开，不送气。|哥 gē；高 gāo；工 gōng|与 k 对比，g 不送气
k|声母|舌根抬起抵住软腭，气流冲开，送气。|科 kē；看 kàn；空 kōng|舌根不要过度用力
h|声母|舌根接近软腭，气流从窄缝摩擦通过。|喝 hē；好 hǎo；红 hóng|与 g、k 同属舌根音
j|声母|舌面前部抬起抵住硬腭，气流冲开，不送气。|鸡 jī；家 jiā；九 jiǔ|注意与 z、zh 的舌位区别
q|声母|舌面前部抬起接近硬腭，气流摩擦冲开，送气。|七 qī；桥 qiáo；球 qiú|类似 j 但送气
x|声母|舌面前部接近硬腭，气流从窄缝摩擦通过。|西 xī；小 xiǎo；学 xué|双唇不要收圆
zh|声母|舌尖翘起抵住硬腭前部，气流冲开，不送气。|知 zhī；中 zhōng；桌 zhuō|舌尖上翘，不卷到舌根
ch|声母|舌尖翘起接近硬腭前部，气流冲开，送气。|吃 chī；车 chē；春 chūn|类似 zh 但送气
sh|声母|舌尖翘起接近硬腭前部，气流从窄缝摩擦通过。|诗 shī；山 shān；水 shuǐ|不要读成英语的 sh
r|声母|舌尖翘起接近硬腭前部，气流通过并振动声带。|日 rì；人 rén；软 ruǎn|与 sh 口形相近，但声带振动
z|声母|舌尖平伸抵住上齿背，气流冲开，不送气。|资 zī；早 zǎo；走 zǒu|与 zh 对比，舌尖不上翘
c|声母|舌尖平伸接近上齿背，气流冲开，送气。|次 cì；草 cǎo；从 cóng|类似 z 但送气
s|声母|舌尖平伸接近上齿背，气流从窄缝摩擦通过。|思 sī；三 sān；岁 suì|不要读成英语的 z
y|声母|通常为 i 的零声母形式，实际是 i 的轻化写法。|衣 yī；牙 yá；用 yòng|y 后通常接 i、ü 或复合韵母
w|声母|通常为 u 的零声母形式，实际是 u 的轻化写法。|乌 wū；蛙 wā；文 wén|w 后通常接 u 或相关复合韵母
a|韵母|口腔自然打开，舌位居中，发出响亮的 a。|啊 ā；妈 mā；大 dà|单韵母中口形最大
o|韵母|双唇收圆，舌位后部半高，气流均匀。|哦 ó；波 bō；摸 mō|口形保持稳定，不滑动
e|韵母|嘴角向两侧微展，舌位后部半高，发音不卷舌。|鹅 é；得 dé；热 rè|不是英语的 e
i|韵母|舌尖抵住下齿，舌面前部抬高，双唇展平。|衣 yī；西 xī；米 mǐ|与声母相拼时通常较短
u|韵母|双唇收圆，舌位后部抬高，气流集中。|乌 wū；路 lù；鼓 gǔ|与 ü 的舌位相同但唇形不同
ü|韵母|舌尖抵住下齿，舌面前部抬高，双唇收圆。|迂 yū；女 nǚ；绿 lǜ|键盘输入常写作 v
ai|韵母|由 a 滑向 i，前音响亮，后音较轻。|爱 ài；白 bái；来 lái|不要读成两个独立音节
ei|韵母|由 e 滑向 i，前音响亮，后音较轻。|诶 ēi；黑 hēi；雷 léi|与 ai 对比口形
ui|韵母|是 uei 的缩写，由 u 滑向 ei。|微 wēi；水 shuǐ；对 duì|实际发音不要读成 u-i
ao|韵母|由 a 滑向 o，前音响亮，后音收圆。|凹 āo；高 gāo；跑 pǎo|注意不是 a-o 两个音节
ou|韵母|由 o 滑向 u，双唇逐渐收圆。|欧 ōu；口 kǒu；走 zǒu|收音不要过紧
iu|韵母|是 iou 的缩写，由 i 滑向 ou。|优 yōu；九 jiǔ；留 liú|实际起点通常是 i
ie|韵母|由 i 滑向 ê，前音清楚，后音开口略大。|耶 yē；街 jiē；铁 tiě|不要把 e 读成 o
üe|韵母|由 ü 滑向 ê，双唇由圆逐渐展开。|约 yuē；决 jué；略 lüè|j、q、x 后 ü 上两点省略
er|韵母|特殊韵母，发 e 音时舌尖轻轻上卷。|儿 ér；二 èr；耳 ěr|不要把 r 读成英语卷舌音
an|韵母|由 a 滑向 n，收音时舌尖抵住上齿龈。|安 ān；看 kàn；山 shān|尾音 n 要到位
en|韵母|由 e 滑向 n，收音时舌尖抵住上齿龈。|恩 ēn；门 mén；人 rén|不要过度鼻音
in|韵母|由 i 滑向 n，前音清楚，鼻音收尾。|音 yīn；林 lín；心 xīn|与 ing 对比
un|韵母|uen 的缩写，由 u 滑向 en。|温 wēn；轮 lún；孙 sūn|实际起点是 u
ün|韵母|由 ü 滑向 n，双唇由圆到自然，鼻音收尾。|云 yún；寻 xún；群 qún|j、q、x 后写作 un
ang|韵母|由 a 滑向后鼻音 ng，口腔保持较开。|昂 áng；忙 máng；上 shàng|不要读成 an
eng|韵母|由 e 滑向后鼻音 ng，收音时舌根抬起。|鞥 ēng；冷 lěng；风 fēng|注意后鼻音
ing|韵母|由 i 滑向后鼻音 ng，前音清楚。|英 yīng；明 míng；听 tīng|不要读成 in
ong|韵母|由 o 滑向后鼻音 ng，双唇先收圆再自然。|嗡 wēng；红 hóng；龙 lóng|实际发音接近 ung
zhi|整体认读音节|整体读出，不拆成 zh 和 i 分别拼读。|只 zhǐ；知 zhī；纸 zhǐ|注意是翘舌音
chi|整体认读音节|整体读出，不拆成 ch 和 i 分别拼读。|吃 chī；池 chí；尺 chǐ|注意送气
shi|整体认读音节|整体读出，不拆成 sh 和 i 分别拼读。|诗 shī；十 shí；是 shì|注意翘舌和声调
ri|整体认读音节|整体读出，声带振动，不要加额外元音。|日 rì；入 rù|音节较短
zi|整体认读音节|整体读出，韵母实际接近特殊元音。|字 zì；子 zǐ；资 zī|舌尖平伸
ci|整体认读音节|整体读出，送气，不拆开拼。|次 cì；词 cí；辞 cí|典型例字为 词、辞、瓷
si|整体认读音节|整体读出，气流从舌尖窄缝通过。|四 sì；思 sī；死 sǐ|典型例字为 四、思、死
yi|整体认读音节|整体读出，不拆成 y 和 i。|一 yī；以 yǐ；意 yì|注意不同声调
wu|整体认读音节|整体读出，不拆成 w 和 u。|五 wǔ；无 wú；物 wù|圆唇清晰
yu|整体认读音节|整体读出，实际韵母是 ü。|鱼 yú；雨 yǔ；玉 yù|不要读成英语 you
ye|整体认读音节|整体读出，实际接近 ie。|夜 yè；也 yě；叶 yè|保持自然口形
yue|整体认读音节|整体读出，实际接近 üe。|月 yuè；越 yuè；约 yuē|双唇由圆到展
yuan|整体认读音节|整体读出，实际接近 üan。|圆 yuán；远 yuǎn；园 yuán|不要读成 y-u-an
yin|整体认读音节|整体读出，实际接近 in。|音 yīn；银 yín；引 yǐn|前鼻音收尾
yun|整体认读音节|整体读出，实际接近 ün。|云 yún；允 yǔn|ü 在 y 后省略两点
ying|整体认读音节|整体读出，实际接近 ing。|英 yīng；影 yǐng；硬 yìng|后鼻音收尾
第一声 ˉ|声调|高而平，声带保持较紧，音高基本不变。|妈 mā；天 tiān；山 shān|像平稳的高音线
第二声 ˊ|声调|由中音快速升到高音，声带逐渐加紧。|麻 má；田 tián；明 míng|像疑问句的上扬
第三声 ˇ|声调|通常先降后升；语流中常读成低降调。|马 mǎ；好 hǎo；老 lǎo|单念时降升，连读常变调
第四声 ˋ|声调|由高音快速下降到低音，短促有力。|骂 mà；大 dà；树 shù|下降不要拖长
轻声 ·|声调|又轻又短，没有固定调值，取决于前一音节。|妈妈 māma；桌子 zhuōzi；的 de|不标数字调号
a|常用音节|单韵母音节，口腔打开，按声调变化。|阿 ā；啊 ā；大 dà 中含 a|先练稳 a 的口形
o|常用音节|圆唇单韵母音节，常见于模拟语气词。|哦 ó；噢 ō；喔 ō|日常多以语气词出现
e|常用音节|单韵母音节，嘴角微展，不卷舌。|饿 è；鹅 é；恶 è|与韵母 e 口形一致
ai|常用音节|双元音音节，前音响亮。|爱 ài；矮 ǎi；哎 āi|由 a 滑向 i
an|常用音节|前鼻音音节，舌尖抵上齿龈收尾。|安 ān；岸 àn；暗 àn|不要丢 n
ang|常用音节|后鼻音音节，口腔较开。|昂 áng；盎 àng|与 an 对比
ao|常用音节|双元音音节，前长后短。|凹 āo；袄 ǎo；傲 ào|收音圆唇
ba|常用音节|b 加 a，双唇爆破后接响亮元音。|八 bā；爸 bà；把 bǎ|b 不送气
bai|常用音节|b 加 ai，注意复合韵母滑动。|白 bái；百 bǎi；败 bài|不要拆成 b-a-i
ban|常用音节|b 加 an，前鼻音收尾。|班 bān；半 bàn；办 bàn|n 收音清楚
bang|常用音节|b 加 ang，后鼻音收尾。|帮 bāng；棒 bàng；磅 bàng|舌根抬起
bao|常用音节|b 加 ao，双唇先爆破再收圆。|包 bāo；饱 bǎo；报 bào|ao 不要读断
bei|常用音节|b 加 ei，前音响亮。|北 běi；杯 bēi；被 bèi|与 bai 对比
ben|常用音节|b 加 en，前鼻音收尾。|本 běn；奔 bēn；笨 bèn|本读 běn
beng|常用音节|b 加 eng，后鼻音收尾。|崩 bēng；蹦 bèng|不要读成 ben
bian|常用音节|ian 的缩写，实际接近 ien。|边 biān；变 biàn；扁 biǎn|前鼻音收尾
biao|常用音节|b 加 iao，复合韵母滑动。|标 biāo；表 biǎo|iao 前音响亮
bie|常用音节|b 加 ie，口腔由窄到稍开。|别 bié；憋 biē|不要读成 b-i-e
bing|常用音节|b 加 ing，后鼻音收尾。|冰 bīng；病 bìng|与 bin 对比
bo|常用音节|b 加 o，双唇收圆。|波 bō；博 bó；播 bō|实际 o 接近 uo
bu|常用音节|b 加 u，双唇收圆。|不 bù；布 bù；步 bù|保持圆唇
ca|常用音节|c 加 a，舌尖平伸，送气。|擦 cā；才 cái|不要翘舌
cai|常用音节|c 加 ai，舌尖平伸，送气。|菜 cài；猜 cāi|前音响亮
can|常用音节|c 加 an，前鼻音收尾。|餐 cān；残 cán|舌尖平伸
cang|常用音节|c 加 ang，后鼻音收尾。|仓 cāng；藏 cáng|与 can 对比
cao|常用音节|c 加 ao，收尾圆唇。|草 cǎo；操 cāo|不要读成 c-a-o
ce|常用音节|c 加 e，舌尖平伸。|册 cè；侧 cè|e 不卷舌
cen|常用音节|c 加 en，前鼻音收尾。|参 cēn；岑 cén|日常使用较少
ceng|常用音节|c 加 eng，后鼻音收尾。|层 céng；曾 céng|不要读成 cen
cha|常用音节|ch 加 a，舌尖上翘，送气。|茶 chá；查 chá；叉 chā|与 ca 对比
chai|常用音节|ch 加 ai，舌尖上翘，送气。|柴 chái；拆 chāi|前音响亮
chan|常用音节|ch 加 an，前鼻音收尾。|产 chǎn；缠 chán|舌尖上翘
chang|常用音节|ch 加 ang，后鼻音收尾。|长 cháng；场 chǎng|口腔保持较开
chao|常用音节|ch 加 ao，先送气再圆唇。|超 chāo；吵 chǎo|不要吞掉尾音
che|常用音节|ch 加 e，舌尖上翘。|车 chē；撤 chè|e 不卷舌
chen|常用音节|ch 加 en，前鼻音收尾。|陈 chén；趁 chèn|n 收音清楚
cheng|常用音节|ch 加 eng，后鼻音收尾。|成 chéng；城 chéng|与 chen 对比
chi|常用音节|整体音节，舌尖上翘，送气。|吃 chī；迟 chí；齿 chǐ|不要拆读
chong|常用音节|ch 加 ong，后鼻音收尾。|冲 chōng；重 chóng|双唇先圆再自然
chu|常用音节|ch 加 u，舌尖上翘，圆唇。|出 chū；除 chú；处 chù|与 qu 区分
chuan|常用音节|ch 加 uan，复合韵母，口腔渐收。|穿 chuān；船 chuán|uan 滑动自然
chuang|常用音节|ch 加 uang，后鼻音收尾。|窗 chuāng；床 chuáng|uang 前音响亮
chui|常用音节|ch 加 ui，实际接近 chuei。|吹 chuī；垂 chuí|ui 不要拆读
chun|常用音节|ch 加 un，实际接近 chuen。|春 chūn；纯 chún|前鼻音收尾
chuo|常用音节|ch 加 uo，双唇先圆再稍开。|戳 chuō；绰 chuò|不要读成 chu
ci|常用音节|整体音节，舌尖平伸，送气。|次 cì；词 cí；此 cǐ|与 chi 对比
cong|常用音节|c 加 ong，后鼻音收尾。|从 cóng；匆 cōng|双唇先圆
cu|常用音节|c 加 u，舌尖平伸，圆唇。|粗 cū；醋 cù|不要翘舌
cuan|常用音节|c 加 uan，复合韵母。|窜 cuàn；蹿 cuān|uan 自然滑动
cui|常用音节|c 加 ui，实际接近 cuei。|催 cuī；脆 cuì|ui 不拆读
cun|常用音节|c 加 un，前鼻音收尾。|村 cūn；存 cún|实际接近 cuen
cuo|常用音节|c 加 uo，圆唇后口腔稍开。|错 cuò；措 cuò|不要读成 co
da|常用音节|d 加 a，不送气。|大 dà；打 dǎ；达 dá|与 ta 对比
dai|常用音节|d 加 ai，前音响亮。|大 dài；带 dài；待 dài|注意多音字
dan|常用音节|d 加 an，前鼻音收尾。|单 dān；担 dān；胆 dǎn|n 收音清楚
dang|常用音节|d 加 ang，后鼻音收尾。|当 dāng；党 dǎng|口腔较开
dao|常用音节|d 加 ao，收尾圆唇。|到 dào；道 dào；倒 dǎo|不要读断
de|常用音节|d 加 e，常见结构助词读轻声。|的 de；得 dé；德 dé|注意轻声用法
deng|常用音节|d 加 eng，后鼻音收尾。|等 děng；灯 dēng|与 den 对比
di|常用音节|d 加 i，舌尖抵上齿龈。|低 dī；第 dì；地 dì|i 清晰
dian|常用音节|d 加 ian，前鼻音收尾。|点 diǎn；电 diàn；店 diàn|ian 自然滑动
diao|常用音节|d 加 iao，前音响亮。|调 diào；掉 diào；钓 diào|iao 不拆读
die|常用音节|d 加 ie，口形由窄到稍开。|跌 diē；蝶 dié|不要加多余元音
ding|常用音节|d 加 ing，后鼻音收尾。|定 dìng；丁 dīng|与 din 对比
diu|常用音节|d 加 iu，实际接近 diou。|丢 diū|音节较短
dong|常用音节|d 加 ong，后鼻音收尾。|东 dōng；动 dòng；懂 dǒng|双唇先圆
dou|常用音节|d 加 ou，双唇逐渐收圆。|都 dōu；斗 dǒu；豆 dòu|ou 不拆读
du|常用音节|d 加 u，圆唇清晰。|读 dú；度 dù；独 dú|不要读成英语 do
duan|常用音节|d 加 uan，复合韵母。|段 duàn；短 duǎn；断 duàn|uan 自然滑动
dui|常用音节|d 加 ui，实际接近 duei。|对 duì；队 duì|ui 不拆读
dun|常用音节|d 加 un，前鼻音收尾。|吨 dūn；盾 dǔn；顿 dùn|实际接近 duen
duo|常用音节|d 加 uo，双唇先圆再稍开。|多 duō；躲 duǒ；朵 duǒ|多读 duō
fa|常用音节|f 加 a，上齿触下唇。|发 fā；法 fǎ；罚 fá|唇齿音清楚
fan|常用音节|f 加 an，前鼻音收尾。|饭 fàn；反 fǎn；翻 fān|不要丢 n
fang|常用音节|f 加 ang，后鼻音收尾。|方 fāng；房 fáng|口腔较开
fei|常用音节|f 加 ei，唇齿音后接复合韵母。|飞 fēi；肥 féi；费 fèi|ei 不拆读
fen|常用音节|f 加 en，前鼻音收尾。|分 fēn；粉 fěn；奋 fèn|n 收音清楚
feng|常用音节|f 加 eng，后鼻音收尾。|风 fēng；缝 féng|与 fen 对比
fo|常用音节|f 加 o，双唇收圆。|佛 fó|日常使用较少
fou|常用音节|f 加 ou，双唇收圆。|否 fǒu|ou 不拆读
fu|常用音节|f 加 u，唇齿音后圆唇。|服 fú；福 fú；父 fù|不要读成 f-ü
ga|常用音节|g 加 a，舌根不送气。|嘎 gā；尬 gà|日常使用较少
gai|常用音节|g 加 ai，前音响亮。|该 gāi；改 gǎi|ai 不拆读
gan|常用音节|g 加 an，前鼻音收尾。|干 gān；感 gǎn；敢 gǎn|多音字注意读音
gang|常用音节|g 加 ang，后鼻音收尾。|刚 gāng；钢 gāng|口腔较开
gao|常用音节|g 加 ao，收尾圆唇。|高 gāo；告 gào|ao 不拆读
ge|常用音节|g 加 e，舌根抬起。|哥 gē；个 gè；各 gè|e 不卷舌
gei|常用音节|g 加 ei，口语常用。|给 gěi|ei 不拆读
gen|常用音节|g 加 en，前鼻音收尾。|根 gēn；跟 gēn|n 收音清楚
geng|常用音节|g 加 eng，后鼻音收尾。|更 gèng；耕 gēng|与 gen 对比
gong|常用音节|g 加 ong，后鼻音收尾。|工 gōng；公 gōng；共 gòng|双唇先圆
gou|常用音节|g 加 ou，双唇收圆。|狗 gǒu；够 gòu|ou 不拆读
gu|常用音节|g 加 u，舌根抬起后圆唇。|古 gǔ；故 gù；骨 gǔ|不要读成 g-ü
gua|常用音节|g 加 ua，复合韵母。|瓜 guā；挂 guà；刮 guā|ua 自然滑动
guai|常用音节|g 加 uai，复合韵母。|怪 guài；乖 guāi|uai 不拆读
guan|常用音节|g 加 uan，前鼻音收尾。|关 guān；管 guǎn；惯 guàn|uan 自然滑动
guang|常用音节|g 加 uang，后鼻音收尾。|光 guāng；广 guǎng|口腔保持较开
gui|常用音节|g 加 ui，实际接近 guei。|贵 guì；归 guī；鬼 guǐ|ui 不拆读
gun|常用音节|g 加 un，前鼻音收尾。|滚 gǔn；棍 gùn|实际接近 guen
guo|常用音节|g 加 uo，圆唇后稍开。|国 guó；过 guò；果 guǒ|不要读成 go
ha|常用音节|h 加 a，舌根接近软腭。|哈 hā；蛤 há|口语中常见
hai|常用音节|h 加 ai，前音响亮。|海 hǎi；还 hái|ai 不拆读
han|常用音节|h 加 an，前鼻音收尾。|汉 hàn；含 hán；喊 hǎn|n 收音清楚
hang|常用音节|h 加 ang，后鼻音收尾。|行 háng；航 háng|多音字注意语境
hao|常用音节|h 加 ao，收尾圆唇。|好 hǎo；号 hào|ao 不拆读
he|常用音节|h 加 e，舌根接近软腭。|和 hé；河 hé；喝 hē|多音字常见
hei|常用音节|h 加 ei，唇形自然。|黑 hēi|ei 不拆读
hen|常用音节|h 加 en，前鼻音收尾。|很 hěn；恨 hèn|n 收音清楚
heng|常用音节|h 加 eng，后鼻音收尾。|横 héng；恒 héng|与 hen 对比
hong|常用音节|h 加 ong，后鼻音收尾。|红 hóng；洪 hóng|双唇先圆
hou|常用音节|h 加 ou，双唇收圆。|后 hòu；厚 hòu|ou 不拆读
hu|常用音节|h 加 u，舌根接近软腭后圆唇。|湖 hú；虎 hǔ；护 hù|不要读成 h-ü
hua|常用音节|h 加 ua，复合韵母。|花 huā；画 huà；话 huà|ua 自然滑动
huai|常用音节|h 加 uai，复合韵母。|坏 huài；怀 huái|uai 不拆读
huan|常用音节|h 加 uan，前鼻音收尾。|欢 huān；环 huán；换 huàn|uan 自然滑动
huang|常用音节|h 加 uang，后鼻音收尾。|黄 huáng；慌 huāng|口腔保持较开
hui|常用音节|h 加 ui，实际接近 huei。|会 huì；回 huí；灰 huī|ui 不拆读
hun|常用音节|h 加 un，前鼻音收尾。|混 hùn；婚 hūn|实际接近 huen
huo|常用音节|h 加 uo，圆唇后稍开。|火 huǒ；或 huò|不要读成 ho
ji|常用音节|j 加 i，舌面前部抬起。|机 jī；几 jǐ；记 jì|与 zi 区分
jia|常用音节|j 加 ia，复合韵母。|家 jiā；假 jiǎ；价 jià|ia 自然滑动
jian|常用音节|j 加 ian，前鼻音收尾。|见 jiàn；间 jiān；简 jiǎn|ian 自然滑动
jiang|常用音节|j 加 iang，后鼻音收尾。|讲 jiǎng；将 jiāng|口腔保持较开
jiao|常用音节|j 加 iao，前音响亮。|叫 jiào；教 jiào；角 jiǎo|iao 不拆读
jie|常用音节|j 加 ie，口形由窄到稍开。|街 jiē；姐 jiě；界 jiè|ie 不拆读
jin|常用音节|j 加 in，前鼻音收尾。|进 jìn；金 jīn；近 jìn|与 jing 对比
jing|常用音节|j 加 ing，后鼻音收尾。|京 jīng；静 jìng；经 jīng|舌根抬起
jiong|常用音节|j 加 iong，后鼻音收尾。|窘 jiǒng|日常使用较少
jiu|常用音节|j 加 iu，实际接近 jiou。|九 jiǔ；久 jiǔ；酒 jiǔ|iu 不拆读
ju|常用音节|j 加 ü，键盘常写 ju。|句 jù；局 jú；举 jǔ|ü 上两点省略
juan|常用音节|j 加 üan，前鼻音收尾。|卷 juǎn；倦 juàn|uan 中 u 实际为 ü
jue|常用音节|j 加 üe，圆唇后展唇。|觉 jué；决 jué|üe 不拆读
jun|常用音节|j 加 ün，前鼻音收尾。|军 jūn；俊 jùn|ün 上两点省略
ka|常用音节|k 加 a，舌根送气。|卡 kǎ；咖 kā|与 ga 对比
kai|常用音节|k 加 ai，前音响亮。|开 kāi；凯 kǎi；慨 kǎi|开读 kāi
kan|常用音节|k 加 an，前鼻音收尾。|看 kàn；刊 kān|n 收音清楚
kang|常用音节|k 加 ang，后鼻音收尾。|康 kāng；抗 kàng|口腔较开
kao|常用音节|k 加 ao，收尾圆唇。|考 kǎo；靠 kào|ao 不拆读
ke|常用音节|k 加 e，舌根抬起。|科 kē；可 kě；客 kè|e 不卷舌
ken|常用音节|k 加 en，前鼻音收尾。|肯 kěn；啃 kěn|n 收音清楚
keng|常用音节|k 加 eng，后鼻音收尾。|坑 kēng|与 ken 对比
kong|常用音节|k 加 ong，后鼻音收尾。|空 kōng；孔 kǒng|双唇先圆
kou|常用音节|k 加 ou，双唇收圆。|口 kǒu|ou 不拆读
ku|常用音节|k 加 u，舌根抬起后圆唇。|苦 kǔ；库 kù|不要读成 k-ü
kua|常用音节|k 加 ua，复合韵母。|夸 kuā；跨 kuà|ua 自然滑动
kuai|常用音节|k 加 uai，复合韵母。|快 kuài；块 kuài|uai 不拆读
kuan|常用音节|k 加 uan，前鼻音收尾。|宽 kuān；款 kuǎn|uan 自然滑动
kuang|常用音节|k 加 uang，后鼻音收尾。|框 kuàng；狂 kuáng|口腔保持较开
kui|常用音节|k 加 ui，实际接近 kuei。|亏 kuī；愧 kuì|ui 不拆读
kun|常用音节|k 加 un，前鼻音收尾。|困 kùn；昆 kūn|实际接近 kuen
kuo|常用音节|k 加 uo，圆唇后稍开。|阔 kuò；扩 kuò|不要读成 ko
la|常用音节|l 加 a，气流从舌两侧通过。|拉 lā；辣 là|与 na 对比
lai|常用音节|l 加 ai，前音响亮。|来 lái；赖 lài|ai 不拆读
lan|常用音节|l 加 an，前鼻音收尾。|蓝 lán；懒 lǎn|n 收音清楚
lang|常用音节|l 加 ang，后鼻音收尾。|郎 láng；浪 làng|口腔较开
lao|常用音节|l 加 ao，收尾圆唇。|老 lǎo；劳 láo|ao 不拆读
le|常用音节|l 加 e，常见助词读轻声。|了 le；乐 lè|注意轻声用法
lei|常用音节|l 加 ei，唇形自然。|累 lèi；雷 léi|ei 不拆读
leng|常用音节|l 加 eng，后鼻音收尾。|冷 lěng|与 len 对比
li|常用音节|l 加 i，舌尖抵上齿龈。|里 lǐ；力 lì；立 lì|i 清晰
lia|常用音节|l 加 ia，复合韵母。|俩 liǎ|ia 自然滑动
lian|常用音节|l 加 ian，前鼻音收尾。|连 lián；脸 liǎn；练 liàn|ian 自然滑动
liang|常用音节|l 加 iang，后鼻音收尾。|两 liǎng；亮 liàng|口腔保持较开
liao|常用音节|l 加 iao，前音响亮。|了 liǎo；料 liào|多音字注意读音
lie|常用音节|l 加 ie，口形由窄到稍开。|列 liè；烈 liè|ie 不拆读
lin|常用音节|l 加 in，前鼻音收尾。|林 lín；临 lín|与 ling 对比
ling|常用音节|l 加 ing，后鼻音收尾。|领 lǐng；零 líng|舌根抬起
liu|常用音节|l 加 iu，实际接近 liou。|六 liù；留 liú|iu 不拆读
long|常用音节|l 加 ong，后鼻音收尾。|龙 lóng；笼 lóng|双唇先圆
lou|常用音节|l 加 ou，双唇收圆。|楼 lóu；漏 lòu|ou 不拆读
lu|常用音节|l 加 u，圆唇清晰。|路 lù；陆 lù；露 lù|不要读成 l-ü
lü|常用音节|l 加 ü，双唇收圆，键盘输入常写作 lv。|绿 lǜ；旅 lǚ|与 lu 舌位相同唇形不同
luan|常用音节|l 加 uan，复合韵母。|乱 luàn|uan 自然滑动
lüe|常用音节|l 加 üe，键盘输入常写作 lve。|略 lüè|üe 不拆读
lun|常用音节|l 加 un，前鼻音收尾。|论 lùn；轮 lún|实际接近 luen
luo|常用音节|l 加 uo，圆唇后稍开。|落 luò；罗 luó|不要读成 lo
ma|常用音节|m 加 a，双唇鼻腔音起头。|妈 mā；马 mǎ；骂 mà|声调练习常用音节
mai|常用音节|m 加 ai，前音响亮。|买 mǎi；卖 mài|ai 不拆读
man|常用音节|m 加 an，前鼻音收尾。|满 mǎn；慢 màn|n 收音清楚
mang|常用音节|m 加 ang，后鼻音收尾。|忙 máng|口腔较开
mao|常用音节|m 加 ao，收尾圆唇。|猫 māo；毛 máo|ao 不拆读
me|常用音节|m 加 e，常见语气词。|么 me|口语中使用频繁
mei|常用音节|m 加 ei，唇形自然。|没 méi；美 měi；每 měi|ei 不拆读
men|常用音节|m 加 en，前鼻音收尾。|门 mén；们 men|们常读轻声
meng|常用音节|m 加 eng，后鼻音收尾。|梦 mèng；猛 měng|与 men 对比
mi|常用音节|m 加 i，双唇起头后展唇。|米 mǐ；秘 mì；迷 mí|i 清晰
mian|常用音节|m 加 ian，前鼻音收尾。|面 miàn；棉 mián|ian 自然滑动
miao|常用音节|m 加 iao，前音响亮。|苗 miáo；秒 miǎo|iao 不拆读
mie|常用音节|m 加 ie，口形由窄到稍开。|灭 miè|ie 不拆读
min|常用音节|m 加 in，前鼻音收尾。|民 mín|与 ming 对比
ming|常用音节|m 加 ing，后鼻音收尾。|明 míng；名 míng|舌根抬起
miu|常用音节|m 加 iu，实际接近 miou。|谬 miù|iu 不拆读
mo|常用音节|m 加 o，实际接近 muo。|摸 mō；末 mò；莫 mò|o 前通常带 u 色彩
mou|常用音节|m 加 ou，双唇收圆。|某 mǒu|ou 不拆读
mu|常用音节|m 加 u，圆唇清晰。|木 mù；母 mǔ；目 mù|不要读成 m-ü
na|常用音节|n 加 a，舌尖抵上齿龈。|那 nà；拿 ná|与 la 对比
nai|常用音节|n 加 ai，前音响亮。|奶 nǎi；耐 nài|ai 不拆读
nan|常用音节|n 加 an，前鼻音收尾。|南 nán；难 nán|n 收音清楚
nang|常用音节|n 加 ang，后鼻音收尾。|囊 náng|日常使用较少
nao|常用音节|n 加 ao，收尾圆唇。|脑 nǎo|ao 不拆读
ne|常用音节|n 加 e，常见语气词。|呢 ne|口语中使用频繁
nei|常用音节|n 加 ei，唇形自然。|内 nèi|ei 不拆读
nen|常用音节|n 加 en，前鼻音收尾。|嫩 nèn|n 收音清楚
neng|常用音节|n 加 eng，后鼻音收尾。|能 néng|与 nen 对比
ni|常用音节|n 加 i，舌尖抵上齿龈。|你 nǐ；泥 ní；逆 nì|你读 nǐ
nian|常用音节|n 加 ian，前鼻音收尾。|年 nián；念 niàn|ian 自然滑动
niang|常用音节|n 加 iang，后鼻音收尾。|娘 niáng；酿 niàng|口腔保持较开
niao|常用音节|n 加 iao，前音响亮。|鸟 niǎo|iao 不拆读
nie|常用音节|n 加 ie，口形由窄到稍开。|捏 niē|ie 不拆读
nin|常用音节|n 加 in，前鼻音收尾。|您 nín|口语常用
ning|常用音节|n 加 ing，后鼻音收尾。|宁 níng|舌根抬起
niu|常用音节|n 加 iu，实际接近 niou。|牛 niú|iu 不拆读
nong|常用音节|n 加 ong，后鼻音收尾。|农 nóng|双唇先圆
nu|常用音节|n 加 u，圆唇清晰。|努 nǔ；怒 nù|与 nü 对比
nü|常用音节|n 加 ü，键盘输入常写作 nv。|女 nǚ|双唇收圆
nuan|常用音节|n 加 uan，复合韵母。|暖 nuǎn|uan 自然滑动
nüe|常用音节|n 加 üe，键盘输入常写作 nve。|虐 nüè|üe 不拆读
nuo|常用音节|n 加 uo，圆唇后稍开。|诺 nuò|不要读成 no
o|常用音节|圆唇单韵母音节，口形稳定。|哦 ó；噢 ō|语气词常用
ou|常用音节|双元音音节，双唇逐渐收圆。|欧 ōu；偶 ǒu|ou 不拆读
pa|常用音节|p 加 a，双唇送气。|怕 pà；爬 pá|与 ba 对比
pai|常用音节|p 加 ai，前音响亮。|排 pái；牌 pái|ai 不拆读
pan|常用音节|p 加 an，前鼻音收尾。|判 pàn；盘 pán|n 收音清楚
pang|常用音节|p 加 ang，后鼻音收尾。|旁 páng|口腔较开
pao|常用音节|p 加 ao，收尾圆唇。|跑 pǎo；泡 pào|ao 不拆读
pei|常用音节|p 加 ei，唇形自然。|配 pèi；陪 péi|ei 不拆读
pen|常用音节|p 加 en，前鼻音收尾。|喷 pēn|n 收音清楚
peng|常用音节|p 加 eng，后鼻音收尾。|朋 péng；碰 pèng|与 pen 对比
pi|常用音节|p 加 i，双唇送气。|皮 pí；批 pī；屁 pì|i 清晰
pian|常用音节|p 加 ian，前鼻音收尾。|片 piàn；偏 piān|ian 自然滑动
piao|常用音节|p 加 iao，前音响亮。|票 piào；飘 piāo|iao 不拆读
pie|常用音节|p 加 ie，口形由窄到稍开。|撇 piē；瞥 piē|ie 不拆读
pin|常用音节|p 加 in，前鼻音收尾。|品 pǐn|与 ping 对比
ping|常用音节|p 加 ing，后鼻音收尾。|平 píng；瓶 píng|舌根抬起
po|常用音节|p 加 o，实际接近 puo。|坡 pō；破 pò|o 前通常带 u 色彩
pou|常用音节|p 加 ou，双唇收圆。|剖 pōu|ou 不拆读
pu|常用音节|p 加 u，双唇送气后圆唇。|普 pǔ；铺 pū|不要读成 p-ü
qi|常用音节|q 加 i，舌面前部送气。|七 qī；起 qǐ；气 qì|与 ji 对比
qia|常用音节|q 加 ia，复合韵母。|恰 qià|ia 自然滑动
qian|常用音节|q 加 ian，前鼻音收尾。|前 qián；钱 qián；千 qiān|ian 自然滑动
qiang|常用音节|q 加 iang，后鼻音收尾。|强 qiáng；枪 qiāng|口腔保持较开
qiao|常用音节|q 加 iao，前音响亮。|桥 qiáo；巧 qiǎo|iao 不拆读
qie|常用音节|q 加 ie，口形由窄到稍开。|且 qiě；切 qiè|ie 不拆读
qin|常用音节|q 加 in，前鼻音收尾。|亲 qīn；琴 qín|与 qing 对比
qing|常用音节|q 加 ing，后鼻音收尾。|清 qīng；请 qǐng|舌根抬起
qiong|常用音节|q 加 iong，后鼻音收尾。|穷 qióng|日常使用较少
qiu|常用音节|q 加 iu，实际接近 qiou。|秋 qiū；求 qiú|iu 不拆读
qu|常用音节|q 加 ü，键盘常写 qu。|去 qù；取 qǔ；区 qū|ü 上两点省略
quan|常用音节|q 加 üan，前鼻音收尾。|全 quán；权 quán|uan 中 u 实际为 ü
que|常用音节|q 加 üe，圆唇后展唇。|却 què；确 què|üe 不拆读
qun|常用音节|q 加 ün，前鼻音收尾。|群 qún|ün 上两点省略
ran|常用音节|r 加 an，舌尖上翘。|然 rán；染 rǎn|n 收音清楚
rang|常用音节|r 加 ang，后鼻音收尾。|让 ràng|口腔较开
rao|常用音节|r 加 ao，收尾圆唇。|绕 rào|ao 不拆读
re|常用音节|r 加 e，舌尖上翘，不卷舌。|热 rè|e 不卷舌
ren|常用音节|r 加 en，前鼻音收尾。|人 rén；认 rèn|n 收音清楚
reng|常用音节|r 加 eng，后鼻音收尾。|扔 rēng|与 ren 对比
ri|常用音节|整体音节，舌尖上翘，声带振动。|日 rì|不要读成英语 r
rong|常用音节|r 加 ong，后鼻音收尾。|容 róng；荣 róng|双唇先圆
rou|常用音节|r 加 ou，双唇收圆。|肉 ròu|ou 不拆读
ru|常用音节|r 加 u，舌尖上翘后圆唇。|如 rú；入 rù|不要读成 r-ü
ruan|常用音节|r 加 uan，复合韵母。|软 ruǎn|uan 自然滑动
rui|常用音节|r 加 ui，实际接近 ruei。|锐 ruì|ui 不拆读
run|常用音节|r 加 un，前鼻音收尾。|润 rùn|实际接近 ruen
ruo|常用音节|r 加 uo，圆唇后稍开。|若 ruò|不要读成 ro
sa|常用音节|s 加 a，舌尖平伸。|撒 sā；洒 sǎ|与 sha 对比
sai|常用音节|s 加 ai，前音响亮。|赛 sài；塞 sāi|ai 不拆读
san|常用音节|s 加 an，前鼻音收尾。|三 sān；散 sàn|n 收音清楚
sang|常用音节|s 加 ang，后鼻音收尾。|桑 sāng；丧 sàng|口腔较开
sao|常用音节|s 加 ao，收尾圆唇。|扫 sǎo|ao 不拆读
se|常用音节|s 加 e，舌尖平伸。|色 sè|e 不卷舌
sen|常用音节|s 加 en，前鼻音收尾。|森 sēn|n 收音清楚
seng|常用音节|s 加 eng，后鼻音收尾。|僧 sēng|日常使用较少
sha|常用音节|sh 加 a，舌尖上翘。|沙 shā；傻 shǎ|与 sa 对比
shai|常用音节|sh 加 ai，前音响亮。|晒 shài|ai 不拆读
shan|常用音节|sh 加 an，前鼻音收尾。|山 shān；善 shàn|n 收音清楚
shang|常用音节|sh 加 ang，后鼻音收尾。|上 shàng；商 shāng|口腔较开
shao|常用音节|sh 加 ao，收尾圆唇。|少 shǎo；烧 shāo|ao 不拆读
she|常用音节|sh 加 e，舌尖上翘。|设 shè；蛇 shé|e 不卷舌
shei|常用音节|sh 加 ei，口语常用。|谁 shéi|ei 不拆读
shen|常用音节|sh 加 en，前鼻音收尾。|深 shēn；身 shēn|n 收音清楚
sheng|常用音节|sh 加 eng，后鼻音收尾。|生 shēng；声 shēng|与 shen 对比
shi|常用音节|整体音节，舌尖上翘。|是 shì；十 shí；时 shí|不要拆读
shou|常用音节|sh 加 ou，双唇收圆。|手 shǒu；收 shōu|ou 不拆读
shu|常用音节|sh 加 u，舌尖上翘后圆唇。|书 shū；树 shù；叔 shū|书读 shū
shua|常用音节|sh 加 ua，复合韵母。|刷 shuā|ua 自然滑动
shuai|常用音节|sh 加 uai，复合韵母。|帅 shuài；甩 shuǎi|uai 不拆读
shuan|常用音节|sh 加 uan，前鼻音收尾。|栓 shuān|uan 自然滑动
shuang|常用音节|sh 加 uang，后鼻音收尾。|双 shuāng|口腔保持较开
shui|常用音节|sh 加 ui，实际接近 shuei。|水 shuǐ；睡 shuì|ui 不拆读
shun|常用音节|sh 加 un，前鼻音收尾。|顺 shùn|实际接近 shuen
shuo|常用音节|sh 加 uo，圆唇后稍开。|说 shuō|不要读成 sho
si|常用音节|整体音节，舌尖平伸。|四 sì；死 sǐ；思 sī|与 shi 对比
song|常用音节|s 加 ong，后鼻音收尾。|送 sòng；松 sōng|双唇先圆
sou|常用音节|s 加 ou，双唇收圆。|搜 sōu|ou 不拆读
su|常用音节|s 加 u，舌尖平伸后圆唇。|速 sù；素 sù|不要读成 s-ü
suan|常用音节|s 加 uan，复合韵母。|算 suàn；酸 suān|uan 自然滑动
sui|常用音节|s 加 ui，实际接近 suei。|岁 suì；虽 suī|ui 不拆读
sun|常用音节|s 加 un，前鼻音收尾。|孙 sūn|实际接近 suen
suo|常用音节|s 加 uo，圆唇后稍开。|所 suǒ|不要读成 so
ta|常用音节|t 加 a，舌尖送气。|他 tā；塔 tǎ；踏 tà|他读 tā
tai|常用音节|t 加 ai，前音响亮。|太 tài；台 tái|ai 不拆读
tan|常用音节|t 加 an，前鼻音收尾。|谈 tán；贪 tān；摊 tān|谈读 tán
tang|常用音节|t 加 ang，后鼻音收尾。|糖 táng；汤 tāng|口腔较开
tao|常用音节|t 加 ao，收尾圆唇。|套 tào；桃 táo|ao 不拆读
te|常用音节|t 加 e，舌尖送气。|特 tè|e 不卷舌
teng|常用音节|t 加 eng，后鼻音收尾。|疼 téng|与 ten 对比
ti|常用音节|t 加 i，舌尖送气。|题 tí；体 tǐ；提 tí|i 清晰
tian|常用音节|t 加 ian，前鼻音收尾。|天 tiān；田 tián|ian 自然滑动
tiao|常用音节|t 加 iao，前音响亮。|条 tiáo；跳 tiào|iao 不拆读
tie|常用音节|t 加 ie，口形由窄到稍开。|铁 tiě|ie 不拆读
ting|常用音节|t 加 ing，后鼻音收尾。|听 tīng；停 tíng|舌根抬起
tong|常用音节|t 加 ong，后鼻音收尾。|同 tóng；通 tōng|双唇先圆
tou|常用音节|t 加 ou，双唇收圆。|头 tóu|ou 不拆读
tu|常用音节|t 加 u，舌尖送气后圆唇。|图 tú；土 tǔ|不要读成 t-ü
tuan|常用音节|t 加 uan，复合韵母。|团 tuán|uan 自然滑动
tui|常用音节|t 加 ui，实际接近 tuei。|推 tuī；退 tuì|ui 不拆读
tun|常用音节|t 加 un，前鼻音收尾。|吞 tūn；屯 tún|实际接近 tuen
tuo|常用音节|t 加 uo，圆唇后稍开。|托 tuō；脱 tuō|不要读成 to
wa|常用音节|w 加 a，实际起点接近 u。|挖 wā；娃 wá|ua 自然滑动
wai|常用音节|w 加 uai，复合韵母。|外 wài|uai 不拆读
wan|常用音节|w 加 uan，前鼻音收尾。|晚 wǎn；完 wán|uan 自然滑动
wang|常用音节|w 加 uang，后鼻音收尾。|王 wáng；网 wǎng|口腔保持较开
wei|常用音节|w 加 ui，实际接近 wuei。|为 wèi；位 wèi；围 wéi|ui 不拆读
wen|常用音节|w 加 en，实际起点接近 u。|问 wèn；文 wén|n 收音清楚
weng|常用音节|w 加 eng，后鼻音收尾。|翁 wēng|与 wen 对比
wo|常用音节|w 加 uo，圆唇后稍开。|我 wǒ|不要读成 wo 的英语音
wu|常用音节|整体音节，圆唇清晰。|五 wǔ；无 wú；物 wù|不要拆读
xi|常用音节|x 加 i，舌面前部摩擦。|西 xī；习 xí；细 xì|西读 xī
xia|常用音节|x 加 ia，复合韵母。|下 xià；夏 xià|ia 自然滑动
xian|常用音节|x 加 ian，前鼻音收尾。|先 xiān；现 xiàn|ian 自然滑动
xiang|常用音节|x 加 iang，后鼻音收尾。|想 xiǎng；向 xiàng|口腔保持较开
xiao|常用音节|x 加 iao，前音响亮。|小 xiǎo；笑 xiào|iao 不拆读
xie|常用音节|x 加 ie，口形由窄到稍开。|写 xiě；些 xiē|ie 不拆读
xin|常用音节|x 加 in，前鼻音收尾。|心 xīn；新 xīn|与 xing 对比
xing|常用音节|x 加 ing，后鼻音收尾。|行 xíng；星 xīng|舌根抬起
xiong|常用音节|x 加 iong，后鼻音收尾。|兄 xiōng；熊 xióng|日常使用较少
xiu|常用音节|x 加 iu，实际接近 xiou。|修 xiū；休 xiū|iu 不拆读
xu|常用音节|x 加 ü，键盘常写 xu。|许 xǔ；需 xū|ü 上两点省略
xuan|常用音节|x 加 üan，前鼻音收尾。|选 xuǎn；宣 xuān|uan 中 u 实际为 ü
xue|常用音节|x 加 üe，圆唇后展唇。|学 xué；雪 xuě|üe 不拆读
xun|常用音节|x 加 ün，前鼻音收尾。|寻 xún；训 xùn|ün 上两点省略
ya|常用音节|y 加 ia，实际起点为 i。|牙 yá；亚 yà|ia 自然滑动
yan|常用音节|y 加 ian，前鼻音收尾。|眼 yǎn；烟 yān|ian 自然滑动
yang|常用音节|y 加 iang，后鼻音收尾。|羊 yáng；样 yàng|口腔保持较开
yao|常用音节|y 加 iao，前音响亮。|要 yào；药 yào|iao 不拆读
ye|常用音节|整体音节，实际接近 ie。|也 yě；夜 yè|ie 不拆读
yi|常用音节|整体音节，不拆成 y 和 i。|一 yī；以 yǐ；意 yì|声调练习常用
yin|常用音节|整体音节，前鼻音收尾。|音 yīn；银 yín|in 不拆读
ying|常用音节|整体音节，后鼻音收尾。|英 yīng；影 yǐng|ing 不拆读
yo|常用音节|y 加 o，口语中常见。|哟 yō|日常使用较少
yong|常用音节|y 加 ong，后鼻音收尾。|用 yòng；永 yǒng|双唇先圆
you|常用音节|y 加 ou，实际起点为 i。|有 yǒu；又 yòu|ou 不拆读
yu|常用音节|整体音节，实际韵母为 ü。|鱼 yú；雨 yǔ；玉 yù|不要读成英语 you
yuan|常用音节|整体音节，实际接近 üan。|远 yuǎn；圆 yuán|uan 中 u 实际为 ü
yue|常用音节|整体音节，实际接近 üe。|月 yuè；越 yuè|üe 不拆读
yun|常用音节|整体音节，实际接近 ün。|云 yún|ün 不拆读
za|常用音节|z 加 a，舌尖平伸。|杂 zá|与 zha 对比
zai|常用音节|z 加 ai，前音响亮。|在 zài；再 zài|ai 不拆读
zan|常用音节|z 加 an，前鼻音收尾。|赞 zàn|n 收音清楚
zang|常用音节|z 加 ang，后鼻音收尾。|藏 zàng|口腔较开
zao|常用音节|z 加 ao，收尾圆唇。|早 zǎo；造 zào|ao 不拆读
ze|常用音节|z 加 e，舌尖平伸。|则 zé|e 不卷舌
zei|常用音节|z 加 ei，唇形自然。|贼 zéi|ei 不拆读
zen|常用音节|z 加 en，前鼻音收尾。|怎 zěn|n 收音清楚
zeng|常用音节|z 加 eng，后鼻音收尾。|增 zēng|与 zen 对比
zha|常用音节|zh 加 a，舌尖上翘。|炸 zhà；扎 zhā|与 za 对比
zhai|常用音节|zh 加 ai，前音响亮。|摘 zhāi|ai 不拆读
zhan|常用音节|zh 加 an，前鼻音收尾。|站 zhàn；展 zhǎn|n 收音清楚
zhang|常用音节|zh 加 ang，后鼻音收尾。|张 zhāng；长 zhǎng|口腔较开
zhao|常用音节|zh 加 ao，收尾圆唇。|找 zhǎo；照 zhào|ao 不拆读
zhe|常用音节|zh 加 e，舌尖上翘。|这 zhè；着 zhe|e 不卷舌
zhen|常用音节|zh 加 en，前鼻音收尾。|真 zhēn；镇 zhèn|n 收音清楚
zheng|常用音节|zh 加 eng，后鼻音收尾。|正 zhèng；争 zhēng|与 zhen 对比
zhi|常用音节|整体音节，舌尖上翘。|只 zhǐ；知 zhī；纸 zhǐ|不拆读
zhong|常用音节|zh 加 ong，后鼻音收尾。|中 zhōng；种 zhǒng|双唇先圆
zhou|常用音节|zh 加 ou，双唇收圆。|周 zhōu；州 zhōu|ou 不拆读
zhu|常用音节|zh 加 u，舌尖上翘后圆唇。|主 zhǔ；住 zhù；猪 zhū|不要读成 zh-ü
zhua|常用音节|zh 加 ua，复合韵母。|抓 zhuā|ua 自然滑动
zhuai|常用音节|zh 加 uai，复合韵母。|拽 zhuài|uai 不拆读
zhuan|常用音节|zh 加 uan，复合韵母。|转 zhuǎn；专 zhuān|uan 自然滑动
zhuang|常用音节|zh 加 uang，后鼻音收尾。|装 zhuāng；壮 zhuàng；撞 zhuàng|先发 zh，再滑向 uang
zhui|常用音节|zh 加 ui，实际接近 zhuei。|追 zhuī|ui 不拆读
zhun|常用音节|zh 加 un，前鼻音收尾。|准 zhǔn|实际接近 zhuen
zhuo|常用音节|zh 加 uo，圆唇后稍开。|桌 zhuō；着 zhuó|不要读成 zho
zi|常用音节|整体音节，舌尖平伸。|子 zǐ；字 zì；自 zì|与 zhi 对比
zong|常用音节|z 加 ong，后鼻音收尾。|总 zǒng；宗 zōng|双唇先圆
zou|常用音节|z 加 ou，双唇收圆。|走 zǒu|ou 不拆读
zu|常用音节|z 加 u，舌尖平伸后圆唇。|组 zǔ；足 zú|不要读成 z-ü
zuan|常用音节|z 加 uan，复合韵母。|钻 zuān|uan 自然滑动
zui|常用音节|z 加 ui，实际接近 zuei。|最 zuì；嘴 zuǐ|ui 不拆读
zun|常用音节|z 加 un，前鼻音收尾。|尊 zūn|实际接近 zuen
zuo|常用音节|z 加 uo，圆唇后稍开。|做 zuò；坐 zuò；左 zuǒ|不要读成 zo";
            var result = new List<Entry>();
            foreach (string line in raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = line.Split('|');
                if (p.Length < 5) throw new InvalidDataException("拼音数据格式错误：" + line);
                result.Add(new Entry(p[0].Trim(), p[1].Trim(), p[2].Trim(), p[3].Trim(), p[4].Trim()));
            }
            return result.ToArray();
        }
    }
}
