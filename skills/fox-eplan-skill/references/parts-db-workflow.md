# 流程 C 参考：EPLAN 2022 部件库查询、新增与多语言补全（MDPartsManagement API 实测）

> 实证环境：客机 EPLAN Electric P8 2022.0.3（Windows 7 + PowerShell 2.0），宿主机经 `eplan_run_module` 无头执行 C# 模块。
> 实证工单（2026-12-30）：用户给订货号 `6ES7214-1AH50-0XB0`、`6ES7214-1HH50-0XB0` 要求「新增部件库」；选择口径为「追加到现有 ESS_part001.adb / 完整建库 / 只建库不挂工程」，探测后又改为「只补全现有 SIE. 部件」。

## C0. 部件库物理位置与文件

| 项 | 实测事实 |
| --- | --- |
| 主部件库入口 | `C:\Users\Public\EPLAN\Data\部件\CASC\ESS_part001.alk`（42 B，内容 `ESS_part001.adb` + `1.0` 两行，指向 .adb） |
| 实际存储 | 同目录文件夹 `ESS_part001.adb\`（`Article.eod/.eox`、`Blob.eod/.eox`、`TxtLookUp`、`User`、`XBlob` 等 + 各 `*.lck` 4 B 锁文件） |
| 同目录旧库/副本 | `ESS_part001.mdb`、`ESS_part001 backup 1/2.mdb`、`ESS_part001 - 副本.mdb`、`ESS_part201801.mdb`（524 MB 旧库）——2022 当前生效的是 `.adb` |
| 规模与内容 | 8570 个部件；含 EPLAN 原厂 Data Portal 数据（西门子部件号带 **`SIE.` 前缀**，如 `SIE.6ES7214-1AH50-0XB0`、`SIE.6ES7214-1AG40-0XB0`） |
| 备份/回退 | 无 EPLAN Undo 栈；写前整目录复制到客机 `C:\EplanMCP\backup\parts_YYYYMMDD_HHMM\`（含 `ESS_part001.adb\` + `ESS_part001.alk`），比较文件数/总字节；回退=关闭 EPLAN 后覆盖回原位（先确认 `Get-Process` 无 eplan/W3u） |

## C1. 查询先于新建（铁律落地）

1. 用户说「新增部件库」时先区分两件事：**新建库文件**还是**往现有库加/补部件**；默认按现有库处理，但必须经用户确认。
2. 给订货号后**先搜库**（`db.Parts` 遍历 PartNr + `ARTICLE_DESCR1` + `ARTICLE_NOTE` 关键字，或 `db.GetPart(pn)`），再下“缺失”结论。实测两个西门子 G2 CPU 均已在库（`SIE.` 前缀），且原厂数据完整：37 个功能模板连接点、3D/2D 宏引用、图片、GTIN、尺寸/重量、官网链接。
3. 命中 `SIE.` 前缀条目时，**用 AskUserQuestion 让用户选**：① 新建无前缀独立部件号（复制母本全部数据）② 直接用现有 SIE. 部件 ③ 只补全现有 SIE. 部件。不得擅自新建重复条目，也不得擅自改用户未指定字段。

## C2. 只读探测（先看全貌再决定改什么）

- 遍历 `p.Properties.ExistingIds`（`MDAnyPropertyId`）→ `id.Id` + `id.Definition.Name`（客机中文界面下 Name 为中文）+ `p.Properties[id].ToMultiLangString()`。
- 判断多语言字段是否缺失：对 `MultiLangString` 调 `m.GetString(ISOCode.Language.L_zh_CN / L_en_US / L_de_DE / L_fr_FR / L_es_ES)`。
- `GetAsString()` 输出内部串（`lang@text;...`）；**`??_??@值;` 是 EPLAN 对单语技术字段的常规存储**——经典 `SIE.6ES7214-1AG40-0XB0` 与 G2 部件同样如此，**禁止批量改写**。
- 对照同族经典件（1AG40 / 1HG40）与 G2 件（1AH50 / 1HH50）逐项比对，才判定 G2 特有缺陷：
  - `22004 零件:名称 1`（ARTICLE_DESCR1）原文 `??_??@{{SIMATIC S7-1200 G2 …}};??_??@SIMATIC …;`（非法语言 + `{{}}` 重复占位，且无 en/de/fr/es 正式条目）；经典件为 de/en/fr/es 四语正常值。
  - `22005 零件:名称 2`（ARTICLE_DESCR2）、`22009 描述`（ARTICLE_NOTE）、`22042 数量单位`（ARTICLE_QUANTITYUNIT）：en/de/es/fr 有，**缺 zh_CN**。
- 功能模板只读：`p.FunctionTemplatePositions`（`MDFunctionTemplatePosition[]`，共 37 项：PLCBox 1 + PLC 端子 `X10`/`X11`/`X80`/`P1 R`/`P2 R`）；属性读取在 2022 报 `CS0618` 已过时警告但可用，非过时派生类为 `MDPlcTemplatePosition` / `MDComponentTemplatePosition` / `MDTerminalTemplatePosition` 等。

## C3. 写入 API 与已知字段 ID

编译引用已含 `Eplan.EplApi.MasterDatau.dll`（`eplan_run_module` 宿主机 csc 自动引用 9 个 `Eplan.EplApi.*u.dll`）。

| 类型 | 实测可用成员 |
| --- | --- |
| `Eplan.EplApi.MasterData.MDPartsManagement` | `new` → `OpenDatabase(string databaseName)`（传 `.alk` 路径）；`CreateDatabase`、`ImportParts`、`ExportParts` |
| `MDPartsDatabase` | `IsOpen`、`IsReadOnly`、`Type`、`Version`、`Parts`、`GetPart(pn)`、`ExistsPart(pn)`、`CreateTransaction()`、`Close()`（无 Save；Close 持久化） |
| `MDPartsDatabaseTransaction` | `Commit()` / `Rollback()` / `Dispose()` |
| `MDPart` : `MDPartsDatabaseItem` | `PartNr`、`Variant`、`Type`、`Properties`、`FunctionTemplatePositions`、`AddFunctionTemplatePosition()`、`GenericProductGroup/ProductGroup/ProductSubGroup` |
| `MDPartsDatabaseItemPropertyList` | 强类型属性（ID 已实测）：22001 `ARTICLE_PARTNR`、22002 `ARTICLE_TYPENR`、22003 `ARTICLE_ORDERNR`、22004 `ARTICLE_DESCR1`、22005 `ARTICLE_DESCR2`、22006 `ARTICLE_DESCR3`、22007 `ARTICLE_MANUFACTURER`、22008 `ARTICLE_SUPPLIER`、22009 `ARTICLE_NOTE`、22010 `ARTICLE_MACRO`（图形宏）、22012 `ARTICLE_HEIGHT`、22013 `ARTICLE_WIDTH`、22014 `ARTICLE_DEPTH`、22042 `ARTICLE_QUANTITYUNIT`、22045 `ARTICLE_PICTUREFILE`、22046 `ARTICLE_WEIGHT`、22105 `ARTICLE_PLCTYPE`、22145 `ARTICLE_GROUPSYMBOLMACRO`（原理图宏）、22222 `ARTICLE_MANUFACTURER_NAME` |
| `MDPropertyValue` | `Set(MultiLangString)` / `Set(string/bool/int/double)`、`ToMultiLangString()`、`ToString()`、`IsEmpty`、`Id`、`Definition` |
| `Eplan.EplApi.Base.MultiLangString` | `AddString(ISOCode.Language, string)`、`DeleteString(ISOCode.Language)`、`GetString(ISOCode.Language)`、`GetAsString()`、`ContainsData()` |

- 语言枚举是嵌套类型 `Eplan.EplApi.Base.ISOCode+Language`（`L_zh_CN`、`L_en_US`、`L_de_DE`…），不是顶层 `Language`。
- **追加某语言（保留其余语种）**：`m = v.ToMultiLangString(); try{m.DeleteString(lang);}catch{} m.AddString(lang, text); v.Set(m);`
- **整字段重写多语**：`new MultiLangString()` → `AddString(L_zh_CN, zh)` → `AddString(L_en_US, en)` → `v.Set(m);`
- 事务模板：一次性预检各目标 `ExistsPart` → `tx = db.CreateTransaction()` → 改全部部件 → `tx.Commit()`（catch 内 `Rollback()` 后 rethrow）→ `finally db.Close()`；再重新 `OpenDatabase` 读回校验。

## C4. 写后验收与编码陷阱（必须照做）

- 客机控制台为 GBK，模块 `Console.OutputEncoding=UTF8` 经 PowerShell 2.0 `Out-File` 后再读会变乱码（`固定中文` 显示 `锛?` 之类），**不得凭日志肉眼看中文是否写对**。
- 在**模块内部**做断言：`actual == expected` 字符串相等 + UTF-8 字节 hex 固化期望值（ASCII 免疫传输编码）：
  - `件` = `E4BBB6`；`中央处理单元` = `E4B8ADE5A4AEE5A484E79086E58D95E58583`；`SIMATIC S7-1200 G2：` 全角冒号 = `EFBC9A`；`紧凑型` = `E7B4A7E58791E59E8B`。
- 验收项：目标字段 PASS；原有 en/de/es/fr 值长度/内容保留；`ARTICLE_DESCR1` 原文不含 `??_??`/`{{`/`}}`；`FunctionTemplatePositions.Length` 仍为 37；`db.Parts.Length` 仍为 8570；`FAIL_COUNT=0`。
- 落盘确认：`ESS_part001.adb\Article.eod/.eox`、`Blob.*` 修改时间更新；验证用只读重开还会刷新 `User.eod`（正常）；模块退出后无 eplan/W3u 残留进程。

## C5. 本次实测结果（SIE.6ES7214-1AH50-0XB0 / SIE.6ES7214-1HH50-0XB0）

| 属性 | 改前 | 改后 |
| --- | --- | --- |
| 22004 ARTICLE_DESCR1 | `??_??@{{…}};??_??@…;` | `zh_CN@SIMATIC S7-1200 G2 CPU 1214C, DC/DC/DC, 14DI/10DO; en_US@同`（1HH50 为 `DC/DC/RLY`） |
| 22005 ARTICLE_DESCR2 | en/de/es/fr | 原 4 语保留 + `zh_CN@中央处理单元` |
| 22009 ARTICLE_NOTE | en/de/es/fr | 原 4 语保留 + 中文官方描述（1AH50：DC/DC/DC、10 DO 24V DC；1HH50：DC/DC/RLY、10 DO 继电器 2A；含 20.4-28.8V DC、250KB/750KB/20KB） |
| 22042 ARTICLE_QUANTITYUNIT | en/de/es/fr | 原 4 语保留 + `zh_CN@件` |

- 中文来源：西门子工业商城商品页（1AH50 → detailIndex/52500000173、1HH50 → detailIndex/52500000174）。
- 未改动：部件总数 8570、每件 37 个连接点、宏/图片/GTIN/尺寸/重量/制造商。
- 脚本留档（宿主机）：`eplan-mcp\work\dev\ProbePartDetail.cs`、`ProbeMls.cs`、`FixPartZh.cs`（顶部 `Patches` 常量区可扩充部件号）、`VerifyPartZh.cs`。

## C6. 部件相关踩坑速查

| 现象 | 根因 | 处理 |
| --- | --- | --- |
| 按订货号搜不到/以为库中没有 | 原厂条目带 `SIE.` 前缀 | 先按关键字模糊搜（如 `6ES7214`）再判缺失；`GetPart("6ES7214-…")` 返回 null 时试 `SIE.6ES7214-…` |
| 新版本号（G2）部件中文列空白/显示异常 | 数据源把 `名称 1` 写成 `??_??` + `{{}}` 重复串，其余描述缺 zh_CN | 按 C3 修复 DESCRIPTION 与追加 zh_CN，不动 `??_??` 技术字段 |
| 日志里中文全是乱码，疑似写坏 | 客机 GBK 控制台与 UTF-8 模块输出/PS2 `Out-File` 双重转码 | 模块内字符串/字节断言；日志只做 ASCII 状态与 hex 输出 |
| `eplan_run_module` 返回 OUTPUT 为空但 `EXE_EXIT=0` | 客机侧回传通道截断/丢失 | 用 `eplan_fetch` 取 `C:\EplanMCP\jobs\j_<id>\out.txt` 到宿主机再读；job id 见宿主机 `eplan-mcp\jobs` 最新目录 |
| 客机 PS 报 `找不到与参数名称“File/Raw/Depth”匹配的参数` | 客机为 PowerShell 2.0 | 用 `Get-ChildItem | Where-Object {-not $_.PSIsContainer}`、`[IO.File]::ReadAllText()` |
| 编译出现大量 `CS0618 … deprecated` | `MDFunctionTemplatePosition.TerminalNr` 等旧属性 | 只读探测可忽略；要写模板改用 `MDPlcTemplatePosition` 等派生类 |
