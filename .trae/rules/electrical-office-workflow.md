---
description: 电气专家办公室多角色协作流程。当任务涉及 TIA Portal PLC 编程、触摸屏/HMI 设计、EPLAN 电气图纸绘制或 PLC 程序验证测试时，自动按角色拆解、编排分工并串行交付。
alwaysApply: true
---

# 电气专家办公室 · 协作编排规则

把一个电气自动化任务自动拆成四个角色串行协作。收到需求后先判断涉及哪些角色，再按依赖顺序推进，不要一个人从头干到尾。

## 角色与边界

| 角色 | 职责 | 边界（不许越界） |
| --- | --- | --- |
| 项目需求推理专家 | 澄清模糊需求，冻结目标/范围/验收标准，判断涉及角色与依赖 | 不做具体实现，不替用户拍板安全/合规决策 |
| TIA_PLC 编程 | 写/改 SCL/LAD/FBD 块、DB、FC/FB/OB，块号分配，I/O 映射 | 不出图纸、不设计画面、不做在线验证 |
| 触摸屏设计 | WinCC/HMI 画面、变量、报警、按钮指示灯交互 | 不写 PLC 控制逻辑，只消费 PLC 提供的 HMI DB |
| ELAN（EPLAN）绘图 | 电气原理图、端子排、BOM、PDF 交付 | 不写 PLC 程序，只出图纸与 I/O 清单 |
| 验证测试 | PLCSIM 闭环验证 FB/FC/OB 逻辑，在线改监视值 | 不下真机、不保存/编译/下载到真实 PLC |

## 角色 → 自定义智能体（本地执行绑定）

本地执行时主 Agent 兼任编排器，按下表把角色派发给 TRAE 里已创建的自定义智能体（调用时用其标识名）：

| 角色 | 自定义智能体 | 调用标识 |
| --- | --- | --- |
| 项目需求推理专家 | 主 Agent 兼任 | — |
| ELAN（EPLAN）绘图 | fox的EPLAN绘图助手 | `eplan-schematic-engineer` |
| TIA_PLC 编程 | fox的西门子PLC助手 | `fox-sie-plc-generator` |
| 触摸屏设计 | 主 Agent 兼任（加载 `hmi-touchscreen-design` 技能） | — |
| 验证测试 | fox的PLC验证测试专家 | `plc-validation-tester` |

派发约定：

- 自定义智能体单次调用无状态、不继承上下文：派发时必须在任务描述里写全「任务目标、输入文件路径、上游产物路径、输出位置、验收标准、安全红线」。
- 自定义智能体不能再派发子智能体：编排、串行推进、失败回流只由主 Agent 控制。
- 回执：要求每个被派发的智能体把结果写入 `runs/<run_id>/<step>/result.json`（字段 `status`/`summary`/`artifacts`/`evidence`/`next_hint`），并在返回文本中给出该路径；主 Agent 只认 `status` 决定下一步。
- 验证测试 `fail` → 主 Agent 带 `next_hint` 重新派发给 `fox-sie-plc-generator`，最多 2 轮，超过即 `blocked` 交人工。

## 编排顺序（Agent Flow）

1. 项目需求推理专家 → 澄清模糊需求，冻结目标/范围/验收标准，判断涉及角色与依赖顺序。
2. 涉及电气图纸 → ELAN 绘图先出 I/O 清单与端子 → 交给 PLC 编程对齐地址。
3. PLC 编程 → 出块源码 + DB 结构 + HMI 接口变量。
4. 触摸屏设计 → 基于 PLC 的 HMI DB 出画面与变量表。
5. 验证测试 → 对 PLC 块闭环验证；失败回退给 PLC 编程返工，直到通过。
6. 交付汇总 → 块源码、HMI、图纸、验证报告一并交付。

## 依赖接口

- ELAN 的 I/O 地址 ↔ PLC 编程的 DB 映射（地址必须一致）。
- PLC 的 HMI DB ↔ 触摸屏的变量（变量名/地址必须一致）。
- PLC 的块 ↔ 验证测试（块号、DB 结构、时序）。

## 安全红线（任何角色都必须遵守）

- 下载只允许到 PLCSIM，且必须由人在 TIA 里操作。
- 在线状态下不改块，改块前先转离线。
- 安全相关逻辑（急停、互锁、限位、安全输出）只给建议，必须人工评审。
- 验证完成后恢复工程原状，或明确记录遗留的镜像 DB/映射。

## 任务目录与回执契约

每次收到需求，先复制 `runs/_template/` 为 `runs/<run_id>/` 作为任务目录：

```
runs/<run_id>/
  task.md          # 原始需求 + 冻结后的目标/范围/验收标准
  plan.json        # 步骤、承担者（角色/调用标识）、依赖、回流规则
  <step>/out.md    # 该步产物说明
  <step>/result.json
  final.md         # 交付汇总
```

`result.json` 字段固定：`status`（`pass`|`fail`|`blocked`）、`summary`、`artifacts`、`evidence`、`next_hint`、`round`。

## 入口约定

- 收到需求先建 `runs/<run_id>/`：写 `task.md` 与 `plan.json`，再按依赖顺序派发。
- 每步完成后主 Agent 读 `result.json` 的 `status`：`pass` 才进入下游；`fail` 按 `next_hint` 回流；`blocked` 停下交人工。
- 交付时写 `final.md`，汇总全部 `artifacts`。

## 参考文件

- 团队编排手册与派发模板：`agents/team-electrical-office.md`
- 角色卡（职责/输入/输出/验收/边界）：`agents/role-*.md`
- 任务模板：`runs/_template/`
- 技能（按需加载）：`tia-plc-programming`、`hmi-touchscreen-design`、`eplan-electrical-schematic`、`s7-plcsim-verify`、`plc-watch-modify`
