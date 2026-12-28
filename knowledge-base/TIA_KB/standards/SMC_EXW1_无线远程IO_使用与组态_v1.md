# SMC EXW1 无线远程 IO（PROFINET）使用与组态 v1

- 整理日期：2026-12-26
- 资料目录（原件不复制入库，仅提取要点）：`D:\资料_on U\SMC 远程模块\`
  - `DOC1102693.pdf`（35 页）：EXW1-BPNAC1-X10 / EXW1-BENAC1-X10 无线 Base Web 服务器与配对指南
  - `SMC 远程模块\EXW1_EX600-W.pdf`（72 页，样本 C02-28H）：EXW1 / EX600-W 系列选型、型号含义、规格
  - `SMC 远程模块\PCATE31059-6(CN).pdf`：旧款 EX510 网关样本，文本编码无法解析，**未纳入本文**
  - `SMC 远程模块\S-CN-25-332 + 远程无线IO模块+附件.xlsx`：本项目采购清单
  - `V2.43 CC-B NL-II_12_12_2024-*.zip`：PROFINET GSDML（`GSDML-V2.43-SMC-EXW1-BPN-20241212.xml`）
  - `EX9-ZSW-IPC1_V101.zip`：`SMC IP Address Setting Tool`（Base IP 设置工具）
  - `SMC Certificate Generator Setup 2.2.0.0-*.zip`：Base 设备证书生成工具（Web Setting 页需要）
  - `6087fdb6781c807b03cc2ccbc1f09b4b.mp4`：操作演示视频（未提取）
- 相关项目文档：`projects\AGV_TEMP\process\SMC_EXW1_远程IO_PLC程序参考_v1.md`
- 说明：标注「整理者补充」为非原文推导，实施前需实测/人工评审。

---

## 1. 系统构成

```
PC（同网段）── 以太网 ── EXW1-BPNAC1-X10（无线 Base，PROFINET，IP67）
                                   │ 2.4GHz FHSS 无线（SMC 加密，P.I.D 配对）
                                   ├── EXW1-RDM…（无线远程模块，IP20，8DI/8DO）
                                   ├── EXW1-RL…（IO-Link 主站远程）
                                   └── EXA1-…（空气管理/真空单元远程）
