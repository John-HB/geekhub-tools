using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GeekHubTools;

internal sealed class Question
{
    public string Category, Text, Options, Answer, Explanation;
    public string[] OptionList;
    public Question(string[] p)
    {
        Category = p[0]; Text = p[1]; Options = p[2]; Answer = p[3]; Explanation = p[4];
        OptionList = Options.Split('；');
    }
}

internal sealed class MainForm : Form
{
    private readonly List<Question> all = new List<Question>();
    private List<Question> current = new List<Question>();
    private readonly ComboBox category;
    private readonly TextBox questionText;
    private readonly Button[] optionButtons = new Button[4];
    private readonly Label feedback;
    private readonly Label progress;
    private readonly string wrongPath = Store.PathFor("计算机基础题库", "wrong_questions.csv");
    private int index;
    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "计算机基础题库"; Width = 940; Height = 700; StartPosition = FormStartPosition.CenterScreen; Font = Theme.UiFont;
        string raw = "计算机组成|冯·诺依曼计算机的核心思想是？|存储程序；手工计算；模拟信号；电子管|存储程序|程序和数据以二进制形式存放在存储器中，控制器按指令顺序执行。\n计算机组成|计算机中负责解释并执行指令的部件是？|运算器；控制器；存储器；输入设备|控制器|控制器从存储器取指令、译码并产生控制信号。\n计算机组成|通常衡量 CPU 主频的单位是？|GB；MHz；DPI；Mbps|MHz|主频表示每秒时钟周期数，常用 GHz。\n计算机组成|1 KiB 等于多少字节？|1000；1024；2048；10000|1024|Ki 表示二进制倍数，1 KiB=2¹⁰ B。\n计算机组成|下列哪一项属于易失性存储器？|RAM；ROM；硬盘；U盘|RAM|断电后 RAM 内容通常丢失。\n计算机组成|Cache 位于 CPU 与主存之间，主要作用是？|永久存储；提高访问速度；打印输出；联网|提高访问速度|利用程序访问的局部性减少 CPU 等待时间。\n计算机组成|运算器中 ALU 的中文名称是？|算术逻辑单元；地址逻辑单元；高级语言单元；自动加载单元|算术逻辑单元|ALU 完成算术运算和逻辑运算。\n计算机组成|指令执行过程通常依次为？|执行、译码、取指；取指、译码、执行；译码、取指、写回；写回、执行、译码|取指、译码、执行|完整流水线还可能包括取操作数和写回等阶段。\n计算机组成|下列设备中属于输出设备的是？|键盘；鼠标；显示器；扫描仪|显示器|显示器把计算机处理结果呈现给用户。\n计算机组成|CPU 中用于临时存放正在处理数据的是？|寄存器；总线；光盘；网卡|寄存器|寄存器速度最快，但容量很小。\n计算机组成|总线按传输内容通常分为？|地址总线、数据总线、控制总线；内存、外存、缓存；串口、并口、USB；CPU、GPU、NPU|地址总线、数据总线、控制总线|三类总线分别传输地址、数据和控制信息。\n计算机组成|磁盘存取时间不包括？|寻道时间；旋转延迟；数据传输时间；开机时间|开机时间|存取时间通常由寻道、旋转延迟和传输时间组成。\n计算机组成|下列哪一项是只读存储器？|RAM；ROM；SSD；DDR|ROM|ROM 常用于保存固化的引导或系统信息。\n计算机组成|补码的主要优点是？|便于浮点运算；统一加减法运算；扩大内存；提高分辨率|统一加减法运算|有符号数用补码表示后，减法可转换为加法。\n计算机组成|若采用 8 位无符号整数，最大值为？|127；128；255；256|255|2⁸-1=255。\n计算机组成|若采用 8 位原码表示有符号整数，其最小值通常为？|-255；-128；-127；0|-127|原码有 +0 和 -0 两个表示，范围为 -127～127。\n计算机组成|ASCII 编码最初主要用于表示？|英文字符；汉字；图片；声音|英文字符|ASCII 是 7 位字符编码。\n计算机组成|下列哪一种进制数可以直接对应二进制每一位？|八进制和十六进制；十进制和七进制；十二进制和六十进制；二进制和九进制|八进制和十六进制|3 位二进制对应 1 位八进制，4 位对应 1 位十六进制。\n计算机组成|计算机体系结构与计算机组成的区别是？|前者研究概念结构，后者研究具体实现；前者研究软件，后者研究硬件；完全相同；前者只研究网络|前者研究概念结构，后者研究具体实现|体系结构关注程序员可见的属性，组成关注硬件实现。\n计算机组成|GPU 通常更适合？|大量并行计算；串行分支密集任务；机械打印；电源管理|大量并行计算|GPU 核心多，适合图形、矩阵和并行计算。\n操作系统|进程与线程的根本区别是？|线程是资源分配的基本单位；进程是 CPU 调度基本单位；进程是资源分配的基本单位，线程是 CPU 调度基本单位；二者完全相同|进程是资源分配的基本单位，线程是 CPU 调度基本单位|同一进程内线程共享部分地址空间和资源。\n操作系统|下列哪种情况最可能发生死锁？|多个进程互斥等待对方资源；所有进程等待 CPU；文件写入磁盘；进程正常退出|多个进程互斥等待对方资源|死锁通常与互斥、占有且等待、不可剥夺、循环等待有关。\n操作系统|进程的基本状态不包括？|就绪；运行；阻塞；完成|完成|基本状态通常为就绪、运行、阻塞。\n操作系统|处于运行态的进程时间片用完后会转为？|就绪态；阻塞态；终止态；挂起态|就绪态|时间片到后回到就绪队列等待下一次调度。\n操作系统|分页存储管理的优点是？|消除外部碎片；完全消除内部碎片；支持程序浮动和离散存储；无需地址转换|支持程序浮动和离散存储|分页可能产生内部碎片，但可避免外部碎片。\n操作系统|页面置换算法中，OPT 算法是？|最佳置换算法；先进先出；最近最久未使用；随机置换|最佳置换算法|OPT 知道未来页面访问序列，主要用于理论比较。\n操作系统|LRU 算法的中文含义是？|最近最久未使用；最早最先使用；随机替换；最少使用|最近最久未使用|LRU 根据过去访问时间进行置换。\n操作系统|虚拟内存的主要作用是？|扩大可用地址空间；提高硬盘转速；消除所有缺页；增加 CPU 主频|扩大可用地址空间|通过内外存统一管理，使程序可使用超过物理内存的地址空间。\n操作系统|发生缺页中断时，通常需要？|调入所需页面；立即删除程序；关闭电源；格式化磁盘|调入所需页面|操作系统根据页面置换策略把页面调入内存。\n操作系统|文件的逻辑结构主要分为？|记录文件和流式文件；磁盘和光盘；目录和权限；源码和目标文件|记录文件和流式文件|逻辑结构独立于具体存储设备。\n操作系统|文件目录的主要作用是？|实现文件名到物理位置的映射；加速 CPU 运算；保存图像；管理网络协议|实现文件名到物理位置的映射|目录帮助用户定位和管理文件。\n操作系统|下列哪一种调度算法有利于短作业？|先来先服务；短作业优先；时间片轮转；优先级固定|短作业优先|SJF 可降低平均等待时间，但可能造成长作业饥饿。\n操作系统|时间片轮转调度适合？|分时交互系统；单道批处理；硬件中断；只读光盘|分时交互系统|轮转使各进程周期性获得 CPU，响应较及时。\n操作系统|进程同步中，信号量的 P 操作通常用于？|申请资源；释放资源；创建线程；结束进程|申请资源|P 操作可能阻塞，V 操作用于释放资源。\n操作系统|银行家算法主要用于？|避免死锁；实现文件压缩；计算路由；管理缓存|避免死锁|通过安全性检查决定是否分配资源。\n操作系统|以下哪个不是常见的 I/O 控制方式？|程序查询方式；中断方式；DMA 方式；分页方式|分页方式|分页属于内存管理，不是 I/O 控制方式。\n操作系统|DMA 方式的主要特点是？|外设与内存直接传送；CPU 逐字节搬运；只能输出；无需中断|DMA 方式|DMA 减少 CPU 对数据传输的直接干预。\n操作系统|系统调用的作用是？|用户程序请求操作系统服务；关闭显示器；格式化文本；连接蓝牙|用户程序请求操作系统服务|系统调用是用户态进入内核态的接口。\n操作系统|下列哪一种属于字符设备？|磁盘；打印机；U盘；磁带|打印机|字符设备通常按字符流访问，打印机是常见例子。\n网络|OSI 参考模型分为几层？|4；5；7；8|7|从下到上为物理、数据链路、网络、传输、会话、表示、应用层。\n网络|TCP/IP 模型通常分为几层？|3；4；5；7|4|常见四层为网络接口层、网际层、传输层、应用层。\n网络|HTTP 默认端口号是？|21；22；53；80|80|HTTPS 默认端口为 443。\n网络|DNS 的主要作用是？|域名解析为 IP 地址；加密网页；分配内存；压缩图片|域名解析为 IP 地址|DNS 将便于记忆的域名转换为 IP 地址。\n网络|下列哪一个协议提供可靠字节流传输？|TCP；UDP；IP；ICMP|TCP|TCP 通过确认、重传和顺序控制提供可靠传输。\n网络|UDP 的主要特点是？|无连接、不可靠；面向连接、可靠；只用于文件；必须加密|无连接、不可靠|UDP 开销小，常用于实时音视频和 DNS。\n网络|IPv4 地址由多少位二进制数组成？|16；32；64；128|32|通常写作四段十进制数，每段 0～255。\n网络|IPv6 地址由多少位二进制数组成？|32；64；128；256|128|IPv6 可缓解地址不足问题。\n网络|子网掩码的作用是？|区分网络地址和主机地址；加密数据；分配域名；压缩文件|区分网络地址和主机地址|IP 地址与掩码按位与可得到网络地址。\n网络|192.168.1.10/24 的网络地址是？|192.168.0.0；192.168.1.0；192.168.1.10；192.168.1.255|192.168.1.0|/24 表示前 24 位为网络位。\n网络|私有 IP 地址段 192.168.0.0/16 属于？|A 类；B 类；C 类；D 类|C 类|192.168 是私有地址范围。\n网络|MAC 地址工作在哪一层？|物理层；网络层；传输层；应用层|数据链路层|MAC 地址用于局域网内的帧寻址。\n网络|ARP 的主要作用是？|由 IP 地址查询 MAC 地址；由域名查询 IP；加密传输；路由选择|由 IP 地址查询 MAC 地址|ARP 在同一链路内解析 IPv4 到 MAC 地址。\n网络|交换机通常工作在哪一层？|物理层；数据链路层；网络层；应用层|数据链路层|普通交换机根据 MAC 地址转发帧。\n网络|路由器通常工作在哪一层？|数据链路层；网络层；传输层；会话层|网络层|路由器根据 IP 地址和路由表转发数据包。\n网络|默认网关的作用是？|访问其他网络时的下一跳；保存网页；分配 CPU；格式化磁盘|访问其他网络时的下一跳|主机把非本地网络的数据包交给默认网关。\n网络|TCP 三次握手的目的是？|建立可靠连接并同步序列号；传输文件；加密网页；分配域名|建立可靠连接并同步序列号|SYN、SYN+ACK、ACK 完成双向确认。\n网络|TCP 四次挥手中的 TIME_WAIT 主要作用是？|确认最后 ACK 并处理延迟报文；永久保存页面；增加带宽；建立路由|确认最后 ACK 并处理延迟报文|等待时间通常为 2MSL。\n网络|下列哪一个状态码表示资源未找到？|200；301；404；500|404|404 Not Found 表示服务器未找到请求资源。\n网络|HTTP 状态码 500 表示？|成功；重定向；服务器内部错误；未授权|服务器内部错误|5xx 通常表示服务器端错误。\n网络|GET 与 POST 的主要区别之一是？|GET 通常用于获取资源，POST 通常用于提交数据；POST 不能有请求体；GET 总是加密；二者完全相同|GET 通常用于获取资源，POST 通常用于提交数据|实际语义还受缓存、安全和幂等性等影响。\n网络|HTTPS 主要通过在 HTTP 下层使用什么提供安全？|TLS；FTP；SMTP；Telnet|TLS|TLS 提供机密性、完整性和身份认证。\n网络|对称加密的特点是？|加密解密使用相同密钥；没有密钥；只能公钥；不可解密|加密解密使用相同密钥|分发密钥是对称加密的重要问题。\n网络|非对称加密通常使用？|公钥和私钥；两个相同密码；随机端口；IP 地址|公钥和私钥|公钥可公开，私钥需保密。\n网络|DHCP 的主要作用是？|自动分配 IP 配置；解析网页；传输视频；管理权限|自动分配 IP 配置|可动态分配 IP、子网掩码、网关和 DNS 等。\n网络|NAT 的主要作用是？|实现私有网络与公网地址转换；提高 CPU 主频；存储文件；解析域名|实现私有网络与公网地址转换|NAT 常用于家庭和小型办公网络共享出口。\n网络|Ping 命令主要基于哪个协议？|ICMP；HTTP；FTP；SMTP|ICMP|Ping 通过 ICMP 回显请求和回显应答测试连通性。\n网络|Traceroute 的主要作用是？|显示到目标经过的路由路径；下载文件；设置 IP；加密网页|显示到目标经过的路由路径|不同操作系统命令名可能不同。\n数据库|关系数据库的基本组成单位是？|表；图像；视频；进程|表|表由行和列组成。\n数据库|主键的主要作用是？|唯一标识每一行；加密数据；自动备份；压缩文件|唯一标识每一行|主键不能重复，通常不能为空。\n数据库|外键的主要作用是？|维护表间引用完整性；提高字体大小；创建图片；关闭数据库|维护表间引用完整性|外键用于建立和约束表之间的关系。\n数据库|SQL 中用于查询数据的关键字是？|SELECT；INSERT；UPDATE；DELETE|SELECT|SELECT 是查询语句的核心。\n数据库|SQL 中用于更新数据的关键字是？|SELECT；UPDATE；INSERT；DROP|UPDATE|UPDATE 通常与 SET 和 WHERE 搭配。\n数据库|WHERE 子句的作用是？|过滤记录；排序结果；分组统计；创建表|过滤记录|WHERE 在分组前对行进行筛选。\n数据库|HAVING 子句通常用于？|过滤分组后的结果；创建索引；插入数据；修改表结构|过滤分组后的结果|HAVING 常与 GROUP BY 配合。\n数据库|默认情况下，SQL 查询结果顺序是？|不确定；按主键；按插入顺序；按字母|不确定|需要稳定顺序时应使用 ORDER BY。\n数据库|JOIN 用于？|关联多个表；删除数据库；创建用户；备份文件|关联多个表|通过连接条件合并相关记录。\n数据库|LEFT JOIN 会保留？|左表全部记录及匹配的右表记录；仅两表匹配记录；仅右表记录；无任何记录|左表全部记录及匹配的右表记录|未匹配的右表字段通常为 NULL。\n数据库|索引的主要优点是？|加快查询速度；增大文件体积；破坏唯一性；自动修复数据|加快查询速度|索引会增加写入和维护成本，不是越多越好。\n数据库|事务的 ACID 中，A 表示？|原子性；可用性；异步；认证|原子性|事务中的操作要么全部完成，要么全部回滚。\n数据库|事务的 ACID 中，C 表示？|一致性；并发性；缓存；压缩|一致性|事务应使数据库从一个一致状态转到另一个一致状态。";
        foreach (string line in raw.Split('\n')) all.Add(new Question(line.Split('|')));
        Label head = Theme.Label("计算机组成 / 操作系统 / 网络 / 数据库 · 共 80 题，选择答案后立即显示解析");
        head.Dock = DockStyle.Top; head.Height = 34; head.Padding = new Padding(10, 8, 10, 0); Controls.Add(head);
        Panel top = new Panel(); top.Dock = DockStyle.Top; top.Height = 48; top.Padding = new Padding(10, 6, 10, 6);
        category = new ComboBox(); category.Location = new Point(10, 8); category.Width = 190; category.DropDownStyle = ComboBoxStyle.DropDownList;
        category.Items.AddRange(new object[] { "全部科目", "计算机组成", "操作系统", "网络", "数据库" }); category.SelectedIndex = 0;
        category.SelectedIndexChanged += delegate { index = 0; current = Filter(); ShowQuestion(); };
        top.Controls.Add(category);
        progress = Theme.Label(""); progress.Location = new Point(220, 10); top.Controls.Add(progress); Controls.Add(top);
        Panel body = new Panel(); body.Dock = DockStyle.Fill; body.Padding = new Padding(18);
        questionText = Theme.Input(true); questionText.Dock = DockStyle.Top; questionText.Height = 112; questionText.ReadOnly = true;
        questionText.Font = new Font(Theme.UiFont.FontFamily, 12F); questionText.BackColor = Color.White;
        FlowLayoutPanel options = new FlowLayoutPanel(); options.Dock = DockStyle.Top; options.Height = 176; options.FlowDirection = FlowDirection.TopDown;
        options.WrapContents = false; options.Padding = new Padding(0, 10, 0, 0);
        string[] letters = new string[] { "A", "B", "C", "D" };
        for (int i = 0; i < 4; i++)
        {
            int n = i; Button b = new Button(); b.Width = 760; b.Height = 34; b.TextAlign = ContentAlignment.MiddleLeft;
            b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.FromArgb(248, 250, 252); b.Margin = new Padding(0, 3, 0, 3);
            b.Click += delegate { CheckAnswer(n, letters[n], b); }; optionButtons[i] = b; options.Controls.Add(b);
        }
        body.Controls.Add(options);
        feedback = Theme.Label(""); feedback.Dock = DockStyle.Top; feedback.Height = 100; feedback.Padding = new Padding(0, 8, 0, 0); body.Controls.Add(feedback);
        body.Controls.Add(questionText);
        FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 48;
        actions.Controls.Add(Theme.Button("上一题", delegate { if (index > 0) { index--; ShowQuestion(); } }));
        actions.Controls.Add(Theme.Button("下一题", delegate { Next(); }));
        actions.Controls.Add(Theme.Button("显示答案", delegate { Reveal(); }));
        actions.Controls.Add(Theme.Button("复制题目", delegate { if (current.Count > 0) Theme.Copy(QuestionCopy(current[index]), this); }));
        actions.Controls.Add(Theme.Button("记入错题", delegate { SaveWrong(); }));
        actions.Controls.Add(Theme.Button("删除该错题", delegate { DeleteWrong(); }));
        body.Controls.Add(actions); Controls.Add(body);
        body.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        current = Filter(); ShowQuestion();
    }
    private List<Question> Filter()
    {
        string cat = category.SelectedItem as string; List<Question> result = new List<Question>();
        foreach (Question q in all) if (cat == "全部科目" || q.Category == cat) result.Add(q);
        return result;
    }
    private void ShowQuestion()
    {
        if (current.Count == 0) return;
        if (index < 0 || index >= current.Count) index = 0;
        Question q = current[index]; progress.Text = "第 " + (index + 1) + " / " + current.Count + " 题 · " + q.Category;
        questionText.Text = q.Text;
        for (int i = 0; i < 4; i++)
        {
            optionButtons[i].Text = ((char)('A' + i)) + ". " + (i < q.OptionList.Length ? q.OptionList[i] : "");
            optionButtons[i].BackColor = Color.FromArgb(248, 250, 252);
            optionButtons[i].Enabled = i < q.OptionList.Length;
        }
        feedback.Text = "请选择一个答案。"; feedback.ForeColor = Color.FromArgb(71, 85, 105);
    }
    private void CheckAnswer(int n, string letter, Button clicked)
    {
        if (current.Count == 0 || index < 0 || index >= current.Count) return;
        Question q = current[index];
        int answerIndex = -1;
        for (int i = 0; i < q.OptionList.Length && i < 4; i++)
            if (string.Equals(q.OptionList[i].Trim(), q.Answer.Trim(), StringComparison.Ordinal)) { answerIndex = i; break; }
        for (int i = 0; i < 4; i++) optionButtons[i].Enabled = false;
        if (answerIndex >= 0 && answerIndex < 4)
            optionButtons[answerIndex].BackColor = Color.FromArgb(220, 252, 231);
        if (answerIndex < 0)
        {
            feedback.Text = "题库答案配置异常，无法定位正确选项：\r\n答案字段：" + q.Answer;
            feedback.ForeColor = Theme.ErrorColor;
            return;
        }
        if (n == answerIndex) { feedback.Text = "回答正确！\r\n解析：" + q.Explanation; feedback.ForeColor = Color.FromArgb(22, 101, 52); }
        else { clicked.BackColor = Color.FromArgb(254, 226, 226); feedback.Text = "回答错误。正确答案：" + q.Answer + "\r\n解析：" + q.Explanation; feedback.ForeColor = Theme.ErrorColor; }
    }
    private void Reveal()
    {
        if (current.Count == 0 || index < 0 || index >= current.Count) return;
        Question q = current[index]; feedback.Text = "正确答案：" + q.Answer + "\r\n解析：" + q.Explanation; feedback.ForeColor = Theme.Accent;
    }
    private void Next() { if (current.Count == 0) return; index = (index + 1) % current.Count; ShowQuestion(); }
    private static string QuestionCopy(Question q)
    {
        return "【" + q.Category + "】" + q.Text + "\r\n" + q.Options.Replace("；", "\r\n") + "\r\n答案：" + q.Answer + "\r\n解析：" + q.Explanation;
    }
    private void SaveWrong()
    {
        if (current.Count == 0 || index < 0 || index >= current.Count) return;
        Question q = current[index]; List<string[]> rows = Csv.Read(wrongPath); rows.Add(new string[] { q.Category, q.Text, q.Options, q.Answer, q.Explanation });
        Csv.Write(wrongPath, rows); feedback.Text = "已保存到本机错题本。"; feedback.ForeColor = Theme.Accent;
    }
    private void DeleteWrong()
    {
        if (current.Count == 0 || index < 0 || index >= current.Count) return;
        Question q = current[index]; List<string[]> rows = Csv.Read(wrongPath); int found = -1;
        for (int i = 0; i < rows.Count; i++) if (rows[i].Length > 1 && rows[i][1] == q.Text) { found = i; break; }
        if (found < 0) { feedback.Text = "本机错题本中没有这道题。"; feedback.ForeColor = Theme.ErrorColor; return; }
        if (MessageBox.Show(this, "确定从错题本删除这道题吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        rows.RemoveAt(found); Csv.Write(wrongPath, rows); feedback.Text = "错题已删除。"; feedback.ForeColor = Theme.Accent;
    }
}
