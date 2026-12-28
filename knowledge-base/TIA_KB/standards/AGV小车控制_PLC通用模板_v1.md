# AGV 小车控制 PLC 通用模板 v1（基于 SEER AGV ModbusTCP）

- 整理日期：2026-12-26
- 来源（参考实现）：`projects\AGV_TEMP\process\04_AMR_AGV小车控制程序参考_v1.md`（AGV TEMP 工程 04_AMR 组 7 块，只读导出）
- 原始导出：`projects\AGV_TEMP\source\04_AMR\`
- 协议依据：`standards\AGV_ModbusTCP协议_v1.md`（SEER AGV ModbusTCP 地址表）
- 适用：S7-1200/1500 + TIA Portal V16~V19（V21.1 需实测）、SEER/仙工类 AGV（Modbus TCP 从站/服务器，端口 502）
- 说明：本文为**可移植模板**，块号/DB 号/站点编码/充电位等均为占位示例，接入新项目时按 §8 适配清单逐项替换；标注「建议」为对参考实现的风险修正，需人工评审与实测。

---

## 1. 模板定位与前提

**前提条件（不满足时先与 AGV 厂家确认）**
1. AGV 支持 Modbus TCP（端口 502），PLC 作为 Modbus 客户端（MB_CLIENT），AGV 作为服务器；仅单机模式有效、不支持高速读写。
2. 已拿到 AGV 寄存器表（1x/3x/4x/0x 地址与含义、32 位量字节序）；本模板默认按 SEER 协议表，其他品牌需替换地址映射。
3. AGV 的「定位确认、导航状态、当前站点、当前地图、电量、充电状态、急停、DI/DO」等寄存器与模板一致或可映射。
4. 站点/地图/充电位编码已规划（模板默认：站点 1~199 普通、200~299 接驳、600~699 地图点、700~790 充电位，按项目修改）。
5. 网络：PLC 与 AGV 同网段或有路由；AGV IP 固定；防火墙放行 TCP 502。

**不适用/边界**
- 安全功能（急停、防撞、安全区域）不得用本模板的 Modbus 状态位替代，必须硬线安全回路并人工评审。
- 多 AGV 场景：每台 AGV 一组 FB 实例与 DB（或每台独立连接/独立轮询链），本模板按单 AGV 设计。

## 2. 模板架构（块划分，块号占位）

| 块 | 建议编号 | 类型 | 职责 |
|---|---|---|---|
| `<P>_00_AGV` | FC 主调度 | FC/LAD 或 SCL | 初始化、充电位判断、调用 Modbus→导航→HMI 映射、地图解析/切换/重定位 |
| `<P>_10_AGV_MbusTcp` | FB 客户端 | FB（LAD+SCL） | MB_CLIENT 链式轮询 8 通道，维护 `req.byteN` 与 `statusN` |
| `<P>_03_AGV_Navi` | FB 导航 | FB | 导航状态机（确认定位→导航→完成/失败，暂停/继续/取消） |
| `<P>_02_AGV_HMI` | FC 映射 | FC | AGV 状态 → HMI/UPC 数据区、HMI 按钮 → 0x 线圈、DO 控制、充电通断 |
| `<P>_00_AGV_Public_DB` | DB 公共 | 全局 DB（Standard） | `client`、`agvData`、`navi`、`Timer[0..63]`、`Plus[0..255]`、充电/重定位标志 |

调用链：`FC 主调度 → FB Modbus → FB 导航 → FC 映射`（顺序固定：先刷新输入再跑状态机再映射输出）。

## 3. 数据区模板（DB 公共，Standard 布局）

> 参考实现用 Standard 是为了绝对地址访问与旧工程兼容；新项目建议改 Optimized + 符号访问（见 §7）。

```
client : Struct
  connect : TCON_IP_v4          // RemoteAddress.ADDR[1..4] = AGV IP
  connectId : CONN_OUC          // 连接 ID，模板 16#5~16#12（每通道独立）
