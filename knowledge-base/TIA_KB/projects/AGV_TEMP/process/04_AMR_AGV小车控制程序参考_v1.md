# AGV 小车控制 PLC 程序参考（AGV TEMP / 04_AMR）v1

- 来源：VM-TIA19 中工程 `D:\TIA Projects\AGV TEMP\AGV TEMP.ap19`（TIA Portal V19，PLC：`S7-1200 station_1` / `PLC_1`，CPU 1214C DC/DC/DC，离线状态）
- 导出方式：2026-12-26 通过 Openness **只读导出** `04_AMR` 组全部 7 个块（未修改工程、未保存、未下载）
- 原始 XML 与逻辑转写：`projects\AGV_TEMP\source\04_AMR\`
  - `*.xml`（7 个块的 Openness 导出原件）
  - `04_AMR_LAD逻辑转写.txt`（LAD 网络 → 可读连接表，含引脚/操作数）
  - `04_AMR_SCL与DB结构.txt`（SCL 网络原文转写 + DB 完整成员结构）
- 相关协议：`standards\AGV_ModbusTCP协议_v1.md`（SEER AGV ModbusTCP 地址表）
- 通用模板（已提纯并修正）：`standards\AGV小车控制_PLC通用模板_v1.md`
- 说明：本文为程序提纯；标注「整理者补充/观察」的内容为分析结论，实施前需人工评审与实测。

---

## 1. 块清单与调用关系

| 块 | 编号 | 类型/语言 | 作用 |
|---|---|---|---|
| 04_00_ARM | FC1400 | FC / LAD（16 网络） | 主调度：初始化、充电位判断、调用导航 FB、调用 HMI、地图编号解析/切换/重定位、充电阈值 |
| 04_02_ARM_HMI | FC1408 | FC / LAD 29 段 + SCL 5 段 | HMI/UPC 数据映射、DO/IO 状态、重定位/确认定位/控制权/导航按钮、充电逻辑 |
| 04_03_navigationFB | FB1420 | FB / LAD | 导航状态机（确认定位→导航→完成/失败，暂停/继续/取消） |
| 04_03_navigationFB_DB | DB1420 | 实例 DB | FB1420 实例 |
| 04_10_ARM_MbusTcp_V1 | FB1410 | FB / LAD 10 段 + SCL 2 段 | Modbus TCP 客户端（MB_CLIENT × 8 通道顺序轮询） |
| 04_10_ARM_MbusTcp_V1_DB | DB1410 | 实例 DB | FB1410 实例（含 MB_CLENT_INF、connectIp_1..8、req 状态字节） |
| 04_00_ARM_Public_DB | DB1400 | 全局 DB（**Standard 非优化**） | 公共数据：client、agvData、navi、Timer[0..63]、Plus[0..255]、标志位 |

调用链（按 FC1400 网络顺序）：
`FC1400 → FB1410(Modbus) → FB1420(导航) → FC1408(HMI)`，数据集中在 DB1400，HMI/UPC 通过 `public` DB（DB2611）与 `108_Fx_HMI_DB` 交互。

## 2. DB1400（04_00_ARM_Public_DB）数据结构

MemoryLayout = **Standard（非优化，可按绝对地址访问）**。

| 成员 | 类型 | 说明 |
|---|---|---|
| `client` | Struct | `connect : TCON_IP_v4`（AGV IP）、`req/disconnect/mb_mode/mb_data_addr/mb_data_len/mb_data_ptr/done/busy/error/status` |
| `agvData.input_1x000` | Bool[1..80] | 读 1x00001~00080（只读状态量） |
| `agvData.input_3x000` | Int[1..100] | 读 3x00001~00100（只读寄存器，按 Int 存放，32 位量占 2 个 Int） |
| `agvData.input_3x101` | Int[1..40] | 预留（当前 FB1410 未使用） |
| `agvData.output_0x000` | Bool[1..75] | 写 0x00001~00075（可写线圈） |
| `agvData.output_4x000` | Int[1..86] | 写 4x 寄存器，仅用 [1]=导航站点、[29]=切换地图、[31]=任务链号 |
| `agvData.unTr_FloatToPlc` | DWord | 读 3x00135-136 原始 2 字（未转换） |
| `agvData.input_3x135_136` | DWord | `ROL(unTr_FloatToPlc, 16)` 字交换后的 32 位值 |
| `agvData.电池次数` | Real | 由绝对地址 `DB2611.DBD214`（BitOffset 1712）DWord→Real 转换 |
| `agvData.自动重定位` | Struct | `ON`、`STEP`、`地图编号_接口`、`Step_1` |
| `agvData.地图编号backup / 地图编号auto` | Int | 地图号备份 / 解析结果 |
| `agvData.置信度CheckFlag` | Bool | 重定位后 10s 置信度检查窗口 |
| `navi` | Struct | `targetStation`、`startNavi`、`pauseNavi`、`ContinueNavi`、`cancelNavi`、`crtStation`、`pauseDone`、`naviMoving`、`naviDone`、`cancelNaviDone`、`error`、`任务链激活`、`reset`、`allowMobile` |
| `Timer` | IEC_TIMER[0..63] | 全局定时器池（各 FC 共用） |
| `Plus` | Bool[0..255] | 全局上升沿脉冲位池（PBox 用） |
| `agv_在充电位置` / `agv_重新充电ON` / `agv_导航到充电位` / `AMR_重定位ON_UPC` / `AMR_at重定位点` | Bool | 充电与重定位标志 |

### 2.1 Modbus 地址 ↔ DB 映射（由 FB1410 确定）

| Modbus 区 | MB_CLIENT 参数 | DB 指针 | 方向 |
|---|---|---|---|
| 1x 00001~00080 | MB_MODE=0，MB_DATA_ADDR=10001，LEN=80 | `agvData.input_1x000[1..80]` | 读 |
| 3x 00001~00100 | MB_MODE=0，MB_DATA_ADDR=30001，LEN=100 | `agvData.input_3x000[1..100]` | 读 |
| 0x 00001~00075 | MB_MODE=1，MB_DATA_ADDR=00001，LEN=75 | `agvData.output_0x000[1..75]` | 写 |
| 4x 00001 | MB_MODE=1，MB_DATA_ADDR=40001，LEN=1 | `output_4x000[1]`（导航站点） | 写 |
| 4x 00029 | MB_MODE=1，MB_DATA_ADDR=40029，LEN=1 | `output_4x000[29]`（切换地图） | 写 |
| 4x 00031 | MB_MODE=1，MB_DATA_ADDR=40031，LEN=1 | `output_4x000[31]`（任务链号） | 写 |
| 3x 00135-136 | MB_MODE=0，MB_DATA_ADDR=30135，LEN=2 | `agvData.unTr_FloatToPlc`（DWord） | 读 |

## 3. FB1410（04_10_ARM_MbusTcp_V1）Modbus TCP 客户端

### 3.1 接口与静态
- 输入：`targetAddr1..4 : Byte`（AGV IP 四段）、`connectId : CONN_OUC`
- 输出：`connected_o`、`error_o`
- 静态：`req.byte1..byte8`（8 个请求/忙标志）、`req.status1..8 : Word`、`up[0..9]`、`Timer[0..63]`、`MB_CLENT_INF : MB_CLIENT`、`connectIp_1..8 : TCON_IP_v4`（另有 `connectIp` 未使用）

### 3.2 SCL N2：连接参数
`connectIp_1..8.RemoteAddress.ADDR[1..4] := targetAddr1..4`，连接 ID 依次为 `16#5 ~ 16#12`（8 个独立连接，避免冲突）。

