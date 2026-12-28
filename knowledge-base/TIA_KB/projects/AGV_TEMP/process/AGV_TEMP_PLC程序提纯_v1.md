# AGV TEMP PLC 程序提纯 v1（全项目）

- 来源：VM-TIA19 工程 `D:\TIA Projects\AGV TEMP\AGV TEMP.ap19`（TIA Portal V19，离线只读导出，未修改工程）
- 导出日期：2026-12-26（重新导出，含当前工程状态）
- 原始导出与转写：`projects\AGV_TEMP\source\FULL_PLC\`
  - 37 个块 XML（<200KB；`02_20_Robot_Control_v2_1` 227KB、`02_alarm` 242KB、`04_02_ARM_HMI` 235KB、`cmdSku` 254KB 未归档原件，逻辑见转写）
  - `全部块LAD逻辑转写.txt`、`全部块SCL与DB结构.txt`、`DB结构汇总.txt`、`device_tree.txt`、`block_tree.txt`、`tags.txt`
- 关联专题文档（不重复展开）：
  - `04_AMR_AGV小车控制程序参考_v1.md`（AGV 导航/Modbus 客户端/地图/充电）
  - `SMC_EXW1_远程IO_PLC程序参考_v1.md`（SMC 远程 IO 程序）
  - `standards\SMC_EXW1_无线远程IO_使用与组态_v1.md`
- **ROBOT 控制约定**：按用户要求，机器人控制逻辑以之前项目 `projects\博西项目V1_2\process\博西项目V1_2_PLC程序提纯_v1.md` 的模板为准；本文 §6 只写本工程差异与适配。
- 说明：标注「整理者观察」为分析结论，需人工评审/实测。

---

## 1. 工程概况

| 项 | 内容 |
|---|---|
| 工艺 | 摇床上下料工作站：非夕 FX 机械臂 + AGV 小车（SEER）+ SMC EXW1 无线远程 IO + UPC 上位机 |
| PLC | `S7-1200 station_1` / `PLC_1` = `6ES7 214-1AG40-0XB0/V4.6`（CPU 1214C DC/DC/DC） |
| HMI | `HMI_1`（`6AV2 123-2GB03-0AX0` KTP700 Basic PN）、`HMI_2`（`6AV2 127-3GB03-0AX0` MTP700 Unified） |
| SMC 远程 IO | 截图网络视图有 GSD 设备 `EXW1-BPN`（SMC EXW1-BPN，接 PN/IE_2）；但 Openness 导出的设备树仅含 S7-1200 与 HMI_1，**未见 EXW1-BPN 设备项（待保存/核对，见风险）** |
| 机器人 | 非夕 FX，Modbus TCP 从站 `192.168.2.100`，connectId=1 |
| AGV | SEER AGV，Modbus TCP 客户端（FB1410，8 请求轮询），IP 来自 `DB1400.client.connect` |
| UPC | 上位机通过 Modbus TCP 访问 PLC（MB_SERVER，保持寄存器区 `DB2611` 132 words） |
| 变量表 | 仅默认变量表；程序内使用 `Tag_xxx` 与 `EXW1-RDM _1 DIB/DQB`（%IB110/%QB110）等 |

## 2. 块清单

| 位置 | 块 | 编号 | 类型 | 作用 |
|---|---|---|---|---|
| 根 | Main | OB1 | OB/LAD | 主循环：按序调用各 FC |
| 根 | 02_alarm | FC2 | FC/LAD | 报警组态/人工复位（ALARM 10000x/2000x/3000x/3101x） |
| 根 | 09_out | FC3 | FC/LAD | 启动/停止/复位按钮灯输出 |
| 根 | 105_FX_HMI | FC105 | FC/LAD | 空（4 个空网络） |
| 根 | 116_BYTEtoDO_DItoBYTE | FB116 | FB/LAD | 字节↔Bool 数组映射（SMC 远程 IO） |
| 根 | 101_INPUT | DB101 | Standard | 输入映像（i0.0 急停、i0.1 循环启动、i0.2 循环停止、i0.3 复位…） |
| 根 | 108_Fx_HMI_DB | DB108 | Optimized | HMI 按钮/倍率/方案 ID/离线命令/地图号/仿真 |
| 根 | 111_SMC_Remot / DB116 | DB111 / DB116 | Optimized / 实例 | 远程 IO DI/DO[0..7]、FB116 实例 |
| 根 | cmdSku | DB200 | Optimized | 指令坐标/站点/方案映射表（512/64 数组） |
| 根 | public | DB38 | Optimized | 公共 Timer/Plus/报警字/HMI 状态/autoTest |
| 01_AutoRun | 01_auto | FC1100 | FC/LAD | 自动流程总控（启停/复位/循环启动/调用 01_01） |
| 01_AutoRun | 01_01_CALL_Robot_AGV_autoRun | FB1101 | FB/LAD | 5 个任务实例调用 FB1110（PRE1/ACT/PRE2/部署ACT1/部署ACT2） |
| 01_AutoRun | 01_10_robot_agv_AutoRun | FB1110 | FB/LAD | 单个「AGV 站点 + 机器人方案」任务的 6 步时序 |
| 01_AutoRun | 01_10_CALL_Robot_AGV_autoRun_DB | DB1101 | 实例 | FB1101 实例（含 68 个 FB1110 实例，仅用 001~005） |
| 02_Robot | 02_00_ROBOT | FC1200 | FC/LAD | 机器人总入口：Modbus 调用、状态映射、倍率、安全信号 |
| 02_Robot | 02_10_FxRobot_MbusTcp_V2_2 | FB1210 | FB/LAD+SCL | 非夕 Modbus TCP 8 通道轮询 + 字交换 + Float 接口 |
| 02_Robot | 02_11_PLC_RoT_Mbus交互_DB | DB2211 | Standard | `FX_MBUS_TCP : "FX_MBUS_TCP_v2"` |
| 02_Robot | 02_20_Robot_Control_v2_1 | FB1220 | FB/LAD | 机器人握手状态机（模板 v2.1） |
| 02_Robot | 02_00_Robot_Public_DB / DB2220 / DB2210 | — | — | 机器人公共数据/实例 |
| 04_AMR | 04_00_ARM / 04_02_ARM_HMI / 04_03_navigationFB / 04_10_ARM_MbusTcp_V1 等 | 1400/1408/1420/1410 | — | AGV 控制（见 04_AMR 专题文档） |
| 06_UPC_FxPLC | 06_00_UPC_PLC | FC1600 | FC/LAD | UPC 交互总控（模式/指令滤波/调用 06_20/调用 MB_SERVER） |
| 06_UPC_FxPLC | 06_10_PLC_MbusServ | FB1610 | FB/LAD+SCL | MB_SERVER（保持寄存器 DB2611，132 words，任意客户端 IP） |
| 06_UPC_FxPLC | 06_11_PLC_UPC_交互_DB | DB2611 | Standard | UPC 交互区（to_FxPLC 40001~40100、to_UPC 40101~40132） |
| 06_UPC_FxPLC | 06_20_CMD_UPC_PLC_ROT | FC1620 | FC/LAD+SCL | UPC 指令解析（P1..P5）/索引计算/指令反馈/结束清指令 |
| 06_UPC_FxPLC | 06_00_UPC_PLC_Public_DB | DB2600 | Optimized | 指令滤波/CMD_Px/readyToWork/自动任务_ActNum[0..5] |
| 09_AI_TEST | 09_00_CALL_AI_TEST / 09_10_AI_TEST / DB1901 / DB1902 | 1900/1901 | — | AI 测试块（见记忆：qRun 自锁等） |

## 3. Main（OB1）调用顺序

| 网络 | 内容 |
|---|---|
| N1 | CALL `02_alarm` |
| N2 | CALL `09_out` |
| N3 | CALL `02_00_ROBOT`（机器人 Modbus + 状态） |
| N4 | CALL `01_auto`（自动流程） |
| N5 | CALL `04_00_ARM`（AGV 控制） |
| N6 | CALL `06_00_UPC_PLC`（UPC 交互） |
| N7 | CALL FB116（DB116）：`111_SMC_Remot.DO[0..7]` → `EXW1-RDM _1 DQB`(%QB110)；`EXW1-RDM _1 DIB`(%IB110) → `111_SMC_Remot.DI[0..7]` |
| N8 | REMOT TEST：`DO[6] := Clock_1Hz OR DI[6]`；`DO[7] := NOT Clock_1Hz OR DI[7]`（测试，正式应删） |
| N9 | REMOT TO ROT TEST：`DI[6]`→`DO[0/2/4]`；`DI[7]`→`DO[1/3/5]`（测试，正式应删） |
| N11 | CALL `09_00_CALL_AI_TEST` |

> 注意：N7 先写 DO，N8/N9 之后又覆盖 DO[0..7]；正式运行必须删除 N8/N9。

## 4. 数据区与 I/O

### 4.1 101_INPUT（Standard）

`i0.0_急停_BTN`、`i0.1_循环启动_BTN`、`i0.2_循环停止_BTN`、`i0.3_复位_BTN`、i0.4~i1.5 预留。
（注：`public` DB 里另有标签 `急停按钮`、`启动按钮`、`停止按钮`、`复位按钮` 等，需与 I/O 点核对，见风险。）

### 4.2 108_Fx_HMI_DB（Optimized）

按钮：`联机模式_HMI_btn`、`离线模式_HMI_btn`、`循环启动HMI_btn`、`循环停止HMI_btn`、`停止程序HMI`、`暂停_HMI_btn`、`清除错误HMI`、`软急停_HMI_btn`、`RESET_HMI_btn`、`关门确认_HMI_btn`、`人工拖拽ON_HMI_btn`、`浮动使能_HMI_btn`、`一键回原_HMI_btn`、`安全确认HMI`、`清除报警信息HMI`、`SIM_ON`。
参数：`机器人倍率_HMI : DInt`、`机器人倍率_jog+/jog-`、`autoWork_PLAN_ID`、`人工拖拽_PLAN_ID`、`一键启动_PLAN_ID`、`OffLine_CMDtoPLC : UInt`、`Charge_ReST_HMI_i`、`置信度判断阈值_HMI_i`、`ARM_*_HMI`、`AMR_offline_地图编号`、`HMI_变量`。

### 4.3 01_00_AutoRun_Public_DB（DB1100，Optimized）

`Plus[0..255]`、`Timer[0..63]`、`WorkMode`、`PRE1/ACT/PRE2_agvSation_Auto`、`PRE1/ACT/PRE2_rotPlan_Auto`、`自动部署_ON`、`autoCycle_ST_on`、`部署计算{Now_ActNum, ActNum_1, NextNum_1, ActNum_2, NextNum_2, Now_Step, ACT_agvSation_部署1_i, ACT_rotPlan_部署1_i, ACT_agvSation_部署2_i, ACT_rotPlan_部署2_i}`。

### 4.4 cmdSku（DB200，Optimized）

映射数组（下标即索引）：`PRE1_agvSation[0..512]`、`PRE1_rotPlan[0..64]`、`ACT_agvSation[0..512]`、`ACT_rotPlan[0..64]`、`PRE2_agvSation[0..512]`、`PRE2_rotPlan[0..64]`、`agvStation_部署[0..512]`、`ACT_rotPlan_部署[0..64]`、`部署坐标[0..512]`；索引 `ACT_agvSt_IDX`、`ACT_rotPl_IDX`、`ACT_agvSt_IDX1/2_部署`、`ACT_rotPl_IDX1/2_部署`。

### 4.5 public（DB38，Optimized）

`Timer[0..7]`、`Plus[0..31]`、`ini{iniPro, iniDone, step, up, time}`、`auto{…agv/agv_robot 结构}`、`alarm[0..7] : Word`、`hmi{主页.机器人状态, AMR.basicInfo/operation/batteryInfo, …}`、`Now_ActNum`、`Now_Step`、`autoTest{ini, start, stop, autoPro, step, up[0..7], homePos}`、`End_Check`、`1_Cycle`、`PLC_Ver`。

### 4.6 06_11_PLC_UPC_交互_DB（DB2611，Standard）

- `to_FxPLC`：`上位机指令`、`复位报警信息`、`地图编号`、`重定位`、`循环启动`、`循环停止`、`立即停止`、`暂停`、`继续`、`AD_40011..AD_40100`。
- `to_UPC`：`Er_Code_40101`、`Op_Mode_40102`、`AD_40103`、`机器人状态_40104`、`指令反馈_40105`、`AMR.batteryInfo.elecQuantity`、`AGV当前站点号`、`电池循环次数40108/40109`、`电池充电状态40110`、`地图编号反馈40111`、`agv定位状态40112`、`AD_40113..AD_40132`。

## 5. 自动流程：01_auto（FC1100）+ 01_01（FB1101）+ 01_10（FB1110）

### 5.1 01_auto 网络

| 网络 | 逻辑 |
|---|---|
| N1 ini | 复位源 OR：`public.autoTest.ini`、`复位按钮`、`RESET_HMI_btn`、`NOT RotToPlc.BitToPlc[0]`、`NOT 急停按钮`、`(OP_Mode=2 AND 复位报警信息=1)`、`(OP_Mode=2 AND UPC_立即停止_on)`、`(机器人状态_40104=2 AND 1x00003 AND TON 5s)` → TON 200ms → 上升沿 `Plus[2]` → 复位 `navi.startNavi`、`Online_Start`、`autoPro`、`BitToRot[7]`、`agv_重新充电ON`、`自动重定位.Step_1`，置位 `navi.reset`（1s 后自动复位）；同时 `step/Now_ActNum/Now_Step/部署计算.Now_Step := 0`。`autoTest.ini=TRUE` 时直接执行上述复位。 |
| N2 start | 启动源：`autoTest.start`、`启动按钮`、(`autoCycle_ST_on AND Clock_1Hz` 在非运行 10s 后)、(`OP_Mode=2 AND 指令反馈≠0 AND PTMP_指令滤波_end≠0` TON 150ms) → 上升沿 `Plus[0]`，且 `navi.error=0` 且 `autoPro=0` → S `autoPro`，R `BitToRot[7]`。停止源：`autoTest.stop`、`停止按钮`、`停止程序HMI`、(`联机模式_HMI_btn AND 立即停止=1`) → R `startNavi/Online_Start/BitToRot[7]/autoPro/循环启动HMI_btn/agv_重新充电ON`；清 `step/Now_ActNum/Now_Step`，`navi.targetStation:=0`，`navi.cancelNavi` 线圈。`autoPro` 上升沿 → `step:=5`。 |
| N3 持续运行人工结束 | `停止按钮`/`停止程序HMI`/`联机模式_HMI_btn` 上升沿 → R `autoCycle_ST_on` |
| N4 控制权/定位正确 | `autoPro AND step=5` → S `occupyCtrolBtn`；TON 0.5s → `step:=10` |
| N5 Start Auto Work Group | `autoPro AND step=10` 上升沿（Plus[16]）：`自动部署_ON=FALSE` → `public.Now_ActNum:=1`；`TRUE` → `部署计算.Now_ActNum:=1` |
| N6 任务组初始化 | 非运行（autoPro=FALSE）：清 `部署计算.Now_Step/Now_ActNum:=0`；`NextNum_1:=2, ActNum_2:=2, ACT_rotPl_IDX2_部署:=2`；`NextNum_2:=3`；`ActNum_1:=1, ACT_rotPl_IDX1_部署:=1`；`Plus[4]` 且 NOT `autoCycle_ST_on` → 清 `OffLine_CMDtoPLC` |
| N7 | CALL FB1101（DB1101） |
| N8 home pos | 关节 `JointToPlc[0..6]` 在范围内（[0] −5~0、[1] −8~0、[2] 12~15、[3] 120~130、[4] −5~0、[5] 39~44、[6] 10~15）→ `public.autoTest.homePos` 与 `BitToRot[9]` |

### 5.2 01_01（FB1101）任务组

5 个 FB1110 实例（001~005）按 `自动部署_ON` 二选一：

| 实例 | 模式 | ActNum | NextNum | AGV 站点输入 | 机器人方案输入 |
|---|---|---|---|---|---|
| 001 AUTO PRE | `自动部署_ON=FALSE` | 1 | 2 | `PRE1_agvSation_Auto` | `PRE1_rotPlan_Auto` |
| 002 AUTO ACT | FALSE | 2 | `public.End_Check` | `ACT_agvSation_Auto` | `ACT_rotPlan_Auto` |
| 003 AUTO PRE2 | FALSE | 3 | `public.End_Check` | `PRE2_agvSation_Auto` | `PRE2_rotPlan_Auto` |
| 004 自动部署 ACT1 | TRUE | `部署计算.ActNum_1` | `NextNum_1` | `部署计算.ACT_agvSation_部署1_i` | `ACT_rotPlan_部署1_i` |
| 005 自动部署 ACT2 | TRUE | `部署计算.ActNum_2` | `NextNum_2` | `ACT_agvSation_部署2_i` | `ACT_rotPlan_部署2_i` |

- N1：`public.1_Cycle` 为 TRUE → `End_Check:=999`（循环结束标志），并将 `1_Cycle:=TRUE`；FALSE → `End_Check:=1`。
- N7：自动部署下 `ActNum_1 = Now_ActNum` 上升沿 → `BitToRot[2] := 部署坐标[ACT_agvSt_IDX1_部署] × 100`（机器人目标坐标）。
- N8：自动任务动作索引计算：`Now_ActNum<=8` 且 `NextNum_1=Now_ActNum` → `ActNum_1/NextNum_1 += 2`；`NextNum_2=Now_ActNum` → `ActNum_2/NextNum_2 += 2`；`Now_ActNum>9` → `ActNum_2:=10, NextNum_2:=End_Check`。
- N9：`自动部署_ON OR NOT autoPro` 时按 `CMD_PLCtoROT` 2601~2604 把 `部署计算.Now_ActNum` 写到 `自动任务_ActNum[0..3]` 对应槽位（2601→[0]、2602→[1]、2603→[2]、2604→[3]），CMD=0 时清零。
- N10 END：`Now_ActNum=999` OR `部署计算.Now_ActNum=999` OR (`机器人状态_40104=2 AND 1x00003` TON 9s) → 上升沿 `Plus[3]` → `autoTest.stop`；TOF 0.5s 期间若 `机器人状态_40104=2` → 置 6；非运行且状态=2 且两个 Now_ActNum=0 → TON 5s → 置 6。
- N11：`SIM_ON` → `Tag_193:=255`，否则 0。

### 5.3 01_10（FB1110）单任务 6 步（autoStep = ActNum×10+1 … +6）

| 步 | 动作 | 转移 |
|---|---|---|
| autoStep[0] | 把 `agvSation` 写入 `navi.targetStation`（当 AGV 站点与当前不同或 `agv_重新充电ON`），0.5s 后 S `navi.startNavi`；`robotPlan>0` 且 `Online_Start=0` 1s → S `Online_Start` + S `循环启动HMI_btn`；R `occupyCtrolBtn`；`robotPlan>0` → `autoWork_PLAN_ID:=robotPlan` | AGV 在移动/到达条件（含 `robotPlan>0` 时需 `Online_Start`；`Tag_158` 旁路）→ autoStep[1]；`agvSation<=0` 或（无重充电且站点=当前且 `naviMoving=0`）0.5s 且（robotPlan≤0 或 Online_Start）→ autoStep[2]；`robotPlan>0` 且无 Online_Start 1s → 重新 S Online_Start |
| autoStep[1] | R `navi.startNavi`；等待 `ActagvStation=agvSation` 0.5s 后 `naviDone` 或 `3x00009=4` → autoStep[2]；`Tag_192` → autoStep[2] | — |
| autoStep[2] | 等待 `naviDone` 变 FALSE → autoStep[3] | — |
| autoStep[3] | `naviMoving=0` 300ms 后：`robotPlan>0` → S `BitToRot[7]`；`BitToPlc[3]`（程序运行）或 `Tag_179` 且 `BitToRot[7]` → autoStep[4]；`robotPlan<=0` 0.5s → autoStep[5] | — |
| autoStep[4] | R `Online_Start`、R `循环启动HMI_btn`；`Auto_ROT_Prog_Done` 或 `Tag_180` 0.5s → autoStep[5]；`Auto_ROT_Prog_Done` → R `BitToRot[7]` | — |
| autoStep[5] | `Now_ActNum := NextNum_Set`，`nowStep:=0` | 下一任务或结束（999） |

- 启动：`autoEnable AND Now_ActNum=ActNum_Set` 上升沿 → `nowStep:=autoStep[0]`，R `BitToRot[7]`。
- 特殊信号：`Tag_158/179/180/192/193` 为工程标签（旁路/仿真），含义需在变量表确认（见风险）。

## 6. ROBOT 控制（按博西项目 V1_2 模板为准）

> 本工程 `02_Robot` 文件夹与博西项目 V1_2 的机器人控制模板同架构（FC1200 + FB1210 + FB1220 + DB2211），但版本较旧：本工程为 `02_20_Robot_Control_v2_1`，博西为 `v3_2`。**控制逻辑描述以博西模板文档 §7 为准**（`projects\博西项目V1_2\process\博西项目V1_2_PLC程序提纯_v1.md`），下面只列本工程实际接线与差异。

### 6.1 模板要点（与博西一致）

- **FB1210（02_10_FxRobot_MbusTcp_V2_2）**：IP `192.168.2.100`、connectId=1；单 `MB_CLIENT` 实例顺序轮询 8 通道；每通道占 `req.byteN` 的位：`x0`=REQ、`x2`=DONE、`x3`=BUSY、`x4`=ERROR，`DONE OR ERROR` 推进到下一字节；`statusN` 存 STATUS；`error_o := OR(req.byte1..8)`（有请求进行即 TRUE，非故障）。
- **寄存器表（AGV 版与博西完全一致，已核对常量）**：

| 通道 | 方向 | MODE | ADDR | LEN | 指针 |
|---|---|---|---|---|---|
| byte1 BitToPlc | 读 | 0 | 1 | 255 | `RotToPlc.BitToPlc`（0急停、1远程运行、2程序请求、3程序运行、4错误、5电机打开、6已暂停、7可停止、8门/模组权限、9门状态、10动作完成、13需人工清、14夹爪…） |
| byte2 DintToPlc | 读 | 0 | 40177 | 120 | `Transfer_中间变量.unTr_DintToPlc`（[0]方案ID状态、[2]姿态、[3]模组位置） |
| byte3 FloatToPlc | 读 | 0 | 40305 | 120 | `unTr_FloatToPlc` |
| byte4 JointToPlc | 读 | 0 | 40001 | 42 | `unTr_JointToPlc` |
| byte5 TcpToPlc | 读 | 0 | 40085 | 38 | `unTr_TcpToPlc` |
| byte6 BitToRot | 写 | 1 | 1 | 255 | `PlcToRot.BitToRot`（0启动、1停止、2允许运动、3确认程序、4清错、5开电机、6暂停、7任务链激活、8预停止、9Home、13Home位、14夹爪、15拖拽） |
| byte7 DintToRot | 写 | 1 | 40017 | 120 | `Tr_DintToRot`（[2]位置编号/指令） |
| byte8 FloatToRot | 写 | 1 | 40145 | 120 | `Tr_FloatToBot` |

- **字序与浮点（SCL）**：
  - N1：`connectIp.RemoteAddress.ADDR[1..4] := targetAddr1..4`；`connectIp.ID := connectId`。
  - N12（读）：`DintToPlc[i] := ROL(unTr_DintToPlc[i],16)`（i=0..63）；`FloatToPlc[i] := ROL(unTr_FloatToPlc[i],16)`；`JointToPlc[i] := ROL(unTr_JointToPlc[i],16)`（i=0..20）；`TcpToPlc[i] := ROL(unTr_TcpToPlc[i],16)`（i=0..18）。
  - N13（写）：`Tr_DintToRot[i] := ROL(DintToRot[i],16)`；`Tr_FloatToBot[i] := ROL(FloatToBot[i],16)`（i=0..63）。
  - N15：`Float_读写.RotToPlc/JointToPlc/TcpToPlc[i] := DWORD_TO_REAL(...)`；`PlcToRot.FloatToBot[i] := REAL_TO_DWORD(Float_读写.PlcToRot[i])`（i=0..63）。
- **FB1220 握手（模板逻辑）**：
  - Step1：PLC 置「允许运动」「打开电机」（v2 更新为脉冲发使能）；
  - Step2：机器人置「程序请求」；
  - Step3：PLC 发「确认程序」脉冲 200ms；
  - Step4：机器人清「程序请求」；
  - Step5：PLC 发「启动程序」脉冲 200ms；
  - 循环启动时重复发启动脉冲；停止/暂停/继续/清除错误/人工拖拽（Step4 拖拽+安全区判断）/预停止/Home/方案 ID/程序倍率/`ROT_Prog_Done`；`o_errorCode`（0=急停被按下）。

### 6.2 本工程 FC1200（02_00_ROBOT）差异

| 网络 | 内容 |
|---|---|
| N1 | `OP_Mode := WorkMode`（被 `NOT AlwaysTRUE` 屏蔽；模式实际由 06_00 决定） |
| N2 | 上电倍率 50 初始化（被 `NOT AlwaysTRUE` 屏蔽） |
| N3 | 10ms 脉冲计数（`脉冲计数_10ms[0/1]`，>1000 置 1001） |
| N5 | CALL FB1210（DB2210）：IP 192.168.2.100，connectId=1；`connected_o → ROT_connected_o` |
| N6 | CALL FB1220（`02_20_Robot_Control_v2_1`，DB2220）：输入 `EMG_Btn:=急停按钮`；`STOP_Btn := 停止按钮 OR NOT 急停按钮 OR NOT BitToPlc[0]`；`Online_Stop/Pause/Continue` 来自 `to_FxPLC.立即停止/暂停/继续`（仅 `联机模式_HMI_btn` 时）；`Start_Btn := 101_INPUT.i0.1_循环启动_BTN`；`Pause_Btn := ROT_ERR_Pause`；`人工拖拽_Btn := 人工拖拽ON_HMI_btn`；`一键启动_Btn := 一键回原_HMI_btn`；`工作方案ID_REQ := autoWork_PLAN_ID`；`安全信号_机器人启动` 来自 DB2220。输出写 `PlcToRot.BitToRot[...]`、`DintToRot[0]`（方案ID）、`DintToRot[1]`（倍率）、`ROT_Prog_Done` 等 |
| N7 | `安全信号_机器人启动 := AlwaysTRUE OR NOT 1x00003`（恒 TRUE，等同强制使能） |
| N8 | HMI `机器人倍率_jog+/jog-` 上升沿：`机器人倍率_HMI ±5` 并写入 `Ptmp_机器人倍率缓存`（倍率由 HMI 给，掉电不保持） |
| N10 | 程序运行时机器人状态映射（写 `to_UPC.机器人状态_40104`）：错误位=1 或 `public.alarm[0]≠0` → 3；远程运行掉线 2s 后：已暂停 → 4；`清除错误HMI`/`autoTest.ini`/`UPC_立即停止_on`/非运行且指令滤波与反馈均为 0 → `OP_Mode=2` → 5，`OP_Mode=1` → 55；`autoPro OR 程序运行` → 2；状态 6 且指令滤波=0 上升沿 → 5 |
| N11 | 程序非运行时：错误位 → 3；已暂停 → 4；远程运行=0 持续 2s → 0 |

### 6.3 与博西模板的差异/待确认

1. 本工程使用 `02_20_Robot_Control_v2_1`（博西为 v3_2）；按用户要求逻辑以博西模板为准，**未逐网络比对 v2.1 与 v3.2 的差异**（不确定）。
2. 本工程 `安全信号_机器人启动` 被 N7 恒置 TRUE；博西模板 N6 也是 `AlwaysTRUE` 强制（见博西文档风险）。
3. 本工程 `BitToRot[7]` 在 01_10/01_auto 中作为「任务激活/允许机器人启动」位使用（博西模板中为其他含义），移植时需按本工程语义。
4. `BitToRot[9]` 本工程用于 Home 位置反馈（01_auto N8），与模板中 Home 位一致；`BitToPlc[10]` 用于机器人动作完成清指令（06_20 N14）。

## 7. AGV 控制（04_AMR，摘要）

完整逻辑见 `04_AMR_AGV小车控制程序参考_v1.md`。要点：
- FC1400 主调度：调用 FB1410 Modbus 客户端（8 请求轮询：读 1x00001~80、3x00001~100、写 0x00001~75、写 4x00001/4x00031、读 3x00135-136、写 4x00029）、FB1420 导航状态机、FC1408 HMI、地图解析/切换/重定位、充电阈值。
- FB1420 step：0 空闲 → 10 确认定位（1s 且 `3x00008=1`）→ 20 导航（1s 目标脉冲窗口；`3x00009=4` → 30；5/7 → 100 失败）→ 30 完成 0.5s → 0；100 需 reset。
- 本工程补充：`06_20` 中强制充电指令会置 `04_00_ARM_Public_DB.agv_导航到充电位`；`06_00` 中 UPC 重定位指令置 `AMR_重定位ON_UPC` + `置信度CheckFlag` + `occupyCtrolBtn`；`01_10` 用 `navi.targetStation/startNavi/naviDone/naviMoving` 驱动 AGV 任务。
- `agv_重新充电ON` 在 01_10 step0 强制走充电位导航。

## 8. UPC 交互（06_00 / 06_10 / 06_20）

### 8.1 通信通道

- `06_10_PLC_MbusServ`（FB1610）：`MB_SERVER`，`MB_HOLD_REG := P#DB2611.DBX0.0 WORD 132`（保持寄存器区 = DB2611 前 264 字节），`connectIp` 全 0（任意客户端 IP）；实例 DB2610。**注意 FC1600 的 N3 与 N9 各调用一次同一实例（重复调用，见风险）**。
- 模式：FirstScan → `OP_Mode:=2`、`Op_Mode_40102:=2`、S `联机模式_HMI_btn`；非 FirstScan 时按 `联机模式_HMI_btn`：TRUE→2，FALSE→1（`OP_Mode` 与 `Op_Mode_40102` 同步）。
- 指令源：`OP_Mode≠2`（离线）→ `OffLine_CMDtoPLC`；`OP_Mode=2`（联机）→ `to_FxPLC.上位机指令`（同时回写 `OffLine_CMDtoPLC`）。

