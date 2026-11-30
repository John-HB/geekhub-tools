using System;
using System.Collections.Generic;
using System.IO;

namespace LanguageLookup
{
    public static class Data
    {
        public static readonly ToolConfig Config = new ToolConfig
        {
            Title = "常见英文缩写",
            FolderName = "常见英文缩写",
            Hint = "输入缩写、英文全称、中文解释或分类",
            CategoryLabel = "分类",
            ColumnTitles = new string[] { "缩写", "英文全称", "分类" },
            ColumnWidths = new int[] { 110, 340, 150 },
            FieldLabels = new string[] { "英文全称", "中文解释", "使用提示" },
            ShowCategoryTabs = false,
            CategoryTabs = new string[0],
            PrimaryFilterLabel = "分类",
            SecondaryFilterLabel = ""
        };

        public static Entry[] Load()
        {
            const string raw = @"AI|IT|Artificial Intelligence|人工智能|用于机器学习、语音识别等智能技术
API|IT|Application Programming Interface|应用程序编程接口|软件之间调用功能的约定
CPU|IT|Central Processing Unit|中央处理器|电脑的核心运算部件
GPU|IT|Graphics Processing Unit|图形处理器|擅长并行处理图形和人工智能计算
RAM|IT|Random Access Memory|随机存取存储器|通常指电脑运行内存
ROM|IT|Read-Only Memory|只读存储器|通常用于固件或存储介质
HDD|IT|Hard Disk Drive|硬盘驱动器|以机械磁盘存储数据
SSD|IT|Solid State Drive|固态硬盘|以闪存芯片存储数据
USB|IT|Universal Serial Bus|通用串行总线|常见外设接口与连接标准
OS|IT|Operating System|操作系统|如 Windows、macOS、Linux
PC|IT|Personal Computer|个人计算机|也可指个人电脑
URL|网络|Uniform Resource Locator|统一资源定位符|即网页或网络资源的地址
HTML|IT|HyperText Markup Language|超文本标记语言|用于描述网页结构
CSS|IT|Cascading Style Sheets|层叠样式表|用于控制网页样式
JS|IT|JavaScript|JavaScript 脚本语言|用于网页交互，也可用于服务端
HTTP|网络|HyperText Transfer Protocol|超文本传输协议|网页传输的基础协议
HTTPS|网络|HyperText Transfer Protocol Secure|安全超文本传输协议|在 HTTP 上加入 TLS 加密
FTP|网络|File Transfer Protocol|文件传输协议|用于在客户端和服务器间传文件
IP|网络|Internet Protocol|互联网协议|也常指 IP 地址
DNS|网络|Domain Name System|域名系统|把域名转换为 IP 地址
DHCP|网络|Dynamic Host Configuration Protocol|动态主机配置协议|自动分配 IP 等网络参数
VPN|网络|Virtual Private Network|虚拟专用网络|通过加密通道连接私有网络
Wi-Fi|网络|Wireless Fidelity|无线保真|通常指无线局域网技术
LAN|网络|Local Area Network|局域网|覆盖较小范围的网络
WAN|网络|Wide Area Network|广域网|覆盖较大地理范围的网络
TCP|网络|Transmission Control Protocol|传输控制协议|提供可靠、有序的数据传输
UDP|网络|User Datagram Protocol|用户数据报协议|无连接、低延迟的数据传输
QR|IT|Quick Response|快速响应|QR code 指二维码
PDF|办公|Portable Document Format|便携式文档格式|常用于电子文档交换
DOC|办公|Document|文档|常见 Word 文档扩展名形式
CSV|办公|Comma-Separated Values|逗号分隔值|用逗号分隔字段的表格文本
SaaS|IT|Software as a Service|软件即服务|通过互联网按需使用软件
PaaS|IT|Platform as a Service|平台即服务|向开发者提供应用运行平台
IaaS|IT|Infrastructure as a Service|基础设施即服务|按需提供服务器和存储资源
CDN|网络|Content Delivery Network|内容分发网络|把内容缓存到离用户更近的节点
CD-ROM|IT|Compact Disc Read-Only Memory|只读光盘|只能读取的光盘存储介质
IoT|IT|Internet of Things|物联网|让日常设备联网并交换数据
GPS|网络|Global Positioning System|全球定位系统|提供位置和时间信息
RFID|IT|Radio Frequency Identification|射频识别|用无线电波识别标签
NFC|网络|Near Field Communication|近场通信|常用于手机支付和近距传输
AR|IT|Augmented Reality|增强现实|在真实世界上叠加数字信息
VR|IT|Virtual Reality|虚拟现实|用计算机生成沉浸式环境
UI|IT|User Interface|用户界面|用户与软件交互的界面
UX|IT|User Experience|用户体验|用户使用产品时的整体感受
ID|生活|Identification|身份证明；标识|ID card 指身份证或身份卡
App|IT|Application|应用程序|通常指移动端应用
CEO|商务|Chief Executive Officer|首席执行官|公司最高行政负责人
CFO|商务|Chief Financial Officer|首席财务官|负责公司财务管理
COO|商务|Chief Operating Officer|首席运营官|负责公司日常运营
CTO|商务|Chief Technology Officer|首席技术官|负责技术方向与研发管理
HR|商务|Human Resources|人力资源|也指人力资源部门
MBA|商务|Master of Business Administration|工商管理硕士|常见商科研究生学位
KPI|商务|Key Performance Indicator|关键绩效指标|衡量目标完成情况
OKR|商务|Objectives and Key Results|目标与关键成果|用于目标管理与对齐
ROI|商务|Return on Investment|投资回报率|衡量投入产生的收益
VAT|商务|Value Added Tax|增值税|许多国家对商品和服务增值部分征税
GDP|经济|Gross Domestic Product|国内生产总值|一定时期内一国境内最终产品价值
GNP|经济|Gross National Product|国民生产总值|一国国民拥有的生产要素产出
IPO|商务|Initial Public Offering|首次公开募股|公司首次向公众发行股票
SOP|商务|Standard Operating Procedure|标准作业程序|规范日常操作步骤
PR|商务|Public Relations|公共关系|也常指公关工作或人员
CRM|商务|Customer Relationship Management|客户关系管理|管理与维护客户关系
ERP|商务|Enterprise Resource Planning|企业资源计划|整合企业内部业务流程
B2B|商务|Business to Business|企业对企业|企业间的商业交易模式
B2C|商务|Business to Consumer|企业对消费者|企业直接面向个人销售
FAQ|办公|Frequently Asked Questions|常见问题解答|常见于网站和产品说明
ETA|旅行|Estimated Time of Arrival|预计到达时间|也常用于估计完成时间
PO|商务|Purchase Order|采购订单|买方向卖方发出的正式采购文件
ATM|生活|Automated Teller Machine|自动取款机|银行自助设备
SMS|网络|Short Message Service|短信服务|手机传统文字短信
MMS|网络|Multimedia Messaging Service|彩信服务|可发送图片和音频的短信业务
P2P|网络|Peer to Peer|点对点|节点之间直接交换数据或资产
OTA|网络|Over-The-Air|空中下载|通过无线网络远程更新或分发
IM|网络|Instant Messaging|即时通信|如聊天软件中的实时消息
VIP|生活|Very Important Person|贵宾；重要人物|也表示高级会员或专属服务
DIY|生活|Do It Yourself|自己动手做|强调亲自完成制作或维修
ASAP|办公|As Soon As Possible|尽快|常用于邮件和工作沟通
FYI|办公|For Your Information|供你参考|用于转发信息而不要求回复
RSVP|社交|Répondez s'il vous plaît|请回复是否出席|常见于正式邀请函
PS|办公|Postscript|附言；又及|写在正文后的补充说明
CC|办公|Carbon Copy|抄送|让其他收件人看到该邮件
BCC|办公|Blind Carbon Copy|密送|其他收件人看不到密送对象
IQ|生活|Intelligence Quotient|智商|衡量智力测验结果的指标
EQ|生活|Emotional Quotient|情商|常指理解和管理情绪的能力
AM|生活|Ante Meridiem|上午|午夜至中午的时间表示
PM|生活|Post Meridiem|下午|中午至午夜的时间表示
BC|历史|Before Christ|公元前|用于公元前的年份
AD|历史|Anno Domini|公元|用于公元后的年份
Mr.|生活|Mister|先生|用于成年男性姓名前
Mrs.|生活|Mistress|夫人；太太|传统上用于已婚女性
Ms.|生活|Miss or Mistress|女士|不标明婚姻状况的女性称谓
Dr.|生活|Doctor|医生；博士|可用于医学博士或其他领域博士
Prof.|生活|Professor|教授|用于学术职称
St.|生活|Saint|圣；圣人|也常用于街道名 Street 的缩写
Ave.|生活|Avenue|大道|常见于地址中的道路名称
Rd.|生活|Road|路；道路|常见于地址中的道路名称
Jan.|生活|January|一月|月份缩写
Feb.|生活|February|二月|月份缩写
Mar.|生活|March|三月|月份缩写
Apr.|生活|April|四月|月份缩写
Jun.|生活|June|六月|月份缩写
Jul.|生活|July|七月|月份缩写
Aug.|生活|August|八月|月份缩写
Sep.|生活|September|九月|月份缩写
Oct.|生活|October|十月|月份缩写
Nov.|生活|November|十一月|月份缩写
Dec.|生活|December|十二月|月份缩写
Mon.|生活|Monday|星期一|星期缩写
Tue.|生活|Tuesday|星期二|星期缩写
Wed.|生活|Wednesday|星期三|星期缩写
Thu.|生活|Thursday|星期四|星期缩写
Fri.|生活|Friday|星期五|星期缩写
Sat.|生活|Saturday|星期六|星期缩写
Sun.|生活|Sunday|星期日|星期缩写
min.|生活|minute|分钟|时间或角度单位
max.|生活|maximum|最大；最大值|表示上限
approx.|生活|approximately|大约|用于数字或时间估计
No.|生活|Number|编号|常写作 No. 1
etc.|生活|et cetera|等等|用于列举未尽事项
e.g.|办公|exempli gratia|例如|来自拉丁语
i.e.|办公|id est|即；也就是说|用于进一步解释
A/C|生活|Air Conditioning|空调|常见于房屋和酒店信息
A4|办公|A4 paper|A4 纸|国际常用的纸张规格
FBI|生活|Federal Bureau of Investigation|美国联邦调查局|美国联邦执法机构
CIA|生活|Central Intelligence Agency|美国中央情报局|美国情报机构
UN|生活|United Nations|联合国|国际组织
USA|生活|United States of America|美利坚合众国|美国常用英文缩写
UK|生活|United Kingdom|联合王国|通常指英国
EU|生活|European Union|欧洲联盟|欧洲区域性组织
WWW|网络|World Wide Web|万维网|互联网中的超文本信息服务
HTML5|IT|HyperText Markup Language 5|超文本标记语言第五版|支持更丰富的网页应用
4G|网络|Fourth Generation|第四代移动通信技术|常用于移动数据网络
5G|网络|Fifth Generation|第五代移动通信技术|具有更高速率和低延迟
8K|IT|8K Resolution|8K 分辨率|约 7680×4320 像素的显示规格
LED|IT|Light Emitting Diode|发光二极管|广泛用于照明和显示屏
LCD|IT|Liquid Crystal Display|液晶显示器|利用液晶控制显示
ATM PIN|生活|Automated Teller Machine Personal Identification Number|银行卡个人识别码|使用自动取款机时输入
PDF/A|办公|Portable Document Format for Archiving|归档用便携式文档格式|适合长期保存电子文档";
            var result = new List<Entry>();
            foreach (string line in raw.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = line.Split('|');
                if (p.Length < 5) throw new InvalidDataException("英文缩写数据格式错误：" + line);
                result.Add(new Entry(p[0].Trim(), p[1].Trim(), p[2].Trim(), p[3].Trim(), p[4].Trim()));
            }
            return result.ToArray();
        }
    }
}