### 3.3 请求轮询状态机

- 启动（N3）：`P(Connected)` 上升沿 → 清零 `req.byte1..8` → 置位 `req.byte1`（启动链）；`connected_o := Connected`；`error_o := OR(req.byte1..8)`。
- 每个网络：`REQ := req.byteN`，`DONE OR ERROR` → 置位下一字节 `req.byte(N+1)` 并复位 `req.byteN`（链式循环，任一时刻只有一个请求）。
- 8 个通道（同一实例 `MB_CLENT_INF`）：

| 通道 | 功能 | MODE | ADDR | LEN | 指针 | 下一 |
|---|---|---|---|---|---|---|
| req.byte1 | 读 1x（状态量） | 0 | 10001 | 80 | input_1x000 | byte2 |
| req.byte2 | 读 3x（寄存器） | 0 | 30001 | 100 | input_3x000 | byte3 |
| req.byte3 | 写 0x（线圈 75 位） | 1 | 00001 | 75 | output_0x000 | byte4 |
| req.byte4 | 写 4x00001 导航站点 | 1 | 40001 | 1 | output_4x000[1] | byte5 |
| req.byte5 | 写 4x00031 任务链号 | 1 | 40031 | 1 | output_4x000[31] | byte6 |
| req.byte6 | 读 3x00135-136（DWord） | 0 | 30135 | 2 | unTr_FloatToPlc | byte7 |
| req.byte7 | 写 4x00029 切换地图 | 1 | 40029 | 1 | output_4x000[29] | byte1 |
| （req.byte8） | 未配置（保留） | — | — | — | — | — |

