---
name: Wireshark电力规约过滤
description: 电力自动化规约的 Wireshark 显示过滤器速查——IEC104(帧类型/ASDU/遥控总召)、61850(MMS/GOOSE/SV)、Modbus、DNP3、101 等常用 display filter 表达式，点一下直接复制，字段名按 Wireshark 3.2+ 并附旧版对照
version: 1.0.0
icon: 🔎
author: GeekHub
tags: [电力, Wireshark, 过滤, 抓包, 104规约, 61850, GOOSE, SV, MMS, Modbus, DNP3, display filter]
category: 电力电气
---

# Wireshark 电力规约过滤速查

电力自动化常用规约的 **Wireshark 显示过滤器（display filter）** 速查工具。左侧选分类，双击表达式或点"复制"按钮，直接粘到 Wireshark 过滤栏用。

## 用法

1. 左侧选分类（104 / 61850 / Modbus / DNP3 / 通用技巧…）
2. 找到需要的过滤条件，**双击表达式**或点右侧**复制**按钮
3. 粘到 Wireshark 顶部的显示过滤栏，回车
4. 顶部搜索框可按关键词、表达式、说明全文检索

## 包含内容

- **104 基础**：按端口 2404、按 IP、按 TCP 流
- **104 帧类型**：I/S/U 帧、STARTDT、序号 N(S)/N(R)
- **104 ASDU**：TypeID、COT、公共地址、IOA、单点状态、品质 IV、**旧版字段对照**
- **104 遥控/总召**：总召唤、遥控选择/执行、对时、初始化结束
- **101** 串口规约
- **61850**：MMS（TCP 102）、GOOSE（0x88b8）、SV 采样值（0x88ba）
- **Modbus**：功能码、寄存器地址、异常响应
- **DNP3**、OPC UA、MQTT、645 电表、IEC 62351
- **通用技巧**：IP 过滤、TCP 重传/乱序、按包长筛选、多条件组合

## 字段名版本说明

Wireshark **3.2+** 的 104 字段前缀是 `iec60870_asdu.*` / `iec60870_104.*`；**3.0 及更早**用 `104asdu.*` / `104apci.*`。工具内"104-ASDU筛选"分类里附了旧版对照条目。若新版字段报错，可点开包详情里的字段，右键 → "作为过滤器应用" 查看你版本的准确字段名。

## 说明

- 完全离线，不联网。
- 过滤条件按标准规约整理；GOOSE/SV 的 APPID、gocbRef、DNP3 站地址等需按工程实际配置调整。
- 字段名依据 Wireshark Display Filter Reference（iec60870_asdu / iec60870_104 / goose / sv / modbus 等）核对。
