# AGV TEMP 工程 SMC EXW1 远程 IO 程序参考 v1

- 来源：VM-TIA19 工程 `D:\TIA Projects\AGV TEMP\AGV TEMP.ap19`（TIA Portal V19，离线只读导出，未修改工程）
- 导出日期：2026-12-26
- 原始导出：`projects\AGV_TEMP\source\SMC_IO\`
  - `111_SMC_Remot__GlobalDB_111.xml`、`116_BYTEtoDO_DItoBYTE__FB_116.xml`、`116_SMC_EXW1_RDM_1__InstanceDB_116.xml`、`Main__OB_1.xml`
  - `device_tree.txt`、`tags.txt`、`SMC_相关块逻辑转写.txt`、`OB1_FC3_FC105_逻辑转写.txt`
- 通用使用方法：`standards\SMC_EXW1_无线远程IO_使用与组态_v1.md`

---

## 1. 工程硬件现状（重要）

| 项 | 内容 |
|---|---|
| PLC 设备 | `S7-1200 station_1`，`PLC_1` = `6ES7 214-1AG40-0XB0/V4.6`（CPU 1214C DC/DC/DC） |
| 其他设备 | `HMI_1`（`6AV2 123-2GB03-0AX0`）、`HMI_2`（`6AV2 123-3GB32-0AW0`） |
| **SMC 设备** | 2026-12-26 用户截图显示网络视图已添加 GSD 设备 `EXW1-BPN`（SMC EXW1-BPN，接 PN/IE_2）；但 Openness 重新导出设备树仍只含 S7-1200 与 HMI_1，**未列出 EXW1-BPN（待保存/核对）** |

结论：
- 该工程**只做了 PLC 程序侧的字节↔位映射与变量占位**，未在硬件组态中安装 GSDML、未添加 EXW1-BPN Base、未组态远程模块槽位。
- 变量表中已手工定义 4 个 I/O 字节变量（默认变量表）：

| 变量名（原文含空格） | 数据类型 | 地址 | 用途 |
|---|---|---|---|
| `EXW1-RDM _1 DIB` | Byte | `%IB110` | 远程模块 1 输入字节 |
| `EXW1-RDM _1 DQB` | Byte | `%QB110` | 远程模块 1 输出字节 |
| `EXW1-RDM _2 DIB` | Byte | `%IB111` | 远程模块 2 输入字节（预留，未使用） |
| `EXW1-RDM _2 DQB` | Byte | `%QB111` | 远程模块 2 输出字节（预留，未使用） |

> 当前硬件未组态时，`%IB110/%QB110` 不对应任何实际 IO，程序读写无效；需按第 4 节补齐硬件组态后生效。

## 2. 程序块与数据

| 块 | 编号 | 类型 | 作用 |
|---|---|---|---|
| `116_BYTEtoDO_DItoBYTE` | FB116 | FB / LAD | `DO[0..7]` ↔ 输出字节，输入字节 → `DI[0..7]` |
| `116_SMC_EXW1_RDM_1` | DB116 | 实例 DB | FB116 的实例（对应远程模块 1） |
| `111_SMC_Remot` | DB111 | 全局 DB | `DI : Array[0..7] of Bool`、`DO : Array[0..7] of Bool` |

### 2.1 FB116 逻辑（LAD 2 段有效，N3/N4 空）

| 网络 | 标题 | 逻辑 |
|---|---|---|
| N1 | DO_PLC TO DO_Byte_SMC | `DO_PLC[0]` → 线圈 `DO_Byte_SMC.%X0`；`DO_PLC[1]` → `%X1`；… `DO_PLC[7]` → `%X7`（8 条并列支路） |
| N2 | DI_Byte_SMC TO DI_bit_PLC | 触点 `DI_Byte_SMC.%X0` → 线圈 `DI_bit_PLC[0]`；… `%X7` → `DI_bit_PLC[7]` |

即：位 0 = 第 1 点，位 7 = 第 8 点；输出字节每次扫描整体刷新。

### 2.2 OB1（Main）调用

**N7 [CALL SMC IO]**

```
CALL FB116, "116_SMC_EXW1_RDM_1"
     DO_PLC      := "111_SMC_Remot".DO[0..7]
     DI_Byte_SMC := "EXW1-RDM _1 DIB"    // %IB110
     DO_Byte_SMC => "EXW1-RDM _1 DQB"    // %QB110
     DI_bit_PLC => "111_SMC_Remot".DI[0..7]