- SCL N11：`input_3x135_136 := ROL(unTr_FloatToPlc, 16)`（字交换）。
- N12：绝对地址 `DB2611.DBD214` → Convert DWord→Real → `agvData.电池次数`。

## 4. FB1420（04_03_navigationFB）导航状态机

### 4.1 接口

| 方向 | 参数 |
|---|---|
| Input | `i_locationConfirmSts:Int`（3x00008）、`i_currentStation:Int`（3x00034）、`i_navi_sts:Int`（3x00009）、`i_allowMobile:Bool`、`i_targetStation:Int`、`i_startNavi`、`i_pauseNavi`、`i_continueNavi`、`i_cancelNavi`、`i_任务链激活`、`i_reset` |
| Output | `o_targetStation:Int`、`o_target任务链号:Int`、`o_locationConfirm`、`o_pauseNavi`、`o_continueNavi`、`o_cancelNavi`、`o_currentStation:Int`、`o_naviMoving`、`o_naviDone`、`o_pauseNaviDone`、`o_cancelNaviDone`、`o_errorCode:Word` |
| Static | `step:Int`、`navi_pro:Bool`、`time1..time5:TON_TIME`、`up:Array[0..7] of Bool` |

### 4.2 step 状态表

| step | 含义 | 逻辑 |
|---|---|---|
| 0 | 空闲 | `i_reset` → 清 `navi_pro`、`step:=0`、`o_errorCode:=0` |
| 10 | 确认定位 | `o_locationConfirm:=TRUE`；`time1`(1s) 到且 `i_locationConfirmSts=1` → step:=20 |
| 20 | 导航中 | `o_naviMoving:=TRUE`；目标输出：`i_任务链激活=TRUE` → `o_target任务链号:=i_targetStation`、`o_targetStation:=0`；否则 → `o_targetStation:=i_targetStation`、`o_target任务链号:=0`；`time2`(1s) 到后**将两个目标清 0**（1s 命令窗口），并判断：`i_navi_sts=4`(到达) → step:=30；`=5`(失败) 或 `=7`(超时) → step:=100 |
| 30 | 导航完成 | 上升沿 `up[0]` → `o_naviDone:=TRUE`；`time3`(0.5s) 到 → 复位 `o_naviDone`、`navi_pro`，step:=0 |
| 100 | 导航失败 | 上升沿 `up[1]` → `o_errorCode.%X0 := TRUE`（即值 1）；无自动退出，需 `i_reset` |

- 启动条件（N2）：`P(i_startNavi)`（`up[4]`）AND `i_allowMobile` AND NOT `navi_pro` → `navi_pro:=TRUE`，step:=10。
- 暂停/继续/取消：`i_pauseNavi→o_pauseNavi`、`i_continueNavi→o_continueNavi`、`i_cancelNavi→o_cancelNavi` 直接透传；`i_navi_sts=3` → `o_pauseNaviDone` 置位 0.5s；`i_navi_sts=6` → `o_cancelNaviDone` 置位 0.5s。
- `o_currentStation := i_currentStation` 每周期刷新。
- N11 标题注释：`0: 导航失败`（errorCode 语义）。

## 5. FC1400（04_00_ARM）主程序网络

