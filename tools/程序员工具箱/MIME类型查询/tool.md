---
name: MIME类型查询
description: 内置约120条扩展名与MIME类型对照，支持双向反查搜索
version: 1.0.0
icon: 📎
author: GeekHub
tags: [MIME, 扩展名, Content-Type, 速查]
category: 程序员工具箱
---
# MIME类型查询

内置约 120 条常见文件扩展名与 MIME 类型的对照表，既支持输入扩展名查 MIME，也支持输入 MIME 类型反查扩展名，精确匹配结果高亮显示。

## 使用方法
1. 在搜索框输入扩展名（如 pdf）或 MIME 片段（如 image、json）。
2. 结果同时按扩展名与 MIME 两列过滤，实现双向反查。
3. 精确等于搜索词的扩展名以深蓝色显示；双击行可复制扩展名。

## 注意事项
- 同一扩展名可能对应多个 MIME（如 .ts 在不同标准下为 video/mp2t），浏览器差异以 MDN 或 IANA 注册表为准。
- .ts 在本表中按视频传输流收录；TypeScript 源码一般使用 text/plain 或 text/javascript 传输。
- 双击复制的是扩展名，MIME 全文可从列表直接选取复制。
