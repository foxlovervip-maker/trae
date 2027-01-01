# 角色卡 · 触摸屏设计

- 承担者：主 Agent 兼任
- 调用标识：—（不派发）
- 绑定技能：`hmi-touchscreen-design`

## 职责

WinCC/HMI 画面、变量、报警、按钮指示灯交互。

## 输入

- PLC 提供的 HMI DB 与变量表（`runs/<run_id>/t_plc/` 产物）

## 输出

- 画面清单与变量表、报警列表、按钮/指示灯交互说明
- `runs/<run_id>/t_hmi/out.md` 与 `result.json`

## 验收标准

- 变量名/地址与 PLC 的 HMI DB 完全一致
- 报警与交互项可追溯到需求条目

## 边界

- 不写 PLC 控制逻辑，只消费 PLC 提供的 HMI DB
