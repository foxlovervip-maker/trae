---
name: tia-plc-programming
description: 在 TIA Portal 中编写、修改、重构 SCL/LAD/FBD 块、DB 与 FC/FB/OB 结构，规划块号分配与 I/O 映射。当用户要求写/改 PLC 程序、建块、对齐 I/O 或整理 DB 结构时使用。在线只读，改块先转离线，下载只到 PLCSIM 且人工操作。
---

# TIA Portal PLC 编程

## 何时用

- 写/改 SCL、LAD、FBD 块；建/改全局 DB、实例 DB；整理 FC/FB/OB 与块号。
- 对齐 I/O 映射、DB 结构；为触摸屏准备 HMI DB；为验证测试准备可测接口。

## 环境事实

- 通过 `tia-portal` MCP 读写块：在线只读，改块前先转离线。
- 知识库在 `knowledge-base/TIA_KB/`：`standards/`（AGV 模板、V90/FB284、SMC 远程 IO、Mbus 交互）、`projects/`（参考项目源码与提纯）。
- 读块用 `get_block_content format:"source"`，返回 contentHash；写块（update/patch）必须带 contentHash。

## 流程

1. 先读 `block_tree.txt` / `tags.txt` / `DB结构汇总.txt`，摸清既有块号与命名，不凭记忆猜。
2. 规划块号分配与 I/O 映射，对齐 EPLAN 的 I/O 清单。
3. 写/改块 → `compile_check` 到 0 错误。
4. 交付：块源码 + DB 结构 + 块号分配表 + HMI 接口变量。

## 命名与块号

- 遵循项目既有规则（参考知识库项目里的块号分配表，如 `standards/` 与 `projects/*/standards`）。
- 新增块说明编号理由；DB 的 `S7_Optimized_Access` 按用途设置（验证需要绝对寻址时用 FALSE）。

## 与验证测试的接口

- 输出可测的块号、DB 结构与状态变量；需要绝对寻址验证时建标准访问镜像 DB（见 `s7-plcsim-verify`）。

## 红线

- 下载只到 PLCSIM 且人工在 TIA 操作。
- 在线不改块；安全逻辑（急停、互锁、限位、安全输出）只给建议，人工评审。
