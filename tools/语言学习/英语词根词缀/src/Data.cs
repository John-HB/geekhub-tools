using System;
using System.Collections.Generic;
using System.IO;

namespace LanguageLookup
{
    public static class Data
    {
        public static readonly ToolConfig Config = new ToolConfig
        {
            Title = "英语词根词缀",
            FolderName = "英语词根词缀",
            Hint = "输入词根、词缀、含义或示例词",
            CategoryLabel = "类型",
            ColumnTitles = new string[] { "词根 / 词缀", "核心含义", "类型" },
            ColumnWidths = new int[] { 170, 280, 160 },
            FieldLabels = new string[] { "核心含义", "示例词", "记忆提示" },
            ShowCategoryTabs = false,
            CategoryTabs = new string[0],
            PrimaryFilterLabel = "类型",
            SecondaryFilterLabel = ""
        };

        public static Entry[] Load()
        {
            const string raw = @"agri|词根|田地；农业|agriculture 农业；agronomy 农学|把 agri 想成 agriculture 中的农田
ambul|词根|走；行走|ambulance 救护车；ambulate 行走|救护车是来回运送病人的车辆
ann|词根|年|annual 年度的；anniversary 周年纪念|一年一次即 annual
anthrop|词根|人；人类|anthropology 人类学；misanthrope 厌世者|anthropology 研究人类的学科
aqu|词根|水|aquarium 水族馆；aquatic 水生的|aquarium 是养水生动植物的容器
arch|词根|主要的；统治者|architect 建筑师；monarch 君主|architect 原指掌管建造的人
aster / astro|词根|星；天体|asterisk 星号；astronomy 天文学|astro 常见于天文词汇
audi|词根|听|audience 听众；audible 听得见的|audience 是听演讲或表演的人
bio|词根|生命；生物|biology 生物学；biography 传记|传记记录一个人的生命经历
cent|词根|百|century 世纪；percent 百分之|一百年为一世纪
chron|词根|时间|chronic 慢性的；chronology 年表|chronic 强调持续时间长
cid / cis|词根|切；杀|incision 切口；homicide 杀人|incision 是切入形成的切口
civ|词根|公民；城市|civil 公民的；civilization 文明|civil rights 即公民权利
cord|词根|心；心脏|cordial 热忱的；concord 和谐|cordial 原指温暖人心的
corp|词根|身体；团体|corporal 身体的；corpse 尸体；corporate 公司的|corporate 来自具有法人资格的团体
cred|词根|相信；信任|credit 信用；credible 可信的|能让人相信才可信
cruci|词根|十字；交叉|crucial 关键的；crucify 钉在十字架上|十字路口常引申为关键点
cult|词根|耕种；培养；崇拜|culture 文化；cultivate 培养；cult 崇拜|culture 原与耕种和培育有关
dent|词根|牙齿|dentist 牙医；dental 牙齿的|dentist 一眼可联想到牙医
dict|词根|说；讲述|dictate 口述；predict 预言；dictionary 词典|predict 是提前说出预测
duc / duct|词根|引导；带领|conduct 引导；educate 教育；product 产品|educate 原指把能力引导出来
fac / fact|词根|做；制作|factory 工厂；manufacture 制造；fact 事实|factory 是制造产品的场所
fer|词根|携带；带来|refer 提到；transfer 转移；fertile 肥沃的|transfer 是从一处带到另一处
form|词根|形状；形式|transform 变形；uniform 制服；inform 通知|uniform 是统一形式的服装
frag / fract|词根|打破；破碎|fragment 碎片；fracture 骨折；fragile 易碎的|fragile 是容易破碎的
geo|词根|土地；地球|geography 地理学；geology 地质学|geo 表示大地或地球
grad|词根|步；级|graduate 毕业；gradual 逐渐的|graduate 原指完成学业阶梯
graph|词根|写；画|photograph 照片；geography 地理学；autograph 签名|graph 常表示书写或记录系统
greg|词根|群；聚集|congregate 聚集；gregarious 爱交际的|gregarious 指喜欢群居的
ject|词根|投；掷|project 投射；reject 拒绝；inject 注射|reject 是投回去
lect|词根|选择；收集；读|select 选择；collect 收集；lecture 讲课|select 是从中挑选
loc|词根|地方|local 地方的；allocate 分配|local 与所在地有关
log|词根|言语；学科|dialogue 对话；biology 生物学；logic 逻辑|biology 中的 log 表示学科
manu|词根|手|manual 手工的；manufacture 制造|manual work 即体力手工劳动
meter / metr|词根|测量|thermometer 温度计；geometry 几何学|meter 表示测量工具或单位
mit / miss|词根|发送；放出|emit 发出；transmit 传输；mission 任务|transmit 是跨越空间发送
phon|词根|声音|telephone 电话；microphone 麦克风|telephone 把声音传到远方
port|词根|携带；运送|transport 运输；portable 便携的；airport 机场|portable 是便于携带的
pos / pon|词根|放置；放下|compose 组成；opposite 相反的；position 位置|compose 是把部分放在一起
scrib / script|词根|写|describe 描述；script 剧本；subscribe 订阅|describe 是写下对事物的说明
sens / sent|词根|感觉；知觉|sensitive 敏感的；consent 同意；resent 怨恨|consent 是共同感觉或赞同
spect|词根|看|inspect 检查；respect 尊重；expect 期待|inspect 是仔细查看
struct|词根|建造；构造|construct 建造；destroy 破坏；structure 结构|destroy 是反向拆毁
tele|词根|远|television 电视；telescope 望远镜|telescope 用来观察远处
terr|词根|土地；陆地|territory 领土；terrain 地形；Mediterranean 地中海|terrain 指地表形态
vac|词根|空|vacant 空的；vacation 假期|vacation 原是空出时间休息
ven / vent|词根|来；到来|invent 发明；prevent 预防；event 事件|prevent 是预先到来并阻挡
vert / vers|词根|转；翻转|convert 转换；reverse 倒转；universe 宇宙|reverse 是向回转
vid / vis|词根|看见|video 视频；visible 可见的；revise 复习|revise 是再看一遍以修正
viv|词根|生活；生命|survive 生存；vivid 生动的|survive 是在灾难后继续活下来
voc / voke|词根|声音；呼唤|voice 声音；invoke 呼吁；provoke 挑衅|voice 是嗓音或发言权
a-|前缀|在……之中；向……|aside 在旁边；awake 醒着|a- 在此表示一种状态
ab-|前缀|离开；偏离|absent 缺席的；abnormal 异常的|absent 是不在现场
ad-|前缀|向；靠近|adapt 适应；advance 前进|adapt 是调整以适合
anti-|前缀|反对；抗|antibody 抗体；antisocial 反社会的|antibody 是对抗病原体的物质
auto-|前缀|自己；自动|automatic 自动的；autonomy 自治|automatic 是自动运行的
bi-|前缀|二；双|bicycle 自行车；bilingual 双语的|bicycle 有两个车轮
co-|前缀|共同；一起|cooperate 合作；coauthor 合著者|cooperate 是共同工作
contra-|前缀|反对；相反|contradict 反驳；contrast 对比|contrast 是把不同点放在一起看
counter-|前缀|相反；对应|counteract 抵消；counterpart 对应的人或物|counterpart 是职位或作用相对应者
de-|前缀|向下；去除；加强|descend 下降；devalue 贬值；decode 解码|decode 是解除编码
dis-|前缀|不；相反；分离|disagree 不同意；disconnect 断开|disagree 与 agree 相反
en-|前缀|使……；放入|enable 使能够；enclose 围住|enable 是赋予能力
ex-|前缀|向外；前任|exit 出口；ex-president 前任总统|exit 是向外离开
extra-|前缀|超出；以外|extraordinary 非凡的；extracurricular 课外的|extraordinary 超出普通的
fore-|前缀|前面；预先|forecast 预报；forehead 额头|forecast 是预先测报
il-|前缀|不（用于 l 开头）|illegal 非法的；illiterate 不识字的|illegal 与 legal 相反
im-|前缀|不；向内（用于 m、p、b）|impossible 不可能的；import 进口|impossible 由 possible 加否定前缀
in-|前缀|不；向内|invisible 看不见的；include 包括|同一前缀需结合词义判断
inter-|前缀|之间；相互|international 国际的；interview 面试|international 发生在国家之间
intro-|前缀|向内；引入|introduce 介绍；introvert 内向的人|introduce 是把事物带到面前
ir-|前缀|不（用于 r 开头）|irregular 不规则的；irresponsible 不负责任的|irregular 与 regular 相反
kilo-|前缀|千|kilometer 千米；kilogram 千克|kilo- 表示一千倍
mal-|前缀|坏；不良|malfunction 故障；malnutrition 营养不良|malfunction 是功能运行不良
micro-|前缀|微小|microscope 显微镜；microwave 微波|microscope 用于观察微小物体
mid-|前缀|中间|midnight 午夜；midterm 期中|midnight 是一天的中间时段
mini-|前缀|小|minibus 小巴；miniskirt 迷你裙|mini- 表示小型
mis-|前缀|错误；不|misunderstand 误解；misuse 误用|misunderstand 是错误地理解
mono-|前缀|单一；独|monologue 独白；monotony 单调|monologue 是一个人的长篇话语
multi-|前缀|多|multimedia 多媒体；multicolor 多色的|multimedia 结合多种媒介
non-|前缀|非；不|nonfiction 非虚构作品；nonsense 胡说|nonfiction 不是虚构的
out-|前缀|向外；超过|outdoor 户外的；outnumber 数量超过|outdoor 指建筑物外面
over-|前缀|过度；在上方|overeat 吃得过多；overcome 克服|overcome 是越过障碍
post-|前缀|之后|postwar 战后的；postpone 推迟|postpone 是放到之后
pre-|前缀|之前；预先|preview 预览；prehistory 史前|preview 是提前观看
pro-|前缀|向前；赞成|progress 进步；provide 提供|provide 有预先准备好的含义
re-|前缀|再；向后；相反|review 复习；return 返回；rebuild 重建|review 是再看一遍
sub-|前缀|下；次；分支|subway 地铁；subtitle 副标题；subdivide 细分|subway 指地下铁路
super-|前缀|超；在上方|supermarket 超市；superstar 超级明星|supermarket 是规模较大的市场
sym-|前缀|共同；相同|sympathy 同情；symphony 交响乐|sympathy 是感受相同处境
trans-|前缀|跨越；转移|translate 翻译；transport 运输|translate 是把意义从一种语言转到另一种
tri-|前缀|三|triangle 三角形；tricycle 三轮车|triangle 有三条边
un-|前缀|不；相反|unhappy 不快乐的；unlock 开锁|unlock 是解除锁定
under-|前缀|在下面；不足|underground 地下的；underestimate 低估|underground 位于地表之下
uni-|前缀|一；单一|universe 宇宙；uniform 制服；union 联盟|uni- 强调合为一体
up-|前缀|向上|uplift 提升；update 更新|update 是使信息保持最新状态
well-|前缀|好；充分地|well-known 著名的；well-educated 受过良好教育的|well-known 是被充分知晓的
-able|后缀|能够……的；可……的|readable 可读的；comfortable 舒适的|comfortable 是能带来舒适感的
-age|后缀|行为；状态；费用|marriage 婚姻；voyage 航行；postage 邮费|voyage 是乘船或飞机长途旅行
-al|后缀|与……有关的；……的人|personal 个人的；principal 校长|personal 与个人有关
-ance / -ence|后缀|状态；行为；性质|importance 重要性；independence 独立|importance 是重要的状态
-ant|后缀|做……的人或物|assistant 助手；important 重要的|assistant 是协助他人的人
-ary|后缀|与……有关的；场所|library 图书馆；secretary 秘书|library 是收藏书籍的场所
-ation|后缀|行为；过程；结果|education 教育；information 信息|education 是培养和教育的过程
-ed|后缀|过去式；具有……特征的|played 玩过；talented 有天赋的|规则动词过去式常用 -ed
-en|后缀|使成为；由……制成|widen 加宽；wooden 木制的|widen 是使变宽
-er|后缀|做……的人或物|teacher 教师；computer 计算机|teacher 是从事教学工作的人
-ese|后缀|国籍；语言|Chinese 中文的；Japanese 日本的|Chinese 可表示中文或中国人
-ful|后缀|充满……的|helpful 有帮助的；beautiful 美丽的|helpful 是充满帮助性质的
-hood|后缀|状态；身份|childhood 童年；neighborhood 邻里|childhood 是童年时期
-ic|后缀|与……有关的；具有……性质的|historic 有历史意义的；magic 魔法|historic 与历史相关
-ing|后缀|进行；行为；材料|reading 阅读；building 建筑物|building 既可指动作也可指建筑
-ion|后缀|行为；过程；结果|action 行动；decision 决定|decision 是作出选择的结果
-ism|后缀|主义；学说；语言特色|socialism 社会主义；tourism 旅游业|tourism 与观光旅行有关
-ist|后缀|从事……的人；主义者|scientist 科学家；artist 艺术家|scientist 是研究科学的人
-ity|后缀|性质；状态|ability 能力；reality 现实|ability 是能够做某事的能力
-ive|后缀|倾向于……的；具有……作用的|active 积极的；creative 有创造力的|active 表示活跃的
-ize / -ise|后缀|使成为；以方式处理|modernize 现代化；realize 实现|realize 是使想法成为现实
-less|后缀|没有……的|homeless 无家可归的；careless 粗心的|careless 是缺少细心的
-like|后缀|像……的|childlike 孩子般的；lifelike 栩栩如生的|lifelike 是像活的一样
-ly|后缀|方式；频率；状态|quickly 快速地；daily 每日的|quickly 说明动作发生的方式
-ment|后缀|行为；结果；手段|development 发展；movement 运动|development 是逐步发展的结果
-ness|后缀|性质；状态|kindness 善良；happiness 幸福|happiness 是幸福的状态
-or|后缀|做……的人或物|actor 演员；motor 马达|actor 是表演戏剧或电影角色的人
-ous|后缀|充满……的；具有……性质的|dangerous 危险的；famous 著名的|dangerous 表示存在危险的
-ship|后缀|状态；身份；技能|friendship 友谊；leadership 领导能力|friendship 是朋友之间的情谊
-sion / -tion|后缀|行为；过程；结果|discussion 讨论；education 教育|discussion 是共同商讨的过程
-th|后缀|性质；状态|health 健康；warmth 温暖|warmth 是温暖的状态
-ty|后缀|性质；状态|safety 安全；honesty 诚实|honesty 是诚实的品质
-y|后缀|状态；性质；场所|difficulty 困难；sunny 晴朗的|sunny 形容阳光充足的天气";
            var result = new List<Entry>();
            foreach (string line in raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = line.Split('|');
                if (p.Length < 5) throw new InvalidDataException("词根词缀数据格式错误：" + line);
                result.Add(new Entry(p[0].Trim(), p[1].Trim(), p[2].Trim(), p[3].Trim(), p[4].Trim()));
            }
            return result.ToArray();
        }
    }
}
