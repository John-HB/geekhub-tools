using System.Collections.Generic;

namespace LinuxCommands
{
    internal static class CommandData
    {
        public const string ToolName = "Linux命令大全";

        public static List<CommandItem> Items()
        {
            List<CommandItem> list = new List<CommandItem>();
            Add(list, "文件/目录", C("pwd", "pwd [-LP]", "显示当前工作目录的绝对路径。", "pwd"));
            Add(list, "文件/目录", C("ls", "ls [-alh] [文件或目录]", "列出目录内容；-a 含隐藏文件，-l 长格式，-h 易读大小。", "ls -alh /var/log"));
            Add(list, "文件/目录", C("cd", "cd [目录]", "切换当前工作目录；不带参数时进入主目录。", "cd /etc && pwd"));
            Add(list, "文件/目录", C("pushd", "pushd 目录", "切换目录并将原目录压入目录栈。", "pushd /tmp"));
            Add(list, "文件/目录", C("popd", "popd", "返回目录栈中上一个目录。", "popd"));
            Add(list, "文件/目录", C("dirs", "dirs [-v]", "显示目录栈中的目录列表。", "dirs -v"));
            Add(list, "文件/目录", C("mkdir", "mkdir [-p] 目录...", "创建目录；-p 可递归创建多级目录。", "mkdir -p project/src/assets"));
            Add(list, "文件/目录", C("rmdir", "rmdir 目录...", "删除一个或多个空目录。", "rmdir old_empty"));
            Add(list, "文件/目录", C("rm", "rm [-rif] 文件或目录...", "删除文件或目录；-r 递归，-i 交互确认，-f 强制。", "rm -ri ./build"));
            Add(list, "文件/目录", C("cp", "cp [-rpi] 源 目标", "复制文件或目录；-r 递归复制目录。", "cp -r ./src ./src_backup"));
            Add(list, "文件/目录", C("mv", "mv [-i] 源 目标", "移动或重命名文件、目录。", "mv report.txt report_final.txt"));
            Add(list, "文件/目录", C("ln", "ln [-s] 目标 链接名", "创建硬链接；-s 创建符号链接。", "ln -s /opt/app/bin/app /usr/local/bin/app"));
            Add(list, "文件/目录", C("touch", "touch [-c] 文件...", "创建空文件或更新时间戳；-c 不创建不存在的文件。", "touch notes.txt"));
            Add(list, "文件/目录", C("stat", "stat 文件", "显示文件大小、权限、时间戳与 inode 等信息。", "stat /etc/hosts"));
            Add(list, "文件/目录", C("file", "file [-bi] 文件", "根据内容识别文件类型；-b 仅输出类型。", "file -bi archive.bin"));
            Add(list, "文件/目录", C("find", "find 路径 [表达式]", "按名称、类型、大小或时间等条件查找文件。", "find . -type f -name '*.log' -mtime +7"));
            Add(list, "文件/目录", C("locate", "locate [-i] 模式", "通过文件名数据库快速查找文件。", "locate -i nginx.conf"));
            Add(list, "文件/目录", C("which", "which 命令...", "显示可执行命令在 PATH 中的位置。", "which python3"));
            Add(list, "文件/目录", C("whereis", "whereis 命令", "查找命令的二进制、源码和帮助文件位置。", "whereis gcc"));
            Add(list, "文件/目录", C("du", "du [-sh] 路径", "统计文件或目录占用空间；-s 汇总，-h 易读单位。", "du -sh /var/log"));
            Add(list, "文件/目录", C("df", "df [-hT]", "显示文件系统容量与可用空间；-T 显示类型。", "df -hT"));
            Add(list, "文件/目录", C("tree", "tree [-L 层级] [目录]", "以树状结构显示目录内容。", "tree -L 2 ./src"));
            Add(list, "文件/目录", C("realpath", "realpath 路径", "输出路径规范化后的绝对路径。", "realpath ./data/../data"));
            Add(list, "文件/目录", C("basename", "basename 路径 [后缀]", "提取路径中的最后一段文件名。", "basename /var/log/syslog"));
            Add(list, "文件/目录", C("dirname", "dirname 路径", "提取文件路径中的目录部分。", "dirname /var/log/syslog"));

            Add(list, "权限", C("chmod", "chmod [选项] 权限 文件...", "修改文件或目录的读、写、执行权限。", "chmod 755 ./run.sh"));
            Add(list, "权限", C("chown", "chown [选项] 用户[:组] 文件...", "修改文件或目录的所有者和所属组。", "chown www:www /var/www/html -R"));
            Add(list, "权限", C("chgrp", "chgrp [选项] 组 文件...", "修改文件或目录的所属组。", "chgrp developers ./build -R"));
            Add(list, "权限", C("umask", "umask [-S] [掩码]", "显示或设置新建文件默认权限的掩码。", "umask 022"));
            Add(list, "权限", C("getfacl", "getfacl [-R] 文件或目录", "显示文件或目录的访问控制列表 ACL。", "getfacl /srv/share"));
            Add(list, "权限", C("setfacl", "setfacl [-m] 权限 文件或目录", "添加或修改文件、目录的 ACL 规则。", "setfacl -m u:alice:rwx /srv/share"));
            Add(list, "权限", C("sudo", "sudo [选项] 命令", "以其他用户（默认 root）权限执行命令。", "sudo apt update"));
            Add(list, "权限", C("su", "su [-] [用户名]", "切换用户；- 同时加载目标用户环境。", "su - deploy"));
            Add(list, "权限", C("id", "id [用户名]", "显示当前或指定用户的 UID、GID 和组信息。", "id"));
            Add(list, "权限", C("whoami", "whoami", "显示当前登录用户名。", "whoami"));
            Add(list, "权限", C("groups", "groups [用户名]", "显示当前或指定用户所属的组。", "groups www-data"));
            Add(list, "权限", C("passwd", "passwd [用户名]", "修改用户密码；普通用户通常只能修改自己的密码。", "passwd"));

            Add(list, "进程", C("ps", "ps [选项]", "显示当前进程快照；常用 aux 或 -ef 形式。", "ps -ef | grep nginx"));
            Add(list, "进程", C("top", "top [-d 秒数]", "动态显示进程、CPU、内存等系统资源使用情况。", "top -d 2"));
            Add(list, "进程", C("htop", "htop", "以交互式彩色界面查看和管理进程。", "htop"));
            Add(list, "进程", C("pgrep", "pgrep [选项] 模式", "按名称或其他条件查找进程并输出 PID。", "pgrep -af nginx"));
            Add(list, "进程", C("pkill", "pkill [选项] 模式", "向名称匹配的进程发送信号；-f 匹配完整命令行。", "pkill -f 'sleep 300'"));
            Add(list, "进程", C("kill", "kill [-信号] PID...", "向指定进程发送信号，默认发送 TERM。", "kill -TERM 12345"));
            Add(list, "进程", C("killall", "killall [选项] 进程名", "按进程名终止所有匹配进程。", "killall firefox"));
            Add(list, "进程", C("nice", "nice -n 调整值 命令", "以指定调度优先级启动命令。", "nice -n 10 ./backup.sh"));
            Add(list, "进程", C("renice", "renice 调整值 -p PID", "修改正在运行进程的调度优先级。", "renice 5 -p 1234"));
            Add(list, "进程", C("nohup", "nohup 命令 [参数]", "忽略挂断信号运行命令，常用于后台任务。", "nohup ./worker >worker.log 2>&1 &"));
            Add(list, "进程", C("jobs", "jobs [-l]", "列出当前 Shell 的后台作业。", "jobs -l"));
            Add(list, "进程", C("bg", "bg [作业号]", "将暂停的作业放到后台继续运行。", "bg %1"));
            Add(list, "进程", C("fg", "fg [作业号]", "将后台作业调到前台运行。", "fg %1"));
            Add(list, "进程", C("wait", "wait [PID或作业号]", "等待指定后台进程结束并返回其退出状态。", "wait $!"));
            Add(list, "进程", C("timeout", "timeout 时长 命令", "在指定时间后终止命令，避免任务无限等待。", "timeout 10 ping example.com"));

            Add(list, "网络", C("ip", "ip [对象] [操作]", "现代 Linux 网络配置工具，可查看地址、路由和链路。", "ip addr show"));
            Add(list, "网络", C("ifconfig", "ifconfig [接口] [选项]", "显示或配置网络接口；新系统建议使用 ip。", "ifconfig eth0"));
            Add(list, "网络", C("ping", "ping [-c 次数] 主机", "测试与目标主机的网络连通性和延迟。", "ping -c 4 1.1.1.1"));
            Add(list, "网络", C("ss", "ss [选项]", "查看套接字、监听端口和连接状态。", "ss -lntp"));
            Add(list, "网络", C("netstat", "netstat [选项]", "显示网络连接、路由表和端口统计；可被 ss 替代。", "netstat -lntp"));
            Add(list, "网络", C("curl", "curl [选项] URL", "传输 URL 数据，支持多种协议、请求头和文件下载。", "curl -L -o page.html https://example.com"));
            Add(list, "网络", C("wget", "wget [选项] URL", "从网络下载文件，支持递归和断点续传。", "wget -c https://example.com/file.zip"));
            Add(list, "网络", C("ssh", "ssh [-p 端口] 用户@主机", "通过 SSH 安全登录远程主机或执行命令。", "ssh -p 22 deploy@example.com"));
            Add(list, "网络", C("scp", "scp [选项] 源 目标", "基于 SSH 在本地与远程主机之间复制文件。", "scp -r ./dist deploy@example.com:/srv/app/"));
            Add(list, "网络", C("rsync", "rsync [选项] 源 目标", "增量同步文件，可压缩传输并保留部分属性。", "rsync -avz ./data/ /backup/data/"));
            Add(list, "网络", C("traceroute", "traceroute [选项] 主机", "显示数据包到达目标主机经过的路由节点。", "traceroute -n example.com"));
            Add(list, "网络", C("dig", "dig [选项] 域名 [类型]", "查询 DNS 记录，输出详细的解析信息。", "dig +short example.com A"));
            Add(list, "网络", C("nslookup", "nslookup 域名 [服务器]", "查询域名对应的 IP 或其他 DNS 记录。", "nslookup example.com 8.8.8.8"));
            Add(list, "网络", C("host", "host [-t 类型] 域名", "简洁地查询 DNS 域名信息。", "host -t MX example.com"));
            Add(list, "网络", C("sftp", "sftp [用户@]主机", "通过 SSH 进行交互式安全文件传输。", "sftp deploy@example.com"));

            Add(list, "文本", C("cat", "cat [-n] 文件...", "连接并输出文件内容；-n 显示行号。", "cat -n /etc/hosts"));
            Add(list, "文本", C("tac", "tac 文件", "按相反顺序输出文件的每一行。", "tac changelog.txt"));
            Add(list, "文本", C("head", "head [-n 行数] 文件", "显示文件开头若干行，默认 10 行。", "head -n 20 access.log"));
            Add(list, "文本", C("tail", "tail [-n 行数] [-f] 文件", "显示文件末尾若干行；-f 持续跟踪新增内容。", "tail -f -n 50 /var/log/syslog"));
            Add(list, "文本", C("less", "less 文件", "分页浏览文件，支持搜索、跳转和退出。", "less /var/log/syslog"));
            Add(list, "文本", C("more", "more 文件", "逐屏显示文件内容。", "more README.txt"));
            Add(list, "文本", C("grep", "grep [选项] 模式 文件...", "按正则表达式搜索文本并输出匹配行。", "grep -RIn 'error' ./logs"));
            Add(list, "文本", C("egrep", "egrep [选项] 模式 文件...", "使用扩展正则表达式搜索，等同 grep -E。", "egrep 'error|warning' app.log"));
            Add(list, "文本", C("sed", "sed [选项] '脚本' 文件", "流式文本编辑器，可替换、删除和提取行。", "sed 's/foo/bar/g' input.txt"));
            Add(list, "文本", C("awk", "awk [选项] '程序' 文件", "按规则处理文本字段、计算和格式化输出。", "awk '{print $1, $NF}' data.txt"));
            Add(list, "文本", C("cut", "cut [选项] 文件", "按字节、字符或分隔符提取列。", "cut -d, -f1,3 data.csv"));
            Add(list, "文本", C("sort", "sort [选项] 文件", "对文本行排序；-n 数值排序，-r 逆序。", "sort -nr scores.txt"));
            Add(list, "文本", C("uniq", "uniq [-c] [文件]", "去除相邻重复行；通常先排序，-c 统计次数。", "sort tags.txt | uniq -c"));
            Add(list, "文本", C("wc", "wc [-lwc] 文件", "统计行数、字数和字节数。", "wc -lwc article.txt"));
            Add(list, "文本", C("tr", "tr [选项] 集合1 集合2", "转换或删除标准输入中的字符。", "tr '[:lower:]' '[:upper:]' < input.txt"));
            Add(list, "文本", C("diff", "diff [选项] 文件1 文件2", "逐行比较文件并显示差异。", "diff -u old.conf new.conf"));
            Add(list, "文本", C("patch", "patch [选项] < 补丁文件", "将补丁应用到源文件或目录。", "patch -p1 < change.patch"));

            Add(list, "压缩", C("tar", "tar [选项] 文件...", "打包或解包文件；-c 创建，-x 解包，-v 显示过程。", "tar -czvf backup.tar.gz ./data"));
            Add(list, "压缩", C("gzip", "gzip [选项] 文件", "使用 gzip 压缩文件，默认生成 .gz 并替换原文件。", "gzip -9 report.txt"));
            Add(list, "压缩", C("gunzip", "gunzip 文件.gz", "解压 gzip 文件。", "gunzip report.txt.gz"));
            Add(list, "压缩", C("bzip2", "bzip2 [选项] 文件", "使用 bzip2 压缩文件，生成 .bz2。", "bzip2 -9 dump.sql"));
            Add(list, "压缩", C("bunzip2", "bunzip2 文件.bz2", "解压 bzip2 文件。", "bunzip2 dump.sql.bz2"));
            Add(list, "压缩", C("xz", "xz [选项] 文件", "使用 LZMA2 算法压缩文件，生成 .xz。", "xz -9 archive.tar"));
            Add(list, "压缩", C("unxz", "unxz 文件.xz", "解压 xz 文件。", "unxz archive.tar.xz"));
            Add(list, "压缩", C("zip", "zip [选项] 压缩包 文件...", "创建 ZIP 压缩包；-r 递归包含目录。", "zip -r project.zip ./src ./README.md"));
            Add(list, "压缩", C("unzip", "unzip [选项] 压缩包", "列出或解压 ZIP 文件；-l 仅列表。", "unzip project.zip -d ./out"));
            Add(list, "压缩", C("7z", "7z 命令 [选项] 压缩包 [文件...]", "使用 7-Zip 压缩或解压多种格式。", "7z x archive.7z -o./out"));

            Add(list, "软件包", C("apt", "apt [选项] 命令 [软件包...]", "Debian/Ubuntu 高级软件包管理命令。", "sudo apt install tree"));
            Add(list, "软件包", C("apt-get", "apt-get [选项] 命令 [软件包...]", "Debian/Ubuntu 软件包管理工具，适合脚本使用。", "sudo apt-get update && sudo apt-get upgrade"));
            Add(list, "软件包", C("dpkg", "dpkg [选项] 软件包.deb", "Debian 低级软件包工具，可安装和查询本地 deb 包。", "dpkg -l | grep nginx"));
            Add(list, "软件包", C("yum", "yum [选项] 命令 [软件包...]", "基于 RPM 的发行版软件包管理工具。", "sudo yum install -y vim"));
            Add(list, "软件包", C("dnf", "dnf [选项] 命令 [软件包...]", "新一代 RPM 软件包管理器，是 yum 的继任者。", "sudo dnf install git"));
            Add(list, "软件包", C("rpm", "rpm [选项] 软件包...", "查询、验证或安装 RPM 软件包。", "rpm -qa | grep httpd"));
            Add(list, "软件包", C("pacman", "pacman [选项] 操作 [软件包...]", "Arch Linux 的软件包管理器。", "sudo pacman -Syu"));
            Add(list, "软件包", C("zypper", "zypper [选项] 命令 [软件包...]", "openSUSE/SLES 的软件包管理工具。", "sudo zypper install htop"));
            Add(list, "软件包", C("snap", "snap [选项] 命令 [软件包...]", "安装和管理 Snap 格式的应用。", "sudo snap install code --classic"));
            Add(list, "软件包", C("flatpak", "flatpak [选项] 命令 [应用]", "安装和管理 Flatpak 沙盒应用。", "flatpak install flathub org.gimp.GIMP"));

            Add(list, "系统", C("uname", "uname [-a]", "显示系统内核与平台信息。", "uname -a"));
            Add(list, "系统", C("hostname", "hostname [选项] [名称]", "显示或设置主机名。", "hostname"));
            Add(list, "系统", C("uptime", "uptime", "显示系统运行时间、登录用户数和平均负载。", "uptime"));
            Add(list, "系统", C("date", "date [选项] [+格式]", "显示或设置系统日期与时间。", "date '+%F %T %z'"));
            Add(list, "系统", C("cal", "cal [选项] [月 年]", "显示日历。", "cal -3"));
            Add(list, "系统", C("free", "free [-h]", "显示内存和交换空间使用情况。", "free -h"));
            Add(list, "系统", C("vmstat", "vmstat [间隔] [次数]", "报告进程、内存、分页、块 I/O 和 CPU 活动。", "vmstat 1 5"));
            Add(list, "系统", C("lscpu", "lscpu", "显示 CPU 架构、型号、核心和线程等信息。", "lscpu"));
            Add(list, "系统", C("lsblk", "lsblk [-f]", "列出块设备及其挂载点和文件系统。", "lsblk -f"));
            Add(list, "系统", C("mount", "mount [选项] 设备 挂载点", "挂载文件系统或显示当前挂载信息。", "mount /dev/sdb1 /mnt/data"));
            Add(list, "系统", C("umount", "umount 设备或挂载点", "卸载已挂载的文件系统。", "umount /mnt/data"));
            Add(list, "系统", C("reboot", "reboot [选项]", "重启系统；需要相应权限。", "sudo reboot"));
            Add(list, "系统", C("shutdown", "shutdown [选项] [时间] [消息]", "安排关机或重启，可使用 -r 重启。", "sudo shutdown -r +10 '维护重启'"));
            Add(list, "系统", C("journalctl", "journalctl [选项] [匹配条件]", "查询 systemd 日志；-u 指定服务，-f 跟踪。", "journalctl -u nginx -f"));
            Add(list, "系统", C("systemctl", "systemctl [选项] 操作 [服务...]", "管理 systemd 服务与系统状态。", "systemctl status nginx"));
            Add(list, "系统", C("dmesg", "dmesg [选项]", "显示内核环形缓冲区中的启动与硬件日志。", "dmesg -T | tail -n 30"));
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
