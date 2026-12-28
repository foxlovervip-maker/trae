# 百奥项目_MTP_V4_5_6 PLC 程序提纯 v1

- 来源：VM-TIA19 工程 `D:\TIA Projects\百奥项目\百奥项目_MTP_V4_5_6\百奥项目_MTP_V4_5_6.ap19`（TIA Portal V19，离线只读导出，未修改工程）
- 导出日期：2026-12-26
- 原始导出与转写：`projects\百奥项目_MTP_V4_5_6\source\PLC\`
  - 29 个块 XML（<200KB；`02_20_Robot_Control_v2_1`、`02_alarm`、`04_02_ARM_HMI`、`cmdSku` 超 200KB 未存原件，逻辑见转写）
  - `全部块LAD逻辑转写.txt`、`全部块SCL与DB结构.txt`、`DB结构汇总.txt`、`device_tree.txt`、`block_tree.txt`、`tags.txt`、`导出日志.txt`
- 说明：本工程与 `AGV TEMP` 工程同源（机器人 Modbus + AGV 04_AMR + UPC 06 + 自动流程 01 架构一致，IP/任务索引/Home 关节范围等不同）；标注「整理者观察」为分析结论，需人工评审/实测。

---

## 1. 工程概况

| 项 | 内容 |
|---|---|
| 工艺 | MTP 移动转运/机器人上下料单站：非夕 FX 机械臂 + AGV + UPC 上位机 + HMI 双屏 |
| PLC | `S7-1200 station_1` / `PLC_1` = `6ES7 214-1AG40-0XB0/V4.6`（CPU 1214C DC/DC/DC） |
| HMI | `HMI_1` = `6AV2 123-2GB03-0AX0`（KTP700 Basic PN）；`HMI_2` = `6AV2 123-3GB32-0AW0`（MTP700 Unified Basic） |
| 机器人 | 非夕 FX，Modbus TCP `192.168.2.156`，connectId=1（FB1210） |
| AGV | SEER AGV，Modbus TCP 客户端（FB1410 8 请求轮询，IP 来自 `DB1400.client.connect`） |
| UPC | Modbus TCP 服务（MB_SERVER，保持寄存器 DB2611，FC1600 交互） |
| 其他 | 设备树另有「未分组的设备」「安全设置」「跨设备功能」项（截图），Openness 枚举仅列出 S7-1200 与 HMI_1/HMI_2（未见未分组设备项，需人工核对） |

## 2. 块清单（共 38 块）

| 位置 | 块 | 编号 | 说明 |
|---|---|---|---|
| 根 | Main | OB1 | 仅调用 6 个 FC，**无 I/O 映像映射**（见 §3） |
| 根 | public | DB38 | 公共 Timer/Plus/报警字/HMI 状态/autoTest |
| 根 | 101_INPUT | DB101 | 输入变量（i0.0 急停、i0.1 循环启动…），**未见写入源** |
| 根 | 108_Fx_HMI_DB | DB108 | HMI 按钮/倍率/方案/离线指令/地图号 |
| 根 | cmdSku | DB200 | 指令/站点/方案映射表（512/64 数组） |
| 根 | 02_alarm | FC2 | 报警（系统 10000x、AGV 2000x、机器人 3000x、动作 31010~31023） |
| 根 | 09_out | FC3 | 按钮灯（直接写 `启动按钮灯/停止按钮灯/复位按钮灯` 符号） |
| 根 | 105_FX_HMI | FC105 | 空（4 空网络） |
| 根 | Flexiv_Teset_FB | FB5 | Flexiv 夹爪力位测试 FB（SCL，未调用） |
| 01_AutoRun | 01_auto | FC1100 | 自动流程总控（7 网络） |
| 01_AutoRun | 01_01_CALL_Robot_AGV_autoRun | FB1101 | 5 个任务实例调用 FB1110（DB1101） |
| 01_AutoRun | 01_10_robot_agv_AutoRun | FB1110 | 单任务 6 步时序（实例为 DB1101 内 001~005） |
| 01_AutoRun | 01_10_robot_agv_AutoRun_backup | FB1198 | 旧版备份（未调用） |
| 01_AutoRun | 01_00_AutoRun_Public_DB / 01_10_Rot_AGV_AutoRun | DB1100 / DB1110 | 流程数据 / Rot_AGV_AutoRun 全局数据 |
| 02_Robot | 02_00_ROBOT | FC1200 | 机器人总入口 |
| 02_Robot | 02_10_FxRobot_MbusTcp_V2_2 | FB1210 | FX Modbus TCP 8 通道（DB2210） |
| 02_Robot | 02_20_Robot_Control_v2_1 | FB1220 | 机器人握手（模板 v2.1，DB2220） |
| 02_Robot | 02_11_PLC_RoT_Mbus交互_DB / 02_00_Robot_Public_DB | DB2211 / DB2200 | Standard 交互区 / 公共数据 |
| 04_AMR | 04_00_ARM / 04_02_ARM_HMI / 04_03_navigationFB / 04_10_ARM_MbusTcp_V1 及 DB | 1400/1408/1420/1410 | AGV 控制（与 AGV TEMP 04_AMR 同源；见 §6） |
| 06_UPC_FxPLC | 06_00_UPC_PLC / 06_10_PLC_MbusServ / 06_20_CMD_UPC_PLC_ROT | 1600/1610/1620 | UPC 交互 / MB_SERVER / 指令解析 |
| 06_UPC_FxPLC | 06_00_UPC_PLC_Public_DB / 06_11_PLC_UPC_交互_DB | DB2600 / DB2611 | 流程数据 / Standard 交互区 |

## 3. Main（OB1）与 I/O 使用方式

Main 仅 6 个网络，依次 CALL：`02_alarm` → `09_out` → `02_00_ROBOT` → `01_auto` → `04_00_ARM` → `06_00_UPC_PLC`。

- **没有** `PLC_ID0 → DB101`、`DB102 → PLC_QD0` 的映像 Move（AGV TEMP 中存在）。
- 按钮/灯改为**直接符号访问**：`急停按钮 %I0.0`、`启动按钮 %I0.1`、`停止按钮 %I0.2`、`复位按钮 %I0.3`；`启动按钮灯 %Q0.0`、`停止按钮灯 %Q0.1`、`复位按钮灯 %Q0.2`；`backup` 占 Q0.3~Q1.1；其余 `Tag_12..Tag_32` 在 M 区（M10.0/M11.x/MW100/MW22/MW26 等）。
- `101_INPUT`（DB101）仍保留（i0.0 急停、i0.1 循环启动、i0.2 循环停止、i0.3 复位，i0.4~i1.5 空名），但**全工程仅在 02_00_ROBOT N6 的 `Start_Btn` 引脚被读取**，未见写入/映像映射 → `Start_Btn` 恒 FALSE（见风险）。

## 4. 自动流程（01_auto / 01_01 / 01_10）

### 4.1 01_auto（FC1100，7 网络）

| 网络 | 逻辑 |
|---|---|
| N1 ini | 复位源 OR：`public.autoTest.ini`、`复位按钮`、`RESET_HMI_btn`、`NOT BitToPlc[0]`、`NOT 急停按钮`、`(OP_Mode=2 AND 复位报警信息=1)`、`(OP_Mode=2 AND UPC_立即停止_on)`、`(机器人状态_40104=2 AND input_1x000[3] TON 5s)` → TON 200ms → 上升沿 → R `navi.startNavi`、`Online_Start`、`autoPro`、`BitToRot[7]`、`agv_重新充电ON`、`自动重定位.Step_1`；S `navi.reset`（1s 自复位）；清 `step/Now_ActNum/Now_Step/部署计算.Now_Step` |
| N2 start | 启动源：`autoTest.start`、`启动按钮`、(`Op_Mode_40102=2 AND 指令反馈_40105≠0 AND PTMP_指令滤波_end≠0` TON 150ms) → 上升沿且 `navi.error=0` 且 `autoPro=0` → S `autoPro`，R `BitToRot[7]`。停止源：`autoTest.stop`、`停止按钮`、`停止程序HMI`、(`联机模式_HMI_btn AND 立即停止=1`) → R `startNavi/Online_Start/BitToRot[7]/autoPro/agv_重新充电ON`；清 `step/Now_ActNum/Now_Step`，`targetStation:=0`，`navi.cancelNavi` 线圈；`autoPro` 上升沿 → `step:=5` |
| N3 | `autoPro AND step=5` → S `occupyCtrolBtn`；TON 0.5s → `step:=10` |
| N4 | `autoPro AND step=10` 上升沿：`自动部署_ON=FALSE` → `public.Now_ActNum:=1`；TRUE → `部署计算.Now_ActNum:=1` |
| N5 | 非运行：清 `部署计算.Now_Step/Now_ActNum`；`NextNum_1:=2`、`ActNum_2:=2`、`ACT_rotPl_IDX2_部署:=2`；`NextNum_2:=3`；`ActNum_1:=1`、`ACT_rotPl_IDX1_部署:=1` |
| N6 | CALL FB1101（DB1101） |
| N7 home pos | 关节 `JointToPlc[0..6]` 在范围（[0] −20~−10、[1] 36~46、[2] −60~−50、[3] 140~150、[4] −42~−32、[5] 20~30、[6] −50~−40）→ `homePos := 范围 AND BitToPlc[2]`；`BitToRot[9] := 范围` |

### 4.2 01_01（FB1101）任务组（与 AGV TEMP 相同结构）

5 个实例（001~005）：PRE1（ActNum 1→Next 2）、ACT（2→End_Check）、PRE2（3→End_Check）、自动部署 ACT1（ActNum_1/NextNum_1）、ACT2（ActNum_2/NextNum_2）；`自动部署_ON` 切换。

- N1：`public.1_Cycle` → `End_Check:=999`；`1_Cycle:=TRUE`；否则 `End_Check:=1`。
- N7：自动部署下 `ActNum_1=Now_ActNum` 上升沿 → `DintToRot[2] := 部署坐标[ACT_agvSt_IDX1_部署] × 100`。
- N8（与 AGV TEMP 差异）：`Now_ActNum<=46` 时 `NextNum_1=Now_ActNum` → `ActNum_1/NextNum_1 +=2`，`ACT_rotPl_IDX1_部署<9` → `+2` 否则 `1`；`NextNum_2=Now_ActNum` → `ActNum_2/NextNum_2 +=2`，`ACT_rotPl_IDX2_部署<10` → `+2` 否则 `2`；`Now_ActNum>46` → `ActNum_2:=48`、`ACT_rotPl_IDX2_部署:=8`、`NextNum_2:=End_Check`。
- N9 END：`Now_ActNum=999` OR `部署计算.Now_ActNum=999` OR (`机器人状态_40104=2 AND input_1x000[3]` TON 9s) → 上升沿 → `autoTest.stop`；TOF 0.5s 内若状态=2 → 置 6；非运行且状态=2 且两个 Now_ActNum=0 → TON 5s → 置 6。

### 4.3 01_10（FB1110）单任务 6 步（autoStep = ActNum×10+1 … +6）

与 AGV TEMP 同构（参考 `projects\AGV_TEMP\process\AGV_TEMP_PLC程序提纯_v1.md` §5.3）：step0 AGV 导航/机器人启动准备 → step1 等待到站（`ActagvStation=agvSation` 0.5s 且 `naviDone` 或 `3x00009=4`）→ step2 等 `naviDone` 变 FALSE → step3 `naviMoving=0` 300ms 后 S `BitToRot[7]`，程序运行位或 `Tag_179` → step4 → step4 等 `Auto_ROT_Prog_Done` 或 `Tag_180` 0.5s → step5 `Now_ActNum:=NextNum_Set`、`nowStep:=0`。
- 旁路标签：`Tag_12`（step0 允许启动导航）、`Tag_158`（step0→1 旁路）、`Tag_179`（step3 完成旁路）、`Tag_180`（step4 完成旁路）。
- `01_10_robot_agv_AutoRun_backup`（FB1198）为无 AGV 站点/方案输入的旧版（仅 ActNum/NextNum），未调用。

## 5. 机器人控制（模板 v2.1）

- 与 `projects\博西项目V1_2\process\博西项目V1_2_PLC程序提纯_v1.md` §6 模板同架构：FB1210 8 通道（寄存器表/字序 ROL 16/Float 接口一致）+ FB1220 `02_20_Robot_Control_v2_1` + FC1200 + DB2211 Standard。
- 本工程参数：IP `192.168.2.156`、connectId=1；`EMG_Btn := 急停按钮`；`STOP_Btn := 停止按钮 OR NOT 急停按钮 OR NOT BitToPlc[0]`；`Online_Stop/Pause/Continue` 来自 `to_FxPLC.立即停止/暂停/继续`（仅 `联机模式_HMI_btn`）；`Start_Btn := 101_INPUT.i0.1_循环启动_BTN`（未映像，见风险）；`Pause_Btn := ROT_ERR_Pause`；`人工拖拽_Btn := 人工拖拽ON_HMI_btn`；`一键启动_Btn := 一键回原_HMI_btn`；`工作方案ID_REQ := autoWork_PLAN_ID`。
- N1/N2 被 `NOT AlwaysTRUE` 屏蔽（OP_Mode 跟随 WorkMode、上电倍率 50）。
- N7：`安全信号_机器人启动 := AlwaysTRUE OR NOT input_1x000[3]`（恒 TRUE）。
- N8：HMI 倍率 jog± 每次 ±5，写 `Ptmp_机器人倍率缓存`。
- N10/N11：`to_UPC.机器人状态_40104` 映射（错误/系统报警→3；已暂停→4；清除错误/ini/立即停止/指令与反馈均为 0 → OP_Mode=2→5、OP_Mode=1→55；运行/autoPro→2；状态 6 且滤波=0 → 5；非运行且远程运行掉线 2s → 0）。
- FB1220 内部 N1~N32 与 AGV TEMP v2.1 同（上电使能、预停止、人工拖拽、倍率、上使能、停止/启动/暂停/继续、循环启停、Step1~5、循环启动重复脉冲、程序结束、清错、errorCode、TEST）。

## 6. AGV 控制（04_AMR）

- 与 AGV TEMP 04_AMR 同源（FB1410 8 请求轮询、FB1420 导航状态机、FC1408 HMI 映射、FC1400 主调度），完整逻辑与风险见：
  - `projects\AGV_TEMP\process\04_AMR_AGV小车控制程序参考_v1.md`
  - `standards\AGV小车控制_PLC通用模板_v1.md`
- 本工程差异（已核对）：`04_02_ARM_HMI`、`04_03_navigationFB`、`04_10_ARM_MbusTcp_V1` 与 AGV TEMP 仅少量差异（网络标题/常量微调，未逐网络 diff）；**`04_00_ARM`（FC1400）、`04_00_ARM_Public_DB`（DB1400）、`public`（DB38）因工程「Inconsistent blocks and PLC data types (UDT)」无法导出**（见风险），这三块内容需在 TIA 中打开工程核对（预计与 AGV TEMP 版本接近）。
- 本工程 FC1408/04 相关：`AMR_offline_地图编号`、`Charge_ReST_HMI_i`、`置信度判断阈值_HMI_i`（Real）等 HMI 变量保留。

## 7. UPC 交互（06_00 / 06_10 / 06_20）

与 AGV TEMP 同构（详见 `AGV_TEMP_PLC程序提纯_v1.md` §8）：
- 模式：FirstScan → OP_Mode=2、Op_Mode_40102=2、S 联机模式；非 FirstScan 按 `联机模式_HMI_btn` 切 1/2。
- 指令：离线 `OffLine_CMDtoPLC` / 联机 `to_FxPLC.上位机指令`；10Hz 5 点滤波 → `PTMP_指令滤波_end`；CALL `06_20_CMD_UPC_PLC_ROT`。
- 06_20：5 位指令解析 P1..P5；`CMD_Checked` 复位支路被 `NOT AlwaysTRUE` 屏蔽、N9 恒置 TRUE；N13 非自动部署下把 CMD 写 `DintToRot[2]` 与 `当前指令反馈_toPLC`（条件含 `Tag_191` 旁路）；N14 `BitToPlc[10]` 1s / 清错 / ini / (`机器人状态=6 OR AlwaysTRUE`) AND CMD=0 300ms / FirstScan → 清指令区；N12 `readyToWork` 逻辑同。
- N13 `电池循环次数 TO UPC` 使用绝对地址（`?Address`，对应 DB2611 区域）；N16 重定位/定位状态同。
- **风险（与 AGV TEMP 相同）**：FC1600 N3 与 N9 **两次调用**同一 FB1610 实例（MB_SERVER 重复调用）；`CMD_Checked` 恒 TRUE；06_20 N14 条件 `OR AlwaysTRUE`；N10/N8 死支路。

## 8. 其他

- `Flexiv_Teset_FB`（FB5，SCL，未调用）：Flexiv 夹爪力位测试——`SystemReady := (rMSW0 OR (rMSW0 AND rMSW1)) AND gACT AND NOT gGTO AND gSTA0 AND gSTA1 AND NOT gSetup AND gReCali`；`rACT := NOT gACT AND NOT gSTA0`；`rReCali := ReCali AND NOT gReCali`；`rSetup := Init AND gSetup`；`rMSW0 := rMSW1 := gACT`；`TargetForce/Vel/Pos` 映射；`rGTO := Trigger AND SystemReady`；`rATR := Open AND SystemReady`；`Nm := ActualForce`、`Position := ActualPos`、`Ready := SystemReady`。依赖 UDT `Flexiv_Input_UDT` / `Flexiv_Output_UDT`（未在导出块列表中，属 PLC 数据类型）。
- `02_alarm`：报警条目比 AGV TEMP 扩展（机器人动作报警 31010~31023：子/母托盘状态与推出/拉回、摇床放料/取料、托盘取料、解锁母盘、力控标定、人工介入、夹爪状态；另 10000 AGV 急停、10001 机器人 MTB 急停、10002 AGV 致命、10003 机器人严重、20000/20001 AGV 报错/警告、20003 低电量、20004 充电异常、20005 置信度、30001~30005 机器人系统报警）。
- `09_out`：绿灯=`程序运行_BIT3 AND AlwaysFALSE` OR `autoPro`；红灯=`NOT 程序运行 AND AlwaysFALSE` OR `NOT 急停按钮` OR (`NOT ROT_connected_o AND Clock_2Hz`)；黄灯=`public.hmi.主页.机器人状态 AND Clock_2Hz`。

## 9. 风险与待确认清单

1. **工程编译不一致**：`public`、`04_00_ARM`、`04_00_ARM_Public_DB` 导出失败（"Inconsistent blocks and PLC data types (UDT) cannot be exported"）→ 需在 TIA 中检查 UDT/块一致性（可能 UDT 缺失或块接口与 UDT 不匹配），修正后才能保证编译/下载正确。
2. **输入未映像 + 101_INPUT 未更新**：Main 无 I/O Move；`02_00_ROBOT` 的 `Start_Btn := 101_INPUT.i0.1_循环启动_BTN` 恒 FALSE（DB101 无写入源）；按钮/灯其余均直接符号访问。需确认 `Start_Btn` 是否应改为 `启动按钮` 标签，或恢复 DB101 映像。
3. **FC1600 重复调用 FB1610**（N3、N9）——MB_SERVER 同实例同周期两次调用。
4. **`CMD_Checked` 恒 TRUE**（06_20 N9）；N8 复位支路 `NOT AlwaysTRUE` 屏蔽；N14 含 `OR AlwaysTRUE` 使清指令条件放宽。
5. **`Tag_12/158/179/180/191` 旁路**：01_10/06_20 使用工程标签旁路等待条件（M 区 Tag_12 等），含义需核对变量表，避免调试后遗留强制。
6. **安全**：急停按钮、机器人急停位仅普通 PLC 逻辑；`安全信号_机器人启动` 恒 TRUE；无安全认证回路，安全功能需人工评审并硬线实现。
7. **AGV 04_AMR 已知风险**（见 AGV TEMP 04_AMR 文档 §8）：`error_o` 语义、取消/失败不复位、提前到达目标未清 0、`DB2611.DBD214` 绝对地址、Standard 布局、HMI 残留旧 DB 等。
8. **机器人倍率掉电不保持**（上电初始化被屏蔽）。
9. **Home 关节范围**为本项目设定（−20~−10 / 36~46 / −60~−50 / 140~150 / −42~−32 / 20~30 / −50~−40），与 AGV TEMP 不同，换型/改夹具后需重新标定。
10. **`Flexiv_Teset_FB` 与 `01_10_robot_agv_AutoRun_backup` 未调用**（测试/备份），建议清理或标注。
11. **HMI_2（MTP700 Unified Basic）**：设备树存在，但导出块中未见 HMI_2 专用交互 DB；需确认 HMI_2 画面变量来源与权限。
12. **未分组设备**：截图有「未分组的设备」，Openness 枚举未见（需用 `UngroupedDevicesGroup` 核对是否为空或含 GSD 设备）。
