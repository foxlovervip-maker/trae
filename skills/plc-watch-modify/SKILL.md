---
name: plc-watch-modify
description: Modify TIA Portal online DB watch values inside a VMware guest through PowerShell screen capture plus injected mouse and keyboard input. Use when the user asks 修改PLC监视值, PLC监视值修改, 在线改值验证程序, or wants automated clicking and typing inside a VMware TIA Portal window. Do not use for offline block editing, compiling, or downloading to a real PLC.
---

# PLC 监视值修改

在 VMware 客户机内运行的 TIA Portal 中，对在线 DB 的「监视值」列做「修改操作数」，用于运行期验证 PLC 程序逻辑。

## 前提与红线

- 只改**监视值**做运行验证，不保存工程、不编译、不下载到真机。
- 下载只允许到 PLCSIM，且由人在 TIA 里操作。
- TIA 处于在线状态时 Openness/MCP 无法读写块，改块需先转离线。

## 环境事实

- TIA Portal 运行在 VMware 客户机（如 PLCSIM S7-1200），客户机未装 VMware Tools。
- 主机 1920x1080；VMware 窗口客户区大小和原点**每次都要重新测量**，不要记忆坐标。
- 客户机坐标 + 客户区原点 = 屏幕绝对坐标（1:1，无缩放）。

## 第一步：标定几何与目标坐标

```powershell
$dir = "<skill>/scripts"
powershell -NoProfile -ExecutionPolicy Bypass -File "$dir\grab_full.ps1"
```

输出 `RECT=...` 与 `CLIENT=...`，取客户区原点 `(ox, oy)`。

抓图并放大读目标单元格位置：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File "$dir\crop.ps1" -Out "$env:TEMP\tia_cu\now.png"
powershell -NoProfile -ExecutionPolicy Bypass -File "$dir\crop.ps1" -X 820 -Y 320 -W 400 -H 320 -Scale 2 -Out "$env:TEMP\tia_cu\zoom.png"
```

`crop.ps1` 参数 `-X -Y` 是**屏幕绝对坐标**。放大图里的像素除以 `-Scale` 再加回 `-X/-Y` 即得屏幕坐标。

## 第二步：一条命令完成改值

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File "$dir\set-watch.ps1" -X <屏幕X> -Y <屏幕Y> -Value <true|false|数值> -Shot "$env:TEMP\tia_cu\out.png"
```

脚本内部固定流程：右键单元格 → 点上下文菜单第一项「修改操作数...」→ 键入值 → 单独回车确定。

- 菜单第一项在光标右下方约 `(+90, +10)`，可用 `-MenuDx/-MenuDy` 调整。
- 布尔值写 `true` / `false`；整型直接写数字。
- 一定要带 `-Shot` 并回读截图确认，不能只看脚本的 `DONE` 输出。

## 注意事项（均为实测踩坑）

1. **每次注入必须独立进程。** 未装 VMware Tools 时，同一 PowerShell 进程内连续 `SendInput` 会被吞（右键生效、后续点击失效）。`set-watch.ps1` 已按此编排，不要改回单进程内快打。
2. **down 和 up 必须分两次发送，中间间隔约 45ms。** 把 `[LEFTDOWN, LEFTUP]` 放进同一次 `SendInput` 会被 VMware 当无效点击吞掉，表现为“脚本显示 DONE 但值没变”。`mouse.ps1` 已按此实现。
3. **禁止先左键单击或慢速双击单元格。** 间隔 400ms 的两次单击会被识别为双击，TIA 进入内联编辑死态，右键菜单里就没有「修改操作数」了。直接右键即可，TIA 会自动选中该单元格。
4. **输入法必须先在客户机内切到「英」。** 否则字母进候选项，不会落到修改值框。确认方法：`crop.ps1 -X 1180 -Y 930 -W 280 -H 70 -Scale 4` 看客户机任务栏输入法图标；显示「中」时单独发一次 `shift` 再复核。
5. **值键完要再单独发一次回车。** 紧跟字母的回车常被输入框吞掉。
6. **两次修改之间会被判为「长按」。** 「修改」是持续写入，从第一次回车到第二次回车的时间就是按住时长。脚本单次约 3 秒，做「短按」类验证（如 3 秒阈值逻辑）会踩到阈值，需改用监控表勾选修改，或先确认阈值大于脚本耗时。
7. **脚本文件必须是纯 ASCII。** PowerShell 5 以 ANSI 读取无 BOM 的 UTF-8，中文注释会破坏解析，导致变量莫名取空。
8. VMware 窗口退出全屏或失焦后几何会变，重新跑 `grab_full.ps1`。
7. VMware 窗口退出全屏或失焦后几何会变，重新跑 `grab_full.ps1`。

## 辅助脚本

- `scripts/grab_full.ps1` — 全屏抓图并输出窗口/客户区几何。
- `scripts/crop.ps1` — 裁剪并放大，用于精确读坐标和验证结果。
- `scripts/mouse.ps1` — 单次鼠标注入，`-Mode click|dbl|right`。
- `scripts/keys.ps1` — 键盘序列，逗号分隔，支持 `ctrl+shift+2` 这类组合。
- `scripts/set-watch.ps1` — 一站式改监视值（内部逐次调独立进程）。

## 已用它验证过的结论

AI_TEST_001 / `FB_AI_Test`（`FB_AI_Test_DB`，DB2990）：

- `bnt1` 短按 → `statState=1` → `output=TRUE`（常亮）。
- `bnt1` 按住超过 3 秒 → `statState=0` → `output=FALSE`。
- 松开 `bnt1` 后 `statPrev1` 跟随为 FALSE。