PLC（S7-1200/1500）── PROFINET ── EXW1-BPNAC1-X10（GSDML，CC-B）
```

- 基本模块必须与**无线连接器 + 专用无线连接器电缆**组合使用；直接装无线连接器时需无线连接器罩。
- 基本模块自带安装板 `EXW1-AB4` 和 1 个 M12 防水盖。
- 无线特性（EXW1 小型）：2.4GHz ISM 2403~2481MHz，FHSS 跳频，事件通信，通信距离约 100m（环境相关），V2.0 协议 1Mbps/2ms、V1.0 250kbps/5ms；EX600-W 模块型约 10m。
- 干扰对策：**F.C.S.**（Frequency Channel Select）可选频率通道 E：5~79ch、N：15~79ch（按国家/地区）；默认 79ch 跳频。

## 2. 本项目实际型号（来自采购 xlsx）

| 物料 | 型号 | 数量 | 说明（按样本型号规则解码） |
|---|---|---|---|
| EXW1 无线基本模块 | `EXW1-BPNAC1-X10` | 1 | B=基本模块；PN=PROFINET；A=M12 接头；C=无线连接器；1=支持 OPC UA。`-X10` 后缀样本未列出，应为套装/特定订货号（**不确定**） |
| EXW1 无线远程模块 | `EXW1-RDMPE3AN` | 1 | R=远程；D=数字；M=输入输出；P=PNP；E3=e-CON 8 入/8 出；A=内部天线；N=频率通道 N（15~79ch） |
| 无线连接器电缆 | `EXW1-AC1-X1` | 1 | 300mm 专用电缆（另有 AC001-SAPU 100mm、AC030-SSPS 2950mm） |
| 无线连接器 | `EXW1-A11N` | 1 | 无线连接器，N 通道（采购表写作 `EXW1-A1 1 N`） |
| e-CON 接头 | `ZS-28-CA-5` | 10 | 远程模块 e-CON 4-pin 接线用 |

### 2.1 EXW1-RDMPE3AN 规格（EXW1-RD□□E□ 系列，P.23）

| 项 | 规格 |
|---|---|
| 点数 | 输入 8 点 + 输出 8 点（2 点/接头） |
| 形式 | PNP（−COM） |
| 接头 | e-CON（4-pin 插孔） |
| 电源 | US1（控制/输入）DC24V±10%；US2（输出）DC24V±10%；US1-US2 内部绝缘；内部消耗 ≤100mA |
| 输入 | ON 电流 Typ.5mA / OFF ≤2mA；ON 电压 ≥11V / OFF ≤5V；传感器供给 0.3A/接头、1A/单元；过流保护/检测 |
| 输出 | 最大 0.3A/点、2A/单元；过流保护/检测 |
| 防护/温度 | IP20；−10~50℃；CE/UKCA；约 130g |
| 通信 | SMC 加密协议；EXW1 基本模块间可选 V2.0/V1.0；FHSS；100m |

### 2.2 EXW1-BPNAC1 规格（P.22）

| 项 | 规格 |
|---|---|
| 协议 | PROFINET IO，Conformance Class B |
| 速率 | 100Mbps |
| 配置 | GSDML 文件 |
| 占有域 | MAX 10464 点 / 10464 点（1308 byte） |
| 功能 | FSU（快速启动）、MRP、System redundancy S.2、WEB 服务器、OPC UA |
| 防护/电源 | IP67；DC24V；约 150g |

## 3. 无线配对（DOC1102693 第 4 节）

> 前提：Base 与 Remote 双方同时处于配对模式；配对通过 Base 的 Web 服务器完成。

### 3.1 远程模块进入配对模式

| 型号 | 操作 |
|---|---|
| `EXW1-RLx`（IO-Link 远程） | 上电 → 长按 FN（配对按钮）>2s → W-NS 橙灯闪烁时松开 → **8s 内**再按 FN 一次 → W-NS 红/绿交替闪 = 配对模式（超 8s 自动退出） |
| `EXA1-xx-SA`（空气管理远程） | 上电 → 打开 DIP 盖 → Setting 1 第 4 位先置 OFF 并重新上电 → 第 4 位执行 `OFF→ON→OFF→ON` → ST/SA LED 闪烁 = 配对模式 |
| `EXW1-RDM…`（本项目数字 IO 远程） | **DOC1102693 未覆盖**，需查 EXW1-RD 系列手册（**不确定**；通常为 FN 按钮或 DIP 进入配对，需实测） |

### 3.2 Base 侧配对步骤

1. PC 与 Base 同网段，浏览器输入 Base IP（示例 192.168.0.16）。
2. 登录：`Administrator`（读写，密码 `admin`，配对/参数修改必须用）或 `Monitor`（只读，免密码）。
3. 左侧 `Setting` → `Wireless Pairing Mode` 显示 `Normal mode` → 点击 `Change mode` → `Notice` 点 OK → Base 自动重启并进入 `Pairing mode`（产品 LED 闪烁）。
4. 重新登录 Administrator → 进入 `Remote Pairing` 页面：`Free remote` 列出处于配对模式的远程。
5. 为 `Free remote` 选择**未占用**的无线通道（下拉框只显示空闲通道）。
6. 按住远程图标拖入 `Remote registration` 区域 → 点击 `Save` 保存。
7. 回到 `Setting` → `Change mode` 切回 `Normal mode` → OK → 重新登录，首页应列出已配对的 Remote 及其通道号。

### 3.3 远程参数查看/修改

- 首页左侧导航选中某个 Remote → 右侧显示其无线通道、型号及设置页签（`I/O process data`、`System parameter`、`SIO parameter`、`IO-Link port` 等，随型号不同）。
- 修改参数必须以 `Administrator` 登录（否则下拉框灰色）→ 选值 → `Write parameter`。
- 常用系统参数（EXW1 远程）：US1/US2 欠压检测、短路检测、AD 更新时间、**总线故障时输出状态**、**RF 超时输出状态**、各点保持/清零/用户值、输入滤波等。
- Base 的 `Setting` 页仅在「Administrator + Base 已加载有效设备证书」时显示；证书用 `SMC Certificate Generator` 生成并加载（DOC1056928）。

## 4. 诊断与调试工具

| 手段 | 说明 |
|---|---|
| LED | Base/Remote 的 LED 指示无线状态与接收电波强度等级（绿灯 1Hz/2Hz、红灯/橙灯闪 = 未连接对应协议版本、灯灭 = 未注册） |
| Base Web 服务器 | 输入输出监测、设定、事件、无线日志；可下载 CSV 日志（重试次数、RSSI、报警时间戳、远程模块编号） |
| PLC 诊断信号 | Base 的 PROFINET 诊断模块（槽 1）可输出系统诊断字；GSDML 可选 `No diag`(0B) / `Simple diag`(4B 输入) / `Detailed15/31/63`（更多字节，含各远程连接状态位） |
| IO Configurator（NFC） | 用 NFC 读写器非接触设定 Base 通信参数、IO 点数、配对、IO 监控、诊断监控（SMC 官网下载） |
| SMC IP Address Setting Tool | `EX9-ZSW-IPC1_V101.zip`，设置/搜索 Base IP |

## 5. TIA Portal PROFINET 组态步骤（整理者补充，按 GSDML 提取）

### 5.1 GSDML 关键信息（`GSDML-V2.43-SMC-EXW1-BPN-20241212.xml`）

| 项 | 值 |
|---|---|
| VendorID / DeviceID | `0x0083`（SMC Corporation）/ `0x001E` |
| DAP / DNS 兼容名 | `EXW1-BPN` |
| 认证 | Conformance Class B，Netload Class II，RT_CLASS_1，S2 冗余 |
| 最小设备间隔 | MinDeviceInterval = 32 |
| 最大 IO | 输入 1500 byte / 输出 1500 byte |
| 槽位 | 槽 1 固定：诊断模块（`ID_MODULE_DIAGNOSTICS`）；槽 2..64：远程模块 |
| 远程模块 `EXW1-RDM` | ModuleIdent 0x100C0000，子模块：Digital Input `Unsigned8`（**1 byte 输入**）+ Digital Output `Unsigned8`（**1 byte 输出**） |
| `EXW1-RDX` / `EXW1-RDY` | 0x100D0000 / 0x100E0000：2 byte 输入 / 2 byte 输出（16 位） |
| 其它模块 | EXW1-RAX 模拟、EXW1-IOL、EXW1-RDM/RDY M12 型（G3C/G4C）、EXA1-20/30/40/60-SA、DUMMY 等 |
| 参数记录 | 远程参数 Index 0xFF（更新使能、电源、故障/空闲/RF 超时输出行为等）；子模块参数 Index 0x3BFF |

### 5.2 步骤

1. TIA → 选项 → 管理通用站描述文件（GSD）→ 从 `V2.43 CC-B NL-II_12_12_2024-*.zip` 安装 GSDML。
2. 网络视图添加设备：`EXW1-BPN`（SMC）。
3. 设备视图槽 1 选诊断模块（不需要诊断选 `No diag`；需要 PLC 监视选 `Simple diag` 等）。
4. 槽 2 添加远程模块 `EXW1-RDM`（对应实际远程型号；本项目为 EXW1-RDM 系列 8DI/8DO → 1 byte in + 1 byte out）。
5. 设置 PROFINET 设备名（如 `EXW1-BPN`）与 IP（与 Base 实际 IP 一致，可用 IP Setting Tool 改 Base IP）；设备名需通过「分配设备名称」写入 Base。
6. 记录/指定 I/O 起始地址（例如 I 110.0~110.7、Q 110.0~110.7），与 PLC 程序符号一致。
7. 编译硬件 → 下载硬件组态到 PLC（**只允许下载到 PLCSIM 或经人工确认后由人在 TIA 操作，禁止自动下载真机**）。
8. 在 Base Web 页面确认已配对远程、通道号正确；TIA 在线看 IO 状态。

> ⚠ 注意：`AGV TEMP` 工程当前**并未**配置 EXW1 设备（详见项目文档），需按上述步骤补齐后 %IB110/%QB110 才有效。

## 6. PLC 侧程序模板（整理者补充，源自 AGV TEMP 的 FB116 做法）

**思路**：每个远程模块占 1 个输入字节 + 1 个输出字节；用一个小 FB 做「Bool 数组 ↔ Byte」互转，便于 HMI/逻辑按位访问。

### 6.1 数据块（全局 DB，例：DB111）

```
DI : Array[0..7] of Bool;   // 远程 DI0..DI7
DO : Array[0..7] of Bool;   // 远程 DO0..DO7
```

### 6.2 转换 FB（AGV TEMP 中为 `116_BYTEtoDO_DItoBYTE`，LAD 两段）

```scl
// 接口
// Input : DO_PLC : Array[0..7] of Bool; DI_Byte_SMC : Byte
// Output: DO_Byte_SMC : Byte;           DI_bit_PLC : Array[0..7] of Bool

