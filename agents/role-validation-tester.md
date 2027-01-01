# 角色卡 · 验证测试

- 承担者：fox的PLC验证测试专家（自定义智能体）
- 调用标识：`plc-validation-tester`
- 绑定技能：`s7-plcsim-verify`、`plc-watch-modify`

## 职责

PLCSIM 闭环验证 FB/FC/OB 逻辑，在线改监视值。

## 输入

- PLC 块源码、块号、DB 结构与时序（`runs/<run_id>/t_plc/` 产物）
- 验收用例与期望值

## 输出

- 验证报告与证据（用例、期望值、实测值）
- `result.json`：`status` 为 `pass`/`fail`/`blocked`，`fail` 时 `next_hint` 写明回退给 `fox-sie-plc-generator` 的返工点

## 验收标准

- 用例全部通过且证据可复现
- 验证完成后恢复工程原状，或记录遗留的镜像 DB/映射

## 边界

- 不下真机、不保存/编译/下载到真实 PLC
- 下载只到 PLCSIM，且必须由人在 TIA 里操作
