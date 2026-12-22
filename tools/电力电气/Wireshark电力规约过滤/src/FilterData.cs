using System.Collections.Generic;

namespace WsFilter
{
    // 一条过滤规则：分类 / 标题 / 表达式 / 说明 / 关键词
    public class FilterItem
    {
        public string Section, Title, Expr, Note, Keywords;
        public FilterItem(string s, string t, string e, string n, string k)
        { Section = s; Title = t; Expr = e; Note = n; Keywords = k; }
    }

    public static class FilterData
    {
        public static readonly string[] Sections = new string[] {
            "104-基础抓包", "104-帧类型", "104-ASDU筛选", "104-遥控与总召",
            "101与串口", "61850-MMS", "61850-GOOSE", "61850-SV采样值",
            "Modbus", "DNP3", "其他规约", "通用抓包技巧"
        };

        public static List<FilterItem> Items = new List<FilterItem>();

        static FilterData()
        {
            // ===== 104 基础抓包 =====
            A("104-基础抓包", "104 全部报文（按端口）", "tcp.port == 2404",
              "104 规约默认 TCP 端口 2404，先框定端口再叠加条件", "104 端口 全部 2404");
            A("104-基础抓包", "104 报文（按协议字段，Wireshark 3.2+）", "iec60870_104",
              "让 Wireshark 按 104 协议解析后过滤；需抓包时协议识别正确", "104 协议 iec60870_104");
            A("104-基础抓包", "客户端→主站 / 子站→主站（按 IP）", "tcp.port == 2404 && ip.src == 192.168.1.100",
              "把 IP 换成子站地址；反向用 ip.dst", "104 IP 源地址 子站");
            A("104-基础抓包", "只看某个 TCP 流", "tcp.stream == 0",
              "右键某包 → 追踪 TCP 流，流号填进来；多连接时很有用", "104 流 stream 会话");

            // ===== 104 帧类型 =====
            A("104-帧类型", "I 帧（信息帧，带数据）", "iec60870_104.type == 0",
              "I 帧携带 ASDU，遥信遥测都在这里。老版本可用 tcp.port==2404 && tcp.len>6", "I帧 信息帧 数据");
            A("104-帧类型", "S 帧（确认帧）", "iec60870_104.type == 1",
              "S 帧只做接收确认，长度固定 6 字节（tcp.len==6 且控制域 01 00）", "S帧 确认");
            A("104-帧类型", "U 帧（控制帧）", "iec60870_104.type == 2",
              "STARTDT/STOPDT/TESTFR 都属 U 帧", "U帧 控制 STARTDT");
            A("104-帧类型", "U 帧-启动传输 STARTDT", "iec60870_104.utype == 0",
              "建链第一步：STARTDT act/con；字段值以实际解码为准，可点字段右键当作过滤器", "STARTDT 启动 建链");
            A("104-帧类型", "I 帧按发送序号", "iec60870_104.tx == 100",
              "N(S) 发送序号，用来查丢包、重传", "序号 tx 发送");
            A("104-帧类型", "I 帧按接收序号", "iec60870_104.rx == 100",
              "N(R) 接收序号，确认到哪一帧", "序号 rx 接收");

            // ===== 104 ASDU 筛选 =====
            A("104-ASDU筛选", "按类型标识 TypeID（新版字段）", "iec60870_asdu.typeid == 13",
              "13=短浮点遥测，1=单点遥信，3=双点遥信，30=带时标单点。数字见下方对照", "typeid 类型标识 遥测 遥信");
            A("104-ASDU筛选", "单点遥信（TypeID=1）", "iec60870_asdu.typeid == 1",
              "不带时标的单点遥信", "单点遥信 1");
            A("104-ASDU筛选", "SOE 带时标遥信（TypeID=30）", "iec60870_asdu.typeid == 30",
              "M_SP_TB_1，带 CP56Time2a 时标", "SOE 时标 30");
            A("104-ASDU筛选", "短浮点遥测（TypeID=13）", "iec60870_asdu.typeid == 13",
              "M_ME_NC_1，最常见的遥测类型", "遥测 浮点 13");
            A("104-ASDU筛选", "按传送原因 COT", "iec60870_asdu.causetx == 3",
              "3=突发/自发，1=周期，6=激活，7=激活确认，20=总召唤响应", "COT 传送原因 突发 周期");
            A("104-ASDU筛选", "按公共地址（站地址）", "iec60870_asdu.addr == 1",
              "COA，通常对应子站/RTU 地址", "公共地址 COA 站地址");
            A("104-ASDU筛选", "按信息对象地址（点号）", "iec60870_asdu.ioa == 4097",
              "IOA 是 24 位值：IOA3*65536+IOA2*256+IOA1。右键字段可 Add as column", "IOA 点号 信息对象地址");
            A("104-ASDU筛选", "某站的某遥测点（组合）", "tcp.port == 2404 && iec60870_asdu.typeid == 13 && iec60870_asdu.addr == 1 && iec60870_asdu.ioa == 4097",
              "精确定位：104端口 + 遥测类型 + 站号 + 点号", "组合 精确定位 遥测点");
            A("104-ASDU筛选", "单点遥信为合位", "iec60870_asdu.siq.spi == 1",
              "SIQ 的单点信息位，1=合、0=分；先确认 typeid==1", "遥信 合位 分位 spi");
            A("104-ASDU筛选", "品质无效的数据（IV=1）", "iec60870_asdu.qds.iv == 1",
              "筛出品质标记为无效的数据点，排查坏数据很有用", "品质 IV 无效 坏数据");
            A("104-ASDU筛选", "旧版 Wireshark（≤3.0）字段对照", "104asdu.typeid == 13 && 104asdu.ioa == 4097",
              "老版本前缀是 104asdu / 104apci，新版是 iec60870_asdu / iec60870_104。若新版字段报错就用这个", "旧版 3.0 104asdu 兼容");

            // ===== 104 遥控与总召 =====
            A("104-遥控与总召", "总召唤命令（C_IC_NA_1）", "iec60870_asdu.typeid == 100",
              "主站发起的总召唤，TypeID=100", "总召唤 100 召唤");
            A("104-遥控与总召", "总召唤响应（COT=20）", "iec60870_asdu.typeid == 100 && iec60870_asdu.causetx == 20",
              "子站响应总召唤上送全数据", "总召唤响应 20");
            A("104-遥控与总召", "遥控命令（单点 C_SC_NA_1）", "iec60870_asdu.typeid == 45",
              "单点遥控，TypeID=45", "遥控 45 C_SC");
            A("104-遥控与总召", "遥控命令（双点 C_DC_NA_1）", "iec60870_asdu.typeid == 46",
              "双点遥控，TypeID=46", "遥控 46 C_DC");
            A("104-遥控与总召", "遥控选择/执行（SCO 位）", "iec60870_asdu.typeid == 45 && iec60870_asdu.sco.se == 1",
              "SCO 的 SE 位：1=选择，0=执行", "遥控 选择 执行 sco");
            A("104-遥控与总召", "时钟同步命令（C_CS_NA_1）", "iec60870_asdu.typeid == 103",
              "对时报文，TypeID=103", "对时 时钟同步 103");
            A("104-遥控与总召", "初始化结束（M_EI_NA_1）", "iec60870_asdu.typeid == 70",
              "子站重启后上送，排查装置重启", "初始化 重启 70");

            // ===== 101 与串口 =====
            A("101与串口", "101 规约（新版字段）", "iec60870_101",
              "串口 101 规约，Wireshark 3.2+ 协议前缀 iec60870_101", "101 串口 iec60870_101");
            A("101与串口", "FT1.2 帧（101链路层）", "iec60870_101",
              "先按协议过滤，再叠加 iec60870_asdu.* 字段", "FT1.2 链路层 101");

            // ===== 61850 MMS =====
            A("61850-MMS", "MMS 全部（TCP 102）", "tcp.port == 102",
              "IEC 61850 MMS 服务走 TCP 102 端口", "MMS 102 61850");
            A("61850-MMS", "MMS 读请求（read）", "mms && mms.confirmedServiceRequest",
              "MMS 读服务请求，先确保 Wireshark 识别为 MMS", "MMS read 读 请求");
            A("61850-MMS", "MMS 报告（report / informationReport）", "mms && mms.informationReport",
              "遥信变位、遥测上送常走报告服务", "MMS report 报告 上送");
            A("61850-MMS", "MMS 控制命令（write）", "mms && mms.write",
              "写服务，遥控/定值下发常用", "MMS write 写 遥控 定值");
            A("61850-MMS", "按逻辑节点/数据对象名", "mms && mms.objectName contains \"MMXU\"",
              "把 MMXU 换成 XCBR/PTOC 等逻辑节点；字符串匹配用 contains", "逻辑节点 MMXU XCBR objectName");

            // ===== 61850 GOOSE =====
            A("61850-GOOSE", "GOOSE 全部（以太类型 0x88b8）", "etherproto == 0x88b8",
              "GOOSE 直接跑在以太网链路层，不经 TCP/IP", "GOOSE 88b8 61850");
            A("61850-GOOSE", "GOOSE（按协议字段）", "goose",
              "让 Wireshark 按 GOOSE 解析", "GOOSE 协议");
            A("61850-GOOSE", "GOOSE 按 APPID", "goose.appID == 0x1000",
              "APPID 区分不同 GOOSE 控制块，按工程配置填", "GOOSE APPID 控制块");
            A("61850-GOOSE", "GOOSE 按数据集名称", "goose.gocbRef contains \"GOOSE1\"",
              "gocbRef 是 GOOSE 控制块引用，定位具体控制块", "GOOSE gocbRef 数据集");
            A("61850-GOOSE", "GOOSE 状态号变位（stNum）", "goose.stNum >= 1",
              "stNum 每次变位+1，用来抓事件；配合 sqNum 看重传", "GOOSE stNum sqNum 变位 重传");
            A("61850-GOOSE", "GOOSE 跳闸报文（常见数据）", "etherproto == 0x88b8 && goose.allData contains \"01\"",
              "粗略筛跳闸/分闸数据，具体编码按工程点位", "GOOSE 跳闸 分闸 allData");

            // ===== 61850 SV 采样值 =====
            A("61850-SV采样值", "SV 全部（以太类型 0x88ba）", "etherproto == 0x88ba",
              "采样值 SV/SMV 直接跑链路层", "SV SMV 88ba 采样值");
            A("61850-SV采样值", "SV（按协议字段）", "sv",
              "让 Wireshark 按 SV 解析", "SV 协议");
            A("61850-SV采样值", "SV 按 APPID", "sv.appID == 0x4000",
              "APPID 区分不同采样值控制块", "SV APPID 控制块");
            A("61850-SV采样值", "SV 按采样率/计数器", "sv.smpCnt >= 0",
              "smpCnt 采样计数器，检查丢采样、计数跳变", "SV smpCnt 采样率 丢包");

            // ===== Modbus =====
            A("Modbus", "Modbus TCP（端口 502）", "tcp.port == 502",
              "Modbus TCP 默认端口 502", "Modbus 502 TCP");
            A("Modbus", "Modbus（按协议字段）", "modbus",
              "让 Wireshark 按 Modbus 解析", "Modbus 协议");
            A("Modbus", "按功能码读寄存器（03）", "modbus.func_code == 3",
              "03=读保持寄存器，遥测常用", "Modbus 功能码 03 读寄存器");
            A("Modbus", "按功能码写单个寄存器（06）", "modbus.func_code == 6",
              "06=写单个保持寄存器", "Modbus 功能码 06 写寄存器");
            A("Modbus", "按功能码读线圈（01）", "modbus.func_code == 1",
              "01=读线圈，遥信常用", "Modbus 功能码 01 线圈 遥信");
            A("Modbus", "按寄存器地址", "modbus.reference_num == 40001",
              "寄存器起始地址，按点表填", "Modbus 寄存器地址 reference_num");
            A("Modbus", "Modbus 异常响应", "modbus.exception_code",
              "筛出异常响应，排查通信错误", "Modbus 异常 错误 exception");

            // ===== DNP3 =====
            A("DNP3", "DNP3 TCP（端口 20000）", "tcp.port == 20000",
              "DNP3 over TCP 常用端口 20000", "DNP3 20000 TCP");
            A("DNP3", "DNP3（按协议字段）", "dnp3",
              "让 Wireshark 按 DNP3 解析", "DNP3 协议");
            A("DNP3", "DNP3 按站地址", "dnp3.dest == 1",
              "目的站地址；源地址用 dnp3.src", "DNP3 站地址 dest src");
            A("DNP3", "DNP3 按功能码", "dnp3.func == 1",
              "功能码，1=读数据；具体码值查 DNP3 规范", "DNP3 功能码 func");

            // ===== 其他规约 =====
            A("其他规约", "OPC UA（TCP 4840）", "tcp.port == 4840",
              "OPC UA 默认端口 4840", "OPC UA 4840");
            A("其他规约", "MQTT（TCP 1883）", "tcp.port == 1883",
              "物联网/能源管理常用 MQTT", "MQTT 1883 物联网");
            A("其他规约", "DL/T 645 电表（常走串口转网口）", "tcp contains 68:04",
              "645 规约帧以 68 开头，转网口后可用字节串粗筛", "645 电表 规约");
            A("其他规约", "IEC 62351 安全（TLS 层）", "tls",
              "带安全认证的规约走 TLS，先按 tls 过滤", "62351 TLS 安全 加密");

            // ===== 通用抓包技巧 =====
            A("通用抓包技巧", "只看某 IP 的流量", "ip.addr == 192.168.1.100",
              "源或目的为该 IP 的所有包", "IP 地址 定位");
            A("通用抓包技巧", "排除某 IP", "!ip.addr == 192.168.1.100",
              "去掉某主机流量，减少干扰", "排除 过滤");
            A("通用抓包技巧", "TCP 重传（查网络质量）", "tcp.analysis.retransmission",
              "重传多说明链路差，104 规约会卡顿", "重传 丢包 网络质量");
            A("通用抓包技巧", "TCP 乱序", "tcp.analysis.out_of_order",
              "乱序包，配合重传排查", "乱序 out_of_order");
            A("通用抓包技巧", "只看指定长度的包（104短帧）", "tcp.len == 6",
              "104 的 S/U 帧长度固定 6，I 帧更长", "长度 tcp.len 短帧");
            A("通用抓包技巧", "组合：某IP的104 I帧", "ip.addr == 192.168.1.100 && tcp.port == 2404 && iec60870_104.type == 0",
              "多条件用 && 连接，按 IP+端口+帧类型精确定位", "组合 IP 104 I帧");
        }

        private static void A(string sec, string title, string expr, string note, string kw)
        {
            Items.Add(new FilterItem(sec, title, expr, note, kw));
        }
    }
}