agvData : Struct
  input_1x000 : Array[1..80] of Bool    // 读 1x00001~00080
  input_3x000 : Array[1..100] of Int    // 读 3x00001~00100（32 位量占 2 个 Int）
  output_0x000 : Array[1..75] of Bool   // 写 0x00001~00075
  output_4x000 : Array[1..86] of Int    // 写 4x，常用 [1] 导航站点、[29] 切换地图、[31] 任务链号
  unTr_FloatToPlc : DWord               // 读 3x00135-136 原始 2 字
  input_3x135_136 : DWord               // ROL(unTr,16) 后 32 位
  电池次数 : Real                        // 来自 UPC 交互 DB 绝对地址（建议改符号）
  自动重定位 : Struct { ON, STEP, 地图编号_接口, Step_1 : Bool }
  地图编号backup : Int
  地图编号auto : Int
  置信度CheckFlag : Bool
navi : Struct
  targetStation : Int
  startNavi / pauseNavi / ContinueNavi / cancelNavi : Bool
  crtStation : Int
  pauseDone / naviMoving / naviDone / cancelNaviDone : Bool
  error : Bool
  任务链激活 : Bool
  reset : Bool
  allowMobile : Bool
Timer : Array[0..63] of IEC_TIMER
Plus : Array[0..255] of Bool
agv_在充电位置 / agv_重新充电ON / agv_导航到充电位 / AMR_重定位ON_UPC / AMR_at重定位点 : Bool
```

### 3.1 默认 Modbus 映射（SEER，需按协议表核对）

| 通道 | 功能 | MODE | ADDR | LEN | 指针 | 说明 |
|---|---|---|---|---|---|---|
| byte1 | 读 1x 状态量 | 0 | 10001 | 80 | `input_1x000[1..80]` | 1x00004 急停、1x00003 充电中、1x00020~27 DI、1x00060~67 DO |
| byte2 | 读 3x 寄存器 | 0 | 30001 | 100 | `input_3x000[1..100]` | 3x00007 当前站点、3x00008 定位确认、3x00009 导航状态、3x00013 电量、3x00034 当前站号、3x00041 当前地图 |
| byte3 | 写 0x 线圈 | 1 | 00001 | 75 | `output_0x000[1..75]` | 0x00002 重定位、0x00003 确认定位、0x00010/11 控制权、0x00020~27/60~67 DO、0x00069 充电 |
| byte4 | 写 4x00001 导航站点 | 1 | 40001 | 1 | `output_4x000[1]` | 非任务链模式 |
| byte5 | 写 4x00031 任务链号 | 1 | 40031 | 1 | `output_4x000[31]` | 任务链模式 |
| byte6 | 读 3x00135-136 | 0 | 30135 | 2 | `unTr_FloatToPlc` | 32 位量（字交换后使用） |
| byte7 | 写 4x00029 切换地图 | 1 | 40029 | 1 | `output_4x000[29]` | AGV 收到后自清 0 |
| byte8 | 预留 | — | — | — | — | 可扩展 |

### 3.2 32 位量字节序（重要）

- 参考实现验证：3x 中 32 位 float 为**低字在前、高字在后**（低地址=低字）。
- 拼接：`DWORD_TO_REAL(SHL(INT_TO_DWORD(高字),16) OR INT_TO_DWORD(低字))`；
- 整块读 2 字到 DWord 后：`ROL(x,16)` 交换字。
- 换 AGV 品牌/固件时**必须实测**：给 AGV 设已知值（如 123.5）读回核对，勿直接照搬。

## 4. Modbus 客户端模板（FB）

### 4.1 接口

```
Input : targetAddr1..4 : Byte; connectId : CONN_OUC
Output: connected_o : Bool; error_o : Bool
Static: MB_CLIENT_Instance : MB_CLIENT;
        connectIp_1..8 : TCON_IP_v4;
        req : Struct { byte1..byte8 : Byte; status1..status8 : Word };
        Timer : Array[0..63] of IEC_TIMER
```

### 4.2 连接参数（SCL）

```scl
// 8 个独立 TCON_IP_v4，连接 ID 递增避免冲突
FOR #i := 1 TO 8 DO
    #connectIp[#i].RemoteAddress.ADDR[1] := #targetAddr1;
    #connectIp[#i].RemoteAddress.ADDR[2] := #targetAddr2;
    #connectIp[#i].RemoteAddress.ADDR[3] := #targetAddr3;
    #connectIp[#i].RemoteAddress.ADDR[4] := #targetAddr4;
    #connectIp[#i].ID := #connectId + (#i - 1);   // 模板 16#5~16#12
    #connectIp[#i].ConnectionType := 16#0B;        // TCP
    #connectIp[#i].ActiveEstablished := TRUE;
