---
name: Linux服务速查
description: 内置 systemd、日志、计划任务、端口与进程管理命令速查
version: 1.0.0
icon: 🐧
author: GeekHub
tags: [linux, systemctl, journalctl, 运维]
category: 云与运维
---
# Linux服务速查

汇集 systemd 服务管理、journalctl 日志、crontab 计划任务、ss/netstat 端口及常用进程诊断命令，支持搜索、复制和导出报告。

## 使用方法
1. 打开工具，在搜索框输入服务名、日志、端口等关键词。
2. 在列表中选中命令，下方查看语法、说明与示例。
3. 点击“复制选中”或双击记录，将命令与示例复制到剪贴板。
4. 点击“导出报告”，把当前筛选结果保存为 UTF-8 文本。

## 注意事项
1. 命令中的服务名、路径和 PID 需按实际环境替换。
2. 涉及 kill、journal 清理、服务屏蔽等操作前请确认目标并做好备份。
3. 速查内容不会连接服务器，也不会执行任何命令。
