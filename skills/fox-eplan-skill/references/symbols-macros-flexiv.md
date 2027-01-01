# 国兴农补苗项目：符号与宏使用实证（FLEXIV / EPLAN 2022.0.3）

> 实证对象：`C:\Users\Public\EPLAN\Data\项目\FLEXIV\国兴农补苗项目.edb`（52 页，`.elk` 指向 `.edb`，版本 14.0）。
> 探针方式：只读复制到 `C:\EplanMCP\work\probe_fx` 后，用 EPLAN API 打开副本读取；**原工程与宏库文件均未修改**。
> 用途：在给同类项目新增/修改符号、复用宏、排查 PLC I/O 配对时作为事实依据。所有数量均为 API 实测值（2026-12-30）。

## 1. 工程基线

| 项 | 实测值 |
| --- | --- |
| 页数 | 52 页：标题页 1、预规划 1（AA-02）、目录 2（AB-01/02）、多线原理图 29、端子图表 4（T1-01…04）、箱柜清单 3（T4-01…03）、连接列表 6（T2×3 + T3×3）、安装板布局 6（T6-01…06） |
| 工程内符号库（全部随工程嵌入 `.edb`，不是全局库引用） | `SPECIAL`、`SPECIAL_en_US`、`IEC_symbol`、`IEC_single_symbol`、`GRAPHICS`、`GRAPHICS_en_US`、`MY_symbol`、`MY_symbol_00` |
| 宏根目录 | `C:\Users\Public\EPLAN\Data\宏\CASC`（工程引用的相对路径都相对此目录） |
| 宏搜索范围（必读） | 宏分布在整个宏库树（= EPLAN「插入中心 > 开始 > 窗口宏/符号宏」树）：顶层文件 + 全部厂商/类别子目录（实测 `3D宏`96、`A-B`3313、`ABB`4、`Demo`6、`DIN EN 60715`9、`ESS_Macro`171、`HAR`5、`INOVANCE`2、`LAPP`1、`Macros.mdb`48、`MEAN WELL`16、`meanwell`6、`Mitsubishi`61、`MURR`16、`MWP`8、`MY MACRO`89、`OS_ESS`22、`P8 Tutorial`15、`PILZ`1（仅 `PNOZ\710001.ema`）、`Puls`122、`PXC`86、`Rittal`3128、`SCHUNK`146、`SEW`2、`SICK`1、`Siemens`2312、`WAGO`5、`Weidmueller`9、`原理图宏`4、`常规`25、`部件图形宏`39 + 顶层 `3dtest.ema` 等）。判缺失前必须对整棵 `Data\宏\CASC` 递归搜索，再扩到 `Data\宏`、`Data\模板`、`C:\Users\Public\EPLAN`、`C:\ProgramData\EPLAN`，并与插入中心树核对 |
| 自定义宏目录 | `C:\Users\Public\EPLAN\Data\宏\CASC\MY MACRO` |
| 西门子标准宏目录 | `...\宏\CASC\Siemens\Drive_Technology\SINAMICS\`、`...\Siemens\Automation_Systems\S7-1200\`、`...\S7-200 SMART\` |
| 功能对象总量 | 33 个逻辑页共约 1800 个功能（`page.Functions`）；其中 **897 个**带 `FUNC_MACRO`（来自 16 个宏文件、分布 24 页） |
| 放置对象类型（`AllPlacements`） | PlaceHolderText 5089、Line 4889、ViewPart 959、Arc 704、Function 571、ReportBlockReference 515、ConnectionDefinitionPoint 509、SymbolReference 496、Terminal 458、Rectangle 454、Text 413、PolyLine 355、BoxedDevice 139、InterruptionPoint 117、Group 92、Cable 86、StrandConnector 68、Image 56、BusTerminal 20、Block 16、PLC 15、LocationBox 12、Plug 2 |

**怎么读这些数据（复现探针）**

1. `new ProjectManager().OpenProject(elk路径)` 打开临时副本（不要直接开原工程）。
2. `project.Pages` 取页；`page.Functions` 取功能；`page.AllPlacements` / `AllFirstLevelPlacements` 取所有/顶层放置对象。
3. 判宏来源：`f.Properties.FUNC_MACRO`（非宏对象读取会抛 `EmptyPropertyException`，必须 try/catch 当空跳过）。
4. 判符号：`f.SymbolVariant.SymbolLibraryName` / `.SymbolName` / `.VariantNr`。
5. 判功能类型：`f.FunctionDefinition.Name`（`MultiLangString`，按 `;` 切分取 `zh_CN@` 段）。
6. 宏文件：`f.Properties.FUNC_MACRO` 为相对 `宏\CASC` 的路径；`Command` 用 `WindowMacro`/`MacroEntry` 类可继续深挖（`MacroEntry` 在 API 中存在且继承 `Placement`，本工程未单独出现 `MacroEntry` 对象实例，宏来源记录在 `FUNC_MACRO`）。

## 2. 本工程自定义符号 `MY_symbol`

`MY_symbol` 共 28 个符号；**实际用到 4 个**，其余为历史/预留。

| 符号名（`SymbolName`） | 功能定义（`FunctionDefinition`） | 实例数 | 所在页 | 用法（实测） |
| --- | --- | --- | --- | --- |
| `PLC_OUT` | PLC 连接点, 数字输出 | 40 | D1-01、D2-01、D3-01、D4-01、E1-01、H2-01 | 多线原理图上代表 PLC 输出通道；功能名直接等于 PLC 总览通道全名，如 `=EFS+EC-A5-01K51:2`（阀岛、机器人和报警灯输出） |
| `PLC_in` | PLC 连接点, 数字输入 | 22 | B1-01、B2-01、H1-01、H3-01、H5-02 | 多线原理图上代表 PLC 输入通道；功能名如 `=EFS+EC-A5-01K51:4`（传感器/按钮/门锁反馈） |
| `Position switch` | 传感器, 可变 | 8 | B1-01、B2-01 | 传感器页每页 4 只：`-B1-01B21/B31/B51/B61`、`-B2-01B21/B31/B51/B61`（注意函数名带前导 `-`，历史遗留写法） |
| `明纬 SDR/EDR 开关电源`（名称末尾含一个空格） | 整流器, 可变 | 1 | A0-04 | 直流控制电源 `=EFS+EC-A0-04T21` |

未使用的 `MY_symbol` 符号（24 个，保留但不建议主动使用）：
`SI_MOTO1`、`ACfilter`、`MainSwitch`、`PLC_SI_OUT`、`PLC_SI_IN`、`M_PW_SUPPLY`、`LAMP_24V`、`Murr_distributor`、`Pressure switch`、`Temperature switch`、`单轴驱动模块`、`双轴驱动模块`、`MCP483 Keyboard`、`24v开关电源`、`SMC20`、`TCU`、`电抗（非调节型电源用）`、`Valves`、`PROFISAFE_INPUT`、`PROFISAFE_OUTPUT`、`QDQ1-39/24型驱动器`、`WDD65S-2A 可变电阻`、`双层端子 带鞍型跳线A`、`XU2`。

`MY_symbol_00`（21 个符号）本工程**0 次使用**（历史/备份库：含 `KM`、`接地端子`、`电源模块`、`无抱闸伺服电机`、`含抱闸伺服电机`、`主轴电机`、`接头`、`接头2`、`灭弧器`、`NCU710.3`、`PLC输入点`、`接地`、`PROFISAFE_OUTPUT` 等）。

### 2.1 `PLC_in` / `PLC_OUT` 关键观察与操作规则

- 两者功能定义分别是「PLC 连接点, 数字输入/输出」，与西门子模块宏在 A5-01/A5-02 生成的 `Terminal` 通道对象形成总览 ↔ 多线的对应关系（例：B1-01 的 `=EFS+EC-A5-01K51:4` ↔ 总览侧同名通道）。
- **新增 I/O 仍必须走 SKILL.md 流程 A 的 A2 GUI 复制已配对的同类型符号**：输入复制 `PLC_in`，输出复制 `PLC_OUT`；不要用 API 新建符号对象或普通线条代替。
- 实测在 B1-01 等页的 `PLC_in`/`PLC_OUT` 功能上读取 `FUNC_PLCADDRESS`、`FUNC_PLCDATATYPE`、`FUNC_PLCCHANNEL_DESIGNATION_MANUAL`、`FUNC_MAINCROSSREFERENCE`、`FUNC_PLCPAIRCROSSREFERENCE`、`FUNC_ISPLACEDIN_OVERVIEW` 均为空（该工程把地址/配对信息放在总览侧通道对象上；不代表可以省略地址）。结论：**验收必须两侧都读**——多线符号 + A5-01/A5-02 总览通道，按 SKILL.md 流程 A 的 A3 字段断言为准；仅看符号页字段会误判。
- 修改设备标识时保持 `A5-01Kxx` 前缀不变（PLC 设备），仅改通道号/地址/连接点描述/功能文本（见 SKILL.md 流程 A 的 A2）。

## 3. 标准库 `IEC_symbol` 实际用到的符号（按功能归类）

| 功能类 | 符号（变体）→ 功能定义 | 次数 |
| --- | --- | --- |
| 端子（带鞍形跳线） | `X2_1` v0 端子 2 连接点 65；`X2_1` v2 26；`XT3_2` v6 端子 4 连接点 55；`XT3_2` v1 PE 端子 5；`XT3_2` v2 4；`XT3_2` v0 2；`XT4OL_2` v2 端子 4 连接点 8；`XT4OL_2` v6 N 端子 2；`XT2_2` v0 3；`X1_B` v2 2；`X` v0 PE 端子 1 | 约 113 |
| 断路器/开关 | `FA1` v0 断路器 5；`FA2_2` v0 两极断路器 1；`Q22` v0 开关两极常开 1 | 7 |
| 线圈/触点 | `K` v0 线圈（常规/主回路分断）3；`SL` v0 常开主触点 3；`W2` v0 转换辅助触点 2；`OMW` v0 常闭辅助触点 1 | 9 |
| 按钮/指示 | `SSA` v0 按钮常开 4；`SONOT2` v0 按钮常闭 1；`HLED` v0 灯单个 2 | 7 |
| 其他 | `SLSDC_ST` v0 光栅发射器 8；`G23` v0 整流器可变 8；`XU_2` v0 带 PE 插座 2；`XBS` v0 公母插针 2；`M2AIRDC` v0 单线圈电机无 PE 1 | 21 |

## 4. 系统库 `SPECIAL` 与图形库 `GRAPHICS`

- `SPECIAL` 库（高度最高，全部由 EPLAN 自动生成/系统使用，**不要手工插入**）：
  `CDPNG` 286（芯线/导线连接点）、`CDP` 223（跳线/一般连接）、`DCPNG` 156、`DC` 139（黑盒）、`CABDL` 86（电缆定义）、`DCP2` v0 80 + v2 64、`DCPNG5` 60、`PLCCPNG` v3 42（数字输出 PLC 连接点）+ v1 30（数字输入）、`DCPOL` 36/24/24/7、`DCP` 25/12、`DCPNG` v2 24 + v3 8、`PLCBCP` 18（总线电缆连接点）、`PLCC` 15（PLC 盒子）、`PLCCPP` 15/6/0、`PLCCP` 2、`NWBCPP` 2/0。
- `GRAPHICS` 库 189 个定义中只用到 **6 个端子外形符号**（均为 `图形` 功能，仅在端子图表页 T1-01…04，名称 `=+` 不带设备标识）：
  | 图形符号 | 次数 | 页 |
  | --- | --- | --- |
  | `PXC-2pin-厚度5.2` | 91 | T1-01…04 |
  | `PXC-4pin-厚度4.2` | 26 | T1-01…04 |
  | `PXC-4pin-厚度4.2-N` | 4 | T1-01 |
  | `PXC-4pin-厚度4.2-PE` | 3 | T1-01 |
  | `PXC-2pin-厚度5.2-N` | 2 | T1-01 |
  | `PXC-2pin-厚度5.2-PE` | 1 | T1-01 |
  - 作用：端子图表里画出菲尼克斯（PXC）端子外观；**不是逻辑端子**，逻辑端子仍是原理图页的 `IEC_symbol|X2_1/XT3_2/XT4OL_2` 等。
  - 同系列其它 PXC 图形符号在库里存在（如 `XSTD_100…`），但本工程未用。

## 5. 宏使用清单（16 个宏，897 个功能对象）

宏文件路径相对 `C:\Users\Public\EPLAN\Data\宏\CASC`。`FUNC_MACRO` 记录在**每个**由宏展开的功能/对象上；一个宏可同时生成黑盒（`BoxedDevice`）、端子（`Terminal`）、`PLC`、`BusTerminal`、`Plug`、`Function` 等。

| # | 宏文件（`FUNC_MACRO` 值） | 类型 | 功能数 | 使用页 | 生成内容/用法（实测命名示例） | 宏文件在盘 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | `MY MACRO\阀岛.ema` | 窗口宏 | 212 | D1-01、D2-01、D3-01、D4-01 | 每页一个阀岛：黑盒 `Q11` + 接插件 `Q11-X:1…25` 等；各页设备名分别 `=EFS+EC-D1-01Q11`…`D4-01Q11` | **缺失**（盘上仅有 `阀岛接口.ema`，不同名） |
| 2 | `Siemens\Drive_Technology\SINAMICS\6SL3210-5FB10-xUFx_2D_.ema` | 窗口宏 | 197 | A2-01、C1-10、C1-20、C1-30、C2-10、C2-20、C3-10、C4-10、C4-20、H1-01 | V90 驱动 `K11`：电源 L1/L2/L3/PE、电机 U/V/W/PE、制动电阻 R1/R2、DCP、STO+/STO1/STO2、+24V/M、X150 P1/P2；网络端口对象还出现在 A2-01、H1-01 的 LAN/PN 网络端口上 | 在 |
| 3 | `MY MACRO\SVLEC 12端口 PNP 981210.ema` | 窗口宏 | 162 | A6-01、B1-01、B2-01、B2-05、H5-02 | 12 端口 M8 分配器：主设备 `X21`（或页内对应 `X…`）+ 端口黑盒 `X0…X11`（每口引脚 `:1/:3/:4`）+ `+/-` 电源脚 | 在（2026-08-26 修改） |
| 4 | `MY MACRO\GUGAO 电机.ems` | 符号宏 | 60 | C1-10、C1-20、C1-30、C2-10、C2-20、C3-10、C4-10、C4-20 | 伺服电机 `M21`：动力 `M21-PW`（U/V/W/PE）、`M21:ENCODER`、抱闸 `M21-BRK`（BK+/BK-；仅带抱闸页生成） | 在 |
| 5 | `MY MACRO\PLC_io_list.ems` | 符号宏 | 58 | A5-02 | 生成 PLC 通道端子对象 `A5-01K31:x`、`A5-01K51:x`（数字输入/输出），用于 PLC I/O 总览清单页 | 在 |
| 6 | `MY MACRO\安全门锁.ems` | 符号宏 | 56 | H3-01 | 一次生成 8 只安全门锁开关：`B21/B41/B51/B71` 与 `B22/B42/B52/B72`，每只含 `11-12 / 21-22 / 33-34` 三组触点 | 在 |
| 7 | `MY MACRO\4芯 M12转M8 Y型连接器.ems` | 符号宏 | 48 | B2-05 | 4 个 Y 型连接器：`X11/X31/X51/X71`，每个 `X0`（M12 进）+ `X1/X2`（2×M8 出），每口 1/3/4 脚 | 在（2024-03-06） |
| 8 | `MY MACRO\SVLEC 8端口 PNP 980810.ema` | 窗口宏 | 34 | H5-01、H5-02 | 8 端口 M8 分配器 `X22` + `X0…X7` 端口 + `+/-` | 在（2026-08-26） |
| 9 | `Siemens\Automation_Systems\S7-1200\6ES7222-1HH32-0XB0.ema` | 窗口宏 | 18 | A5-01、A5-02 | S7-1200 8×继电器输出模块对象（通道名 `A5-01K61:x`） | 在（2023-11-20） |
| 10 | `MY MACRO\GUGAO 6 AXIS CONTROL.ems` | 符号宏 | 16 | A2-01 | 交换机/控制盒 `A21` 的 8 个网口 `A21-P1…P8`（黑盒+连接点） | 在（2017-11-05） |
| 11 | `Siemens\Automation_Systems\S7-1200\6ES7223-1BL32-0XB0.EMA` | 窗口宏 | 11 | A5-01 | S7-1200 16DI/16DO 模块对象（含电源、PE 端子） | 在（2020-09-22） |
| 12 | `Siemens\Automation_Systems\S7-200 SMART\6ES7288-1ST40-0AA0.ema` | 窗口宏 | 10 | A5-01 | S7-200 SMART CPU ST40 对象（`A5-01K31` PLC 盒子、电源端子、I/O 端子） | 在（2024-08-14） |
| 13 | `MY MACRO\IO点.ems` | 符号宏 | 8 | A2-01 | 网络 IO 黑盒点：`C1-10K11`、`C1-20K11`、`C1-30K11`、`C2-10K11`、`C2-20K11`、`C4-10K11`、`C4-20K11` 等（V90 的 PROFINET 接入点） | 在（2022-03-18） |
| 14 | `MY MACRO\2PIN 对插接头.ema` | 窗口宏 | 3 | H4-01 | 插头 `=EFS+EXT.JB-H4-01X21`（`Plug` + 黑盒 + 引脚 1/2），带 `+EXT.JB` 结构前缀 | **缺失** |
| 15 | `MY MACRO\5pin 对插接头.ems` | 符号宏 | 2 | A2-01 | `A2-01A21:V1+`、`:V1-` 电源接入点 | 在（2020-05-31） |
| 16 | `Siemens\Automation_Systems\S7-1200\6ES7214-1AG40-0XB0.EMA` | 窗口宏 | 2 | A2-01 | 单个 `PLC` 盒子 `=EFS+EC-A5-01K31` + 1 个总线端口（网络拓扑页示意用） | 在（2021-01-19） |

> 统计口径：按 `page.Functions` 逐页统计 `FUNC_MACRO` 非空的功能对象；同一功能的 `Placement` 属性读取会得到相同值（`P:FUNC_MACRO`），不要重复计数。`FUNC_MACRO` 抛出 `EmptyPropertyException` 的是非宏对象（33 页均有），须忽略。

### 5.1 宏使用模式（从本工程提炼）

1. **一页多宏、按功能页分组**：阀岛页 D1–D4 各放 1 个 `阀岛.ema`；伺服页 C1-10…C4-20 各放 1 个 V90 宏 + 1 个 `GUGAO 电机.ems`；分配器/门锁/Y 型连接器同理一页 1 个宏。新项目复用这类页时，直接沿用对应页的宏组合即可。
2. **设备标识随所在页前缀生成**：同一宏放不同页得到不同设备名前缀（`=EFS+EC-D1-01Q11` … `D4-01Q11`；`C1-10M21` … `C4-20M21`）。放置后先核对结构标识/页前缀是否自动正确（例如 `C2-20?M21` 带 `?` 的就是未填好/异常，见 §7）。
3. **宏 + 自定义 PLC 符号配合**：阀岛/电机/门锁页除宏本身外，阀线圈/输入反馈用 `MY_symbol PLC_OUT` / `PLC_in` 单独放置（这些符号对象**没有** `FUNC_MACRO`），与 A5-01/A5-02 总览通道配对；不要把 PLC I/O 点也做进宏里去改。
4. **网络页复用端口对象**：A2-01 网络拓扑由 `GUGAO 6 AXIS CONTROL.ems`（交换机 8 口）+ `IO点.ems`（7 台 V90 接入点）+ `5pin 对插接头.ems`（电源）+ S7-1214 宏（PLC 盒子 + 总线口）+ V90 宏端口对象组成，设备标识包括 `=EFS+EXT-A2-01A51`（EXT 结构）。
5. **符号宏（`.ems`）在本工程中同样以 `FUNC_MACRO` 记录**，不要以为只有 `.ema` 才是宏；`.ems`/`.ema` 都通过 `插入 > 宏` 或宏导航器调用。
6. **`FUNC_MACRO` 是相对路径**：值形如 `MY MACRO\阀岛.ema`、`Siemens\Automation_Systems\S7-1200\6ES7223-1BL32-0XB0.EMA`（大小写敏感于真实文件名），相对 `宏\CASC` 解析。

## 6. 操作入口

通用符号/宏的复用、插入、缺失判定步骤统一见 `SKILL.md` 工作流 B（B2/B3）；本工程特有的风险与注意点集中在 §7，不在本文重复。

## 7. 本工程实测的坑与风险（修改/新增时先看）

| 编号 | 发现 | 影响 / 处理 |
| --- | --- | --- |
| M-1 | `MY MACRO\阀岛.ema` 与 `MY MACRO\2PIN 对插接头.ema` 被工程引用，但**全库递归搜索后仍缺失**（整棵 `Data\宏\CASC` 仅见不同名 `阀岛接口.ema`；2PIN 在 `C:\Users\Public\EPLAN`、`C:\ProgramData\EPLAN` 均无同名文件） | 无法从库重新插入或更新这两个宏；不要改名硬套。已放置实例继续可用；新页复用需找原文件或经确认的等价宏 |
| M-2 | 部分电机实例设备名含 `?`：`=EFS+EC-C2-20?M21-PW`、`C3-10?M21`、`C4-20?M21` 等 | 宏占位符/页前缀未清理；**复用宏时不要复制这些带 `?` 的实例**，从干净实例（如 `C1-10M21`）复制，放置后检查功能名 |
| M-3 | `Position switch` 实例名带前导 `-`：`-B1-01B21` 等 | 与现行“设备标识不加前导 `-`”规范不一致；新增时按规范写成 `B1-01B21`，不要沿用旧写法 |
| M-4 | `2PIN 对插接头.ema` 生成的插头带 `=EFS+EXT.JB-H4-01X21` | 宏自带 `+EXT.JB` 结构；插入到其它页/柜时先确认结构标识是否符合目标，不要盲改 |
| M-5 | `MY_symbol` 的 `PLC_in`/`PLC_OUT` 实例上 `FUNC_PLCADDRESS` 等字段为空 | 地址与配对信息在总览通道对象；校验必须两侧都查；别因符号侧字段空就断言未配对/已配对 |
| M-6 | `MY_symbol|明纬 SDR/EDR 开关电源 ` 名称尾部有空格 | API 按名称精确查符号时必须带尾部空格（或按 Trim 后匹配）；改名会破坏引用 |
| M-7 | 宏路径大小写混杂（`6ES7223-1BL32-0XB0.EMA`、`6ES7222-1HH32-0XB0.ema`） | API/脚本按 `FUNC_MACRO` 原值匹配，不要 ToLower 后比较路径 |
| M-8 | `SPECIAL` 符号数量极大（CDPNG 286、CDP 223 等） | 统计“用了多少符号”时先排除 `SPECIAL`（系统自动），否则掩盖自定义符号的真实使用；`GRAPHICS` 图形符号也单列，不与逻辑符号混算 |
| M-9 | `MY_symbol_00` 21 个符号全未使用；`MY_symbol` 28 个中仅 4 个使用 | 勿误用旧库；新增符号前先查 `MY_symbol` 是否已有同功能定义 |
| M-10 | 宏文件修改时间跨度大（2017–2026），`SVLEC` 宏 2026-08-26 更新过 | 复用前核对宏版本/更新时间与工程放置时间；团队共享宏库时先备份 `MY MACRO` 整个目录 |

## 8. 数量与交付核对清单（符号/宏维度）

- [ ] 打开副本后页数 = 52（含 T4-03、T6-04…06、AB-02、A5-02、B2-05、C4-10/20）。
- [ ] `FUNC_MACRO` 非宏对象读取异常已捕获；按宏名分组计数：阀岛 212、V90 197、SVLEC12 162、GUGAO 电机 60、PLC_io_list 58、安全门锁 56、Y 型 48、SVLEC8 34、S7-1222 18、6AXIS 16、S7-1223 11、S7-200 CPU 10、IO点 8、2PIN 3、5pin 2、S7-1214 2（合计 897）。
- [ ] 自定义符号计数：`PLC_OUT` 40、`PLC_in` 22、`Position switch` 8、`明纬…电源` 1。
- [ ] `GRAPHICS PXC-*` 仅出现在 T1-01…04，合计 127 个；不把它们当逻辑端子。
- [ ] 新增/修改后：无新增 `?` 设备名、无新前导 `-` 名称、无新增缺失宏引用；宏框/引脚未丢；必要时对照 SKILL.md 流程 A 的 A4–A5 做 Standard 与还原校验。

## 9. 原始证据文件（宿主机）

- `D:\TRAE CN\Eplan_Work\eplan-mcp\exchange\probe_flexiv.txt`：页清单、对象类型统计、符号计数、宏清单（原始 API 输出）
- `D:\TRAE CN\Eplan_Work\eplan-mcp\exchange\probe_flexiv2.txt`：`MY_symbol` 28 + `MY_symbol_00` 21 符号表、各页自定义符号/宏样例、功能定义统计
- `D:\TRAE CN\Eplan_Work\eplan-mcp\exchange\probe_flexiv3.txt`：符号→功能定义映射（全库）、自定义符号实例、宏样例、PlaceHolderText 分页统计
