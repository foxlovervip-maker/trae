# 国兴农补苗项目：图框 / 表格模板 / 项目模板使用实证（FLEXIV / EPLAN 2022.0.3）

> 实证对象：`C:\Users\Public\EPLAN\Data\项目\FLEXIV\国兴农补苗项目.edb`（52 页，`.elk` 指向 `.edb`，库版本 14.0）。
> 探针：复制到 `C:\EplanMCP\work\probe_fx` 后 EPLAN API 只读读取；原工程、模板库、图框库、表格库均未修改。
> 数据日期：2026-12-30。原始输出：`D:\TRAE CN\Eplan_Work\eplan-mcp\exchange\probe_fx_tpl.txt`、`probe_fx_tpl2.txt`。
> 与 PG_粘度测试工程（38 页）的对照见 `symbols-macros-frames-pg.md` §2–§3、§8–§9。

## 1. 工程基线

| 项 | 实测值 |
| --- | --- |
| 页数 | 52 页：TitlePage 1（AA-00）、Planning 1（AA-02）、TableOfContents 2（AB-01/02）、Circuit 33（原理图 29 + 端子图表 T1-01…04）、PanelLayoutCaption 3（T4-01/02/03）、ConnectionList 6（T2-01…03 + T3-01…03）、PanelLayout 6（T6-01…06） |
| 图框分布 | `A3_001 -FLEXIV` **48 页**；`A4_001 -FLEXIV` **4 页**（仅 `T1-01…T1-04`） |
| 表格（`PAGE_FORMULAR`） | 封面 `MY_firstpage-A3 - FLEXIV` ×1；目录 `F06_002` ×2；箱柜清单 `MY_F18_A4-两列` ×3（T4-01/02/03）；连接列表 `MY_F27_004-V03_A3-sheet` ×6（T2×3 + T3×3） |
| 图框/表格全局源 | `C:\Users\Public\EPLAN\Data\图框\CASC\` 与 `C:\Users\Public\EPLAN\Data\表格\CASC\`（文件见 §2/§3） |
| 工程内嵌表单 | `.edb\Form.eod`（648,500 B）+ `Form.eox`（40,960 B）+ `Form.lck`（4 B，锁文件） |
| 整项目模板 | `Data\模板\CASC\` 下**没有** `国兴农补苗项目*.zw9/.ept` 同名模板；同系列模板存在：`国兴农AI识别单元.zw9` 45,292,782 B（2026-04-13）、`国兴农六盘上下料V1.0.zw9` 44,760,398 B（2024-08-09）、`国兴农穴盘移栽.zw9` 45,432,085 B（2026-03-13），另有 `PG_粘度测试_20250707.zw9`（43 MB）、`PG刀片上下料.zw9`（44.7 MB）、`my_template.ept`、`IEC_bas*.zw9`、`IEC_tpl*.ept` 等 |
| 页面模板属性 | 页面属性中无 `PAGE_TEMPLATE` 类属性；工程属性中也未检出 FRAME/TEMPLATE/TPL 相关配置；模板体现为 `Data\模板` 的 `.zw9/.ept` 文件与页面上的图框/表格绑定 |

## 2. 图框（Plot Frame）实测

| 图框名（`PlotFrame.Name` / `PAGE_FORMPLOT`） | API `Size`（mm） | 页数 | 使用页 |
| --- | --- | --- | --- |
| `A3_001 -FLEXIV` | 420.099 × 297.491（A3 横向） | 48 | AA-00、AA-02、AB-01/02、全部 29 张原理图、T4-01/02/03、T2-01…03、T3-01…03、T6-01…06 |
| `A4_001 -FLEXIV` | 297.200 × 224.199（A4 横向帧） | 4 | 仅 `T1-01`、`T1-02`、`T1-03`、`T1-04` 端子图表 |

- 全局源文件：`Data\图框\CASC\A3_001 -FLEXIV.fn1`（998,156 B）、`A4_001 -FLEXIV.fn1`（1,017,615 B）；同目录还有 `A3_001 -FLEXIV_firstpage.fn1`、`A4_001 -FLEXIV EN.fn1`、CNTY/NTX/传愈智能 等变体。
- **封面 AA-00 不用 `_firstpage` 图框**：与其他 A3 页一样用 `A3_001 -FLEXIV`，封面版式由表格 `MY_firstpage-A3 - FLEXIV` 提供（与 PG 工程一致）。
- 本工程 A4 端子图表页有 **4 页**（T1-01…04）；PG 只有 2 页（T1-01/02），复用模板时不能照抄页数。
- 其他报表（T2/T3/T4/T6）均为 A3 图框，仅 T1 端子图表切 A4。

## 3. 表格模板（Form / `PAGE_FORMULAR`）实测

| 表格名（`PAGE_FORMULAR`） | 全局源文件（`Data\表格\CASC`） | 页数 | 使用页/用途 |
| --- | --- | --- | --- |
| `MY_firstpage-A3 - FLEXIV` | `MY_firstpage-A3 - FLEXIV.f26`（1,538,363 B） | 1 | AA-00 封面（项目/图号/版本信息块） |
| `F06_002` | `F06_002.f06`（26,174 B；另 `F06_002_en_US.f06` 16,929 B） | 2 | AB-01、AB-02 目录 |
| `MY_F18_A4-两列` | `MY_F18_A4-两列.f18`（39,030 B） | 3 | T4-01、T4-02、T4-03 箱柜清单（两列表） |
| `MY_F27_004-V03_A3-sheet` | `MY_F27_004-V03_A3-sheet.f27`（26,447 B） | 6 | T2-01…03 单线连接列表、T3-01…03 电缆连接列表 |

- 无 `PAGE_FORMULAR` 的页面：AA-02 预规划、全部原理图页、T1-01…04、T6-01…06；这些页仅靠图框标题栏（`PlotFrame` 仍为 A3/A4），不套报表表格。
- 与 PG 工程的差异：T4 由 2 页变 3 页、连接列表由 5 页变 6 页（多 T3-03）、T1 由 2 页变 4 页；表格名称与图框名称同一套（同一 FLEXIV 模板体系）。
- **同名陷阱**：`MY_F18_A4-两列` 名称带 “A4”，却套在 A3 页面（T4 页 frame=A3_001）——与 PG 工程同款问题（KB O31）。不要按表名判幅面；换表前先看表宽列宽与当前图框。
- 报表刷新只对既有页调 `Reports().Update(page)`；禁用 `Reports().GenerateProject`（会新增/重排页，主 SKILL 规则）。

## 4. 模板文件（`.zw9`/`.ept`）与内嵌关系

- **工程内嵌**：工程 `.edb\Form.eod` 648,500 B（所有已绑定图框/表格副本所在），所以仅携带 `.edb/.elk` 也能保持当前图框与表格外观。
- **全局源**：`Data\图框\CASC\*.fn1`、`Data\表格\CASC\*.f06/.f18/.f26/.f27` 是可复用的全局库源；工程内嵌副本与全局同名文件的关系需实测（改全局源不保证自动更新已有工程内副本；修改前先备份 `Form.eod` 并对比导出 PDF）。
- **整项目模板**：`Data\模板\CASC\*.zw9`（项目模板，约 43–48 MB）与 `*.ept`（页模板，约 6–11 MB）。本工程**无同名 `.zw9`**；同系列项目模板（AI识别单元/六盘上下料 V1.0/穴盘移栽）可用于同系列新项目创建，属"同系列复用"而非本工程直接模板。
- **探索命令**：在客机 PowerShell 用 `Get-ChildItem -LiteralPath ... | Where-Object { -not $_.PSIsContainer }`（PS2 不支持 `-File/-Directory`）列出 `Data\模板\CASC`、`Data\图框\CASC`、`Data\表格\CASC`。

## 5. API 读取实测注意点

通用读取规则见 `SKILL.md` B1（`PlotFrame.Name/Size` 读所有页；`PAGE_FORMPLOT`/`PAGE_FORMULAR` 用遍历反射取，禁止 `GetProperty`；无 `PAGE_TEMPLATE`）。本工程实测：`GetProperty("PAGE_FORMPLOT")` 抛 `AmbiguousMatchException`，遍历反射取到 4 类表单（f26×1、F06_002×2、MY_F18_A4-两列×3、MY_F27_004-V03_A3-sheet×6）；`PAGE_FORMPLOT` 仅 Circuit + PanelLayout 页非空。

## 6. 操作入口

通用换图框/换表格/复用模板/验证步骤统一见 `SKILL.md` 工作流 B4；本工程特有的绑定与校验数字见 §2、§3、§7。

## 7. 交付核对清单（图框/模板维度）

- [ ] 52 页、页类型统计正确（TitlePage 1 / Planning 1 / TOC 2 / Circuit 33 / PanelLayoutCaption 3 / ConnectionList 6 / PanelLayout 6）。
- [ ] 图框：A3_001 ×48、A4_001 ×4（T1-01…04）；封面 AA-00 是普通 A3 图框 + f26 表单，不是 `_firstpage` 图框。
- [ ] 表格：封面 f26 ×1、F06_002 ×2、MY_F18_A4-两列 ×3、MY_F27_004-V03_A3-sheet ×6；无 `MY_F27_003`/`MY_F27_004.f27` 等旧表误用。
- [ ] 工程内嵌 `Form.eod` 648,500 B 存在；全局源文件均在 `Data\图框\CASC`、`Data\表格\CASC`。
- [ ] 模板：未误认为存在同名补苗 `.zw9`；同系列模板路径/大小记录正确；仍保留 `Data\模板\CASC` 备份。
- [ ] 改后 API 复查计数、`Reports().Update(page)` 逐页刷新、导出 PDF 验收；原工程未修改（本次实证只读）。

## 8. 风险 / 待留意

| 编号 | 现象 | 处理 |
| --- | --- | --- |
| FX-T1 | 表格 `MY_F18_A4-两列` 名字带 A4，实际套在 T4 的 A3 页面（T4-01/02/03 frame=A3_001） | 与 PG 工程 O31 同款；按实际幅面核对列宽，别照表名换图框 |
| FX-T2 | 本工程无同名整项目模板（`Data\模板\CASC` 只有同系列 3 个 `.zw9` 及其他通用模板） | 需要固化时另存模板，不要改 `.edb` 文件名；同系列复用前核对图框/表单/页数（AI识别子单元页数不等于 52） |
| FX-T3 | 库内图框/表单有 `-FLEXIV`、`-FLEXIV EN`、CNTY/NTX/传愈智能 多后缀变体；`_firstpage` 图框未被封面使用 | 以页面属性记录的完整名称为准；换模板前确认后缀/语言版本 |
| FX-T4 | `PAGE_FORMPLOT` 属性在 TitlePage/Planning/TOC/T4/T2/T3 页为空，仅 Circuit/PanelLayout 有值；`GetProperty("PAGE_FORMPLOT")` 会因重名抛 `AmbiguousMatchException` | 用 `PlotFrame.Name/Size` 查所有页；属性读取用遍历反射（§5） |
| FX-T5 | 工程内嵌 `Form.eod` 与全局 `Data\图框/表格` 同名源文件并存，可能不同步 | 改模板/源前备份工程与全局库；改后核对导出 PDF 与页面属性，必要时在工程内重新绑定/导入 |
| FX-T6 | A4 端子图表 4 页（PG 为 2 页）、连接列表 6 页（PG 为 5 页）、T4 3 页（PG 为 2 页） | 从模板/兄弟项目复制页时逐页核对页类型与表格绑定，不要照抄页数 |
| FX-T7 | 本工程 `MY_*` 表单只在 `.edb\Form.eod` 内嵌，全局 `Data\表格\CASC` 没有；在干净模板工程里写 `PAGE_FORMPLOT/PAGE_FORMULAR` 指向它们不生效，PDF 退回 EPLAN 默认图框 | 需原生表单时用同系列 `.zw9` 模板（`国兴农AI识别单元.zw9`，18 页）`CreateProject` 起工程；实测步骤见 `build-from-flexiv-template.md` |

## 9. 从零出整套图纸（2026-12-31 ~ 2027-01-01 实测）

新建整套图纸的图框/表单来源、模板页处理、页名/图号写入、纯五段式设备标识、禁止自绘文本框、`PropertyPlacement` 属性文本 API 与 PDF 断言清单，统一见 `build-from-flexiv-template.md`（SKILL.md §7 流程 D）。
