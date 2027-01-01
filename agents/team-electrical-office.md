# 电气专家办公室 · 团队编排手册

主 Agent 是唯一编排器；自定义智能体只执行单步、无状态、不能再派发子智能体。

## 角色与调用标识

| 角色 | 承担者 | 调用标识 | 角色卡 |
| --- | --- | --- | --- |
| 项目需求推理专家 | 主 Agent 兼任 | — | `role-requirement-analyst.md` |
| ELAN（EPLAN）绘图 | fox的EPLAN绘图助手 | `eplan-schematic-engineer` | `role-eplan-engineer.md` |
| TIA_PLC 编程 | fox的西门子PLC助手 | `fox-sie-plc-generator` | `role-plc-programmer.md` |
| 触摸屏设计 | fox的触摸屏设计助手 | `hmi-touchscreen-designer` | `role-hmi-designer.md` |
| 验证测试 | fox的PLC验证测试专家 | `plc-validation-tester` | `role-validation-tester.md` |

## 编排流程

1. 需求推理：澄清模糊需求，冻结目标/范围/验收标准，确定涉及角色与依赖。
2. 建任务目录：复制 `runs/_template/` 为 `runs/<run_id>/`，写 `task.md` 与 `plan.json`。
3. 按 `plan.json` 依赖顺序派发：
   - 涉及图纸：`eplan-schematic-engineer` 先出 I/O 清单与端子；
   - `fox-sie-plc-generator` 对齐地址，出块源码 + DB 结构 + HMI 接口变量；
   - `hmi-touchscreen-designer` 基于 PLC 的 HMI DB 出画面与变量表；
   - `plc-validation-tester` 闭环验证。
4. 读每步 `result.json` 的 `status`：`pass` 进入下游；`fail` 带 `next_hint` 回流；`blocked` 停下交人工。
5. 交付汇总：写 `final.md`，列出全部 `artifacts`。

## 派发模板（自定义智能体无状态，必须写全）

```
任务目标：
输入文件：<绝对路径列表>
上游产物：<runs/<run_id>/<step>/ 下的产物路径>
输出位置：<runs/<run_id>/<step>/out.md 与 result.json>
验收标准：<可机检的判据>
安全红线：下载只到 PLCSIM 且人工操作；在线不改块；安全逻辑只给建议
回执要求：把结果写入 result.json（status/summary/artifacts/evidence/next_hint），并在返回文本中给出路径
```

## 回流规则

- 验证测试 `fail` → 主 Agent 带 `next_hint` 重新派发给 `fox-sie-plc-generator`，最多 2 轮。
- 超过 2 轮仍 `fail` → `blocked`，停止编排并交人工评审。
- 验证完成后恢复工程原状，或记录遗留的镜像 DB/映射。

## 安全红线（所有角色）

- 下载只允许到 PLCSIM，且必须由人在 TIA 里操作。
- 在线状态下不改块，改块前先转离线。
- 安全相关逻辑（急停、互锁、限位、安全输出）只给建议，必须人工评审。