| 网络 | 内容 |
|---|---|
| N1 CALL ARM_MBUS | 调用 FB1410（DB1410），传入 `DB1400.client.connect.RemoteAddress.ADDR[1..4]`、`connect.ID`；`connected_o/error_o` 未接 |
| N2 初始化 | FirstScan：清 `output_4x000[1]`、`output_4x000[31]`、`自动重定位.STEP`；`地图编号backup := 地图编号_接口`；复位 `自动重定位.Step_1`；**`navi.任务链激活 := TRUE`（AlwaysTRUE）** |
| N3 小车在充电位 | `3x00007`（当前导航站点）∈ {700,710,720,730,740,750,760,770,780,790} → `agv_在充电位置` |
| N4 重新充电条件 | 置位：`agv_在充电位置` AND `agv_导航到充电位` AND `PTMP_指令滤波_end<>0` → `crtStation=ACT_agvSation_Auto` → TON 100ms → 脉冲 `Plus[7]` → S `agv_重新充电ON`。复位：`PTMP_指令滤波_end=0` OR (`NOT public.alarm[1]` 上升沿 → `Plus[8]`) → R。注：并联支路 `NOT AlwaysTRUE AND public.alarm[1]` 恒 FALSE，实际无效（见 §8） |
| N5 CALL ARM_Navi | 调用 FB1420（DB1420）。输入：`startNavi := navi.startNavi AND NOT Tag_181`；`pauseNavi := navi.pauseNavi OR 108_Fx_HMI_DB.ARM_PUSH_HMI OR (联机模式_HMI_btn AND to_FxPLC.暂停=1 → Plus[0])`；`continueNavi`、`cancelNavi` 同理（`ARM_continue_HMI`、`ARM_STOP_HMI`、`停止程序HMI`、`停止按钮`、`to_FxPLC.继续/立即停止`）；`i_locationConfirmSts:=3x00008`、`i_currentStation:=3x00034`、`i_navi_sts:=3x00009`、`i_allowMobile:=1`、`i_targetStation:=navi.targetStation`、`i_任务链激活:=navi.任务链激活`、`i_reset:=navi.reset`。输出：`4x00001`、`4x00031`、`public.hmi.AMR.operation.confirmLocation_auto`、`output_0x000[4..6]`、`navi.crtStation/naviMoving/naviDone/pauseDone/cancelNaviDone/error` |
| N6 任务链—站号切换 | `任务链激活=TRUE` → `output_4x000[1]:=0`；`任务链激活=FALSE` → `output_4x000[31]:=0`（覆盖 N5 输出，保证另一寄存器为 0） |
| N7 call agv hmi | 调用 FC1408 |
| N8 充电阈值设定 | `Charge_ReST_HMI_i` 在 1~9 → 强制 50；>95 或 <=0 → 强制 95 |
| N9 地图编号解析 | `navi.naviDone` OR `02_20_Robot_Control_v2_DB.OP_Mode<>2` → TOF `Timer[26]` 1s；Q 期间按 `3x00007` 映射：610→1、620→2、630→3、640→4、650→5、660→6、670→7、680→8、690→9、600→10 → `地图编号auto` |
| N10 地图编号数据源切换 | `OP_Mode<>2`：若 NOT `AMR_at重定位点` 且 `108_Fx_HMI_DB.AMR_offline_地图编号>0` → `地图编号_接口/地图编号auto := 离线地图号`；若 `3x00007` ∈ 600~690 → `地图编号_接口/离线地图号 := 地图编号auto`，并置 `AMR_at重定位点`。`OP_Mode=2`：`地图编号auto>0` → `地图编号_接口/离线地图号 := 地图编号auto` |
| N11 切换地图+自动重定位+置信度延时 | ① `地图编号_接口<>backup` 且 `Clock_10Hz` → 脉冲 `Plus[10]`：S `occupyCtrolBtn`、S `自动重定位.Step_1`、`backup:=接口`、**`output_4x000[29]:=接口`**（下发切换地图，AGV 收到后自清 0）。② `接口=backup` 且 `3x00041=backup` 且 `Step_1` → TON 0.5s → S `自动重定位.ON`。③ `ON` → TON 0.5s → R `occupyCtrolBtn`、R `Step_1`、R `ON`，S `置信度CheckFlag`。④ `置信度CheckFlag` → TON 10s → R |
| N12 地图编号反馈 | `3x00041`（当前地图名）→ `06_11_PLC_UPC_交互_DB.to_UPC.地图编号反馈40111` |
| N13~N16 | 空网络 |

## 6. FC1408（04_02_ARM_HMI）HMI / 外围映射

### 6.1 状态与数据映射