// 输出：位 → 字节
DO_Byte_SMC := 0;
FOR #i := 0 TO 7 DO
    IF #DO_PLC[#i] THEN
        #DO_Byte_SMC.#i := TRUE;   // SCL 不能动态位寻址，需用 CASE 或 LAD 固定写 %X0..%X7
    END_IF;
END_FOR;

// 输入：字节 → 位
FOR #i := 0 TO 7 DO
    #DI_bit_PLC[#i] := #DI_Byte_SMC.#i;
END_FOR;
```

> 实际工程用 LAD 8 段并列：`DO_PLC[i]` → `DO_Byte_SMC.%Xi` 线圈；`DI_Byte_SMC.%Xi` 触点 → `DI_bit_PLC[i]` 线圈（i=0..7）。SCL 若要动态位，请改用 `CASE` 或 `WORD_TO_BOOL_ARRAY` 类库。

### 6.3 OB1 调用

```
CALL 116_BYTEtoDO_DItoBYTE, DB116
     DO_PLC      := "111_SMC_Remot".DO
     DI_Byte_SMC := "EXW1-RDM _1 DIB"     // %IB110
     DO_Byte_SMC => "EXW1-RDM _1 DQB"     // %QB110
     DI_bit_PLC => "111_SMC_Remot".DI
