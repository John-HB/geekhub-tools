using System.Collections.Generic;

namespace PowerProtocol
{
    // 一条可检索的资料记录：分类 / 标题 / 内容 / 关键词
    public class Entry
    {
        public string Section;
        public string Title;
        public string Body;
        public string Keywords;
        public Entry(string section, string title, string body, string keywords)
        {
            Section = section; Title = title; Body = body; Keywords = keywords;
        }
    }

    // 三列表格数据（编号 / 名称 / 说明），用于类型标识、传送原因等对照表
    public class TableData
    {
        public string Section;
        public string Title;
        public string Note;
        public List<string[]> Rows = new List<string[]>();
        public TableData(string section, string title, string note)
        {
            Section = section; Title = title; Note = note;
        }
        public void Add(string a, string b, string c) { Rows.Add(new string[] { a, b, c }); }
    }

    public static class ProtocolData
    {
        // ============ 章节顺序 ============
        public static readonly string[] Sections = new string[] {
            "快速入门", "104-帧格式", "104-ASDU类型", "104-传送原因", "104-地址与元素",
            "104-报文实例", "104-通信流程", "101与104对比", "61850-概览", "61850-模型与报文",
            "其他规约", "名词术语", "参考来源"
        };

        public static List<Entry> Entries = new List<Entry>();
        public static List<TableData> Tables = new List<TableData>();

        static ProtocolData()
        {
            BuildEntries();
            BuildTables();
        }

        private static void E(string sec, string title, string body, string kw)
        {
            Entries.Add(new Entry(sec, title, body, kw));
        }
        private static TableData T(string sec, string title, string note)
        {
            var t = new TableData(sec, title, note); Tables.Add(t); return t;
        }

