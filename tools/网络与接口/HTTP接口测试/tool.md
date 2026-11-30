---
name: HTTP 接口测试
description: 发送 GET/POST/PUT 等请求调试 HTTP 接口，自动格式化 JSON 响应
version: 1.0.0
icon: 🚀
author: GeekHub
tags: [HTTP, 接口调试, JSON]
category: 网络与接口
---

# HTTP 接口测试

轻量级 HTTP 接口调试工具，支持 GET/POST/PUT/DELETE/HEAD/PATCH 六种方法，可自定义请求头与请求体。响应自动识别 JSON 并格式化缩进，方便快速查看接口返回结构。

## 使用方法

1. 选择请求方法，输入完整 URL（以 http:// 或 https:// 开头）
2. 在 Headers 表格中添加请求头（可用快捷按钮一键插入常用 Content-Type）
3. POST/PUT/PATCH 时在 Body 区填写请求体
4. 按需设置超时秒数（默认 30 秒）、勾选「忽略证书错误」
5. 点击「发送」，在下方标签页查看响应体与响应头
6. 可用「复制响应体」/「保存响应体到文件」导出结果

## 注意事项

- 自签名证书的本地接口可勾选「忽略证书错误」，工具会在请求完成后自动恢复系统校验行为
- 历史记录最多保留最近 50 条，从下拉框选中即可回填全部参数
- JSON 响应会自动缩进展示，非 JSON 文本按原始内容显示