| 网络 | 逻辑 |
|---|---|
| N1 heartBeat | `MB_CLENT_INF.BytesReceived=0` → TON `Timer[0]` 2s；`Connected AND NOT Timer[0].Q AND Clock_0.5Hz` → `public.hmi.AMR.basicInfo.heartBeat` |
| N2 emstop | `input_1x000[4]`（1x00004 急停）→ `basicInfo.emStop` |
| N5 location status | `3x00008` → `basicInfo.positioningConfirmSts` |
| N12 elec quantity | `3x00013` → `batteryInfo.elecQuantity` 及 `to_UPC.AMR.batteryInfo.elecQuantity` |
| N13 charging sts | `input_1x000[3]` → `batteryInfo.chargingSts` |
| N24 input | `input_1x000[20..27]`（1x00020~27 = DI0~DI7）→ `io.inputSts.DI_0..DI_7` |
| N25 output | `input_1x000[60..67]`（1x00060~67 = DO0~DO7）→ `io.outputSts.DO_0..DO_7` |

### 6.2 SCL 浮点/32 位拼接（重要）

- N4 置信度：`locationCredibilityDint := SHL(INT_TO_DWORD(input_3x000[12]),16) OR INT_TO_DWORD(input_3x000[11])` → `DWORD_TO_REAL`。
- N6 坐标：`posX` = [2] 高字 / [1] 低字；`posY` = [4]/[3]；`posRZ` = [6]/[5]（同样 `SHL(高,16) OR 低` → `DWORD_TO_REAL`）。N6 前 4 行残留引用旧 DB `"03_modbus_agv"` 的死代码，实际结果写 `public.hmi...posX/posY/posRZ`。
- N10 电压：[18] 高 / [17] 低；N11 电流：[20] 高 / [19] 低。
- N7 IP：`client.connect.RemoteAddress.ADDR[1..4]` → 字符串拼接 `ipAddr`。
- **结论**：AGV 的 32 位 float 在 3x 寄存器中为「**低字在前、高字在后**」（低地址=低字），与 `standards\AGV_ModbusTCP协议_v1.md` 的 "Little Endian byte swap" 对应；本程序按字交换（SHL 16）处理。

### 6.3 操作按钮与 DO 控制

| 网络 | 逻辑 |
|---|---|
| N17 重定位操作 | `reLocationBtn` OR `自动重定位.ON` OR `AMR_重定位ON_UPC` → `output_0x000[2]`（0x00002 在 Home 点重定位） |
| N18 confirm location | `confirmLocation` OR `confirmLocation_auto` OR `3x00008=3` → `output_0x000[3]`（0x00003 确认定位正确） |
| N19 occupy control | `occupyCtrolBtn` → `output_0x000[10]`（0x00010 抢占控制权） |
| N20 release control | `releaseCtrolBtn` → R `occupyCtrolBtn`，→ `output_0x000[11]`（0x00011 释放控制权） |
| N21 导航到站点 | `navigationBtn`：`任务链激活=TRUE` → `output_4x000[31] := navigationStation`；否则 `output_4x000[1] := navigationStation` |
| N26 DO0~7 置低 | `NContact(Plus[i], io.outputSwitch.DO_i_true)`（下降沿）→ S `output_0x000[20+i]`（0x00020~27），TON 2s → R |
| N27 DO0~7 置高 | `PContact(Plus[8+i], DO_i_true)`（上升沿）→ S `output_0x000[60+i]`（0x00060~67），TON 2s → R |
| N28 控制权充电位释放 | `occupyCtrolBtn` AND (`input_1x000[22]` OR `agv_在充电位置`) → TON `Timer[21]` 6s → 脉冲 `Plus[6]` → R `occupyCtrolBtn` |
| N29 充电逻辑（接通） | (`input_1x000[22]`→TON `Timer[18]` 2s) OR (`chargeBtn` AND `Clock_1Hz`) → 若 `elecQuantity <= Charge_ReST_HMI_i` 且 NOT `input_1x000[3]`(未充电) → 脉冲 `Plus[4]` → S `occupyCtrolBtn` + S `output_0x000[69]`（0x00069 = DO9 置高） |
| N30 充电逻辑（断开） | (`input_1x000[3]` AND `elecQuantity>=100`) OR (NOT `input_1x000[22]` AND `output_0x000[69]`) → TON `Timer[19]` 2000ms → 脉冲 `Plus[9]` → S `occupyCtrolBtn`；TON `Timer[20]` 2100ms → R `output_0x000[69]`；`NOT Timer[20].Q` → R `occupyCtrolBtn` |

## 7. 可复用设计手法（提纯）

