---
name: gitignore生成器
description: 勾选语言与工具模板，合并去重生成 .gitignore 文件
version: 1.0.0
icon: 🙈
author: GeekHub
tags: [git, gitignore, 生成器, 开发]
category: 程序员工具箱
---
# gitignore生成器

内置 C#、Java、Python、Node、Go、Rust、C++、VisualStudio、VSCode、IDEA、Gradle、Maven、Unity、macOS、Windows、Linux 等 16 套常用 gitignore 模板段。勾选后自动合并去重生成 .gitignore 内容，支持复制与另存。

## 使用方法
1. 在左侧列表勾选项目使用的语言与工具（可多选，默认勾选 C#、VSCode、Windows）。
2. 右侧实时生成合并去重后的 .gitignore 内容。
3. 点击「复制」粘贴到项目中，或点击「保存为 .gitignore」直接落盘。

## 注意事项
- 生成内容按「匹配行去重」合并，相同忽略规则只保留一条。
- `.gitignore` 对已被 Git 追踪的文件不生效，需先执行 `git rm --cached` 移除追踪。
- 保存时使用 UTF-8 无 BOM 编码，符合 Git 的读取习惯。
- 模板为通用规则，团队如有自定义规范可在此基础上手工补充。