        private static void BuildEntries()
        {
            // ---------------- 快速入门 ----------------
            E("快速入门", "IEC 60870-5-104 是什么",
"IEC 60870-5-104（简称 104 规约）是电力系统远动通信的网络规约，属于 IEC 60870-5 系列。\n" +
"它把 101 规约的应用层（ASDU）搬到 TCP/IP 网络上：传输层用 TCP（端口一般 2404），链路层的帧同步、差错控制、重发交给 TCP 完成，规约本身只定义应用规约控制信息（APCI）和应用服务数据单元（ASDU）。\n\n" +
"典型用途：调度主站与变电站子站（RTU/保护测控装置）之间的遥信、遥测、遥控、遥调（简称“四遥”）数据传输。\n\n" +
"协议栈：\n" +
"  应用层    ASDU（类型标识/传送原因/公共地址/信息对象）\n" +
"  传输层    APCI（I/S/U 三种帧格式，序号与确认）\n" +
"  TCP      面向连接，默认端口 2404\n" +
"  IP / 以太网",
"IEC104 104规约 远动 四遥 TCP 2404 入门");

            E("快速入门", "APDU 总体结构",
"APDU（应用规约数据单元）= APCI（6 字节）+ ASDU（可变，0~249 字节）。\n\n" +
"字节布局：\n" +
"  启动字符 68H（1 字节）\n" +
"  APDU 长度 L（1 字节）= 控制域 4 字节 + ASDU 长度\n" +
"  控制域 4 字节（决定 I / S / U 帧类型与序号）\n" +
"  ASDU（仅 I 帧有）\n\n" +
"长度限制：L 最大 253（255 减去启动符与长度字节），所以 ASDU 最大 253-4=249 字节。\n" +
"一个 APDU 最多约装 121 个不带品质描述的归一化遥测，或 243 个不带时标的单点遥信；超出要拆成多个 APDU。",
"APDU APCI ASDU 长度 253 68H 结构");

            E("快速入门", "如何快速判断帧类型",
"看控制域第 1 个字节（低两位）：\n" +
"  bit0 = 0            → I 帧（信息帧，携带 ASDU，长度 > 6）\n" +
"  bit0 = 1, bit1 = 0  → S 帧（确认帧，长度 = 6）\n" +
"  bit0 = 1, bit1 = 1  → U 帧（控制帧，长度 = 6）\n\n" +
"工程速记：\n" +
"  68 04 ...  → 长度 4，是 S 帧或 U 帧（短帧）\n" +
"  控制域首字节 07/0B/43 → U 帧（STARTDT/STOPDT/TESTFR）\n" +
"  控制域首字节 01       → S 帧\n" +
"  其余偶数首字节        → I 帧",
"帧类型 判断 控制域 I S U 首字节 01 07 0B 43");

            // ---------------- 104-帧格式 ----------------
            E("104-帧格式", "I 帧（信息传输格式）",
"I 格式（Information transmit format）：用于传输用户数据（ASDU），同时捎带确认对方的 I 帧。\n\n" +
"控制域 4 字节：\n" +
"  字节1~2：发送序号 N(S)，低 7 位有效，左移 1 位（最低位固定 0）\n" +
"  字节3~4：接收序号 N(R)，低 7 位有效，左移 1 位（最低位固定 0）\n" +
"  序号范围 0~127 循环。\n\n" +
"N(S)：本帧的发送序号；N(R)：期望收到的下一个 I 帧序号，表示已确认序号小于 N(R) 的所有 I 帧。\n\n" +
"示例：68 0E 00 00 00 00 ...\n" +
"  控制域 00 00 00 00 → N(S)=0, N(R)=0",
"I帧 信息帧 发送序号 接收序号 NS NR 控制域");

            E("104-帧格式", "S 帧（监视确认格式）",
"S 格式（Supervisory format）：不携带 ASDU，只做接收确认，长度固定 6 字节。\n\n" +
"控制域：\n" +
"  字节1~2：固定 01 00（二进制 1000 0001 0000 0000）\n" +
"  字节3~4：接收序号 N(R)，低 7 位有效，左移 1 位\n\n" +
"典型帧：68 04 01 00 98 53\n" +
"  68 启动符；04 长度；01 00 S 格式标识；98 53 → N(R)=0x4C（0x5398>>1）\n\n" +
"使用策略：收到 I 帧但没有数据要回发时，用 S 帧确认。可每收 1 帧回 1 个 S，也可收 N 帧（常见 8 帧）回 1 个 S。",
"S帧 确认帧 68 04 01 00 NR 流量控制");

            E("104-帧格式", "U 帧（无编号控制格式）",
"U 格式（Unnumbered control function）：用于链路控制，不含 ASDU，长度固定 6 字节，不参与序号计数。\n\n" +
"三种控制功能（同一时刻只能激活一个），每种分 act（激活）/ con（确认）：\n" +
"  STARTDT 启动数据传输：act=07 00 00 00，con=0B 00 00 00\n" +
"  STOPDT  停止数据传输：act=13 00 00 00，con=1B 00 00 00\n" +
"  TESTFR  测试链路：    act=43 00 00 00，con=83 00 00 00\n\n" +
"完整帧（长度都是 04）：\n" +
"  启动激活  68 04 07 00 00 00\n" +
"  启动确认  68 04 0B 00 00 00\n" +
"  停止激活  68 04 13 00 00 00\n" +
"  停止确认  68 04 1B 00 00 00\n" +
"  测试激活  68 04 43 00 00 00\n" +
"  测试确认  68 04 83 00 00 00\n\n" +
"TCP 连接建立后，主站先发 STARTDT act，子站回 STARTDT con，之后才开始数据传输。",
"U帧 STARTDT STOPDT TESTFR 07 0B 13 1B 43 83 启动 停止 测试");

            E("104-帧格式", "控制域字节对照速查",
"控制域第 1 字节的常见取值：\n" +
"  奇数且 bit1=0（…01）→ S 帧，如 01\n" +
"  07 → STARTDT act\n" +
"  0B → STARTDT con\n" +
"  13 → STOPDT act\n" +
"  1B → STOPDT con\n" +
"  43 → TESTFR act\n" +
"  83 → TESTFR con\n" +
"  偶数（最低位 0）→ I 帧，其值为 N(S)×2\n\n" +
"U 帧第 1 字节的位定义（置位的位）：\n" +
"  bit1(0x02)=STARTDT, bit2(0x04)=STOPDT/TESTFR 区分, bit6(0x40)=TESTFR\n" +
"  具体组合以 07/0B/13/1B/43/83 六个固定值为准。",
"控制域 首字节 07 0B 13 1B 43 83 对照 速查");

            // ---------------- 104-传送原因 ----------------
            E("104-传送原因", "传送原因 COT 字段结构",
"传送原因（Cause of Transmission）在 ASDU 中占 1~2 字节。\n\n" +
"扩展模式（COT=2 字节）：\n" +
"  字节1：传送原因代码（低 6 位）+ P/N 位（bit6，0=肯定 1=否定）+ T 位（bit7，0=未测试 1=测试）\n" +
"  字节2：源发地址（Originator Address），通常为 0\n\n" +
"非扩展模式只有 1 字节。国内 104 大多用 2 字节。\n\n" +
"P/N=1 表示命令的否定确认（如遥控返校失败）。T=1 表示测试报文，不实际执行。",
"COT 传送原因 扩展 PN T 源发地址 否定 测试");

            // ---------------- 104-地址与元素 ----------------
            E("104-地址与元素", "信息对象地址 IOA",
"信息对象地址（Information Object Address）在 ASDU 中占 1~3 字节（常用 3 字节，低字节在前）。\n\n" +
"国内常见分配约定（各厂家可能不同，以点表为准）：\n" +
"  遥信：0x000001 起\n" +
"  遥测：0x004001 起（即 16385）\n" +
"  遥控：0x006001 起\n" +
"  遥脉/电度：0x008001 起\n\n" +
"一种常见编码公式：厂站号×65536 + 装置号×256 + 点号。\n" +
"例：厂站 1、装置 3、第 5 点 → 0x00010305。\n\n" +
"注意：这些只是常见习惯，实际必须按工程的点表/信息体地址表。",
"IOA 信息对象地址 遥信 遥测 遥控 点表 地址分配");

            E("104-地址与元素", "可变结构限定词 VSQ",
"VSQ（Variable Structure Qualifier）1 字节：\n" +
"  bit7（SQ）：寻址方式。0=非连续（每个对象都带自己的 IOA）；1=连续（只给第一个 IOA，后续依次 +1）\n" +
"  bit0~6：本 ASDU 包含的信息对象个数 N（1~127）\n\n" +
"例：\n" +
"  0x01 → SQ=0，1 个对象\n" +
"  0x81 → SQ=1，1 个对象（连续，此处只有 1 个看不出差别）\n" +
"  0x0A → SQ=0，10 个对象\n" +
"  0x8A → SQ=1，10 个连续对象",
"VSQ 可变结构限定词 SQ 连续 非连续 信息对象个数");

            E("104-地址与元素", "品质描述词 QDS",
"品质描述词（Quality Descriptor）1 字节，描述数据的品质状态：\n" +
"  bit0  OV  溢出（Overflow）\n" +
"  bit1  EX  超范围（Out of range）\n" +
"  bit2  BL  闭锁（Blocked）\n" +
"  bit3  SB  取代（Substituted）\n" +
"  bit4  NT  不刷新 / 非当前值（Not topical）\n" +
"  bit5  --  保留\n" +
"  bit6  --  保留\n" +
"  bit7  IV  无效（Invalid）\n\n" +
"数据有效时 QDS 通常为 0x00；IV=1（0x80）表示该值无效，工程上应忽略。",
"QDS 品质描述 OV EX BL SB NT IV 无效 闭锁 溢出");

            E("104-地址与元素", "时标格式 CP56Time2a",
"CP56Time2a 是 104 的 7 字节时标格式（毫秒精度），字节从低到高：\n\n" +
"  字节1~2：毫秒（0~59999，低 16 位，小端）\n" +
"  字节3  ：分钟（0~59，低 6 位；bit6=IV 无效，bit7=SU 夏季时间）\n" +
"  字节4  ：小时（0~23，低 5 位；bit6~7 保留）\n" +
"  字节5  ：日（1~31，低 5 位；bit5~6=星期，bit7=SU）\n" +
"  字节6  ：月（1~12，低 4 位）\n" +
"  字节7  ：年（0~99，低 7 位；bit7 保留）\n\n" +
"带时标的 ASDU（如 M_SP_TB_1=30、M_ME_TD_1=35、C_CS_NA_1=103）信息体末尾带这 7 字节。",
"CP56Time2a 时标 毫秒 分钟 小时 日期 7字节 SOE 时钟");

            // ---------------- 104-报文实例 ----------------
            E("104-报文实例", "总召唤（站召唤）报文",
"主站 → 子站，召唤全站数据：\n" +
"  68 0E 00 00 00 00 64 01 06 00 01 00 00 00 00\n" +
"  分解：68 启动；0E 长度14；00 00 00 00 控制域(I,N(S)=0,N(R)=0)；\n" +
"        64 TypeID=100(C_IC_NA_1)；01 VSQ=1；06 00 COT=6激活；\n" +
"        01 00 公共地址=1；00 00 00 IOA=0；00 召唤限定词=0(全部组)\n\n" +
"子站 → 主站，激活确认：\n" +
"  TypeID=100，COT=7（激活确认）\n\n" +
"随后子站以 COT=20（响应站召唤）分帧上送全部遥测遥信，最后 COT=10 结束（总召唤终止限定词）。",
"总召唤 C_IC_NA_1 100 报文 01 06 实例 召唤限定词");

            E("104-报文实例", "单点遥信上送（突发）",
"子站主动上送一个单点遥信变位：\n" +
"  TypeID=1（M_SP_NA_1）\n" +
"  VSQ=0x01（1 个对象）\n" +
"  COT=3（突发/自发）\n" +
"  公共地址=站号\n" +
"  IOA=点地址\n" +
"  信息元素=1 字节：bit0 为值（0=分，1=合），其余位为品质（常在 QDS 单列时为独立字节，视类型而定）\n\n" +
"带时标版本用 TypeID=30（M_SP_TB_1），信息元素后跟 7 字节 CP56Time2a（SOE）。",
"单点遥信 M_SP_NA_1 突发 COT3 SOE M_SP_TB_1 30 报文");

            E("104-报文实例", "单点遥控命令",
"主站 → 子站，单点遥控（C_SC_NA_1，TypeID=45）：\n" +
"  选择：TypeID=45，COT=6（激活），IOA=目标点，SCO=0x81（选择 + 合）\n" +
"  执行：TypeID=45，COT=6，IOA=目标点，SCO=0x01（执行 + 合）\n\n" +
"SCO（单点命令限定词）1 字节：\n" +
"  bit0：命令状态 0=分 1=合\n" +
"  bit7：SELECT/EXECUTE 0=执行 1=选择\n" +
"  其余位保留。\n\n" +
"正常流程：先“选择”并收到激活确认，再“执行”。子站回 COT=7（激活确认）/ COT=10（激活终止）。",
"遥控 单点 C_SC_NA_1 45 SCO 81 01 选择 执行 报文");

            E("104-报文实例", "时钟同步报文",
"主站 → 子站对时（C_CS_NA_1，TypeID=103）：\n" +
"  TypeID=103，VSQ=1，COT=6（激活），公共地址=站号，IOA=0，\n" +
"  信息元素 = 7 字节 CP56Time2a（当前时间）。\n\n" +
"子站回 COT=7（激活确认）。\n\n" +
"通常主站每隔一段时间（如 1 小时或几分钟）对时一次，保证全站 SOE 时标一致。",
"对时 时钟同步 C_CS_NA_1 103 CP56Time2a 报文");

            // ---------------- 104-通信流程 ----------------
            E("104-通信流程", "一次完整通信流程",
"1. 建立 TCP 连接（客户端主站连子站 2404 端口）\n" +
"2. 主站发 STARTDT act（68 04 07 00 00 00）\n" +
"3. 子站回 STARTDT con（68 04 0B 00 00 00）→ 数据传输开始\n" +
"4. 主站发总召唤 C_IC_NA_1（COT=6）\n" +
"5. 子站回激活确认（COT=7），随后上送全数据（COT=20），结束（COT=10）\n" +
"6. 运行期：遥测周期/变化上送，遥信突发上送（COT=3）\n" +
"7. 主站可发遥控、对时、测试帧\n" +
"8. 收 I 帧用 S 帧或捎带确认；长时间无数据用 TESTFR 保活\n" +
"9. 结束时发 STOPDT act，子站回 STOPDT con，关闭 TCP\n\n" +
"超时参数（典型）：t0 连接建立、t1 发送确认超时、t2 无数据发 S 帧、t3 测试帧间隔。",
"通信流程 建链 STARTDT 总召唤 遥测 遥控 对时 STOPDT 超时 t1 t2 t3");

            // ---------------- 101与104对比 ----------------
            E("101与104对比", "IEC 101 与 IEC 104 的区别",
"两者同属 IEC 60870-5 系列，应用层（ASDU 结构与数据类型）相同，区别在传输：\n\n" +
"  ────────── 101 ────────── ────────── 104 ──────────\n" +
"  物理层   RS-232/485 串口        以太网/TCP\n" +
"  链路层   FT1.2 帧（自实现）      TCP 负责可靠传输\n" +
"  传输模式 主从/平衡，半双工       平衡式，全双工长连接\n" +
"  帧格式   固定帧长/可变帧长       I/S/U 三种 APDU\n" +
"  地址     链路地址 1~2 字节       公共地址 2 字节\n" +
"  序号     帧计数位 FCB/FCV        N(S)/N(R) 序号\n" +
"  应用    低速远动、专线          网络调度、变电站自动化\n\n" +
"熟悉 101 的人转 104，主要就是学会 I/S/U 帧和 TCP 建链流程，ASDU 部分几乎一致。",
"101 104 区别 对比 FT1.2 串口 以太网 FCB 序号");

            // ---------------- 61850-概览 ----------------
            E("61850-概览", "IEC 61850 是什么",
"IEC 61850 是变电站自动化系统的通信标准（DL/T 860 等同采用），目标是不同厂家设备互操作、统一建模、统一通信。\n\n" +
"与 104 的本质区别：\n" +
"  104：面向点（遥信/遥测点表），传输“数值+地址”。\n" +
"  61850：面向对象建模，传输“模型中的数据对象”，有自描述能力。\n\n" +
"核心特点：\n" +
"  1. 分层模型：服务器→逻辑设备 LD→逻辑节点 LN→数据对象 DO→数据属性 DA\n" +
"  2. 标准化逻辑节点：如 XCBR（断路器）、MMXU（测量）、PTOC（过流保护）\n" +
"  3. 通信服务映射：MMS（监控）、GOOSE（快速事件）、SV/SMV（采样值）\n" +
"  4. SCL 配置语言：ICD/CID/SCD 文件描述装置能力与变电站配置\n\n" +
"典型应用：数字化变电站、智能变电站的保护测控、间隔层与站控层通信。",
"61850 DL/T860 变电站 建模 逻辑节点 互操作 概览");

            // ---------------- 61850-模型与报文 ----------------
            E("61850-模型与报文", "61850 的三种主要通信方式",
"1. MMS（Manufacturing Message Specification，制造报文规范）\n" +
"   基于 TCP/IP，用于站控层与间隔层之间的客户/服务器通信：读数据、写数据、报告、控制。对应 104 的四遥功能。\n\n" +
"2. GOOSE（Generic Object Oriented Substation Event）\n" +
"   面向组播、基于以太网数据链路层（不经过 TCP/IP），用于保护跳闸、联锁等快速事件传输，要求毫秒级（一般 <4ms）。\n" +
"   采用发布/订阅机制，重发机制保证可靠。\n\n" +
"3. SV / SMV（Sampled Values，采样值）\n" +
"   组播传输电压电流采样值（如合并单元 MU 发送给保护装置），基于以太网链路层，用于数字化采样。\n\n" +
"速记：MMS 走 TCP 传数据，GOOSE 走二层传事件，SV 走二层传采样。",
"MMS GOOSE SV SMV 采样值 组播 跳闸 报文 通信方式");

            E("61850-模型与报文", "61850 逻辑节点命名速查",
"逻辑节点（LN）用 4 个字母表示，首字母是功能组：\n\n" +
"常用功能组首字母：\n" +
"  A 自动装置    C 控制        D 分布式功能\n" +
"  F 功能块      G 通用        I 接口\n" +
"  L 线路        M 测量        P 保护\n" +
"  Q 电能质量    R 保护相关    S 传感器/执行器\n" +
"  T 变压器      X 开关设备    Y 电力设备\n\n" +
"常见逻辑节点：\n" +
"  XCBR  断路器\n" +
"  XSWI  隔离开关\n" +
"  MMXU  三相测量（电压电流功率）\n" +
"  PTOC  过电流保护\n" +
"  PDIFF 差动保护\n" +
"  CSWI  开关控制\n" +
"  CILO  联锁\n" +
"  TCTR  电流互感器\n" +
"  TVTR  电压互感器",
"逻辑节点 LN XCBR MMXU PTOC PDIFF CSWI 命名 61850");

            // ---------------- 其他规约 ----------------
            E("其他规约", "常见电力规约一览",
"除 104/61850 外的常见规约，速查：\n\n" +
"  IEC 60870-5-101  串口远动规约（104 的串口版）\n" +
"  Modbus RTU/TCP   工业通用，电力系统常用于智能电表、装置采集\n" +
"  DNP3.0           北美常用远动规约，功能类似 101/104\n" +
"  IEC 61850        变电站自动化（见前文）\n" +
"  DL/T 645         多功能电能表通信规约（国内电表）\n" +
"  DL/T 476         电力系统实时数据通信应用层协议\n" +
"  CDT              循环式远动规约（早期，广播式循环发送）\n" +
"  IEC 62351        电力通信系统安全（认证、加密）\n" +
"  MQTT / OPC UA    工业物联网/通用数据交换，越来越多用于能源管理",
"Modbus DNP3 645 CDT 476 62351 OPC UA 规约 汇总");

            // ---------------- 名词术语 ----------------
            E("名词术语", "四遥与常用术语",
"四遥：\n" +
"  遥信(YX)  开关量状态（合/分），对应 104 的单点/双点遥信\n" +
"  遥测(YC)  模拟量测量（电压电流功率），对应归一化/标度化/浮点遥测\n" +
"  遥控(YK)  远程控制开关分合，对应单点/双点命令\n" +
"  遥调(YT)  远程调节设定值，对应设定值命令\n\n" +
"其他术语：\n" +
"  SOE  事件顺序记录（带时标的遥信变位）\n" +
"  COS  变位遥信\n" +
"  RTU  远程终端单元（子站）\n" +
"  SCADA 监控与数据采集系统（主站）\n" +
"  ASDU 应用服务数据单元\n" +
"  APDU 应用规约数据单元\n" +
"  IOA  信息对象地址\n" +
"  COT  传送原因\n" +
"  COA  公共地址（站地址）\n" +
"  TI   类型标识（Type Identifier）",
"四遥 遥信 遥测 遥控 遥调 SOE COS RTU SCADA 术语");

            // ---------------- 参考来源 ----------------
            E("参考来源", "资料来源与使用说明",
"本工具资料依据 IEC 60870-5-101/104、IEC 61850 标准及公开技术资料整理，用于工程速查与学习参考。\n\n" +
"重要提示：\n" +
"  1. 各厂家装置、各工程点表的地址分配与实现细节可能不同，实际以设备规约说明书和工程点表为准。\n" +
"  2. 类型标识、传送原因等编码以 IEC 60870-5-101/104 标准文本为准。\n" +
"  3. 6xxxx 段的私有/扩展类型各厂家差异较大，本工具以标准公用类型为主。\n\n" +
"在线参考（可自行查阅核对）：\n" +
"  · IEC 60870-5-104 标准原文（IEC 官网）\n" +
"  · DL/T 634.5104（国内等同采用标准）\n" +
"  · DL/T 860（IEC 61850 国内等同标准）\n" +
"  · 中国工控网、CSDN 等技术社区的 104 规约解析文章\n" +
"  · ems_simulate 在线 104 报文解析工具（600888.github.io/ems_simulate）",
"参考 来源 标准 DL/T 634.5104 DL/T 860 说明");
        }