### 8.2 指令滤波与转发

- 10Hz 采样 6 点循环缓冲 `PTMP_指令滤波_ing[1..5]`；5 个值全相等 → `PTMP_指令滤波_end := CMDtoPLC_接口`（去抖 0.5s）。
- 调用 `06_20_CMD_UPC_PLC_ROT`：输入 `PTMP_指令滤波_end`、`机器人状态_40104`；输出 `to_UPC.指令反馈_40105`。
- N10：`to_UPC.AD_40103 := PlcToRot.DintToRot[0]`（方案 ID 反馈）。
- N11：`立即停止=1` 上升沿 → S `UPC_立即停止_on`；状态=5 持续 2s → R。
- N12：`to_UPC.AGV当前站点号 := navi.crtStation`。
- N13：`to_UPC.电池循环次数40108/40109` ← 绝对地址（`?Address`，即 DB2611 区）——见风险。
- N14：`batteryInfo.chargingSts` → `40110`。
- N15：`重定位=1` 上升沿 → S `occupyCtrolBtn` + S `AMR_重定位ON_UPC` + S `置信度CheckFlag`；0.5s 后 R `occupyCtrolBtn` + R `AMR_重定位ON_UPC`。
- N16：`agv定位状态40112 := 3x00008`（重定位中强制 2）。

