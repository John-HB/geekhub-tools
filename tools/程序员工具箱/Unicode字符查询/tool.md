---
name: Unicode字符查询
description: 字符与Unicode码点互查，输出UTF-8字节/HTML实体/URL编码
version: 1.0.0
icon: 🔤
author: GeekHub
tags: [Unicode, 编码, HTML实体, 字符]
category: 程序员工具箱
---
# Unicode字符查询

输入任意字符即可查看其 Unicode 码点（U+XXXX）、十进制码点、UTF-8 字节序列、HTML 实体与 URL 百分号编码；反向输入码点（U+0041、65、0x41 等写法）即可得到对应字符。另附 60 余个常用符号面板，点击复制。

## 使用方法
1. 在「输入字符」框粘贴或键入字符（支持多码点组合字符，最多 4 个 UTF-16 单元）。
2. 查看左侧结果区：码点、UTF-8 字节、HTML 实体（十进制/十六进制）、URL 编码。
3. 也可在「输入码点」框输入 U+0041 / 65 / 0x41，自动定位到对应字符并展示完整信息。
4. 在常用符号面板点击任一符号（©®™°±×÷→← 等）即可复制。

## 注意事项
- 代理区码点（0xD800-0xDFFF）无效，输入时会给出提示。
- 组合 emoji、变音符号等多单元字符会按每个码点分别展开。
- URL 编码使用 UTF-8 百分号转义，等价于 JavaScript 的 encodeURIComponent。
- 复制按钮作用于完整查询结果文本。
