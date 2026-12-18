using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GeekHubTools;

internal static class Data
{
    public static List<RefItem> Load()
    {
        string raw =
        "OSI/TCPIP\tOSI 参考模型\t七层开放系统互连模型\t物理层、数据链路层、网络层、传输层、会话层、表示层、应用层。\n" +
        "OSI/TCPIP\t物理层\t传输比特流\t定义接口、电气特性、传输速率等，设备包括中继器和集线器。\n" +
        "OSI/TCPIP\t数据链路层\t实现相邻节点可靠帧传输\t负责成帧、差错检测和 MAC 寻址。\n" +
        "OSI/TCPIP\t网络层\t实现跨网络数据包传输\t核心协议是 IP，路由器工作在该层。\n" +
        "OSI/TCPIP\t传输层\t提供端到端通信\tTCP 和 UDP 是该层代表协议。\n" +
        "OSI/TCPIP\t会话层\t管理会话连接\t负责建立、维护和终止会话。\n" +
        "OSI/TCPIP\t表示层\t处理数据表示\t涉及编码、压缩和加密等。\n" +
        "OSI/TCPIP\t应用层\t为应用提供网络服务\tHTTP、DNS、SMTP 等属于应用层协议。\n" +
        "OSI/TCPIP\tTCP/IP 四层模型\t网络接口层、网际层、传输层、应用层\t与 OSI 分层不是严格一一对应。\n" +
        "OSI/TCPIP\t封装\t数据逐层加入协议头部\t发送端自上而下封装，接收端自下而上解封装。\n" +
        "OSI/TCPIP\t协议数据单元 PDU\t某层传输的数据单位\t常见有帧、数据包和报文段。\n" +
        "OSI/TCPIP\t开放标准\t公开且可由多方实现的规范\t有助于不同厂商设备互联互通，如 TCP/IP 和 HTTP 标准。\n" +
        "OSI/TCPIP\t端口\t标识主机内应用进程\t传输层用端口号区分服务。\n" +
        "OSI/TCPIP\t套接字\t网络编程接口抽象\t常用 IP 地址和端口号标识端点。\n" +
        "OSI/TCPIP\t客户端服务器模型\t客户端发起请求，服务器提供服务\tWeb、邮件等系统广泛采用。\n" +
        "OSI/TCPIP\t对等模型 P2P\t节点既作客户端又作服务器\t文件共享和区块链网络常见。\n" +
        "HTTP/Web\tHTTP\t超文本传输协议\t基于请求—响应，是无状态应用层协议。\n" +
        "HTTP/Web\t请求方法 GET\t通常用于获取资源\t应为安全、幂等操作，不应产生服务器端业务副作用。\n" +
        "HTTP/Web\t请求方法 POST\t通常用于提交数据或创建资源\t不默认幂等，可携带请求体。\n" +
        "HTTP/Web\t请求方法 DELETE\t通常用于删除资源\t语义上应幂等。\n" +
        "HTTP/Web\tOPTIONS\t查询目标资源支持的通信选项\t可用于跨域预检。\n" +
        "HTTP/Web\t状态码 301\t永久重定向\t资源地址已永久改变。\n" +
        "HTTP/Web\t状态码 302\t临时重定向\t客户端仍可使用原地址。\n" +
        "HTTP/Web\t状态码 401\t未认证\t需要有效身份凭证。\n" +
        "HTTP/Web\t状态码 404\t资源未找到\t服务器未找到请求目标。\n" +
        "HTTP/Web\t状态码 503\t服务不可用\t可能因过载或维护暂时不可用。\n" +
        "HTTP/Web\t请求头\t描述请求附加信息\t如 Host、User-Agent、Content-Type。\n" +
        "HTTP/Web\tCookie\t服务器保存在客户端的少量状态信息\t常用于会话和偏好设置。\n" +
        "HTTP/Web\t缓存\t保存响应副本减少重复请求\t需考虑新鲜度、校验和失效策略。\n" +
        "HTTP/Web\tLast-Modified\t资源最后修改时间\t可辅助缓存验证，但精度有限。\n" +
        "HTTP/Web\tContent-Type\t描述响应体的媒体类型\t如 text/html、application/json。\n" +
        "HTTP/Web\tWebSocket\t全双工通信协议\t建立连接后可持续双向传输消息。\n" +
        "DNS/寻址\tDNS\t域名系统\t将域名解析为 IP 地址，采用分布式数据库。\n" +
        "DNS/寻址\t域名层级\t根域、顶级域、二级域等\t例如 www.example.com 从右向左分层。\n" +
        "DNS/寻址\t顶级域名 TLD\t如 .com、.cn\t分为通用、国家和地区等类型。\n" +
        "DNS/寻址\t权威 DNS\t保存特定区域的权威记录\t响应该区域名称解析查询。\n" +
        "DNS/寻址\tA 记录\t域名到 IPv4 地址\t最常见的地址记录之一。\n" +
        "DNS/寻址\tAAAA 记录\t域名到 IPv6 地址\t用于 IPv6 地址解析。\n" +
        "DNS/寻址\tCNAME 记录\t别名指向另一域名\t目标域名仍需继续解析。\n" +
        "DNS/寻址\tTXT 记录\t文本记录\t常用于验证、SPF 等说明。\n" +
        "DNS/寻址\tTTL\t记录缓存生存时间\t影响解析结果更新传播速度。\n" +
        "DNS/寻址\tRARP\t反向地址解析协议\t由 MAC 地址查询 IP，应用较少。\n" +
        "DNS/寻址\tDHCP\t动态主机配置协议\t自动分配 IP、掩码、网关和 DNS 等。\n" +
        "DNS/寻址\tNAT\t网络地址转换\t实现私有地址与公网地址之间的转换。\n" +
        "DNS/寻址\tIPv4\t32 位地址\t地址空间有限，常以点分十进制表示。\n" +
        "DNS/寻址\tIPv6\t128 位地址\t可缓解地址不足，支持地址自动配置等特性。\n" +
        "DNS/寻址\t链路本地地址\t同一链路内使用的地址\tIPv6 以 fe80::/10 开头。\n" +
        "DNS/寻址\t广播地址\t向同一网络所有主机发送\t具体地址取决于子网。\n" +
        "TCP/UDP\tTCP\t传输控制协议\t面向连接、可靠、有序的字节流服务。\n" +
        "TCP/UDP\tUDP\t用户数据报协议\t无连接、不可靠的数据报服务。\n" +
        "TCP/UDP\tTCP 报文头\t包含端口、序列号、确认号等\t字段支持连接管理和可靠传输。\n" +
        "TCP/UDP\t序列号\t标识字节流中的位置\t用于排序、确认和重传。\n" +
        "TCP/UDP\t确认号 ACK\t表示期望收到的下一字节\t累计确认可一次确认多段数据。\n" +
        "TCP/UDP\t三次握手\t建立 TCP 连接的过程\tSYN、SYN+ACK、ACK 完成参数同步。\n" +
        "TCP/UDP\t四次挥手\t关闭 TCP 连接的过程\t双方方向可独立关闭，故通常需要四次报文。\n" +
        "TCP/UDP\t滑动窗口\t流量控制机制\t根据接收能力限制发送数据量。\n" +
        "TCP/UDP\t重传\t重新发送丢失或超时数据\t超时重传和快速重传是常见方式。\n" +
        "TCP/UDP\t粘包\t应用层读取时多个数据段边界不清\tTCP 是字节流，需要应用层定义消息边界。\n" +
        "TCP/UDP\tUDP 校验和\t检测数据报传输错误\t可发现部分传输差错。\n" +
        "TCP/UDP\tUDP 长度字段\t标识 UDP 首部与数据的总长度\t接收端可据此检查数据报边界和长度。\n" +
        "TCP/UDP\tTIME_WAIT\t主动关闭方等待状态\t确保最后 ACK 可达并处理旧报文。\n" +
        "TCP/UDP\tTCP Keepalive\t检测长时间空闲连接是否仍可用\t心跳包不能替代应用层业务健康检查。\n" +
        "TCP/UDP\tUDP 适用场景\t实时音视频、游戏和部分 DNS 查询\t可容忍少量丢失但重视时延的应用常采用 UDP。\n" +
        "TCP/UDP\tTCP 洪泛攻击\t利用大量半开连接消耗服务资源\t可通过连接限制、 SYN Cookie 和防火墙缓解。\n" +
        "子网/路由\t子网\t将一个网络划分为多个逻辑网络\t通过子网掩码确定网络位和主机位。\n" +
        "子网/路由\t子网掩码\t区分网络部分和主机部分\t与 IP 地址按位与得到网络地址。\n" +
        "子网/路由\tCIDR\t无类别域间路由\t使用前缀长度表示网络，如 /24。\n" +
        "子网/路由\t/24 网络\t前 24 位为网络位\t常见 IPv4 私有网段 192.168.1.0/24。\n" +
        "子网/路由\t网络地址\t主机位全为 0 的地址\t不能分配给普通主机。\n" +
        "子网/路由\t广播地址\t主机位全为 1 的地址\t用于向网段内所有主机广播。\n" +
        "子网/路由\t可用主机数\t可分配给主机的地址数量\tIPv4 子网通常减去网络地址和广播地址。\n" +
        "子网/路由\t路由表\t保存网络到下一跳的映射\t操作系统和路由器据此转发数据包。\n" +
        "子网/路由\t默认路由\t未匹配其他路由时使用的路径\t通常指向外部网络网关。\n" +
        "子网/路由\t静态路由\t管理员手工配置的路由\t适合小型稳定网络。\n" +
        "子网/路由\t动态路由\t通过路由协议自动交换信息\t如 RIP、OSPF、BGP。\n" +
        "子网/路由\tRIP\t距离矢量路由协议\t以跳数作为度量，实现较简单。\n" +
        "子网/路由\tOSPF\t链路状态路由协议\t使用最短路径树计算路由。\n" +
        "子网/路由\tBGP\t自治系统间路由协议\t互联网核心路由交换的重要协议。\n" +
        "子网/路由\tICMP\t互联网控制报文协议\t用于差错报告和诊断，如 ping。\n" +
        "子网/路由\t路由环路\t数据包在网络中循环转发\t可用 TTL、水平分割和路由毒化等机制缓解。\n";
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
    public MainForm() : base("计算机网络速查", "计算机网络速查", "OSI/TCPIP / HTTP / DNS / 子网 / 路由", Data.Load()) { try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { } UiSkin.Skin(this); }
}