### 8.3 指令格式（06_20）

`CMD` 为 5 位十进制：`P1 P2 P3 P4 P5`（UInt，如 2601 = P1=0,P2=2,P3=6,P4=0,P5=1）。

- N3 解析：`CMD_P1P2 := CMD / 1000`；`CMD_P1 := CMD_P1P2 / 10`；`CMD_P2 := CMD_P1P2 − P1×10`；`TEMP2 := CMD − P1P2×1000`；`TEMP3 := TEMP2 / 10`（P3P4）；`CMD_P3 := TEMP3 / 10`（若 ≥10）；`CMD_P4 := TEMP3 − P3×10`；`CMD_P5 := TEMP2 − TEMP3×10`。
- SCL N4 指令分类与索引：

| 指令 | 条件（P1..P5） | AGV 站点索引 | 机器人方案索引 | 备注 |
|---|---|---|---|---|
| 摇床上下料 | P1~P5 均 >0 | `(P1−1)*24 + (P2−1)*4 + P3` | `(P3−1)*4 + (P4−1)*2 + P5` | `自动部署_ON:=0` |
| 移动 AGV 至接驳位 | P1>0,P2=0,P3=0,P4>0,P5=0 | `216 + (P1−1)*5 + P4 − 4` | 0 | AGV 站点 217~261（预留 9 车×5 点） |
| 机器人接驳 | P1>0,P2=0,P3=0,P4=0,P5>0 | 0 | `16 + P5` | 机器人方案 17~18 |
| 强制机器人充电 | P1>0,P2=0,P3=0,P4>0,P5=9 | `300 + (P1−1)*3 + P4 − 6` | 0 | AGV 站点 300~315；置 `agv_导航到充电位:=1`（ELSE 清 0） |
| 自定义指令 | P1=0,P2=9,P3=8,1≤P5≤9 | 0 | `20 + P5` | 机器人方案 21~29 |
| 0 号指令 | CMD=0 | 0 | 0 | `自动部署_ON:=0`、`NextNum_1:=0` |
| 自动任务组（自动部署） | P1=0,P2=2,P3=6,P5>0（2601~2604） | `ACT_agvSt_IDX1_部署 := (P5−1)*10 + ActNum_1`；`ACT_agvSt_IDX2_部署 := (P5−1)*10 + ActNum_2` | 同站点索引 | `自动部署_ON:=1` |