        private static void BuildTables()
        {
            // ---------------- ASDU 类型标识全表 ----------------
            var ti = T("104-ASDU类型", "ASDU 类型标识 TYPE ID 全表",
"TYPE ID（1 字节）定义 ASDU 的信息类型与结构。带 T 的为带时标类型，带 N 为不带时标。");
            // 遥信
            ti.Add("1", "M_SP_NA_1", "单点信息（不带时标）");
            ti.Add("2", "M_SP_TA_1", "单点信息（带时标 TA，24 位时标，较少用）");
            ti.Add("3", "M_DP_NA_1", "双点信息（不带时标）");
            ti.Add("4", "M_DP_TA_1", "双点信息（带时标 TA）");
            ti.Add("5", "M_ST_NA_1", "步长位置信息（不带时标）");
            ti.Add("6", "M_ST_TA_1", "步长位置信息（带时标 TA）");
            ti.Add("7", "M_SP_NB_1", "带品质描述的归一化单点信息（少见）");
            ti.Add("8", "M_DP_NB_1", "带品质描述的归一化双点信息（少见）");
            ti.Add("9", "M_ME_NA_1", "测量值，归一化值（NVA，2 字节）");
            ti.Add("10", "M_ME_TA_1", "测量值，归一化值带时标 TA");
            ti.Add("11", "M_ME_NB_1", "测量值，标度化值（SVA，2 字节整数）");
            ti.Add("12", "M_ME_TB_1", "测量值，标度化值带时标 TA");
            ti.Add("13", "M_ME_NC_1", "测量值，短浮点（IEEE754，4 字节，最常用遥测）");
            ti.Add("14", "M_ME_TC_1", "测量值，短浮点带时标 TA");
            ti.Add("15", "M_IT_NA_1", "累计量（计数器，不带时标，遥脉）");
            ti.Add("16", "M_IT_TA_1", "累计量带时标 TA");
            ti.Add("17", "M_EP_TA_1", "带时标 TA 的保护事件");
            ti.Add("18", "M_EP_TB_1", "带时标 TB 的保护事件");
            ti.Add("19", "M_EP_TC_1", "带时标 TC 的保护事件");
            ti.Add("20", "M_PS_NA_1", "成组单点信息（状态字）");
            ti.Add("21", "M_ME_ND_1", "测量值，归一化值（不带品质描述）");
            // 带 CP56Time2a 时标（TB 系列，7 字节时标）
            ti.Add("30", "M_SP_TB_1", "单点信息带 CP56Time2a 时标（SOE，常用）");
            ti.Add("31", "M_DP_TB_1", "双点信息带 CP56Time2a 时标");
            ti.Add("32", "M_ST_TB_1", "步长位置信息带 CP56Time2a 时标");
            ti.Add("33", "M_SP_TC_1", "保护单点信息带 CP56Time2a 时标");
            ti.Add("34", "M_DP_TC_1", "保护双点信息带 CP56Time2a 时标");
            ti.Add("35", "M_ME_TD_1", "归一化测量值带 CP56Time2a 时标");
            ti.Add("36", "M_ME_TE_1", "标度化测量值带 CP56Time2a 时标");
            ti.Add("37", "M_ME_TF_1", "短浮点测量值带 CP56Time2a 时标");
            ti.Add("38", "M_IT_TB_1", "累计量带 CP56Time2a 时标");
            ti.Add("39", "M_EP_TD_1", "保护事件带 CP56Time2a 时标");
            ti.Add("40", "M_EP_TE_1", "保护事件带 CP56Time2a 时标");
            ti.Add("41", "M_EP_TF_1", "保护事件带 CP56Time2a 时标");
            // 命令
            ti.Add("45", "C_SC_NA_1", "单点命令（遥控，SCO）");
            ti.Add("46", "C_DC_NA_1", "双点命令（遥控，DCO）");
            ti.Add("47", "C_LC_NA_1", "步长调节命令");
            ti.Add("48", "C_SE_NC_1", "设定值命令，短浮点（遥调，常用）");
            ti.Add("49", "C_SE_NB_1", "设定值命令，标度化值");
            ti.Add("50", "C_SE_NC_1", "设定值命令，短浮点（部分资料编号）");
            ti.Add("51", "C_BO_NA_1", "32 位位串命令");
            ti.Add("58", "C_SC_TA_1", "单点命令带 CP56Time2a 时标");
            ti.Add("59", "C_DC_TA_1", "双点命令带 CP56Time2a 时标");
            ti.Add("60", "C_SE_TA_1", "设定值命令带 CP56Time2a 时标");
            ti.Add("61", "C_SE_TB_1", "设定值命令带 CP56Time2a 时标");
            ti.Add("62", "C_SE_TC_1", "设定值命令带 CP56Time2a 时标");
            // 系统命令
            ti.Add("70", "M_EI_NA_1", "初始化结束（子站启动后上送）");
            ti.Add("100", "C_IC_NA_1", "站召唤命令（总召唤）");
            ti.Add("101", "C_CI_NA_1", "召唤计数命令（电度召唤）");
            ti.Add("102", "C_RD_NA_1", "读命令");
            ti.Add("103", "C_CS_NA_1", "时钟同步命令（对时）");
            ti.Add("104", "C_TS_NA_1", "测试命令");
            ti.Add("105", "C_RP_NA_1", "复位进程命令");
            ti.Add("106", "C_CD_NA_1", "延时获得命令");
            ti.Add("107", "C_TS_TA_1", "带时标测试命令");
            // 参数（110~119）
            ti.Add("110", "P_ME_NA_1", "测量值参数，归一化值");
            ti.Add("111", "P_ME_NB_1", "测量值参数，标度化值");
            ti.Add("112", "P_ME_NC_1", "测量值参数，短浮点");
            ti.Add("113", "P_AC_NA_1", "参数激活");
            // 文件传输（120~127）
            ti.Add("120", "F_FR_NA_1", "文件已准备好");
            ti.Add("121", "F_SR_NA_1", "节已准备好");
            ti.Add("122", "F_SC_NA_1", "召唤目录/选择文件/选择节");
            ti.Add("123", "F_LS_NA_1", "文件/节 Last Section");
            ti.Add("124", "F_AF_NA_1", "文件确认/节确认");
            ti.Add("125", "F_SG_NA_1", "段");
            ti.Add("126", "F_DR_TA_1", "目录（带时标）");

            // ---------------- 传送原因表 ----------------
            var cot = T("104-传送原因", "传送原因 COT 对照表",
"COT 说明数据为什么被传送。1 字节代码（扩展模式再加 1 字节源发地址）。");
            cot.Add("0", "未定义", "Not used");
            cot.Add("1", "周期/循环", "周期上送（Cyclic）");
            cot.Add("2", "背景扫描", "Background scan");
            cot.Add("3", "突发/自发", "SPONTANEOUS，遥信变位常用");
            cot.Add("4", "初始化", "Initialized");
            cot.Add("5", "请求/被请求", "Requested");
            cot.Add("6", "激活", "Activation，主站发命令");
            cot.Add("7", "激活确认", "Activation confirmation");
            cot.Add("8", "停止激活", "Deactivation");
            cot.Add("9", "停止激活确认", "Deactivation confirmation");
            cot.Add("10", "激活终止", "Activation termination，命令执行结束");
            cot.Add("11", "远方命令引起的返送", "Return information caused by remote command");
            cot.Add("12", "当地命令引起的返送", "Return information caused by local command");
            cot.Add("13", "文件传输", "File transfer");
            cot.Add("20", "响应站召唤", "Introgenated by station，总召唤上送");
            cot.Add("21", "响应第1组召唤", "Interrogated by group 1");
            cot.Add("22", "响应第2组召唤", "Interrogated by group 2");
            cot.Add("23", "响应第3组召唤", "Interrogated by group 3");
            cot.Add("24", "响应第4组召唤", "Interrogated by group 4");
            cot.Add("25", "响应第5组召唤", "Interrogated by group 5");
            cot.Add("26", "响应第6组召唤", "Interrogated by group 6");
            cot.Add("27", "响应第7组召唤", "Interrogated by group 7");
            cot.Add("28", "响应第8组召唤", "Interrogated by group 8");
            cot.Add("29", "响应第9组召唤", "Interrogated by group 9");
            cot.Add("30", "响应第10组召唤", "Interrogated by group 10");
            cot.Add("31", "响应第11组召唤", "Interrogated by group 11");
            cot.Add("32", "响应第12组召唤", "Interrogated by group 12");
            cot.Add("33", "响应第13组召唤", "Interrogated by group 13");
            cot.Add("34", "响应第14组召唤", "Interrogated by group 14");
            cot.Add("35", "响应第15组召唤", "Interrogated by group 15");
            cot.Add("36", "响应第16组召唤", "Interrogated by group 16");
            cot.Add("37", "响应累计量召唤", "Interrogated by counter");
            cot.Add("38", "响应累计量第1组", "Interrogated by counter group 1");
            cot.Add("39", "响应累计量第2组", "Interrogated by counter group 2");
            cot.Add("40", "响应累计量第3组", "Interrogated by counter group 3");
            cot.Add("41", "响应累计量第4组", "Interrogated by counter group 4");
            cot.Add("42", "未知编号", "Unknown identifier");
            cot.Add("44", "远程召唤", "Remote interrogated");

            // ---------------- U 帧控制功能表 ----------------
            var uf = T("104-帧格式", "U 帧控制功能对照表",
"U 帧控制域 4 字节（完整帧：68 04 + 控制域）。同一时刻只激活一个功能。");
            uf.Add("STARTDT act", "07 00 00 00", "启动数据传输-激活（主站→子站）");
            uf.Add("STARTDT con", "0B 00 00 00", "启动数据传输-确认（子站→主站）");
            uf.Add("STOPDT act", "13 00 00 00", "停止数据传输-激活");
            uf.Add("STOPDT con", "1B 00 00 00", "停止数据传输-确认");
            uf.Add("TESTFR act", "43 00 00 00", "测试帧-激活（保活/检测链路）");
            uf.Add("TESTFR con", "83 00 00 00", "测试帧-确认");

            // ---------------- 品质描述 QDS 表 ----------------
            var qds = T("104-地址与元素", "品质描述词 QDS 位定义",
"QDS 1 字节，bit0 为最低位。数据通常有效时=0x00。");
            qds.Add("bit0 (0x01)", "OV", "溢出 Overflow");
            qds.Add("bit1 (0x02)", "EX", "超范围 Out of range");
            qds.Add("bit2 (0x04)", "BL", "闭锁 Blocked");
            qds.Add("bit3 (0x08)", "SB", "取代 Substituted");
            qds.Add("bit4 (0x10)", "NT", "不刷新/非当前 Not topical");
            qds.Add("bit5 (0x20)", "保留", "Reserved");
            qds.Add("bit6 (0x40)", "保留", "Reserved");
            qds.Add("bit7 (0x80)", "IV", "无效 Invalid（此值应忽略）");

            // ---------------- SCO/DCO 表 ----------------
            var sco = T("104-报文实例", "命令限定词 SCO/DCO",
"遥控命令的信息元素。SCO 单点，DCO 双点，均 1 字节。");
            sco.Add("0x81", "SCO 选择-合", "bit7=1 选择，bit0=1 合");
            sco.Add("0x80", "SCO 选择-分", "bit7=1 选择，bit0=0 分");
            sco.Add("0x01", "SCO 执行-合", "bit7=0 执行，bit0=1 合");
            sco.Add("0x00", "SCO 执行-分", "bit7=0 执行，bit0=0 分");
            sco.Add("0x83", "DCO 选择-合", "双点命令，选择合闸");
            sco.Add("0x84", "DCO 选择-分", "双点命令，选择分闸");
            sco.Add("0x03", "DCO 执行-合", "双点命令，执行合闸");
            sco.Add("0x04", "DCO 执行-分", "双点命令，执行分闸");

            // ---------------- 61850 逻辑节点 ----------------
            var ln = T("61850-模型与报文", "61850 常用逻辑节点",
"逻辑节点 4 字母，首字母为功能组。");
            ln.Add("XCBR", "断路器", "开关设备-X，断路器位置与操作");
            ln.Add("XSWI", "隔离开关", "隔离开关");
            ln.Add("CSWI", "开关控制", "断路器/隔离开关控制");
            ln.Add("CILO", "联锁", "开关联锁逻辑");
            ln.Add("MMXU", "三相测量", "电压、电流、功率、频率测量");
            ln.Add("MMXN", "单相测量", "单相测量值");
            ln.Add("PTOC", "过电流保护", "过流/零序过流保护");
            ln.Add("PDIFF", "差动保护", "差动保护");
            ln.Add("PDIS", "距离保护", "阻抗/距离保护");
            ln.Add("PTOV", "过电压保护", "过电压保护");
            ln.Add("PTUV", "低电压保护", "低电压保护");
            ln.Add("TCTR", "电流互感器", "电流采样");
            ln.Add("TVTR", "电压互感器", "电压采样");
            ln.Add("GGIO", "通用输入输出", "通用 I/O，扩展用");
            ln.Add("MENV", "环境测量", "温度湿度等");
        }
    }
}