1. **单实例 MB_CLIENT 链式轮询**：用 `req.byte1..8` 状态链串行发起 8 个请求，`DONE OR ERROR` 推进到下一字节，`Connected` 上升沿复位启动。代码量小、易扩展通道。
2. **每通道独立连接参数**：`connectIp_1..8 : TCON_IP_v4`，连接 ID 递增（16#5~16#12），避免同一连接 ID 冲突。
3. **32 位量字序处理**：两寄存器拼接 `SHL(高字,16) OR 低字`；整块读 DWord 后用 `ROL(x,16)` 交换字。
4. **自动清零命令的脉冲宽度控制**：AGV 收到 4x 命令后自清 0，FB1420 在 step 20 用 `time2` 1s 窗口输出目标，1s 后主动清 0，避免重复触发；4x00029 切换地图用「目标值≠备份值」变化检测代替读回。
5. **HMI 按钮驱动 0x 线圈**：S 线圈 + TON 2s 自动 R，配合 AGV 收到自清 0 的机制。
6. **公共 DB 的 Timer[0..63] / Plus[0..255] 池**：跨 FC 共享定时器与上升沿位，避免每个块自建静态资源。
7. **站号→地图号映射 + 重定位流程**：3x00007 在 600~790 区间编码地图/充电位；切图→等 `3x00041` 回读一致→0.5s→自动重定位→0.5s 复位→10s 置信度观察窗口。
8. **任务链/站点双模式**：`navi.任务链激活` 决定目标写入 4x00031（预存任务链）还是 4x00001（路径导航站点），并保证另一寄存器清 0。

## 8. 风险与待确认（整理者观察，需人工评审/实测）

1. **MB_CLIENT 共用同一实例 `MB_CLENT_INF`**：8 个调用共用 1 个实例；当前靠串行轮询保证同一时刻只有 1 个 REQ。西门子通常建议每个调用独立实例，长期运行/异常并发时存在实例数据被覆盖风险（**不确定，需验证**）。
2. **`error_o` 命名与语义不符**：`error_o := OR(req.byte1..8)`，实际含义是「有请求正在进行」，并非通信错误；MB_CLIENT 的 `ERROR` 引脚未汇总，仅保留 `status1..8`。上层若用 `error_o` 判故障会误判。
3. **FC1400 N4 死支路**：`NOT AlwaysTRUE AND public.alarm[1]` 恒 FALSE，疑似遗留/笔误，需确认原意（是否应为 `agv_在充电位置 AND NOT public.alarm[1]`）。
4. **`agv_导航到充电位` 在本组块内无写入点**：仅被 N4 读取，赋值应来自其他文件夹/程序块，需在完整工程中确认来源。
5. **取消导航后状态机不复位**：FB1420 在 step 20 收到 `i_cancelNavi` 仅透传 `o_cancelNavi` 并产生 `o_cancelNaviDone`，`navi_pro` 与 `step` 仍为 20，需外部 `i_reset` 才能再次启动；`step=100` 失败同样需 `i_reset`。
6. **step 20 提前到达时目标未清零**：若 `i_navi_sts=4` 在 `time2`(1s) 之前到达，跳转 step 30 后 `o_targetStation/o_target任务链号` 保持非 0，PLC 会持续写同一目标到 AGV（可能重复触发任务链）；当前依赖 1s 窗口覆盖，建议实测确认。
7. **FC1408 N21 与 FB1420 同时写 `output_4x000[31]`**：N5 调用 FB1420 后 N7 调 FC1408，N21 按钮会覆盖 FB1420 输出；`任务链激活` 恒 TRUE 时按钮直接写任务链号，需确认 HMI 按钮为点动/单次触发，避免长按重复下发。
8. **绝对地址 `DB2611.DBD214`**：N12 用非符号绝对地址读 `public` DB 区域，DB 结构变更会读错，建议改为符号访问。
9. **DB1400 为 Standard 布局**：非优化访问，允许绝对寻址；若后续改为优化访问，需检查所有绝对地址引用。
10. **HMI 侧 `"03_modbus_agv"` 残留代码**：FC1408 N6 前 4 行引用旧 DB，实际结果未使用，属死代码（工程中该 DB 存在才可编译），移植时需删除或替换。
11. **安全提示**：`occupyCtrolBtn`（控制权抢占/释放）、充电接通/断开（DO9）、导航/暂停/取消/重定位命令均属运动与能源相关控制，**仅作参考逻辑，不得直接作为安全输出**；急停 `1x00004` 等仅做状态监视，安全回路必须由硬件安全链实现并人工评审。