- 索引映射到 `cmdSku`：`PRE1_agvSation/ACT_agvSation/PRE2_agvSation`、`PRE1/ACT/PRE2_rotPlan`、`agvStation_部署`、`ACT_rotPlan_部署`、`部署坐标`。

### 8.4 指令反馈与完成清空

- N2：`CMD≠0` → `CMD_PLCtoROT:=CMD`，`指令反馈:=当前指令反馈_toPLC`。
- N6：`CMD=0` → `CMD_P1..P5 := 0`。
- N8：`CMD_Checked` 复位条件被 `NOT AlwaysTRUE` 屏蔽（不执行）；**N9 恒置 `CMD_Checked := TRUE`**（本工程强制为 1）。
- N12：`readyToWork` 置位：`(机器人状态=5 OR OP_Mode=1) AND 当前指令反馈=0 AND CMD_Checked AND NOT 清除错误HMI AND NOT autoTest.ini`；复位：`当前指令反馈≠0 OR 机器人状态=2` 持续 200ms。
- N13（非自动部署）：`CMD≠0 AND (readyToWork OR Tag_191) AND NOT 清除错误HMI AND NOT autoTest.ini` → `DintToRot[2] := CMD`（机器人指令）与 `当前指令反馈_toPLC := CMD`。
- N14：`BitToPlc[10]=1`（机器人动作完成）持续 1s → 上升沿；或 `清除错误HMI`/`autoTest.ini` 上升沿；或 `(机器人状态=6 OR AlwaysTRUE) AND CMD=0` 持续 300ms；或 FirstScan → 清 `当前指令反馈_toPLC`、`DintToRot[2]`、`CMD_PLCtoROT`。
- N10：自动部署模式下 `BitToRot[2] := 部署坐标[ACT_agvSt_IDX1_部署] × 100`（01_01 N7）。

