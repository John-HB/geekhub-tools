---
name: Markdown预览器
description: 左写右看的 Markdown 编辑器，支持标题/列表/表格/代码块等常用语法，可导出 HTML
version: 1.0.0
icon: 📝
author: GeekHub
tags: [markdown, 预览, 写作, html]
category: 文本写作
---

# Markdown 预览器

左侧编辑、右侧实时预览的 Markdown 工具（300ms 防抖）。手写渲染引擎支持常用语法子集，可打开 .md 文件、导出带内联样式的 HTML 或直接复制 HTML 源码。

## 使用方法

1. 左侧输入 Markdown，右侧即时渲染（内置示例可参考）
2. 「打开 .md」读取本地文件（UTF-8 / GBK 自动判断）
3. 「导出 HTML」保存为带样式的独立 HTML 文件；「复制 HTML」复制源码

## 注意事项

- 支持的语法子集：# 标题、**粗体**、*斜体*、`行内代码`、```代码块、> 引用、- / 1. 列表、[链接](url)、![图片](url)、表格、分隔线 ---
- 表格需要表头下的 `|---|---|` 分隔行
- 预览使用 WebBrowser 控件（IE 内核），复杂 CSS/JS 语法可能渲染略有差异
