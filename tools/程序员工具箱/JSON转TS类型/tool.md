---
name: JSON转TS类型
description: 粘贴JSON递归生成TypeScript interface，支持嵌套数组与null联合类型
version: 1.0.0
icon: 🧩
author: GeekHub
tags: [JSON, TypeScript, 类型, 生成器]
category: 程序员工具箱
---
# JSON转TS类型

粘贴 JSON 即可生成 TypeScript interface：嵌套对象递归展开为独立接口，数组按首元素推断元素类型，null 字段转为可选属性并附加 `| null` 联合类型，非法字段名自动加引号。

## 使用方法
1. 上方粘贴 JSON 文本，可修改「接口名」设定根接口名称。
2. 点击「生成 TypeScript」，下方输出 interface 定义。
3. 点击「复制结果」复制全部类型代码。

## 注意事项
- 数组元素类型按首元素推断，混合类型数组会生成联合类型；空数组生成 `unknown[]`。
- null 字段生成 `field?: null | null` 形式的可选 + null 联合，需按业务收窄。
- 以数字开头或含特殊字符的键名会自动加引号并转义。
- 解析器为手写的极简 JSON 解析（支持对象/数组/字符串/数字/布尔/null），不支持注释与尾逗号。