## 9. 报警（02_alarm）与按钮灯（09_out）

- `02_alarm` 网络分组（标题）：N1 报警人工复位（持续报警不可复位）；N2 HMI 报警提示；N3~N9 系统报警 `ALARM_10000`（AGV 急停）、`10001`（机器人 MTB 急停）、`10002`（AGV 致命错误）、`10003`（机器人严重错误）、`10004/10005`（TEST）；N11~N17 AGV 报警 `ALARM_20000`（AGV 报错）、`20001`（WARNING）、`20002`（被阻挡，不报）、`20003`（<15% 电量）、`20004`（充电异常）、`20005`（置信度，切图 10s 后检测）；N19~N24 机器人系统 `ALARM_30001`（非外部自动）、`30002`（未使能）、`30003`（程序号反馈错）、`30004`（无程序请求，被屏蔽）、`30005`（通讯中断）；N25~N31 机器人动作 `ALARM_31010~31014`（子/母托盘状态、推出/拉回异常）；N26 `error Code To UPC`（机器人动作报警触发暂停，确认清除后解除）。
- `public.alarm[0..7] : Word` 为报警字；`02_00_ROBOT` 用 `alarm[0]≠0` 判断系统级报警。
- `09_out`：
  - 绿色启动灯：`程序运行_BIT3 AND AlwaysFALSE` OR `autoPro` → `启动按钮灯`；
  - 红色停止灯：`NOT 程序运行 AND AlwaysFALSE` OR `NOT 急停按钮` OR (`NOT ROT_connected_o AND Clock_2Hz`) → `停止按钮灯`；
  - 黄色复位灯：`public.hmi.主页.机器人状态 AND Clock_2Hz` → `复位按钮灯`。

