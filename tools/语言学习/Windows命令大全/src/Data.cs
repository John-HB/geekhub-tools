using System.Collections.Generic;

namespace WindowsCommands
{
    internal static class CommandData
    {
        public const string ToolName = "Windows命令大全";

        public static List<CommandItem> Items()
        {
            List<CommandItem> list = new List<CommandItem>();
            Add(list, "文件/目录", C("cd / chdir", "cd [/d] [路径]", "显示当前目录或切换目录；/d 可同时切换盘符。", "cd /d D:\\Projects"));
            Add(list, "文件/目录", C("dir", "dir [盘符:][路径][文件名] [选项]", "显示目录中的文件和子目录。", "dir D:\\Logs /a /o-d"));
            Add(list, "文件/目录", C("md / mkdir", "md 目录...", "创建目录或多级目录。", "mkdir D:\\Backup\\2026"));
            Add(list, "文件/目录", C("rd / rmdir", "rd [/s] [/q] 目录", "删除目录；/s 递归，/q 静默删除。", "rd /s /q D:\\Temp\\old"));
            Add(list, "文件/目录", C("del / erase", "del [/p] [/f] 文件...", "删除一个或多个文件；/p 删除前确认。", "del /p D:\\Temp\\*.tmp"));
            Add(list, "文件/目录", C("copy", "copy [/v] 源文件... 目标", "复制文件；/v 验证复制结果。", "copy D:\\a.txt D:\\Backup\\a.txt"));
            Add(list, "文件/目录", C("xcopy", "xcopy 源 [目标] [选项]", "复制文件和目录树，支持排除文件。", "xcopy D:\\Src D:\\Backup\\Src /e /i /y"));
            Add(list, "文件/目录", C("robocopy", "robocopy 源 目标 [文件...] [选项]", "强大的目录复制工具，支持镜像和增量复制。", "robocopy D:\\Src E:\\Backup\\Src /MIR /R:2 /W:2"));
            Add(list, "文件/目录", C("move", "move [/y] 源 目标", "移动文件或目录，也可用于重命名。", "move /y D:\\Temp\\report.pdf D:\\Reports\\"));
            Add(list, "文件/目录", C("ren / rename", "ren 原文件名 新文件名", "重命名文件或目录。", "ren report.txt report-final.txt"));
            Add(list, "文件/目录", C("type", "type 文件", "在控制台显示文本文件内容。", "type D:\\Logs\\app.log"));
            Add(list, "文件/目录", C("more", "more 文件", "逐屏显示文本文件内容。", "more D:\\Docs\\readme.txt"));
            Add(list, "文件/目录", C("find", "find [/v] \"字符串\" 文件...", "在文本文件中搜索指定字符串；/v 显示不匹配行。", "find \"ERROR\" D:\\Logs\\app.log"));
            Add(list, "文件/目录", C("findstr", "findstr [选项] 字符串 文件...", "使用正则表达式搜索文本文件。", "findstr /s /i \"error\" D:\\Logs\\*.log"));
            Add(list, "文件/目录", C("where", "where [选项] 文件名...", "按文件名和 PATH 查找可执行文件或文件。", "where python"));
            Add(list, "文件/目录", C("attrib", "attrib [选项] 文件...", "显示或修改文件归档、隐藏、只读和系统属性。", "attrib +h +r D:\\Secret.txt"));
            Add(list, "文件/目录", C("icacls", "icacls 文件或目录 [选项]", "显示或修改 NTFS 访问控制列表。", "icacls D:\\Share /grant Users:(OI)(CI)M"));
            Add(list, "文件/目录", C("takeown", "takeown [/f] 文件或目录 [/r]", "取得文件所有权；/r 递归处理。", "takeown /f D:\\Locked.txt"));
            Add(list, "文件/目录", C("mklink", "mklink [[/d]|[/h]|[/j]] 链接 目标", "创建符号链接、硬链接或目录联接。", "mklink /d D:\\Link D:\\Target"));
            Add(list, "文件/目录", C("compact", "compact [选项] 文件或目录...", "显示或修改 NTFS 文件压缩属性。", "compact /c /s:D:\\Archive *"));
            Add(list, "文件/目录", C("forfiles", "forfiles [选项]", "批量选择文件并对匹配文件执行命令。", "forfiles /p D:\\Temp /m *.tmp /d -7 /c \"cmd /c del @path\""));
            Add(list, "文件/目录", C("tree", "tree [盘符:][路径] [选项]", "以树状结构显示目录。", "tree D:\\Projects /f"));
            Add(list, "文件/目录", C("PS: Get-ChildItem", "Get-ChildItem [[-Path] 路径] [选项]", "列出文件和目录，别名 gcls、ls、dir。", "Get-ChildItem -Path D:\\Logs -Force"));
            Add(list, "文件/目录", C("PS: Get-Location", "Get-Location", "获取当前工作目录，别名 pwd。", "Get-Location"));
            Add(list, "文件/目录", C("PS: Set-Location", "Set-Location [-Path] 路径", "切换当前工作目录，别名 cd、chdir。", "Set-Location D:\\Projects"));
            Add(list, "文件/目录", C("PS: New-Item", "New-Item [-Path] 路径 [-ItemType] 类型", "创建文件、目录、注册表项等新项目。", "New-Item -Path D:\\Temp\\note.txt -ItemType File"));
            Add(list, "文件/目录", C("PS: Remove-Item", "Remove-Item [-Path] 路径 [-Recurse]", "删除文件或目录；-Recurse 递归，-Force 强制。", "Remove-Item D:\\Temp\\old -Recurse -Force"));
            Add(list, "文件/目录", C("PS: Copy-Item", "Copy-Item [-Path] 源 [-Destination] 目标 [-Recurse]", "复制文件或目录，别名 copy、cp。", "Copy-Item D:\\a.txt D:\\Backup\\"));
            Add(list, "文件/目录", C("PS: Move-Item", "Move-Item [-Path] 源 [-Destination] 目标", "移动或重命名文件，别名 move、mi。", "Move-Item D:\\a.txt D:\\b.txt"));
            Add(list, "文件/目录", C("PS: Rename-Item", "Rename-Item [-Path] 路径 [-NewName] 名称", "重命名文件、目录或其他项目。", "Rename-Item report.txt report-final.txt"));
            Add(list, "文件/目录", C("PS: Get-Content", "Get-Content [-Path] 文件 [-TotalCount] 行数", "读取文件内容，别名 gc、type、cat。", "Get-Content D:\\Logs\\app.log -Tail 50"));
            Add(list, "文件/目录", C("PS: Set-Content", "Set-Content [-Path] 文件 [-Value] 内容", "向文件写入内容，默认覆盖已有内容。", "Set-Content D:\\Temp\\note.txt 'hello'"));
            Add(list, "文件/目录", C("PS: Test-Path", "Test-Path [-Path] 路径", "测试路径是否存在，返回 True 或 False。", "Test-Path D:\\Windows\\System32"));
            Add(list, "文件/目录", C("PS: Resolve-Path", "Resolve-Path [-Path] 路径", "将相对路径或通配符解析为完整路径。", "Resolve-Path .\\*.txt"));

            Add(list, "网络", C("ipconfig", "ipconfig [/all] [/renew] [/flushdns]", "显示 IP 配置；/all 显示完整信息，/flushdns 清缓存。", "ipconfig /all"));
            Add(list, "网络", C("ping", "ping [-t] [-n 次数] 主机", "测试网络连通性；-t 持续发送，-n 指定次数。", "ping -n 4 www.microsoft.com"));
            Add(list, "网络", C("pathping", "pathping [选项] 目标主机", "结合路由跟踪与丢包统计诊断网络。", "pathping example.com"));
            Add(list, "网络", C("tracert", "tracert [-d] [-h 跳数] 主机", "显示数据包到达目标经过的路由路径。", "tracert -d example.com"));
            Add(list, "网络", C("nslookup", "nslookup [选项] 域名 [服务器]", "查询 DNS 记录。", "nslookup example.com 8.8.8.8"));
            Add(list, "网络", C("netstat", "netstat [-ano] [-p 协议]", "显示活动连接、监听端口及进程 ID。", "netstat -ano | findstr :443"));
            Add(list, "网络", C("netsh", "netsh 上下文 [命令]", "显示和修改本机网络配置。", "netsh wlan show interfaces"));
            Add(list, "网络", C("curl", "curl [选项] URL", "Windows 10 及以上自带，用于 HTTP 等协议请求。", "curl -I https://example.com"));
            Add(list, "网络", C("ssh", "ssh [-p 端口] 用户@主机", "通过 OpenSSH 客户端连接远程主机。", "ssh user@example.com"));
            Add(list, "网络", C("scp", "scp [选项] 源 目标", "基于 SSH 在主机之间安全复制文件。", "scp D:\\a.txt user@example.com:/tmp/"));
            Add(list, "网络", C("ftp", "ftp [选项] [主机]", "启动交互式 FTP 客户端；明文协议，注意安全。", "ftp ftp.example.com"));
            Add(list, "网络", C("PS: Test-NetConnection", "Test-NetConnection 主机 [-Port 端口]", "测试 TCP 连接和网络路由信息。", "Test-NetConnection example.com -Port 443"));
            Add(list, "网络", C("PS: Get-NetIPAddress", "Get-NetIPAddress [-AddressFamily] 地址族", "显示本机 IP 地址及接口信息。", "Get-NetIPAddress -AddressFamily IPv4"));
            Add(list, "网络", C("PS: Get-NetTCPConnection", "Get-NetTCPConnection [-State] 状态 [-LocalPort 端口]", "显示 TCP 连接及关联进程。", "Get-NetTCPConnection -State Listen"));

            Add(list, "系统", C("hostname", "hostname", "显示本机计算机名称。", "hostname"));
            Add(list, "系统", C("systeminfo", "systeminfo [选项]", "显示操作系统、硬件、补丁和网络等详细配置。", "systeminfo /fo list"));
            Add(list, "系统", C("ver", "ver", "显示 Windows 版本信息。", "ver"));
            Add(list, "系统", C("cls", "cls", "清除命令提示符窗口屏幕。", "cls"));
            Add(list, "系统", C("help", "help [命令]", "显示 Windows 命令帮助信息。", "help robocopy"));
            Add(list, "系统", C("whoami", "whoami [选项]", "显示当前用户名、组、特权或 SID。", "whoami /groups"));
            Add(list, "系统", C("date", "date [/t]", "显示或修改系统日期；/t 仅显示。", "date /t"));
            Add(list, "系统", C("time", "time [/t]", "显示或修改系统时间；/t 仅显示。", "time /t"));
            Add(list, "系统", C("shutdown", "shutdown [选项]", "关闭、重启计算机或注销当前用户。", "shutdown /r /t 60 /c \"计划维护\""));
            Add(list, "系统", C("sfc", "sfc [/scannow]", "扫描并修复受保护的系统文件。", "sfc /scannow"));
            Add(list, "系统", C("dism", "dism [选项] [命令]", "维护 Windows 映像和组件存储。", "DISM /Online /Cleanup-Image /RestoreHealth"));
            Add(list, "系统", C("driverquery", "driverquery [选项]", "列出已安装的驱动程序及属性。", "driverquery /fo csv"));
            Add(list, "系统", C("wmic", "wmic 类别 [属性] [where 条件]", "查询或操作 WMI 信息；新系统建议使用 CIM cmdlet。", "wmic os get caption,version,buildnumber"));
            Add(list, "系统", C("powercfg", "powercfg [选项] [命令]", "管理电源方案、睡眠和电池报告。", "powercfg /batteryreport /output D:\\battery.html"));
            Add(list, "系统", C("msinfo32", "msinfo32 [选项]", "打开系统信息窗口。", "msinfo32 /nfo D:\\system.nfo"));
            Add(list, "系统", C("winver", "winver", "显示 Windows 版本和内部版本号窗口。", "winver"));
            Add(list, "系统", C("PS: Get-ComputerInfo", "Get-ComputerInfo [属性...]", "获取操作系统、硬件和系统配置信息。", "Get-ComputerInfo WindowsProductName,OsBuildNumber"));
            Add(list, "系统", C("PS: Get-Date", "Get-Date [-Format] 格式", "获取当前日期和时间或格式化日期。", "Get-Date -Format 'yyyy-MM-dd HH:mm:ss'"));
            Add(list, "系统", C("PS: Get-CimInstance", "Get-CimInstance -ClassName 类名", "查询 CIM/WMI 系统信息。", "Get-CimInstance Win32_OperatingSystem | Select-Object Caption,Version"));

            Add(list, "进程", C("tasklist", "tasklist [选项] [筛选器]", "显示当前运行的进程、PID 和内存使用。", "tasklist /fi \"imagename eq notepad.exe\""));
            Add(list, "进程", C("taskkill", "taskkill [选项] [/pid PID | /im 映像名]", "按 PID 或映像名结束进程；/f 强制结束。", "taskkill /f /im notepad.exe"));
            Add(list, "进程", C("start", "start [选项] 程序或命令", "启动程序、命令或打开文件；空标题参数可处理带空格路径。", "start \"\" \"D:\\Tools\\editor.exe\""));
            Add(list, "进程", C("timeout", "timeout [/t 秒数] [选项]", "暂停指定秒数；脚本中等待时需输入重定向。", "timeout /t 5 /nobreak >nul"));
            Add(list, "进程", C("PS: Get-Process", "Get-Process [[-Name] 名称] [选项]", "获取本地或远程进程，别名 ps、gps。", "Get-Process -Name chrome"));
            Add(list, "进程", C("PS: Stop-Process", "Stop-Process [-Id] PID [-Force]", "停止一个或多个运行进程。", "Stop-Process -Id 1234 -Force"));
            Add(list, "进程", C("PS: Start-Process", "Start-Process [-FilePath] 程序 [-ArgumentList] 参数", "启动进程，可指定工作目录和凭据。", "Start-Process notepad.exe"));
            Add(list, "进程", C("PS: Wait-Process", "Wait-Process [-Id] PID [-Timeout] 秒数", "等待进程退出，超时可选。", "Wait-Process -Id 1234 -Timeout 30"));
            Add(list, "进程", C("PS: 资源排序", "Get-Process | Sort-Object WorkingSet64 -Descending | Select-Object -First 10", "列出内存占用最高的 10 个进程。", "Get-Process | Sort-Object CPU -Descending | Select-Object -First 10 Name,Id,CPU"));
            Add(list, "进程", C("PS: Get-Process 路径", "Get-Process | Select-Object Name,Id,Path", "显示进程名称、ID 与可执行文件路径。", "Get-Process | Where-Object {$_.Path -like '*Temp*'}"));

            Add(list, "服务", C("sc", "sc [服务器] 操作 [服务名] [选项]", "与服务控制管理器通信，查询或配置服务。", "sc query Spooler"));
            Add(list, "服务", C("net start", "net start [服务]", "列出正在运行的服务或启动指定服务。", "net start Spooler"));
            Add(list, "服务", C("net stop", "net stop 服务名", "停止指定 Windows 服务。", "net stop Spooler"));
            Add(list, "服务", C("PS: Get-Service", "Get-Service [[-Name] 名称]", "获取本机或远程计算机上的服务，别名 gsv。", "Get-Service -Name Spooler"));
            Add(list, "服务", C("PS: Start-Service", "Start-Service [-Name] 服务名", "启动一个或多个服务。", "Start-Service -Name Spooler"));
            Add(list, "服务", C("PS: Stop-Service", "Stop-Service [-Name] 服务名 [-Force]", "停止一个或多个服务。", "Stop-Service -Name Spooler"));
            Add(list, "服务", C("PS: Restart-Service", "Restart-Service [-Name] 服务名 [-Force]", "重启指定服务。", "Restart-Service -Name Spooler"));
            Add(list, "服务", C("PS: Set-Service", "Set-Service [-Name] 服务名 [-StartupType] 类型", "修改服务启动方式等属性。", "Set-Service -Name Spooler -StartupType Manual"));
            Add(list, "服务", C("PS: New-Service", "New-Service -Name 名称 -DisplayName 显示名 -BinaryPathName 路径", "创建新的 Windows 服务。", "New-Service -Name MyAgent -BinaryPathName 'C:\\Agent\\agent.exe'"));
            Add(list, "服务", C("PS: Remove-Service", "Remove-Service [-Name] 服务名", "删除指定 Windows 服务。", "Remove-Service -Name MyAgent"));

            Add(list, "注册表", C("reg query", "reg query 键名 [/v 值名] [/s]", "查询注册表项、值或递归子项。", "reg query HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion"));
            Add(list, "注册表", C("reg add", "reg add 键名 [/v 值名] [/t 类型] [/d 数据]", "添加或修改注册表项和值。", "reg add HKCU\\Software\\MyApp /v Theme /t REG_SZ /d Dark"));
            Add(list, "注册表", C("reg delete", "reg delete 键名 [/v 值名] [/f]", "删除注册表项或值；/f 不提示确认。", "reg delete HKCU\\Software\\OldApp /f"));
            Add(list, "注册表", C("reg export", "reg export 键名 文件.reg", "将注册表项导出为 .reg 文件。", "reg export HKCU\\Software\\MyApp D:\\myapp.reg"));
            Add(list, "注册表", C("reg import", "reg import 文件.reg", "导入 .reg 文件中的注册表内容。", "reg import D:\\myapp.reg"));
            Add(list, "注册表", C("reg save", "reg save 键名 文件.hiv", "将注册表配置单元保存为 hive 文件。", "reg save HKLM\\SAM D:\\sam.hiv"));
            Add(list, "注册表", C("reg load", "reg load 键名 文件.hiv", "将 hive 文件加载到指定注册表项。", "reg load HKLM\\TempHive D:\\sam.hiv"));
            Add(list, "注册表", C("reg unload", "reg unload 键名", "卸载先前加载的 hive 文件。", "reg unload HKLM\\TempHive"));
            Add(list, "注册表", C("PS: Get-ItemProperty", "Get-ItemProperty 注册表路径 [-Name 值名]", "读取注册表项中的属性值。", "(Get-ItemProperty HKCU:\\Software\\MyApp).Theme"));
            Add(list, "注册表", C("PS: Set-ItemProperty", "Set-ItemProperty 注册表路径 -Name 值名 -Value 数据", "创建或修改注册表值。", "Set-ItemProperty HKCU:\\Software\\MyApp -Name Theme -Value Dark"));
            Add(list, "注册表", C("PS: Remove-ItemProperty", "Remove-ItemProperty 注册表路径 -Name 值名", "删除指定注册表值。", "Remove-ItemProperty HKCU:\\Software\\MyApp -Name Theme"));
            Add(list, "注册表", C("PS: New-ItemProperty", "New-ItemProperty 注册表路径 -Name 值名 -PropertyType 类型 -Value 数据", "在注册表项中新建值。", "New-ItemProperty HKCU:\\Software\\MyApp -Name Count -PropertyType DWord -Value 1"));

            Add(list, "用户/权限", C("net user", "net user [用户名 [选项]]", "显示、创建或修改本地用户账户。", "net user alice *"));
            Add(list, "用户/权限", C("net localgroup", "net localgroup [组名 [选项]]", "管理本地用户组及组成员。", "net localgroup Administrators alice /add"));
            Add(list, "用户/权限", C("runas", "runas [选项] 程序", "以其他用户身份运行程序。", "runas /user:Administrator cmd.exe"));
            Add(list, "用户/权限", C("cacls", "cacls 文件或目录 [选项]", "旧式 ACL 工具；新脚本建议使用 icacls。", "cacls D:\\Share /grant Users:R"));
            Add(list, "用户/权限", C("PS: Get-LocalUser", "Get-LocalUser [[-Name] 用户名]", "获取本地用户账户信息。", "Get-LocalUser"));
            Add(list, "用户/权限", C("PS: New-LocalUser", "New-LocalUser -Name 用户名 [-Password] 密码", "创建本地用户账户。", "New-LocalUser -Name alice -NoPassword"));
            Add(list, "用户/权限", C("PS: Add-LocalGroupMember", "Add-LocalGroupMember -Group 组 -Member 用户", "将用户或组添加到本地组。", "Add-LocalGroupMember -Group Users -Member alice"));
            Add(list, "用户/权限", C("PS: Get-Acl", "Get-Acl 路径", "获取文件、目录或注册表项的 ACL。", "(Get-Acl D:\\Share).Access"));
            return list;
        }

        private static CommandItem C(string name, string syntax, string description, string example)
        {
            return new CommandItem { Name = name, Syntax = syntax, Description = description, Example = example };
        }

        private static void Add(List<CommandItem> list, string group, CommandItem item)
        {
            item.Group = group;
            list.Add(item);
        }
    }
}
