# PG_粘度测试项目：符号 / 宏 / 图框 / 模板使用实证（FLEXIV / EPLAN 2022.0.3）

> 实证对象：`C:\Users\Public\EPLAN\Data\项目\FLEXIV\PG_粘度测试.edb`（38 页，`.elk` 指向 `.edb`，库版本 14.0）。
> 探针方式：复制到 `C:\EplanMCP\work\probe_pg` 后由 EPLAN API 只读读取；原工程、模板库、宏库均未修改。
> 数据日期：2026-12-30。API 原始输出见文末 §10。

## 1. 工程基线

| 项 | 实测值 |
| --- | --- |
| 页数 | 38 页：TitlePage 1（AA-00）、Planning 1（AA-02）、TableOfContents 2（AB-01/02）、Circuit 24（多线原理图 22：A0-00…H3-10 + 端子图表 T1-01/02）、PanelLayoutCaption 2（T4-01/02）、ConnectionList 5（T2-01…03 单线 + T3-01/02 电缆）、PanelLayout 3（T1-10 端子排布局 + T6-01/02 布局） |
| 逻辑页功能对象 | 约 1100+（含报告页），**273 个功能带 `FUNC_MACRO`**，来自 **14 个宏文件**、分布 16 页（见 §5） |
| 工程内符号库 | `SPECIAL`、`SPECIAL_en_US`、`IEC_symbol`、`IEC_single_symbol`、`GRAPHICS`、`GRAPHICS_en_US`、`MY_symbol`、`MY_symbol_00`（全部随 `.edb` 嵌入） |
| 工程内表单 | `.edb\Form.eod`（648,500 B）保存已嵌入的图框/表格；页面只记录名称（`PAGE_FORMPLOT` / `PAGE_FORMULAR`） |
| 图框库（全局源文件） | `C:\Users\Public\EPLAN\Data\图框\CASC\`：`A3_001 -FLEXIV.fn1`（998,156 B）、`A4_001 -FLEXIV.fn1`（1,017,615 B）等 |
| 表格库（全局源文件） | `C:\Users\Public\EPLAN\Data\表格\CASC\`：`MY_firstpage-A3 - FLEXIV.f26`、`F06_002.f06`、`MY_F18_A4-两列.f18`、`MY_F27_004-V03_A3-sheet.f27` 等 |
| 模板库 | `C:\Users\Public\EPLAN\Data\模板\CASC\`：含同名派生项目模板 **`PG_粘度测试_20250707.zw9`**（43,044,394 B）及通用模板（`IEC_tpl001.ept`、`my_template.ept`、`IEC_bas*.zw9` 等） |

**探针 API 关键点**

- 图框：`page.PlotFrame.Name`、`page.PlotFrame.Size`；对应页面属性 `PAGE_FORMPLOT`（值同 PlotFrame.Name）。
- 表格模板：`page.Properties.PAGE_FORMULAR`（仅封面/目录/报表页有值；电路页为空）。
- 模板：页面属性表里**不存在** `PAGE_TEMPLATE` 类属性；模板以整项目 `.zw9`/页模板 `.ept` 文件形式存于 `Data\模板\CASC`，图框/表格分别以 `.fn1`/`.f06`/`.f18`/`.f27`/`.f26` 存于 `Data\图框`、`Data\表格`。
- 宏：`f.Properties.FUNC_MACRO`（非宏对象抛 `EmptyPropertyException` 须 try/catch）；符号：`f.SymbolVariant.*`；功能定义：`f.FunctionDefinition.Name`（MultiLangString 取 `zh_CN@`）。

## 2. 图框（Plot Frame）使用实测

| 图框名（`PlotFrame.Name` / `PAGE_FORMPLOT`） | 尺寸（API `Size`，mm） | 页数 | 使用页 |
| --- | --- | --- | --- |
| `A3_001 -FLEXIV` | 420.098555 × 297.4905698（A3 横向） | 36 | AA-00、AA-02、AB-01/02、全部 27 张原理图、T4-01/02、T1-10、T2-01…03、T3-01/02、T6-01/02 |
| `A4_001 -FLEXIV` | 297.2 × 224.19896（A4 横向帧） | 2 | 仅端子图表 `T1-01`、`T1-02` |

要点：
- 全局源文件在 `Data\图框\CASC`：`A3_001 -FLEXIV.fn1`、`A4_001 -FLEXIV.fn1`；同目录还有 `A3_001 -FLEXIV_firstpage.fn1`、`A4_001 -FLEXIV EN.fn1` 等变体。
- 本工程封面 AA-00 **不是**用 `_firstpage` 图框，而是普通 `A3_001 -FLEXIV` 图框 + 封面表格 `MY_firstpage-A3 - FLEXIV`。
- 图框名含企业标识后缀（`-FLEXIV`）；同一位置存在 CNTY/NTX/传愈智能等其它后缀版本，改图框前先核对后缀与中英文（`... EN.fn1`）。
- 仅 T1-01/02 端子图表切 A4 图框，其余报表（T2/T3/T4/T6）和布局均沿用 A3 图框。

## 3. 表格模板（Form / `PAGE_FORMULAR`）使用实测

| 表格名（`PAGE_FORMULAR`） | 全局源文件（`Data\表格\CASC`） | 页数 | 使用页 | 用途 |
| --- | --- | --- | --- | --- |
| `MY_firstpage-A3 - FLEXIV` | `MY_firstpage-A3 - FLEXIV.f26`（1,538,363 B） | 1 | AA-00 | 封面（项目/图号/版本信息块） |
| `F06_002` | `F06_002.f06`（26,174 B） | 2 | AB-01、AB-02 | 目录表格 |
| `MY_F18_A4-两列` | `MY_F18_A4-两列.f18`（39,030 B） | 2 | T4-01、T4-02 | 箱柜清单（两列表格） |
| `MY_F27_004-V03_A3-sheet` | `MY_F27_004-V03_A3-sheet.f27`（26,447 B） | 5 | T2-01/02/03（单线连接列表）、T3-01/02（电缆连接列表） | 连接列表表格（A3） |

要点：
- 原理图页（Circuit）、端子排布局 T1-10、布局 T6 只有 `PAGE_FORMPLOT`，没有 `PAGE_FORMULAR`——标题栏信息完全由图框承载，原理图不套表格。
- `MY_F18_A4-两列` 名称含 "A4" 且数值上被套在 A3 图框上（页面仍是 A3_001）；复用其它工程时不要按名称误改成 A4 图框。G 命名与实际幅面不一致，接入新项目前核对表格列宽（详见 §9 风险 F-2）。
- 表格/图框通过页面属性绑定：设置页属性 `PAGE_FORMPLOT`（图框）与 `PAGE_FORMULAR`（表格）即可整页替换；报表页改表格后需按 SKILL 的报表刷新规则只 `Reports().Update(page)`，不要 `Reports().GenerateProject`。
- `Form.eod` 已随工程嵌入，全局同名文件是模板源；修改 `Data\表格`/`Data\图框` 源文件是否会同步到已有工程需以工程内“图框/表格属性”实测对比（保守做法：改完导入/更新工程内模板再核对页面属性与导出 PDF）。
- 工程内存在 `Form.eod`，说明图框/表格可以随 `.edb` 独立携带；交付或迁移到别的机器时不只需要 `.edb`，还要确保目标机有同名全局模板（否则改模板/刷新报表可能找不到源）。

## 4. 自定义符号 MY_symbol（实际用 5 个）

`MY_symbol` 同样 28 个符号（与国兴农补苗工程同库），本工程比补苗工程多用了 `Valves`：

| 符号名 | 功能定义 | 实例数 | 所在页 | 实例名示例 |
| --- | --- | --- | --- | --- |
| `PLC_in` | PLC 连接点, 数字输入 | 18 | A0-06、C1-01、C1-20、C2-01、C3-01、D1-05、H1-01、H3-02、H3-03 | `=EFS+EC-A5-01K31:3`、`:11`、`:12`、`:1`… |
| `PLC_OUT` | PLC 连接点, 数字输出 | 16 | A0-06、C1-01、C1-15、C2-01、C3-01、H2-01、H3-02 | `=EFS+EC-A5-01K31:8`、`:5`、`:6`、`:7`… |
| `Position switch` | 传感器, 可变 | 8 | C1-01、C1-20、C2-01、C3-01、C3-16、D1-05 | `-C1-01B61`、`-C1-20B21/B51`、`-C2-01B61`、`-C3-01B61/B71`、`-C3-16B51`、`-D2-01B21` |
| `Valves` | 阀, 常规, 可变 | 7 | C1-15、C3-15 | `-C1-15V21/V41/V61/V71`、`-C3-15V51/V61/V81` |
| `明纬 SDR/EDR 开关电源 ` | 整流器, 可变 | 1 | A0-04 | `=EFS+EC-A0-04T21` |

- `MY_symbol_00`（21 个符号）本工程仍 **0 次使用**。
- **PLC I/O 全部挂在 `A5-01K31` 一个 CPU 名下**（`=EFS+EC-A5-01K31:x`），不再像补苗工程分 K31/K51/K61 多个设备；输入/输出点直接跨页分布在现场页（驱动器 A0-06/C1-01/C2-01…、传感器页 C1-20/C3-16/D1-05、操作按钮 H1-01/H3-02/H3-03 等）。
- `Valves` 用在 C1-15/C3-15（气动阀页），实例名同样带历史前导 `-`。
- `Position switch` 和 `Valves` 实例名全部带前导 `-`（与“设备标识不加前导 `-`”规范冲突，新项目不要沿用）；其中 `-D2-01B21` 放在 `=EFS+EC/D1-05` 页上，页前缀与设备名前缀不一致，疑为旧版复制遗留（§9 R-3）。
- 与补苗工程一致：`PLC_in`/`PLC_OUT` 的地址/配对字段应按 SKILL.md 流程 A 的 A3 在总览侧核实；不要只凭符号页字段判断。

## 5. IEC_symbol 与 SPECIAL / GRAPHICS

### 5.1 IEC_symbol 使用（节选主要项）

| 符号 | 次数 | 用途/功能定义 |
| --- | --- | --- |
| `XBS` v0 | 68 | 公插针和母插针（驱动/PLC/信号接插件针脚，如 `C1-01X41:1…`、`H3-01X6x`、`H3-03` 等） |
| `XT3_2` v6 | 44 | 端子,带鞍形跳线,4 连接点（多为 N 端子变体按实际功能定义区分） |
| `X2_1` v2 | 39 | 端子,带鞍形跳线,2 连接点（N） |
| `XBS` v2 | 38 | 公插针和母插针（`=EFS+EXT.ACT-C1-01X42:1…` 等带 `+EXT.ACT` 结构） |
| `X1_B` v2 | 9 | 端子,带鞍形跳线,2 连接点 |
| `XT4OL_2` v6 | 8 | 端子,带鞍形跳线,4 连接点（N） |
| `S` v0 | 7 | 常开触点,辅助触点（如 `=EFS+EC-H3-01K21`、`H1-01K51`、`A0-06K21`） |
| `X2_1` v0 / `XT3_2` v2 / `XT3_2` v1(PE) / `XT2_2` / `XT3_2` v0 / `XT4OL_2` v2 / `XT4_2` / `X`(PE) | 6/4/3/3/2/2/1/1 | 端子类 |
| `SSA` v0 | 4 | 按钮,常开触点 |
| `K` v0 | 3 | 线圈（主回路分断/常规） |
| `FA2_2` v0 | 2 | 两极断路器 |
| `SL` v0 | 2 | 常开触点,主触点（`=EFS+EC-A0-06K21`） |
| `XU_2` v0 | 2 | 插座,有 PE,3 连接点 |
| `HLED` v0 | 2 | 灯,单个 |
| `O` v0 / `W2_2` v0 / `W2` v0 / `OMW` v0 | 各 1–2 | 常闭/转换辅助触点 |
| `QLS2_2` v0 | 1 | 两极安全开关（总开关 `=EFS+EC-A0-00S41`） |
| `G23` v0 | 1 | 整流器,可变（`A0-04T21` 同类另有 MY_symbol） |

### 5.2 SPECIAL 与 GRAPHICS

- `SPECIAL`（系统自动，**不可手插**）主要项：`CDP` 197、`CDPNG` 161、`DC` 72（黑盒）、`CABDL` 47（电缆定义）、`PLCCP` 39/20/6（PLC 连接点/电源）、`DCPOL` 36/29/24/12/7/5（设备连接点）、`DCP` 24/6、`DCPM` 12+4、`DCP2` 10/8、`DCPNG` 8、`PLCBCP` 6（总线电缆连接点）、`PLCC` 4（PLC 盒子）、`NWBCPP` 1。
- `GRAPHICS` 仅用于 T1-01/T1-02 端子图表：`PXC-2pin-厚度5.2` 45、`PXC-4pin-厚度4.2` 20、`PXC-2pin-厚度5.2-N` 2、`PXC-4pin-厚度4.2-N` 2、`PXC-2pin-厚度5.2-PE` 1、`PXC-4pin-厚度4.2-PE` 1（合计 71）。
- 统计符号用量时仍须把 `SPECIAL` 单列剔除、`GRAPHICS` 单列。

## 6. 宏使用清单（14 个宏，273 个功能）

宏路径相对 `C:\Users\Public\EPLAN\Data\宏\CASC`；宏搜索范围按 `SKILL.md` B2（整棵 `CASC` 树，完整目录清单见 `symbols-macros-flexiv.md` §1），不要只搜 `MY MACRO`。

| # | 宏文件（FUNC_MACRO 值） | 类型 | 功能数 | 使用页 | 生成内容/设备名示例 | 在盘 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | `MY MACRO\安全门锁.ems` | 符号宏 | 54 | H3-01 | 安全门锁组：`H3-01B51:1/2/3/4/9/10` 等（含双通道/辅助触点） | 在（2018-01-27） |
| 2 | `Siemens\Drive_Technology\SINAMICS\6SL3210-5FB10-xUFx_2D_.ema` | 窗口宏 | 38 | A2-01、C1-10、C3-10、H1-01 | V90 驱动 `K11` 端口/动力端子；网络页与 HMI 页复用 `X150 P1/P2`、`LAN1/NC/LAN` 端口 | 在 |
| 3 | `MY MACRO\恩爵MIL接口继电器模组16P.ems` | 符号宏 | 36 | C1-01、C2-01、C3-01 | 16P 继电器模组接口：`C1-01K21:GND/VCC`、`K21-SIGNAL:DIR+/DIR-/PUL+/PUL-` 等 | 在（2022-03-17） |
| 4 | `MY MACRO\2PIN 对插接头.ema` | 窗口宏 | 30 | C3-15、H3-03、H3-10 | 对插头 `C3-15X41`（1/2、插头体）、`X61`、`C3-15X51` 等成对出现 | **缺失**（盘上无此文件） |
| 5 | `Siemens\Automation_Systems\S7-200 SMART\6ES7288-1ST40-0AA0.ema` | 窗口宏 | 23 | A2-01、A5-01 | S7-200 SMART CPU ST40：`A5-01K31` PLC 盒 + `:1/:2/…/:18/:19/:20` 电源/I/O 端子 | 在 |
| 6 | `PILZ\PNOZ_SIGMA\750104.ema` | 窗口宏 | 18 | H1-01、H3-01 | PNOZ s4（750104）安全继电器：`H1-01K51`（急停）、`H3-01K21`（门锁）含 `:1/:2/:3` 等端子 | **缺失**（全库树递归：插入中心 `PILZ` 目录仅有 `PNOZ\710001.ema`；全盘仅见 750104 的 jpg 图片，无同名宏） |
| 7 | `MY MACRO\15EDGRKM-3.81mm.ems` | 符号宏 | 18 | H3-01 | 3.81 mm 插拔端子：`H3-01X81:1/2`、`X61:1/2`、`X62`、`X63`… 每只 2 脚 | 在（2021-07-11） |
| 8 | `MY MACRO\GUGAO 6 AXIS CONTROL.ems` | 符号宏 | 16 | A2-01 | 交换机/控制盒 `A21-P1…P8` + `A22-NET1…` 网口 | 在（2017-11-05） |
| 9 | `MY MACRO\EL-SPI.ems` | 符号宏 | 15 | C1-01、C2-01、C3-01 | 驱动/电机接口 `=EFS+EXT.ACT-C1-01M31-Power:A+/A-/B+/B-`（三页各 5 个功能，带 `+EXT.ACT` 结构） | 在（2018-01-08） |
| 10 | `MY MACRO\GUGAO 电机.ems` | 符号宏 | 7 | C1-10 | 电机 `C1-10M21`：`M21-PW:1/2/3` 等 | 在 |
| 11 | `Siemens\Automation_Systems\S7-200 SMART\6ES7288-5CM01-0AA0.ema` | 窗口宏 | 7 | C3-10 | S7-200 SMART CM01 RS485 信号板：`A5-01K31:1/3/4/5/6` 等 | 在 |
| 12 | `MY MACRO\UPS_AC220V.ema` | 窗口宏 | 6 | C1-01、C2-01、C3-01 | `K21-High Voltage`、`K21-SIGNAL`（每页各 2 个黑盒/接口） | 在（2018-11-27） |
| 13 | `MY MACRO\5pin 对插接头.ems` | 符号宏 | 4 | A2-01 | `A21:V1+/V1-`、`A22:V1+/V1-` 两路电源接入点 | 在（2020-05-31） |
| 14 | `MY MACRO\IO点.ems` | 符号宏 | 1 | A2-01 | 网络接入点 `C1-10K11` | 在（2022-03-18） |

合计：54+38+36+30+23+18+18+16+15+7+7+6+4+1 = **273**。

**用法要点**

- 一页一组宏仍成立：门锁页 H3-01 放 `安全门锁.ems` + `15EDGRKM-3.81mm.ems` + PNOZ s4 宏；驱动器页 C1-01/C2-01/C3-01 放继电器模组宏 + `EL-SPI.ems` + `UPS_AC220V.ema`；网络页 A2-01 放交换机宏 + 5pin 接头 + IO点 + V90 端口对象 + CPU 宏。
- **同一设备标识可被不同宏的放置段拼接**：`C3-10` 上既有 V90（`K11`）又有 CM01（`K31` RS485 板）宏，都指向 `=EFS+EC-C3-10` 页前缀。
- `PILZ\PNOZ_SIGMA\750104.ema` 与 `MY MACRO\2PIN 对插接头.ema` 引用缺失 → 已放置实例仍可编辑，但**不能从宏库重新插入或更新**；别改名硬套。
- `UPS_AC220V.ema`、`EL-SPI.ems` 等旧宏（2018 年）与 2022 新版宏混用，修改宏库前先备份并记录版本；`6ES7223...EMA` 那种大小写混用在本工程同样存在（`6ES7288-5CM01-0AA0.ema` 等）。

## 7. 图框/模板操作入口

通用图框/表格/模板的操作规则与步骤统一见 `SKILL.md` 工作流 B4；本工程特有的图框/表格组合与校验数字见 §2、§3、§8，风险见 §9。

## 8. 数量与交付核对清单

- [ ] 38 页；页面类型统计：TitlePage 1、Planning 1、TableOfContents 2、Circuit 24（22 多线原理 + T1-01/02）、PanelLayoutCaption 2（T4-01/02）、PanelLayout 3（T1-10 + T6-01/02）、ConnectionList 5（T2-01…03 + T3-01/02）。
- [ ] 图框：A3_001 ×36、A4_001 ×2；表格：封面 f26×1、F06_002×2、MY_F18_A4-两列×2、MY_F27_004-V03_A3-sheet×5。
- [ ] 宏：14 个、273 功能（按 §6 逐项核对；补苗项目已有的 2PIN 缺失问题在本工程复现，另新增 `PILZ\PNOZ_SIGMA\750104.ema` 缺失）。
- [ ] 自定义符号：`PLC_in` 18、`PLC_OUT` 16、`Position switch` 8、`Valves` 7、`明纬 SDR/EDR 开关电源 ` 1；`MY_symbol_00` 0。
- [ ] `GRAPHICS PXC-*` 只出现在 T1-01/T1-02（71 个）；`SPECIAL` 系统符号单列。
- [ ] 交付前：缺失宏要在工程库补齐或说明；若复用写新页，设备标识不带前导 `-`、不用 `?`/旧页前缀；模板、图框、表格文件名与实际幅面/企业后缀一致。

## 9. 本工程实测风险（原工程不改）

| 编号 | 现象 | 影响 / 处理 |
| --- | --- | --- |
| R-1 | `PILZ\PNOZ_SIGMA\750104.ema` 被工程引用 18 个功能，整棵 `Data\宏\CASC` 递归 + `C:\Users\Public\EPLAN`、`C:\ProgramData\EPLAN` 全盘搜索均未找到该文件（插入中心 `PILZ` 目录实测仅有 `PNOZ\710001.ema`；全盘仅有 750104 的 jpg 图片） | 和补苗缺失 `阀岛.ema` 同类；不可重插/更新该宏；需补齐原 PILZ 宏库或经确认迁移；已放置实例保留在工程 |
| R-2 | `MY MACRO\2PIN 对插接头.ema` 在本工程同样被引用 30 个功能，整棵宏库树递归 + EPLAN 数据目录全盘搜索均无同名文件 | 与补苗工程 O28 同源；不要改名硬套，先补齐宏库 |
| R-3 | `Valves`/`Position switch` 实例名带前导 `-`（`-C1-15V21`、`-C1-01B61` 等）；`-D2-01B21` 出现在 `=EFS+EC/D1-05` 页 | 前导 `-` 不符合新规范；`-D2-01B21` 页前缀与设备名前缀不一致，疑旧版遗留；新项目勿照抄 |
| R-4 | 表格 `MY_F18_A4-两列` 名字带 A4，却套在 A3 页面（T4-01/02 的 frame=A3_001） | 不要按名字误解幅面；换表格时核对列宽与图幅；建议新模板统一命名 |
| R-5 | 图框名 `A3_001 -FLEXIV` / `A4_001 -FLEXIV` 带企业后缀，封面表格 `MY_firstpage-A3 - FLEXIV` 同理；模板库还有 CNTY/NTX/传愈/EN 版本 | 复用/换公司模板时核对后缀与语言版本；不能只看前缀 `A3_001` |
| R-6 | 工程 `模板\CASC` 有同名 `.zw9`（43 MB），但项目图框/表格已经内嵌 `Form.eod`；全局模板源与工程副本可能不同步 | 改全局 `.fn1/.f06/.f18/.f26/.f27` 前先确认项目内模板；新项目从 `.zw9` 复制后核对页面模板属性 |
| R-7 | `MY_symbol` 中 `PLC_in`/`PLC_OUT` 挂在单一 CPU `A5-01K31` 上；`PLC_in` 18 与 `PLC_OUT` 16 实例跨 10+ 现场页 | 增加点用 GUI 复制同类型符号（与主 SKILL 同），不要按旧工程跨设备名猜测；配对仍两侧验证 |
| R-8 | 存在同名不同大小写宏/文件（如 `.EMA`/`.ema`，`-FLEXIV` 与 `-FLEXIV EN.fn1`） | API 按 `FUNC_MACRO` / `PAGE_FORMPLOT` 原文精确匹配；不要大小写归一化 |

## 10. 原始证据与复现

- 宿主机原始输出：
  - `D:\TRAE CN\Eplan_Work\eplan-mcp\exchange\probe_pg.txt`（页清单、图框/表格属性、宏计数、符号计数）
  - `D:\TRAE CN\Eplan_Work\eplan-mcp\exchange\probe_pg2.txt`（MY_symbol 分页/示例、IEC 选中符号分页、GRAPHICS 分页、页面属性名、项目属性）
- 复现：把工程复制到 `C:\EplanMCP\work\probe_pg` → `new ProjectManager().OpenProject(elk)` → 按 §1 的 API 读；先 try/catch `FUNC_MACRO` 的 `EmptyPropertyException`；不直接打开原工程。
- 关键统计程序化核对：按页 `PAGE_FORMPLOT` 分组计数（36/2）、`PAGE_FORMULAR` 分组（1/2/2/5）、`FUNC_MACRO` 分组（14 组=273）、各符号 lib/name/variant 计数。