ENDFOR;
```

### 4.3 链式轮询逻辑（每个通道一个网络或 SCL CASE）

```scl
// 启动：Connected 上升沿 → 清 req.byte1..8 → req.byte1 := 1
IF #Connected AND NOT #Connected_prev THEN
    #req.byte1 := 1; #req.byte2 := 0; ... #req.byte8 := 0;
END_IF;

// 任一时刻只有一个 byteN 为 1；该通道 REQ := req.byteN
// MB_CLIENT 输出 DONE / BUSY / ERROR 分别写 req 的位或局部变量
// 完成条件：DONE OR ERROR → 置位下一通道 req.byte(N+1)，复位 req.byteN
IF #req.byte1 AND (#done1 OR #error1) THEN
    #req.status1 := #status1;
    #req.byte1 := 0; #req.byte2 := 1;
END_IF;
// … 依次到 byte7 完成后回 byte1；byte8 预留
```

要点：
- 每个通道只在自己的 `byteN` 为 1 时使能 REQ；`DONE OR ERROR` 必须同时推进（否则 ERROR 会卡死链）。
- 记录每通道 `statusN` 便于诊断；建议增加 `error_o := 任一通道 ERROR 且未恢复` 或独立 `commError` 输出（参考实现 `error_o = OR(byte1..8)` 是「有请求在进行」，不是故障）。
- 单实例 MB_CLIENT 串行轮询在参考工程可用；若担心实例覆盖，可每通道独立实例（占资源）或严格保证互斥并实测（建议）。

## 5. 导航状态机模板（FB）

### 5.1 接口

```
Input : i_locationConfirmSts:Int, i_currentStation:Int, i_navi_sts:Int, i_allowMobile:Bool,
        i_targetStation:Int, i_startNavi, i_pauseNavi, i_continueNavi, i_cancelNavi,
        i_任务链激活:Bool, i_reset:Bool
Output: o_targetStation:Int, o_target任务链号:Int, o_locationConfirm, o_pauseNavi, o_continueNavi,
        o_cancelNavi, o_currentStation:Int, o_naviMoving, o_naviDone, o_pauseNaviDone,
        o_cancelNaviDone, o_errorCode:Word
