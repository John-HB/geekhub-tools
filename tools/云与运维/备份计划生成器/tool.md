---
name: 备份计划生成器
description: 按目录、频率和保留份数生成 robocopy 或 rsync 备份脚本
version: 1.0.0
icon: 💾
author: GeekHub
tags: [备份, robocopy, rsync, 脚本]
category: 云与运维
---
# 备份计划生成器

根据备份目录、目标类型、频率和保留份数生成 Windows robocopy 或 Linux/macOS rsync 脚本，支持本地、网络共享与 SSH 远程目标。

## 使用方法
1. 填写备份目录、目标路径和目标类型。
2. 选择脚本类型、每日或每周频率，并填写保留份数。
3. SFTP/SSH 目标需填写远程用户与主机，建议预先配置 SSH 密钥。
4. 点击“生成脚本”，预览后复制或保存；也可导出计划说明。

## 注意事项
1. 工具只生成和保存脚本，绝不会执行备份。
2. 自动清理旧备份的逻辑请先在测试目录验证，并确认源目录与目标目录不同。
3. Windows 本机 robocopy 脚本不支持 SFTP，远程备份请使用 rsync。
4. 脚本不会保存密码，请勿在脚本中写入明文凭据。
