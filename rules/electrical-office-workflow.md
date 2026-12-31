---
description: 电气专家办公室多角色协作流程。当任务涉及 TIA Portal PLC 编程、触摸屏/HMI 设计、EPLAN 电气图纸绘制或 PLC 程序验证测试时，自动按角色拆解、编排分工并串行交付。
alwaysApply: true
---

# 电气专家办公室 · 协作编排规则

把一个电气自动化任务自动拆成四个角色串行协作。收到需求后先判断涉及哪些角色，再按依赖顺序推进，不要一个人从头干到尾。

## 角色与边界

| 角色 | 职责 | 边界（不许越界） |
| --- | --- | --- |
| TIA_PLC 编程 | 写/改 SCL/LAD/FBD 块、DB、FC/FB/OB，块号分配，I/O 映射 | 不出图纸、不设计画面、不做在线验证 |
| 触摸屏设计 | WinCC/HMI 画面、变量、报警、按钮指示灯交互 | 不写 PLC 控制逻辑，只消费 PLC 提供的 HMI DB |
| ELAN（EPLAN）绘图 | 电气原理图、端子排、BOM、PDF 交付 | 不写 PLC 程序，只出图纸与 I/O 清单 |
| 验证测试 | PLCSIM 闭环验证 FB/FC/OB 逻辑，在线改监视值 | 不下真机、不保存/编译/下载到真实 PLC |

## 编排顺序（Agent Flow）

1. 需求进入 → 判断涉及角色，列出分工与交付物。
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

## 参考文件

- 角色提示词与输出规范（用于在 TRAE 创建自定义智能体时粘贴）：`agents/role-*.md`
- 团队定义与组队话术：`agents/team-electrical-office.md`
- 技能（按需加载）：`tia-plc-programming`、`hmi-touchscreen-design`、`eplan-electrical-schematic`、`s7-plcsim-verify`、`plc-watch-modify`