Static: step:Int, navi_pro:Bool, time1..time5:TON_TIME, up:Array[0..7] of Bool
```

### 5.2 状态表（模板默认）

| step | 含义 | 动作 | 转移 |
|---|---|---|---|
| 0 | 空闲 | `i_reset` → 清 `navi_pro/step/errorCode` | `P(i_startNavi) AND i_allowMobile AND NOT navi_pro` → `navi_pro:=1`，step:=10 |
| 10 | 确认定位 | `o_locationConfirm:=TRUE` | `time1`(1s) 到 且 `i_locationConfirmSts=1` → step:=20 |
| 20 | 导航中 | `o_naviMoving:=TRUE`；`i_任务链激活` → `o_target任务链号:=i_targetStation`、`o_targetStation:=0`；否则反向；1s 命令窗口后清两者 | `i_navi_sts=4` → step:=30；`=5`（失败）或 `=7`（超时）→ step:=100 |
| 30 | 完成 | 上升沿 `o_naviDone:=TRUE` | 0.5s → 清 `o_naviDone/navi_pro`，step:=0 |
| 100 | 失败 | `o_errorCode.%X0:=TRUE` | 无自动退出，需 `i_reset`（建议改为可自动/受控复位，见 §7） |

- 暂停/继续/取消：`i_pauseNavi/i_continueNavi/i_cancelNavi` 直接透传输出；`i_navi_sts=3` → `o_pauseNaviDone` 0.5s；`=6` → `o_cancelNaviDone` 0.5s。
- `o_currentStation := i_currentStation` 每周期刷新。
- **建议修正**（参考实现的已知风险）：
  1. 进入 step 30 时（无论 1s 窗口是否已到）立即清 `o_targetStation/o_target任务链号`，避免提前到达时目标保持非 0 重复触发。
  2. 收到 `i_cancelNavi` 且 `i_navi_sts=6`（取消完成）或 step 100 时，允许 `i_reset` 或在完成脉冲后自动回 step 0，避免卡死。
  3. step 20 增加超时监控（如 60s 无状态变化 → step 100），不要仅依赖 AGV 的 `=7`。

### 5.3 导航状态码（SEER，按协议表核对）

| 3x00009 | 含义 | 模板处理 |
|---|---|---|
| 0 | 空闲/无导航 | — |
| 3 | 暂停 | `pauseDone` 脉冲 |
| 4 | 到达目标 | 导航完成 |
| 5 | 导航失败 | 失败 step 100 |
| 6 | 取消完成 | `cancelNaviDone` 脉冲 |
| 7 | 超时 | 失败 step 100 |

## 6. HMI/映射层模板（FC）

| 功能 | 模板逻辑 |
|---|---|
| 心跳 | `MB_CLIENT.BytesReceived=0` → TON 2s；`Connected AND NOT 超时 AND Clock_0.5Hz` → 心跳位 |
| 急停/状态 | 1x00004 → 急停；3x00008 → 定位确认状态；1x00003 → 充电中 |
| 电量 | 3x00013 → HMI/上位机 |
| DI/DO 反馈 | 1x00020~27 → DI0~7；1x00060~67 → DO0~7 |
| 浮点拼接 | 3x 低字在前：`SHL(高,16) OR 低` → REAL（位置 X/Y/RZ、电压、电流、置信度） |
| IP 显示 | `client.connect.RemoteAddress.ADDR[1..4]` → 字符串 |
| 重定位 | `reLocationBtn OR 自动重定位.ON OR 外部重定位` → 0x00002 |
| 确认定位 | `confirmLocation OR 自动确认 OR 3x00008=3` → 0x00003 |
| 控制权 | `occupyCtrolBtn` → 0x00010；`releaseCtrolBtn` → R occupy + 0x00011 |
| 导航按钮 | 任务链激活 → 4x00031；否则 4x00001 |
| DO 置高/置低 | 上升沿 → S 0x00060+i（2s 后 R）；下降沿 → S 0x00020+i（2s 后 R） |
| 充电接通 | 充电桩信号（1x00022 2s）或手动充电按钮（1Hz）且 电量≤阈值 且 未充电 → S occupy + S 0x00069 |
| 充电断开 | (充电中且 电量≥100) 或 (NOT 1x00022 且 0x00069) → 2s → S occupy；2.1s → R 0x00069；R occupy |
| 控制权释放 | `occupyCtrolBtn AND (1x00022 OR agv_在充电位置)` → 6s → R occupy |
| 地图切换/重定位 | `地图编号_接口≠backup` → 10Hz 脉冲：S occupy、S Step_1、backup:=接口、写 4x00029；`接口=backup 且 3x00041=backup 且 Step_1` → 0.5s → S ON；ON → 0.5s → R occupy/Step_1/ON，S 置信度CheckFlag；CheckFlag → 10s → R |

## 7. 相对参考实现的改进建议（模板默认采用）

| 项 | 参考实现问题 | 模板建议 |
|---|---|---|
| 通信故障输出 | `error_o=OR(byte1..8)` 实为「请求中」 | 增加 `commError := 任一 statusN<>0 或连续 N 次 ERROR`；`busy_o := OR(byte1..8)` |
| 取消/失败复位 | 取消后 step 仍 20；失败需手动 reset | 取消完成脉冲后自动回 0（或提供 `i_autoReset`）；失败保持需 HMI 复位 |
| 提前到达清目标 | step 20 未到 1s 就跳 30，目标未清 0 | 跳 30 时立即清目标输出 |
| 死支路/残留 | `NOT AlwaysTRUE` 支路、旧 DB 引用 | 移植时删除，不保留 |
| 绝对地址 | `DB2611.DBD214` 读电池次数 | 改符号访问或由接口传入 |
| 双写冲突 | FC 映射按钮直接写 `output_4x000[31]` 与状态机输出冲突 | 按钮只写请求变量，由状态机统一输出；或按钮用单次脉冲 |
| DB 布局 | Standard 非优化 | 新项目用 Optimized + 符号；若保留 Standard 需固定布局并文档化 |
| 安全 | 运动/充电/控制权均为普通逻辑 | 急停/防撞/充电安全由硬线安全链实现；本模板仅作控制与监视，人工评审 |

## 8. 新项目适配清单

1. **硬件/软件**：确认 CPU 型号、G1/G2、固件、TIA 版本；确认 MB_CLIENT 库可用（S7-1200 内置）。
2. **网络**：AGV IP、PLC IP、网段、防火墙 TCP 502；先 ping 通再下载（仅 PLCSIM 或人工确认后下载真机）。
3. **协议核对**：按 `AGV_ModbusTCP协议_v1.md` 或厂家表逐项核对 1x/3x/0x/4x 地址、长度、写入后自动复位规则、32 位字节序。
4. **地址规划**：站点编号、接驳位、地图点、充电位、任务链号；修改 FC 主调度中的充电位集合与地图映射。
5. **DB 与块**：复制 §3 数据区模板；按项目块号规则分配块号（查 `projects\<项目>\standards\块号分配表.md`）。
6. **调用顺序**：OB1 中按 `Modbus → 导航 → 映射` 顺序调用；确认 `Timer/Plus` 池无冲突。
7. **HMI/UPC 接口**：映射电量、位置、状态、报警、指令（若需 UPC 下发，增加指令滤波与反馈，参考 AGV TEMP 06_20）。
8. **安全接入**：急停、安全门、防撞条等硬线接入；PLC 只做状态显示；安全逻辑人工评审。
9. **测试**：按 §9 用例逐项验证（先用 PLCSIM + Modbus 从站模拟器，再上真机由人操作）。

## 9. 测试用例（模板验收）

| # | 用例 | 步骤 | 期望 |
|---|---|---|---|
| T1 | 连接建立 | 下载后给 AGV 上电/断开 | `connected_o` 正确翻转；`busy_o` 轮询不卡死；`commError` 置位/复位 |
| T2 | 状态读取 | AGV 置急停、充电中、DI/DO 已知值 | HMI 映射位/字节一致；32 位量数值正确（已知值核对字节序） |
| T3 | 确认定位 | 启动导航，定位未确认/已确认 | step 10 等待；`3x00008=1` 后 1s 进入 step 20；`0x00003` 输出正确 |
| T4 | 导航成功 | 下发目标站点（非任务链） | 4x00001 输出 1s 后清 0；`3x00009=4` → 完成脉冲 0.5s → 回空闲 |
| T5 | 导航失败/超时 | 模拟 `3x00009=5/7` | 进入 step 100，`errorCode=1`；复位后可重新启动 |
| T6 | 暂停/继续/取消 | 导航中分别触发 | 0x00004~6 输出正确；`=3` → pauseDone；`=6` → cancelNaviDone 且状态机可回空闲（模板改进） |
| T7 | 任务链模式 | `任务链激活=1` 导航 | 目标写 4x00031 且 4x00001=0；反之亦然 |
| T8 | 地图切换 | 修改地图编号并等待 AGV 回读 3x00041 | 4x00029 下发；0.5s 后重定位；0x00002 输出；置信度窗口 10s |
| T9 | 充电接通/断开 | 电量低于阈值/充电桩信号/电量≥100 | 0x00069 置位/复位；控制权占用/释放时序符合 §6 |
| T10 | DO 控制 | HMI 置高/置低 DO0~7 | 0x00060+i / 0x00020+i 2s 脉冲，反馈 DO 状态一致 |
| T11 | 断线恢复 | 拔网线/AGV 断电再恢复 | 不卡死、无越界写；恢复后自动重连轮询 |
| T12 | 安全联锁 | 急停/安全门触发 | 硬线安全回路动作；PLC 仅显示状态；不得依赖本模板输出 |

## 10. 风险与安全提示

1. 本模板仅覆盖 AGV 的 Modbus 控制与状态映射，**不含安全功能**；急停、防撞、充电安全、控制权冲突处理必须硬件/安全评审。
2. 不同 AGV 固件/品牌的寄存器表、写入后复位行为、32 位字节序可能不同，**必须逐项实测**后再投运。
3. 写 4x/0x 命令时注意 AGV 的「自动清 0/自动复位」规则，避免重复触发或命令丢失；关键命令建议加反馈确认。
4. 控制权（0x00010/11）与充电（0x00069）涉及车辆运动/能源，调试时先空载/低速并在现场有人监护。
5. 禁止自动下载真机；下载/在线修改必须由人在 TIA 中确认。
