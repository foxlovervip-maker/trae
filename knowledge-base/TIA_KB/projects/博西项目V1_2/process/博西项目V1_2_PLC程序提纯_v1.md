# 博西项目 V1_2 PLC 程序提纯 v1

- 来源：VM-TIA19 工程 `D:\TIA Projects\博西项目\博西项目V1_2\博西项目V1_2.ap19`（TIA Portal V19，离线只读导出，未修改工程）
- 导出日期：2026-12-26
- 原始导出与转写：`projects\博西项目V1_2\source\`
  - 32 个块 XML（<200KB；`03_00_1_SINA_POS` 485KB、`02_20_Robot_Control_v3_2` 203KB 未归档原件，逻辑见转写）
  - `全部块LAD逻辑转写.txt`、`全部块SCL与DB结构.txt`、`DB结构汇总.txt`
  - `device_tree.txt`、`block_tree.txt`、`tags.txt`
- 说明：标注「整理者观察」为分析结论，需人工评审/实测。

---

## 1. 工程概况

| 项 | 内容 |
|---|---|
| 工艺 | 厨房/洗衣场景机器人工作站：非夕（FX）机械臂 + V90 PN 平移伸出模组（直线模组）+ 开合门/卷帘门/洗碗机门 + HMI |
| PLC | `S7-1200 station_1` / `PLC_1` = `6ES7 214-1HG40-0XB0/V4.6`（CPU 1214C DC/DC/DC） |
| HMI | `HMI_1`（`6AV2 123-2GB03-0AX0`） |
| 驱动 | 程序 HWID 常量引用 `SINAMICS-V90-PN_1~驱动_1~西门子报文_111__PZD-12_12`（V90 PN，报文 111 PZD12/12）；注：Openness 设备树枚举只返回 S7-1200 与 HMI_1，截图设备树含 SINAMICS V90 PN，**V90 硬件项未在枚举结果中列出，待核对** |
| 机器人 | 非夕 FX，Modbus TCP 从站 IP `192.168.2.100`，connectId=1 |
| 变量表 | 仅默认变量表（无自定义符号），I/O 通过 DB101/DB102 与绝对地址映射 |

## 2. 块清单

| 块 | 编号 | 类型 | 作用 |
|---|---|---|---|
| Main | OB1 | OB/LAD | 初始化、I/O 映像、按序调用各功能 |
| 01_00_AutoRun | FC1100 | FC/LAD | 自动流程状态机（AUTO_STEPS 0→1→5→10→15→20→25→30）、暂停/恢复、WorkMode 切换 |
| 02_00_ROBOT | FC1200 | FC/LAD | 机器人控制总入口：模式传递、倍率、门状态/位置反馈、EMG、TCP 换算、方案切换 |
| 02_10_FxRobot_MbusTcp_V2_2 | FB1210 | FB/LAD | 非夕机器人 Modbus TCP 8 通道轮询（DB2210） |
| 02_20_Robot_Control_v3_2 | FB1220 | FB/LAD | 机器人握手状态机（上使能/程序请求/确认/启动/暂停/继续/停止/错误） |
| 03_00_V90_CALL | FC1300 | FC/LAD | V90 平移模组控制：模式切换（Auto/JOG/MDI）、目标位置编号、启停、调用 FB1302 |
| 03_00_1_SINA_POS | FB1301 | FB/SCL | 西门子 SINA_POS 标准块封装（V90 报文 111） |
| 03_00_2_V90_INF | FB1302 | FB/LAD | V90 接口封装：使能重试、模式切换、MM↔LU 换算、调用 SINA_POS（DB1310） |
| 05_00_EXD_Control | FC1500 | FC/LAD | 开合门/卷帘门/洗碗机门控制、门仿真、工作条件 |
| 05_01_Valve_Function_V1 | FB1501 | FB/LAD | 通用门/阀开关控制与报警延时（DB1531 开合门、DB1532 卷帘门） |
| 06_00_UPC_PLC | FC1600 | FC/LAD | 空（3 个空网络）；UPC 交互 DB 已建（DB1600/DB1601） |
| 103_ALARM | FC103 | FC/LAD | 报警位写入 DB103（当前未调用，见风险） |
| 104_安全信号 | FC104 | FC/LAD | 安全就绪合成（当前未调用，见风险） |
| 106_LAMP | FB106 | FB/LAD | 面板 LED 指示（DB106） |
| 108_Fx_HMI | FC108 | FC/LAD | HMI 按钮/状态映射与 HMI 操作逻辑 |
| 100/101/102/103/106/108/1600/1601/1100/1300/2200/2211/2500 | DB | 全局/实例 DB | 公共标志、I/O 映像、报警、HMI、各功能公共数据 |

## 3. Main（OB1）调用顺序

| 网络 | 内容 |
|---|---|
| N1 初始化 | FirstScan：S `ALL_安全_readyON`；S `102_OUTPUT.Q0.5_机器人EMG_REL`；若 `i0.6` 暂停按钮=0 → R `系统暂停ing` |
| N2 输入映像 | `PLC_ID0`（%ID0，I0.0~I3.7）→ `DB101.DBD0`（绝对地址） |
| N3 输出映像 | `DB102.DBW0`（绝对地址）→ `PLC_QW0`（%QW0，Q0.0~Q1.7） |
| N4~N8 | CALL `03_00_V90_CALL` → `01_00_AutoRun` → `02_00_ROBOT` → `108_Fx_HMI` → `05_00_EXD_Control` |
| N9 CALL ALARM | **使能前串 `NOT AlwaysTRUE` → 恒 FALSE，FC103 当前不会执行** |
| N10 CALL 安全信号 | **同样被 `NOT AlwaysTRUE` 屏蔽，FC104 当前不会执行** |
| N11 CALL LAMP | FB106（DB106），输出 `Q0.7_LED_GN`、`Q1.0_LED_BU` |

> ⚠ 顺序上 N4~N8 在 N2/N3 之后，I/O 映像为本周期开头采样；输出在周期末统一刷新（过程映像）。

## 4. I/O 与数据区

### 4.1 101_INPUT（Standard，DB101.DBD0 ← %ID0，32 位）

| 位 | 用途 |
|---|---|
| I0.0 | 开始按钮 BTN_ST（`01_00_AutoRun.BTN_ST`）；同时作为 FC104 急停安全条件之一（见 §8） |
| I0.2 | 开合门_Opened |
| I0.3 | 开合门_Closed |
| I0.4 | 卷帘门_Opened |
| I0.5 | 卷帘门_Closed（同时用于 FC104「其他安全」） |
| I0.6 | BTN_暂停_i（常闭/按下=0：下降沿置 `系统暂停ing`，继续按钮+按下恢复） |
| I2.3 / I2.7 | 光栅安全（两者串联 → `光栅安全_readyON`） |

### 4.2 102_OUTPUT（Standard，DB102.DBW0 → %QW0，16 位）

| 位 | 用途 |
|---|---|
| Q0.1 / Q0.2 | 开合门_Open / 开合门_Close（FB1501 `Work_OutPut` / `Home_OutPut`） |
| Q0.3 / Q0.4 | 卷帘门_Close / 卷帘门_Open（注意：Home 对应 Q0.4 开、Work 对应 Q0.3 关） |
| Q0.5 | 机器人EMG_REL（FirstScan 置位；STEP=0 确认启动时置位；STEP=0 急停位=1 或 姿态=0 持续 30s 复位） |
| Q0.6 | 洗碗机开门_P（脉冲输出，`AUTO_洗碗机门open` 1s 自动复位） |
| Q0.7 / Q1.0 | LED_GN / LED_BU |

### 4.3 主要 DB

| DB | 布局 | 关键成员 |
|---|---|---|
| 100_Public_DB | Optimized | `Plus[0..63]`、`Timer[0..15]`、`IEC_Counter[0..7]`、`光栅安全_readyON`、`急停安全_readyON`、`其他安全_readyOn`、`ALL_安全_readyON`、`浮动允许`、`识别盘更换MAUN_ON` |
| 01_00_AutoRun_Public_DB（DB1100） | Optimized | `WorkMode`（1=手动/离线，2=联机/自动）、`AUTO_STEPS`、`BTN_ST`、`BTN_CFM_ON`、`AUTO_ReadyOn`、`AUTO_Start`、`AUTO_Running`、`系统暂停ing`、`AUTO_洗碗机门open`、`机器人姿态反馈`、`模组位置AUTO_CMD/RBT_CMD`、`直线模组{CMDToPLC,目标编号,位置编号反馈,伸出_POS_mm[0..99]}` |
| 02_00_Robot_Public_DB（DB2200） | Optimized | `Plus[0..255]`、`Timer[0..63]`、`MBUS_Start`、`home_pos`、`TCP_X/Y/Z/RX/RY/RZ_mm`、`mainPlanID`、`homePlanID` |
| 02_11_PLC_RoT_Mbus交互_DB（DB2211） | Standard | `FX_MBUS_TCP : "FX_MBUS_TCP_v2"`（RotToPlc/PlcToRot 位、DInt、Float、Transfer_中间变量） |
| 03_00_Public_DB（DB1300） | Optimized | `平移伸出模组{电机_INF : "V90_CALL_INF", 电机可运行, 交互标识, Auto_电机定位状态, Auto_Pos_mm, Auto_Pos_Check_mm, MDI_START, AUTO_START, AUTO_START_持续脉冲, AUTO_START_HOLD, Run_Stop_安全条件}` |
| 05_00_Public_DB（DB2500） | Optimized | 开合门/卷帘门 `Open_Auto_i/Close_Auto_i`、`Opened/Closed`、`可打开/可关闭` |
| 108_Fx_HMI_DB（DB108） | Optimized | HMI 按钮位、`机器人倍率_HMI`、`SIMI_I{开合门/卷帘门SIM_ON, 设备开合门Opened/Closed, 设备卷帘门Opened/Closed, 姿态屏蔽_ON}`、`模组平移电机_HMI : "V90_HMI_INF"`、`AUTO_RUN{Ready,Start,Stop,Holding}` |
| 06_00_UPC_FxPLC_交互_DB（DB1601） | Standard | `UPC_to_非夕{上位机指令, 穴孔识别数据[1..256]}`、`非夕_to_UPC{Op_Mode, 指令反馈, 苗盘选择, 识别数据clear[0..255]}` |

## 5. 自动流程：01_00_AutoRun（FC1100）

- `WorkMode`（1=手动，2=联机）：手动时 `AUTO_STEPS := 0`，`CMDToPLC` 取 HMI 离线命令；联机时根据机器人权限/姿态切换 `模组位置AUTO_CMD` 与 `模组位置RBT_CMD`。
- `直线模组.CMDtoPLC`（0~99）→ `目标编号`；`伸出_POS_mm[目标编号]` → V90 目标位置。
- 暂停：`NOT i0.6` 下降沿 → S `系统暂停ing`；`继续_HMI_btn AND i0.6` → R。
- 启动确认（STEP 0）：
  - 按住 `BTN_ST` 2s 或 HMI `AUTO_RUN.Ready` 上升沿 → S `BTN_CFM_ON` + S `AUTO_ReadyOn` → STEP=1。
  - STEP 0 且机器人「程序运行」位为 1 → 以 1Hz 置位/复位 `Online_Stop`（在线停止闪烁请求）。
  - STEP 0 且急停位=1 且姿态=103 或 0 → TON 30s → R `Q0.5_机器人EMG_REL`。
  - `AUTO_ReadyOn AND BTN_CFM_ON`：`BTN_ST` → `AUTO_Start`；上升沿 → S `Q0.5_机器人EMG_REL` + S `联机模式_HMI_btn`。
- STEP 1（就绪保持）：30s 超时 / `BTN_ST` 10s / `AUTO_RUN.Stop` / FirstScan / WorkMode=1 → 复位 Ready/Running/CFM，STEP=0，清 CMD；同时急停位/姿态条件满足时 R `Q0.5_机器人EMG_REL`。
- STEP 1 → 5：`AUTO_ReadyOn AND (AUTO_Start OR AUTO_RUN.Start OR (AUTO_RUN.Holding AND Clock_1Hz))` → R Ready/CFM，S `AUTO_Running`，STEP=5。
- 主流程：

| STEP | 动作 | 转移条件 |
|---|---|---|
| 5 自动门打开 | 上升沿 S `开合门_Open_Auto_i`；TON 3s → 脉冲 S `卷帘门_Open_Auto_i` | 机器人急停位=0（`BitToPlc[0]`）且 `开合门_Opened` 且 `卷帘门_Opened` → STEP=10 |
| 10 平移伸出+机器人启动 | S `Online_Start`；若 `位置编号反馈≠2` → `模组位置AUTO_CMD:=2` | `位置编号反馈=2` 且机器人「程序运行」位=1 → R `Online_Start`，STEP=15 |
| 15 等待机器人半折叠、关开合门 | 姿态=101 上升沿 → S `开合门_Close_Auto_i` + S `AUTO_洗碗机门open` | `开合门_Closed` → STEP=20 |
| 20 机器人工作、半折叠后开合门 | 姿态=102 上升沿 → S `开合门_Open_Auto_i` | `开合门_Opened` → STEP=25 |
| 25 机器人收拢、缩回模组 | 姿态=103 且 `位置编号反馈≠1` → `模组位置AUTO_CMD:=1`；`位置编号反馈=1` → STEP=30 | 同左；或 `一键回原_HMI_btn` 上升沿 → STEP=25 并 S `Q0.5_机器人EMG_REL` + S `联机模式_HMI_btn` |
| 30 关闭自动门+结束 | 上升沿 S `开合门_Close_Auto_i`；TON 3s → 脉冲 S `卷帘门_Close_Auto_i` | 机器人「程序运行」位=0 且 开合门_Closed 且 卷帘门_Closed → TON 1s → 若 ReadyOn&CFM 则 STEP=1；R Running，S ReadyOn+CFM，R `Online_Stop`；姿态=0 时 S `Online_Stop` |

- 机器人姿态反馈（`RotToPlc.DintToPlc[2]`）：`0`=收拢/未知、`101`=半折叠（展开过程）、`102`=工作姿态、`103`=完全收拢；`DintToPlc[0]`=方案 ID 状态、`DintToPlc[3]`=机器人请求的模组位置（`模组位置RBT_CMD`）。
- 机器人倍率：HMI `机器人倍率_HMI`（jog+/jog- 每次 ±5）；上电初始化 50 被 `NOT AlwaysTRUE` 屏蔽（见风险）。

## 6. V90 平移伸出模组（FC1300 / FB1302 / FB1301）

- 硬件：V90 PN，报文 111（PZD12/12），HWID 常量 `SINAMICS-V90-PN_1~驱动_1~西门子报文_111__PZD-12_12` 同时给 `HWIDSTW/HWIDZSW`。
- 单位换算：`LU_TO_1mm_OR_0_1度_Real := 4000.0`（FB1302 内 `MM→LU` 乘 4000，`LU→MM` 除 4000，结果存 `SINA_o_ActPos_mm_OR_0_1度`）。
- 模式：
  - Auto：HMI `i_Auto_ON` 上升沿（Plus[36]）或 `联机模式_HMI_btn` → S `Auto_Mode_ON`，R MDI/JOG。
  - JOG：`i_JOG_ON` 上升沿（Plus[39]）→ R Auto/MDI，S JOG；`i_JOG+`/`i_JOG-` 互锁并写 `JOG+/JOG-`，速度取 `i_MDI_JOG_Vel_kLU_min`。
  - MDI：`i_MDI_ON` 上升沿（Plus[40]）→ R Auto/JOG，S MDI；`i_MDI_START` 上升沿（Plus[41]）→ `MDI_START` 脉冲；位置/速度取 HMI。
- Auto 定位流程：
  - `CMDToPLC≠0 AND Auto_Mode_ON AND 电机可运行 AND NOT 系统暂停ing` → 写 `SINA_i_Vel_1kLU_1min := HMI 速度`。
  - `Auto_电机定位状态=2` → 上升沿（Plus[37]）→ `AUTO_START` 脉冲；TON 3s 且 `SINA_o_ActVel=0` → `AUTO_START_HOLD`；Hold 时以 1Hz 产生 `AUTO_START_持续脉冲`（持续重发启动）。
  - 定位状态：`2`=需要定位运动（|目标-实际|>1mm 时置 2，位置编号反馈=200）；`SINA_o_POS_Done` 且误差≤2mm → `位置编号反馈:=目标编号`，状态=5（定位完成）；状态=5 且 `交互标识=0` → 状态=0。
  - 手动模式位置编号反馈：实际位置=伸出_POS_mm[1/2/3] → 反馈 1/2/3，否则 200。
- 启动/停止：
  - Start = `(MDI_START OR AUTO_START OR AUTO_START_持续脉冲) AND 电机可运行 AND NOT 系统暂停ing`。
  - Stop = `Run_Stop_安全条件 OR 系统暂停ing`；`Run_Stop_安全条件` 来自 `02_00_ROBOT` N10：`机器人远程运行位=1 AND 机器人急停位=0`。
- 电机可运行：`卷帘门已开` 且（`开合门已开` 或（`WorkMode=2 AND (机器人权限位8 OR 平移模组权限toRBT_HMI)` 且（`AUTO_STEPS=20` 或 `DintToPlc[0]=6`）））；门反馈可被 `SIMI_I` 仿真值替代。
- FB1302：上使能（Safety Stop/Enable 重试：3s 内未使能自动复位循环，持续发使能脉冲）、模式切换、位置 MM→LU、延时发 SINA_POS Start、输出使能/回零/误差/实际位置。
- 注：FC1300 N2 直接 `AlwaysTRUE → Enable_Axis & Safety_OK`（无安全条件串入），安全依赖 FB1302/驱动侧（见风险）。

## 7. 非夕机器人 Modbus TCP（FB1210 / FB1210 数据 / FC1200 / FB1220）

### 7.1 FB1210 8 通道轮询

- 目标 IP `192.168.2.100`，connectId=1；单个 `MB_CLIENT_Instance` 顺序轮询；`MBUS_Start` 或 `req.byte1` 启动。
- 每通道占 1 个 `req.byteN` 的位：`x0`=REQ/进行中、`x2`=DONE、`x3`=BUSY、`x4`=ERROR；`DONE OR ERROR` → 置位下一通道 `byte(N+1).x0` 并复位当前 `byteN.x0`（byte8 完成后回 byte1）；`statusN` 存 STATUS。
- `error_o := OR(req.byte1..byte8)`（有请求进行即 TRUE，非真正错误，命名易误解）。

| 通道 | 方向 | MODE | ADDR | LEN | 指针 | 说明 |
|---|---|---|---|---|---|---|
| byte1 BitToPlc | 读 | 0 | 1 | 255 | `RotToPlc.BitToPlc` | 机器人→PLC 位（0急停、1远程运行、2程序请求、3程序运行、4错误、5电机打开、6已暂停、7可停止、8门/模组权限、9门状态、13需人工清、14夹爪…） |
| byte2 DintToPlc | 读 | 0 | 40177 | 120 | `Transfer_中间变量.unTr_DintToPlc` | 32 位整数区（[0]方案ID状态、[2]姿态、[3]模组位置） |
| byte3 FloatToPlc | 读 | 0 | 40305 | 120 | `unTr_FloatToPlc` | 浮点区 |
| byte4 JointToPlc | 读 | 0 | 40001 | 42 | `unTr_JointToPlc` | 关节区 |
| byte5 TcpToPlc | 读 | 0 | 40085 | 38 | `unTr_TcpToPlc` | TCP 位姿（float [0..2]=X/Y/Z m，[3..5]=RX/RY/RZ） |
| byte6 BitToRot | 写 | 1 | 1 | 255 | `PlcToRot.BitToRot` | PLC→机器人位（0启动、1停止、2允许运动、3确认程序、4清错、5开电机、6暂停、8预停止、9门状态、13 Home、14夹爪、15拖拽） |
| byte7 DintToRot | 写 | 1 | 40017 | 120 | `Transfer_中间变量.Tr_DintToRot` | 整数区（[2]位置编号反馈） |
| byte8 FloatToRot | 写 | 1 | 40145 | 120 | `Transfer_中间变量.Tr_FloatToBot` | 浮点区 |

> N12/N13「高低位转换」、N15「FLOAT 读写接口」为空网络；实际字序转换在 `Transfer_中间变量` 与外部块中完成（未见额外 SCL）。

### 7.2 FC1200（02_00_ROBOT）要点

- `OP_Mode := WorkMode`（传给 FB1220）。
- 门状态反馈：`开合门_Opened AND NOT 开合门_Closed` → S `BitToRot[9]`；`Closed AND NOT Opened` → R。
- 位置反馈：`直线模组.位置编号反馈` → `DintToRot[2]`。
- `Run_Stop_安全条件 := RotToPlc.BitToPlc[1] AND NOT BitToPlc[0]`。
- 夹爪打开：方案 ID = 人工拖拽方案（2）且程序运行位=1 且 `夹爪打开_HMI_btn` → `BitToRot[14]`。
- Home 位置：TCP_X ∈ [78,500] mm 且 TCP_Y ∈ [−645,−69] mm → `home_pos` 与 `BitToRot[13]`。
- TCP 换算：`TCP_X/Y/Z_mm := TcpToPlc[0..2] × 1000`（m→mm）；`TCP_RX/RY/RZ_mm := TcpToPlc[3..5] × 100`。
- 方案切换：主程序 `mainPlanID`：1=厨房（默认）、11=单擦灶台、12=单收杯碗；`主程序切换_HMI_btn` → 3=洗衣场景，`homePlanID=5/6`；`一键回原` 使用 `homePlanID`，`人工拖拽` 用方案 2。
- FB1220（02_20_Robot_Control_v3_2）握手步骤（按网络标题）：Step1 PLC 置「允许运动」「打开电机」；Step2 机器人置「程序请求」；Step3 PLC 发「确认程序」脉冲 200ms；Step4 机器人清「程序请求」；Step5 PLC 发「启动程序」脉冲 200ms；另含循环启动重复脉冲、暂停/继续/停止/错误清除、`errorCode`（0=急停按下）、倍率设定与错误判断、拖拽安全区判断。

## 8. 自动门/卷帘门/洗碗机门（FC1500 / FB1501）

- 门对象：开合门（`Q0.1` 开 / `Q0.2` 关，`DB1531`）、卷帘门（`Q0.4` 开 / `Q0.3` 关，`DB1532`）。
- FB1501 输入：`ManuMode`、`AutoMode`、`Auto_Home_i/Auto_Work_i`、`HMI_Home_i/HMI_Work_i`、`Safety_iLockOK_i`、`Home_iLockOK_i/Work_iLockOK_i`、`Home_Pos_i/Work_Pos_i`、`Mounted_Real_Home/Work_SENS`、延时设定（0.1s 单位）、`Reset_Alarm_i`、`Q_Hold`。
- 动作：Home 输出（关门/卷帘门开）与 Work 输出（开门/卷帘门关）互锁（`NOT 对方 doing`），由 10Hz 计数延时确认 `Home_Pos_OK/Work_Pos_OK`（0.1s 计数 ≥ 设定值）；`Q_Hold` 保持输出直到到位。
- 调用参数：
  - 开合门：Auto_Home=关、Auto_Work=开；Home_Pos_OK 延时 1（0.1s），Work 延时 2（0.2s）。
  - 卷帘门：Auto_Home=开、Auto_Work=关；Home_Pos_OK 延时 2，Work 延时 1。
  - 两者 `Mounted_Real_Home_SENS=1`、`Mounted_Real_Work_SENS=1`、`Home_iLockOK_i=1`、`Work_iLockOK_i=1`、`Reset_Alarm_i=1`（常 TRUE）、`Alarm_Delay0.1S=3000`、`Q_Hold=0`。
- 工作条件（FC1500 N3/N4）：
  - 开合门可关闭：NOT `开合门_Closed` 且（模组位置 ≤0 且（机器人姿态 `DintToPlc[2]`=0 或 =103 或 100~102）或 `姿态屏蔽_ON` 或 `SIMI_I` 仿真）。可打开：NOT `开合门_Opened`。
  - 卷帘门可关闭：NOT `卷帘门_Closed` 且（模组位置 ≤0 或 `姿态屏蔽_ON`）。可打开：NOT `卷帘门_Opened`。
- 门仿真（SIMI_I）：`开合门SIM_ON`/`卷帘门SIM_ON` 时，按 `Q0.1/Q0.2/Q0.4/Q0.3` 输出延时 2s 模拟 `设备…Opened/Closed`，供无硬件调试。
- 洗碗机门（N7）：`WorkMode=1` 时 HMI `洗碗机开门_open_hmi_o`，或 `WorkMode=2` 且 `AUTO_洗碗机门open` 且 `NOT 单擦灶台_on` → `Q0.6_洗碗机开门_P`；`AUTO_洗碗机门open` 1s 自动复位（`Timer[7]`）。
- 安全条件：`Safety_iLockOK_i := NOT 系统暂停ing`。

## 9. 安全与报警（当前状态需重点评审）

- `104_安全信号`（FC104，**当前未调用**）：
  - `安全确认HMI` 上升沿（Plus[2]）→ S `ALL_安全_readyON`。
  - 安全条件触发：`NOT 光栅安全_readyON`（并联 `NOT AlwaysTRUE` 死支路）OR `NOT 其他安全_readyOn` → 上升沿（Plus[9]）且 `NOT AlwaysTRUE` → R `ALL_安全_readyON`（**因 `NOT AlwaysTRUE` 串联，复位永不执行**）。
  - `光栅安全_readyON := i2.3 AND i2.7`；`其他安全_readyOn := i0.5_卷帘门_Closed`；`急停安全_readyON := i0.0 AND NOT RotToPlc.BitToPlc[0]`（注：i0.0 同时是开始按钮，语义需核对）。
- `103_ALARM`（FC103，**当前未调用**）：写 `DB103.外部变量报警组01` 的位：`DBX1.0 := NOT ALL_安全_readyON`；`DBX1.1 := NOT 急停安全_readyON AND NOT AlwaysTRUE`（恒 FALSE）；`DBX1.2 := RotToPlc.BitToPlc[4]`（机器人故障）。
- **整理者观察（高优先级）**：
  1. Main N9/N10 用 `NOT AlwaysTRUE` 屏蔽了 FC103/FC104 → 安全联锁与报警写入均不执行；`ALL_安全_readyON` 仅靠 FirstScan 置位并保持。
  2. FC104 N3 中 `NOT AlwaysTRUE` 使安全复位永不执行；FC103 N4 同样使急停报警恒 FALSE。
  3. 急停安全条件使用 `i0.0`（与开始按钮 BTN_ST 相同）——需核对硬件定义是否笔误（可能应为急停输入点）。
  4. 机器人急停仅通过 `BitToPlc[0]` 与 `Q0.5_机器人EMG_REL` 处理，未接入 PLC 安全逻辑；`Q0.5` FirstScan 直接置位。
  5. `ALL_安全_readyON` 等非安全型信号，**不得替代硬线安全回路**；安全功能需按 ISO 13849/PLC 安全评审。

## 10. 灯光（FB106）

- `Q_LED_BU := OR(BU_ON[0..3])`；`Q_LED_GN := OR(GN_ON[0..3])`。
- STEP=0 或 WorkMode=1：`BU_ON[0] := SINA_o_Enabled AND BitToPlc[1]`；`BU_ON[1] := (NOT Enabled OR NOT BitToPlc[1]) AND Clock_1Hz`（蓝灯常亮/1Hz 闪烁）。
- WorkMode=2 且 STEP=1：`BU_ON[2] := Clock_1Hz`；`GN_ON[0] := Clock_1Hz`（蓝绿 1Hz 闪烁 = 准备中）。
- WorkMode=2 且 STEP>1：`GN_ON[1] := TRUE`（绿灯常亮 = 运行中）。

## 11. HMI（FC108，摘要）

- 按钮与状态映射、`AUTO_RUN.{Ready,Start,Stop,Holding}` 握手、`机器人倍率_HMI` jog±、`洗碗机开门_open_hmi_o`、`SIMI_I` 仿真开关、门手动开/关、`V90_HMI_INF`（`i_Auto_ON/i_JOG_ON/i_MDI_ON/i_MDI_START/i_MDI_Pos_mm/i_MDI_JOG_Vel_kLU_min/i_Auto_Vel_kLU_min`）等。
- `108_Fx_HMI` 还处理 HMI 控制权（`平移模组权限toRBT_HMI`、`联机模式_HMI_btn`）与 `OffLine_CMDtoPLC` 离线命令。

## 12. 风险与待确认清单

1. **FC103/FC104 被 `NOT AlwaysTRUE` 屏蔽**：安全合成与报警写入均未运行；`ALL_安全_readyON` 仅 FirstScan 置位。需确认是否有意屏蔽，安全逻辑必须人工评审。
2. **FC104 复位支路失效**：`NOT AlwaysTRUE` 串联导致安全失效时 `ALL_安全_readyON` 不会复位；且 `急停安全` 使用 `i0.0`（与开始按钮同一地址）。
3. **FC103 急停报警支路恒 FALSE**（`NOT AlwaysTRUE`）。
4. **FB1501 报警被禁用**：调用处 `Reset_Alarm_i=1`（常 TRUE），N8 中 `NOT Reset_Alarm_i` 恒 FALSE → `Alarm/Alarmed` 恒 FALSE；门卡住/传感器异常不会报警。
5. **FB1501 N8 重复判断**：OR 支路 36/37 均为 `Not_HomePos_DelayTimer >= Alarm_Delay_temp`，疑似第二条应为 `Not_WorkPos_DelayTimer`（工作位超时漏判）。
6. **报警延时偏长**：`Alarm_Delay0.1S=3000` 按 10Hz 计数 = 300s（5min），疑似应为 300（30s），需确认。
7. **V90 使能安全**：FC1300 N2 用 `AlwaysTRUE` 直接给 `Enable_Axis/Safety_OK`，未串安全条件；安全依赖驱动/外部回路。
8. **02_00_ROBOT N6**：`AlwaysTRUE → 安全信号_机器人启动` 每周期强制 TRUE。
9. **02_00_ROBOT N2**：机器人倍率上电初始化 50 被 `NOT AlwaysTRUE` 屏蔽（倍率由 HMI 给定，掉电不保持，需确认）。
10. **FB1210 `error_o` 语义**：`OR(req.byte1..8)` 表示有请求进行，不是通信故障；STATUS 未汇总，故障诊断需读 `req.statusN`。
11. **FB1210 位/寄存器数量**：BitToPlc/BitToRot 长度 255（位），Dint/Float 120（字）——需与机器人侧 Modbus 映射表逐项核对（本工程未见对应文档）。
12. **03_00_1_SINA_POS 485KB / 02_20 203KB 原件未入库**（超 200KB 限制），逻辑见转写文件；SINA_POS 为西门子标准封装，使用前核对版本与 V90 固件/报文 111 匹配。
13. **V90 硬件项未出现在 Openness 设备树枚举**（仅 S7-1200 + HMI_1），但 HWID 常量引用 `SINAMICS-V90-PN_1~驱动_1~西门子报文_111__PZD-12_12`，截图设备树有 SINAMICS V90 PN —— 需在 TIA 中人工确认硬件组态。
14. **I/O 映像绝对地址**：Main N2/N3 用 `DB101.DBD0`/`DB102.DBW0` 绝对地址（DB101/102 为 Standard 布局），改优化访问或调整 DB 结构会破坏映射。
15. **05_00_EXD_Control N3 中姿态判断含 `DintToPlc[2] ∈ 100..102`**，与 101/102/103 编码混用，需核对机器人姿态定义。