```

## 7. 调试检查清单

1. 24V 电源 US1/US2 正常；Base/Remote LED 状态正常。
2. Base IP 与 PC 同网段，可打开 Web 页面；确认已配对、通道号不冲突。
3. 确认 F.C.S. 频率通道设置与现场无线 LAN/AGV 避开。
4. TIA 中设备名、IP、槽位模块与实际一致；GSDML 版本与 Base 固件匹配。
5. I/O 地址与程序符号一致（%IB/%QB），在线监控 DI/DO 字节。
6. 检查诊断模块输入字节（如启用 Simple diag）确认各远程在线状态。
7. 断线/掉电恢复测试：确认 RF 超时与总线故障时 DO 的输出行为符合工艺安全要求（参数 0xFF 中配置）。
8. 输出 DO 驱动电磁阀/负载前确认 PNP 接线、公共端 COM、负载电流 ≤0.3A/点。

## 8. 风险与不确定项

1. **EXW1-RDM 的配对进入方法**未在 DOC1102693 中给出（该文档只覆盖 EXA1-xx-SA 与 EXW1-RLx），需查 EXW1-RD 手册或实测。
2. `EXW1-BPNAC1-X10` 的 `-X10` 后缀含义样本未说明（可能为含附件套装），采购/替换时需向 SMC 确认。
3. `PCATE31059-6(CN).pdf` 为旧款 EX510 系列中文样本且文本无法解析，未提取；如现场有 EX510 设备需另找资料。
4. Base Web 的 `Setting` 页需设备证书（SMC Certificate Generator），未加载证书时只能看不能改。
5. 无线远程 IO **不是安全功能**：急停、安全门、安全输出必须走硬线安全回路；本模块 DO 仅用于普通控制，需人工评审。
6. 本文 PROFINET 组态步骤为按 GSDML 推断的通用流程，未在 AGV TEMP 中实际组态验证；首次实施请按 TIA 实际界面核对。
