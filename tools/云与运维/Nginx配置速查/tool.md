---
name: Nginx配置速查
description: 搜索常用 Nginx 虚拟主机、反向代理、限流和 HTTPS 配置片段
version: 1.0.0
icon: 🌐
author: GeekHub
tags: [nginx, 配置, 反向代理, https]
category: 云与运维
---
# Nginx配置速查

内置 40 余条常用 Nginx 配置片段，覆盖 server、location、upstream、proxy_pass、限流、SSL、缓存与日志，并附配置检查和重载命令。

## 使用方法
1. 输入关键词，如“代理”“限流”“SSL”或“缓存”筛选配置。
2. 选择记录，在下方查看配置片段、说明和完整示例。
3. 双击记录或点击“复制选中”复制内容。
4. 点击“导出报告”保存当前筛选的配置资料。

## 注意事项
1. 配置块需放入正确的 http、server 或 location 上下文。
2. 修改线上配置后必须先执行 `nginx -t`，通过后再平滑重载。
3. HTTPS 证书路径、域名与后端端口请按实际环境修改。