```

**N8 [REMOT TEST]（测试逻辑）**
- `"111_SMC_Remot".DO[6] := Clock_1Hz OR "111_SMC_Remot".DI[6]`
- `"111_SMC_Remot".DO[7] := NOT Clock_1Hz OR "111_SMC_Remot".DI[7]`

**N9 [REMOT TO ROT TEST]（测试逻辑）**
- `DI[6] = TRUE` → `DO[0]`、`DO[2]`、`DO[4]` 置 TRUE
- `DI[7] = TRUE` → `DO[1]`、`DO[3]`、`DO[5]` 置 TRUE

> N8/N9 明显是调试用（心跳闪灯 + 输入直通输出），**正式运行前应删除或屏蔽**，否则会覆盖 `DO[0..7]`（位于 N7 之后，同周期覆盖 FB116 写入的 DO 位）。

## 3. 地址与模块对应关系

| 模块 | 输入 | 输出 |
|---|---|---|
| 远程模块 1（EXW1-RDM，8DI/8DO） | 输入 `%IB110` → DB111.DI[0..7] | 输出 `%QB110` ← DB111.DO[0..7] |
| 远程模块 2（预留） | `%IB111` | `%QB111`（无 FB 调用/实例，未使用） |

- GSDML 中 `EXW1-RDM` 模块 = **1 byte 输入 + 1 byte 输出**，与程序「1 个 IB + 1 个 QB」一致。
- 工程里远程模块名写作 `EXW1-RDM _1`，采购型号为 `EXW1-RDMPE3AN`（PNP、e-CON 8 入/8 出、内部天线、N 通道）。

## 4. 补齐硬件组态的步骤（整理者补充，按 GSDML 推断，未在工程中实际执行）

1. 选项 → 管理通用站描述文件 → 安装 `GSDML-V2.43-SMC-EXW1-BPN-20241212.xml`（来自 `D:\资料_on U\SMC 远程模块\V2.43 CC-B NL-II_12_12_2024-*.zip`）。
2. 网络视图添加 `EXW1-BPN`（SMC）；设 PROFINET 设备名（如 `EXW1-BPN`）与 IP（与 Base 实际 IP 一致）。
3. 设备视图槽 1：诊断模块（不需要诊断选 `No diag`；需要 PLC 诊断选 `Simple diag`，占 4 byte 输入，需另分配地址如 `%IB112`）。
4. 槽 2：添加 `EXW1-RDM`；把该模块输入/输出起始地址设为 **110**（输入 `I110.0`、输出 `Q110.0`），与现有变量 `%IB110/%QB110` 对应。
5. 如需第二台远程：槽 3 再加 `EXW1-RDM`，地址设 111，并新增 FB116 实例 DB 与调用（复制 DB116/OB1 N7 调用，实例 DB 改为第二个）。
6. 编译硬件 → 下载硬件组态（**仅 PLCSIM 或人工在 TIA 中确认后下载，禁止自动下载真机**）。
7. 用 Base Web 服务器完成远程配对（见 `standards\SMC_EXW1_无线远程IO_使用与组态_v1.md` 第 3 节），并给 Base 分配设备名。
8. 在线验证：强制/触发 DI，观察 `111_SMC_Remot.DI`；置位 `DO`，观察远程输出 LED 与 `%QB110`。

## 5. 注意点与风险

1. **无硬件组态**：当前工程中 `%IB110/%QB110` 无对应 IO 设备，程序行为只是内存镜像；移植到新项目时必须同时补齐 GSDML/设备组态。
2. **测试网络覆盖输出**：OB1 N8/N9 在 FB116 调用之后写 `DO[0..7]`，正式程序必须删除，否则远程输出不受控。
3. **第二个模块未实例化**：`%IB111/%QB111` 变量已建但无 FB 调用；启用时需新增实例 DB（不可复用 DB116，否则两个远程的 DI/DO 数据互相覆盖）。
4. **位序**：DB111.DI/DO 的 `[0]` 对应字节 `%X0`（最低位）→ 接线时以远程模块端子/标签的第 1 点对应 bit0，需对照 EXW1-RDM 手册端子定义确认（**待核对**）。
5. **PNP 输出**：远程输出为 PNP（−COM），公共端与负载接线按 PNP 处理；输出最大 0.3A/点、2A/单元。
6. **诊断未接入**：工程未使用 Base 诊断模块；无线断线/远程掉站时 PLC 不会自动报警，建议后续启用 `Simple diag` 并在程序里监视。
7. **安全**：远程 DO 只用于普通控制；急停/安全回路不得经由无线远程 IO，需硬线安全链并人工评审。
8. **变量名含空格**：`EXW1-RDM _1 DIB` 等变量名带空格与连字符，SCL 中引用需加双引号；建议后续规范命名。