## 10. SMC 远程 IO 与 AI TEST

- SMC 远程 IO：OB1 N7 调用 FB116（DB116）实现 `111_SMC_Remot.DI/DO[0..7]` ↔ `%IB110/%QB110`；OB1 N8/N9 为测试逻辑（正式应删）；第二模块 `%IB111/%QB111` 仅建标签未使用。硬件组态与配对见 `SMC_EXW1_远程IO_PLC程序参考_v1.md` 与 `standards\SMC_EXW1_无线远程IO_使用与组态_v1.md`。
- AI TEST：`09_00_CALL_AI_TEST`（FC1900）每周期调用 `09_10_AI_TEST`（FB1901，DB1901），输入来自 DB1902 的 `iEnable/iReset/iForce`，输出 `qRun/qLamp`（逻辑见项目记忆：qRun 自锁、复位优先）。

## 11. 风险与待确认清单

1. **EXW1-BPN 设备未出现在 Openness 设备树**：截图网络视图有 GSD 设备 `EXW1-BPN`（接 PN/IE_2），但导出设备树仅 S7-1200 + HMI_1；可能为 GSD 设备未保存或 Openness 未枚举。需在 TIA 中保存并核对 I/Q 起始地址是否为 110（对应 `%IB110/%QB110`）。
2. **OB1 N8/N9 测试网络覆盖 DO[0..7]**：正式运行前必须删除，否则 SMC 远程输出不受控。
3. **FC1600 重复调用 FB1610**：N3 与 N9 在同一周期两次调用 `06_10_PLC_MbusServ`（同一实例 DB2610），可能导致 MB_SERVER 实例状态异常；应只保留一处调用。
4. **06_20 N9 `CMD_Checked` 恒 TRUE**：原模板的指令校验被强制旁路（本工程注释「此项目强制为1」）；N8 复位支路被 `NOT AlwaysTRUE` 屏蔽。
5. **06_20 N14 条件含 `OR AlwaysTRUE`**（第 49 行）：`(机器人状态=6 OR AlwaysTRUE) AND CMD=0` 恒等价于 `CMD=0`，300ms 清指令条件被放宽；同时 `NOT AlwaysTRUE` 支路（43→55.in1）恒 FALSE。
6. **06_20 SCL N4 重复赋值**：`ACT_agvSt_IDX1_部署` 先按 `(P5−1)*24 + (ActNum_1+1)/2` 赋值，下一行又被 `(P5−1)*10 + ActNum_1` 覆盖；`ACT_agvSt_IDX2_部署` 同样——前者为遗留死代码。
7. **06_20 SCL 注释与条件不一致**：注释「P1=0,P2=1,P3=6」，实际条件 `P2=2`（2601~2604 解码为 P2=2），以代码为准。
8. **01_10 旁路标签**：`Tag_158/179/180/192/193`、`06_20 Tag_191` 为工程标签（疑为 SMC 远程 IO 或仿真强制位），含义未在导出中说明，需在变量表核对。
9. **02_00_ROBOT N7 安全信号恒 TRUE**：`安全信号_机器人启动 := AlwaysTRUE OR NOT 1x00003`，等同强制允许机器人启动；N1/N2（OP_Mode 跟随 WorkMode、倍率上电 50）被 `NOT AlwaysTRUE` 屏蔽。
10. **机器人控制版本差异**：本工程 FB1220 为 v2.1，博西模板为 v3.2；按用户要求以博西模板逻辑为准，但未逐网络比对两版本差异。
11. **机器人倍率掉电不保持**：初始化被屏蔽，倍率仅由 HMI jog± 修改；`Ptmp_机器人倍率缓存` 与 HMI 值同步需确认。
12. **状态码语义**：`to_UPC.机器人状态_40104` 取值 0/2/3/4/5/6/55（55 仅在 `OP_Mode=1` 时），与 UPC 协议需逐项核对。
13. **DB2611 绝对地址耦合**：`MB_SERVER` 以 `P#DB2611.DBX0.0 WORD 132` 暴露保持寄存器；`06_00 N13` 用绝对地址读 `电池循环次数`；`04_10 N12` 读 `DB2611.DBD214` 为 `电池次数`。DB2611 成员顺序/长度改动会破坏 UPC 寄存器映射。
14. **01_01 声明 68 个 FB1110 实例，仅用 001~005**：占用 DB1101 空间，建议清理或说明预留。
15. **01_auto N1 复位源含 `NOT BitToPlc[0]` 与 `NOT 急停按钮`**：机器人急停/按钮状态会触发全流程复位并置 `navi.reset`；需确认是否符合预期（可能造成运行中被复位）。
16. **01_10 step0 逻辑复杂**：`Tag_158` 可跳过等待直接进入下一步；`agv_重新充电ON` 强制走充电位；需在真机/仿真验证各分支。
17. **安全**：本工程急停/安全信号均为普通 PLC 逻辑（无安全 PLC/F-CPU），`急停按钮`、`BitToPlc[0]`、`安全信号_机器人启动` 不得替代硬线安全回路；安全相关逻辑必须人工评审。
18. **04_AMR 与 SMC 专题风险**：见对应文档（如 `04_AMR` 的 11 条风险、`SMC` 的未组态风险）。
