---
name: fox-eplan-skill
description: EPLAN Electric P8（实测 2022.0.3）四项工作流：A. PLC I/O 多线点新增/配对修复（GUI 复制已配对端子 + API 收尾 + 报表安全刷新 + Standard/还原/PDF 门禁）；B. 工程资产只读盘点与复用（符号库、宏、图框、表格模板、项目模板）；C. 部件库查询、新增与多语言补全（ESS_part001.adb + MDPartsManagement API 实测）；D. 按客户模板从零出整套图纸（图框/表格/模板一律以 references/user-frames-templates.md 登记表为准：同系列 .zw9 模板建工程 + 登记表规定图框/表单 + 纯五段式设备标识 + 禁止自绘文本框 + 原生属性文本 + 标题栏图号写入 + PDF 文本断言）。参考项目默认优先客机 C:\Users\Public\EPLAN\Data\项目\ 下工程。含实测案例与故障速查。调用本技能时必须先联动加载 eplan-electrical-schematic。不适用于非 EPLAN 图纸。
---

# fox EPLAN 技能（PLC I/O + 工程资产盘点/复用 + 部件库维护 + 按客户模板出整套图纸）

**配套知识库（只读）：`D:\TRAE CN\Knowledge Bases\Electrical_Design_KB\index.html`**——第 1 章端子定义标准、第 4 章装配标识规范、第 7 章符号库与宏应用、第 8 章 EPLAN 实操技能（与本技能同步）。涉及端子/电位/线色/标识规范、符号宏盘点、案例复盘时先读 index.html 定位对应章节；通用规范与客户批准资料冲突时以客户批准资料为准并在证据表标注；知识库只读，不改原图/原文档。

## 0. 强制联动技能（每次调用本技能必做）

> **只要加载或使用本 `fox-eplan-skill`，必须先检查 `eplan-electrical-schematic` 是否已加载：未加载则立即通过 `Skill` 工具调用 `eplan-electrical-schematic`（即 `Skill(name="eplan-electrical-schematic")`），已加载则直接遵循其规则；完成后再继续本技能的任何流程（A、B 或 C）。**
> - 这是一条硬性前置步骤，无需用户再次点名；用户只调用 `fox-eplan-skill` 时也自动执行。
> - 若 `eplan-electrical-schematic` 未能加载，先报告并停止，不得跳过它独自执行 EPLAN 修改/交付。
> - 两者关系：`eplan-electrical-schematic` 是 EPLAN 电气图纸与自动化总技能（强制库源、验收门禁、还原/PDF 核对等），本 `fox-eplan-skill` 补充其可执行的 PLC I/O 实操细节与工程资产（符号/宏/图框/模板）盘点复用规则；冲突时以更严格的交付/安全门禁为准。

**先判任务类型**
- **流程 A（修改工程）**：新增/修复 PLC I/O 多线点，保留与 PLC 总览的原生配对。
- **流程 B（只读盘点/知识提纯）**：查工程用了哪些符号/宏/图框/表格/模板、怎么复用或替换。**只读任务一律在临时副本上做，不修改原工程、原图、宏库、模板库。**
- **流程 C（部件库新增/补全）**：往现有部件库查/加/补部件（含中文多语言字段与异常占位修复）。**写库前先整库备份，先搜后建，改后重开断言。**
- **流程 D（按客户模板从零出整套图纸）**：按 `references/user-frames-templates.md` 登记表的图框/表单/模板新建整套原理图与报表。**图框/表单必须来自登记表指定的同系列 `.zw9` 模板工程，设备标识纯五段式，禁止自绘文本框/线条。** 详见 §7、`references/build-from-flexiv-template.md` 与登记表。

## 1. 铁律与边界

1. **PLC 多线点只能由 GUI 复制得到**：在 EPLAN 界面复制同 PLC 上已配对的输入/输出端子，插入模式选“不改更”，再改地址/连接点/描述/功能文本。禁止用 API `Placement.CopyTo`、手工新建独立 PLC 端子或直接写地址属性冒充二次表示（会丢失原生配对）。
2. **修改的落点**：
   - 修改类任务：直接改用户指定的工程/交付目录（同名、同目录，不另建 `_终版` 等副本）；临时工作副本只用于冻结基线、试算与隔离验证，最终产物写回指定工程/目录。
   - 只读类任务（盘点、提纯知识库、分析）：复制到临时目录后读取，原工程与相关库**一律不动**。
3. **不造符号、不挂无依据部件号**：不使用普通线条/方框替代 EPLAN 原生符号或宏；不挂没有依据的新部件号。
4. **不降标准**：不关闭、不放宽 Standard 检查项，不删除/绕过校验失败；有基线继承错误时按用户确认的基线阈值或新增 delta 断言并记录，不能谎报 0。
5. **API 写入**统一走 `EPLAN_CUSTOM_USER=EPLAN_DESIGNER` 运行器，避免写入本机 OS 用户名。
6. **先证据后结论**：配对、连接、校验均先输出实测字段/对象证据再下判断。
7. **参考项目默认来源（用户 2026-12-30 指定）**：需要参考/克隆现成工程时，**默认优先到客机 `C:\Users\Public\EPLAN\Data\项目\` 下按客户子目录取 `.edb/.elk`**（如 `...\Data\项目\<客户>\<工程>.edb`）；用户给出具体路径时以用户路径为准；不要再到其它路径另找参考工程。参考工程只读：产物另建新名字工程（如 `<原名>V1_x`），不覆盖原件。
8. **部件库写入门禁**：写部件库前必须把客机 `C:\Users\Public\EPLAN\Data\部件\CASC\ESS_part001.adb\` + `.alk` 整目录备份（部件库无 EPLAN Undo）；**先搜库再判缺失（原厂西门子件带 `SIE.` 前缀，命中时须让用户选“新建无前缀件/直接用/只补全现有件”）**；不改原厂单语技术字段的 `??_??` 语言标记，不动用户未指定的语言与字段；改后必须重开 `OpenDatabase` 做断言验收（中文落库用模块内字符串/UTF-8 字节断言，不靠日志肉眼判断）。
9. **图框/表单来源铁律（2026-12-31 用户纠偏；2027-01-01 登记表化）**：图框/表格/整项目模板的名称、路径、绑定关系**一律以 `references/user-frames-templates.md` 登记表为唯一来源**，本 SKILL.md 与其它 reference 不再硬编码资产名。铁律不变：私有表单（登记表 §2，如 `MY_*` 系列）只存在于参考工程 `.edb\Form.eod` 内嵌副本，全局 `Data\表格\CASC` 没有。**新建整套图纸必须用登记表指定的同系列整项目模板 `.zw9`（`CreateProject(elk, zw9路径)`）起工程**；禁止在干净模板（`IEC_bas001`）建工程后写 `PAGE_FORMPLOT`/`PAGE_FORMULAR` 指向私有表单——写不进，PDF 会渲染成 EPLAN 默认图框（`EPLAN GmbH & Co. KG`、占位 `0 76 / 8 93 / 5`）。动手前按登记表 §3 做资产存在性核验；交付前 PDF 按登记表 §4 断言清单核验：出现客户标题栏字样、不出现 `EPLAN GmbH`。
10. **设备标识纯五段式（无前缀、无前导 `-`、无空结构）**：显示设备标识符只写五段式（如 `C1-10K11`、`A0-01Q21`），禁止写 `-C1-10K11`（旧 `SetTag` 拼 `"-"+tag` 的错误）；结构标识必须是 `=EFS+EC` 一类有效结构，禁止出现 `=+-` 空结构。API 内部 `Function.Name` 带结构前缀（`=EFS+EC-C1-10K11`）属正常，`VisibleName` 写纯五段式即可在 PDF 正确显示。PDF 断言：`=EFS+EC-`=0、`=+-`=0、`-C1-10K11`=0。
11. **禁止自绘文本框/线条/边框**：不得用 `Page.DrawText/DrawLine/DrawRect` 自绘说明文字、表头、边框来补标题栏/图框/型号文字。型号、规格、描述、连接点代号一律用 EPLAN **原生属性文本**（`PropertyPlacement`）随符号显示；API 未验证前不得用自绘文本冒充，须如实标 fail 并写入 next_hint。
12. **模板页不可随意删**：在模板工程上批量 `Page.Remove()` 删页会残留孤立派生连接（`005-017 目标和/或源不存在`，实测 52 页骨架删 49 页 → ×56；zw9 删 17 页 → Standard 13E/7W）；`Connection.Remove` 抛 `S063124`，`CompressProject(p,"")`+`Reorganize(p,false)` 不清，API 打开的工程不进 GUI、第二实例报 `CFG\install.xml doesn't exist`。少量样张可接受并记录；整套交付**不要删页**（改为保留模板页逐页改名+清空+重建），或按用户确认的基线 delta 口径出证据表。

## 2. 触发场景

- 给 EPLAN 工程新增 PLC I/O 点（如 `I0.1`、`Q0.0`）并关联 PLC 总览。
- 报“新加的点没有出现在 PLC 触点/总览上”“总览 I0.1 没有交叉引用”。
- 在 EPLAN 界面复制已有已配对点（如 `K31:7`）改地址，并验证 Standard、连接、报表、`.zw1` 还原、PDF。
- 参考客户机 `C:\Users\Public\EPLAN\Data\项目\` 下的既有工程，克隆出 `<原名>V1_x` 新版本并在其上增改（默认先到此目录找参考工程，见 §1 铁律 7）。
- 在阀岛/气缸类页面新增 PLC 输出（参考同工程其它气缸/阀岛页的既有画法，见 A2 步骤 0）。
- 查工程用到的宏/符号/图框/表格模板、为何缺失、如何复用或替换。
- 用户给订货号要求“新增部件库/补全部件/部件管理加型号”（如 `6ES7214-1AH50-0XB0`）：先查 `ESS_part001.adb` 内是否已存在 `SIE.` 前缀条目，再决定新建/直接引用/补全（见 §6 流程 C）。
- 要求“参考某客户工程（如 `...\Data\项目\FLEXIV\国兴农补苗项目.edb`）的图框/表格模板，从零出整套电气原理图/封面/目录/清单/连接列表”，或用户反馈“图框/元件命名与知识库不匹配”“不要自己加文本框”“标识要五段式不带前缀”（见 §7 流程 D）。

## 3. 工作流 A：PLC I/O 点新增与配对修复

### A1 准备与基线

- 冻结基线前先把工程复制到临时目录（保留原名 `<项目名>.elk/.edb`，剔除 `.lck`）；不要用已污染工程做基线。
- 固化基线：Standard 校验明细（规则代码/对象/消息）与连接清单。
- 目标：总览上已存在、尚无多线表示的通道（例：`=EFS+EC/A5-01` 的 `K31:8`，地址 `I0.1`）。记录连接点描述、插头代号（如 `X10:8`）、通道代号。
- 在目标多线页选同 PLC 上**已配对**的输入/输出端子作复制源；配对存在的可靠判据：
  - 多线端子：`FUNC_MAINCROSSREFERENCE` 非空（如 `=EFS+EC/A5-01.3`）；
  - `FUNC_PLCPAIRCROSSREFERENCE` 非空（指向总览页栏，如 `=EFS+EC/A5-01.4`）；
  - `FUNC_ISPLACEDIN_OVERVIEW` 外部配对标记/配对端，且 `FUNC_PLCPAIRCROSSREFERENCE` 指向本页（如 `=EFS+EC/H1-01.8`）。

### A2 在 EPLAN 界面复制并改地址（关键）

0. **先找同型参照原型**：同页/同工程其它气缸、阀岛输出的既有列就是最佳画法模板（典型阀岛输出链：PLC_OUT 多线点 → CDP → 中间端子 `X21` → CDP/DCPNG → 阀岛引脚 `-Q11-X:7`）。对齐前先只读 dump 同页同型对象的坐标/连接点代号/缆芯颜色，照搬列间距与高低交替规律（见 `references/xuepan-v11-case.md`）；阀体（黑盒）/阀片/缆芯在基线已存在时无需新增部件或重复建缆。
1. 用 EPLAN 打开待修改工程，进入目标多线页。
2. 单击选中已有已配对的 PLC 端子符号（不要框选到导线）。
3. `Ctrl+C`、`Ctrl+V`，点击放在右侧空白位置（临时放置，后续 API 精确对齐）。
4. “插入模式”对话框选 **不改更**（保留原设备标识，如 `A5-01K31`）；**不要选自动编号**（会生成 `...K81` 之类新设备名破坏配对）。键盘 `Up` 可切换单选项，必须截图确认选中后再确认。
5. 若提示“相同符号上下叠加地放置”等，按 Enter 关闭提示，再按两次 `Esc` 退出放置模式。
6. 单击副本符号，`Alt+Enter` 打开属性，逐项改为目标通道：
   - `Alt+A` 地址：目标地址（如 `I0.1`）；
   - `Alt+C` 连接点代号：目标端子号（如 `8`）；
   - `Alt+O` 连接点描述：与总览目标点一致（如 `DI a.1`）；
   - `Alt+U` 功能文本：目标功能文本（如 `动作暂停`）；
   - `Alt+P`/显示设备标识符等保持与原设备一致（如插头 `X10`、设备 `A5-01K31`）。
7. “选择以使用现有设备”列表可用于核对设备标识/连接点/功能文本；手工改地址后再选列表可能不自动刷新连接点，最终以提交后 API 读回为准。
8. **通道代号与数据类型**：副本常继承源值（通道代号仍为 `0`、数据类型空）。提交后检查并补齐：
   - 多线副本通道代号 = 目标通道（如 `1`）；
   - PLC 数据类型 = `BOOL`（数字量输入/输出，按实际类型选择）。
   界面没有可靠快捷键时，用 API 收尾写 `FUNC_PLCCHANNEL_DESIGNATION_MANUAL` / `FUNC_PLCDATATYPE`。
9. Enter 确认 → `Ctrl+S` 保存 → `Alt+F4` 退出 EPLAN，注意确认保存提示。

> GUI 坐标、截图、PowerShell 键鼠注入细节见 `references/plc-io-workflow.md`。

### A3 API 收尾（Alignment / 连接 / 字段）

用 C# EPLAN API 脚本打开工程，只做最小修改，禁止动只读交叉引用属性：

1. 按完整 Function `Name`（如 `=EFS+EC-A5-01K31:8`）定位副本并 `Location = PointD` 对齐到目标坐标（如 `(368.0, 78.0)`）。移动位置不破坏配对；不要重新创建对象。
2. 补齐可写字段（try/catch + 日志记录是否成功）：
   - `FUNC_PLCCHANNEL_DESIGNATION_MANUAL = "1"`（目标通道号）；
   - `FUNC_PLCDATATYPE = "BOOL"`。
   禁止强写 `FUNC_MANUALCROSSREFERENCE`、`FUNC_ISPLACEDIN_PAIRCROSSREFERENCE` 等只读/派生属性（报 `EmptyPropertyException` / `SettingValueFailedException S063113`）。
3. `new Generate().Connections(p)` 生成端子到 PLC 点的导线连接。
   - **CDP 线号/截面别强写**：CDP 专属属性只在 `ConnectionDefinitionPoint` 类（`cdp.Properties.CDP_CON_*`），`Function.Properties` 上没有；直接赋 `CDP_CON_TYPE/DT/WIRENUMBER/WIRECROSSSECTION/UNIT` 实测抛 `SettingValueFailedException S063113`（只读）。保留 try/catch 日志，`Generate.Connections` 后由 EPLAN 按网络上下文自动补齐（实测 `BU / 0.5 / =+ / mm²`）；验收读回 CDP 属性，不以“写入成功”为准。
4. `p.Close()` 保存（DataModel Project 无 `Save()`；Close 持久化；脚本把 `p=null` 防止 finally 重复关闭）。
5. 运行只读校验，读回并断言：
   - 新多线点 `FUNC_PLCADDRESS == "I0.1"`、`PLUG = X10:8`、`FUNC_MAINCROSSREFERENCE` 非空、`FUNC_PLCPAIRCROSSREFERENCE` 指向总览、`FUNC_ISPLACEDIN_OVERVIEW` 配对标记建立；
   - 总览点 `FUNC_PLCPAIRCROSSREFERENCE` 指向新多线页栏（如 `=EFS+EC/H1-01.8`）；
   - 总览页文本/交叉引用显示 `/H1-01.8 动作暂停`；
   - 新连接存在（如 `S31:12 → H1-01K31:8:8`）；
   - 总连接数、页数、功能数未被意外改变。

### A4 校验、报表与交付

- Standard：导出 TSV，与冻结基线按 `(category, code)` 计数和对象逐条比对；优先用项目既有只读 `CheckOnly.cs` 或等价脚本，不用 GUI 弹窗口头判断。
- 报表刷新（逐页 `new Reports().Update(page)`，**禁用 `Reports().GenerateProject(p)`**——会新增/重排页）。**必须按下列安全顺序，先副本试跑、逐页确认后再落地**：
  1. 刷新前备份工程（如 `dev_bak3` 完整 `.edb/.elk`），保留可一键回滚点。
  2. 一次只刷一页 → `Close()` → **关闭并重新打开工程**核对页清单（**同会话页数可能小于重开后页数**：实测刷 T2-01 后同会话 47 页，重开变 48 页、T3 自动多出续页）。
  3. 每刷一页都核对页类型全表（T1/T2/T3/T4/T6 与全部原理图页齐全、无丢页/错序）再刷下一页。
  4. **禁止刷新 T4 箱柜设备清单**：实测在报表陈旧/句柄失效的工程上单刷 T4-01 抛 `InvalidHandleException S063175`，并把 T2/T4 报表页全部清掉（47→45 页）；全量刷新同因破坏。T4 无内容变化时保持原样，在证据表注明“未刷新（原件保留）”。
  5. **目录页（AB-01 等）可安全刷新**：`Reports().Update(page)` 后目录才含新增续页与最新更改日期（不刷则目录缺新页）。
  6. **陈旧报表刷新会真实增删行、可能增页**：基线报表可能残留工程已删除页的旧行（如电缆表含已删页 41 行、缺现行页 118 行），按页刷新后同步为当前拓扑并增 1 续页（47→48 页）。用 base/final PDF 行集合比对写清增删，证据表说明页数变化并请用户确认编号习惯。
  7. 最终页数一律以“关闭重开”后的清单为准，并用于发布断言（`pages`、`conns`）。
- 交付（若用户要求）：用与项目名一致的**同一个交付目录**，不另建 `_终版`。备份自包含 `.zw1` → 全新空目录还原 → 重算连接并 Standard → 从还原工程导出最终 PDF；还原脚本同时断言页数、连接数、新增连接命中数（见 `ReleaseV11.cs`），并拒绝覆盖已有交付文件。
- 门禁：从最终 PDF 独立解析（每页页脚右下 `n/ N` 或 A4 页合并 token `n/N`、页符代码，如 `25|D3-01`）生成 observed JSON，expected 用“基线 PDF 实测顺序 + 新增页插入位”生成，跑 `page_manifest_gate.py` 确认 `manifest_match`（混合 A3/A4 工程用 `visual_qa_audit.py --format ANY`；`--forbid-env-user` 可选）。`visual_qa_audit.py` 与基线 PDF 逐页对比问题计数（注意新增页导致后继页号整体偏移 +1），按“只保新增”记录继承问题，不谎报清零。
- 证据表：项目名/图号/页数/连接数、Standard 前后数字、规则代码计数差、配对字段值、还原校验、PDF/Zw1 SHA-256、样张目检结论、未验证范围。

## 4. 工作流 B：工程资产只读盘点与复用（符号 / 宏 / 图框 / 模板）

### B1 读取方法（API，只读副本）

- 复制 `.edb/.elk` 到临时目录后用 `new ProjectManager().OpenProject(elk路径)` 读取，不直接开原工程。
- 集合：`project.Pages`、`page.Functions`、`page.AllPlacements` / `AllFirstLevelPlacements`、`project.SymbolLibraries`。
- 符号：`f.SymbolVariant.SymbolLibraryName / SymbolName / VariantNr`；功能定义：`f.FunctionDefinition.Name`（`MultiLangString`，按 `;` 拆取 `zh_CN@`）。
- 宏：`f.Properties.FUNC_MACRO`（**非宏对象会抛 `EmptyPropertyException`，必须 try/catch 当空忽略**）；值为相对 `C:\Users\Public\EPLAN\Data\宏\CASC` 的路径。
- 图框：`page.PlotFrame.Name` / `page.PlotFrame.Size`（对所有页有效）。
- 表格/图框属性：`PAGE_FORMPLOT`、`PAGE_FORMULAR`。**不要用 `Properties.GetProperty("PAGE_FORMPLOT")`**（属性表存在重名，实测会抛 `AmbiguousMatchException`）；遍历 `GetProperties(BindingFlags.Public|BindingFlags.Instance)`，按名称包含取值。属性为空不代表无图框（TitlePage/TOC/T4/T2/T3 的图框请看 `PlotFrame`；`PAGE_FORMPLOT` 只在 Circuit/PanelLayout 非空，`PAGE_FORMULAR` 只在封面/目录/箱柜清单/连接列表非空）。页面/工程属性中不存在 `PAGE_TEMPLATE` 类字段。
- 资产管理三层位置：
  - 工程内嵌：`project.SymbolLibraries`（如 `SPECIAL`、`IEC_symbol`、`IEC_single_symbol`、`GRAPHICS`、`MY_symbol`、`MY_symbol_00` 及 `_en_US`）、`.edb\Form.eod`（已嵌入图框/表格）。
  - 全局源：`C:\Users\Public\EPLAN\Data\图框\CASC\*.fn1`、`...\Data\表格\CASC\*.f06/.f18/.f26/.f27`、`...\Data\模板\CASC\*.zw9/.ept`。
  - 宏库：见 B2。

### B2 宏搜索范围与缺失判定（唯一规则）

- **搜索范围 = 整棵 `C:\Users\Public\EPLAN\Data\宏\CASC\**`**（对应 EPLAN「插入中心 > 开始 > 窗口宏/符号宏」树）：顶层宏文件 + 全部厂商/类别子目录。**禁止只搜 `MY MACRO` 或 `Siemens` 就下结论**；完整目录清单与文件数归档在 `references/symbols-macros-flexiv.md §1`。
- 判“宏缺失”前：对整棵 `Data\宏\CASC` 递归搜索（含文件名关键字、大小写/空格变体、插入中心树核对），必要时扩大到 `Data\宏`、`Data\模板`、`C:\Users\Public\EPLAN`、`C:\ProgramData\EPLAN`。
- `.ema`（窗口宏）与 `.ems`（符号宏）都是宏，均登记 `FUNC_MACRO`；路径按 `FUNC_MACRO` 原文精确匹配（大小写混用如 `.EMA/.ema` 不要归一化）。
- 引用宏文件缺失时：已放置实例仍保留在工程可编辑，但**不能从库重插/更新**；不要改名硬套近似文件（如 `阀岛接口.ema` ≠ `阀岛.ema`）。
- **西门子元件缺宏时的优先补数入口（用户 2026-12-30 指定）**：本机全树搜索确认某**西门子元件**没有 3D 宏和 2D 宏时，**优先**到西门子自动化图库（Siemens Automation BildDB，西门子元件 EPLAN 数据库下载页）检索并下载原厂数据：`https://www.automation.siemens.com/bilddb/search.aspx?multipleObjectTypes=61|64|63|65|60`；取得原厂 2D/3D 宏或图形数据后按规范入库复用，仍不得用普通线条/方框手绘替代。

### B3 符号规则

- `SPECIAL` 是 EPLAN 自动生成的系统符号（连接点/黑盒/电缆定义/PLC 连接点等），**不可手工插入**；`GRAPHICS` 的 `PXC-*` 等是端子图表用的图形符号，**不是逻辑端子**。统计用量时两者单列剔除。
- `MY_symbol` 等工程内嵌符号库随 `.edb` 走，跨工程未必同名；优先复制已有符号实例（原位粘贴改设备标识），必须新插时从同库选同名符号，保持原生功能定义。
- 符号名精确匹配（注意有的名称尾部带空格，如 `明纬 SDR/EDR 开关电源 `）；旧库/未用库（如 `MY_symbol_00`）不要误用。
- 新增 PLC I/O 点：输入/输出分别用工程在用的 `PLC_in`/`PLC_OUT` 等符号（以实测为准），仍按流程 A 走 GUI 复制。部分工程符号侧的 `FUNC_PLCADDRESS`/`FUNC_PLCPAIRCROSSREFERENCE` 等为空，地址与配对信息在总览侧通道对象——**验收必须多线符号 + 总览两侧都读**。
- 宏实例可能带脏设备名（如占位符未填的 `?`、旧页前缀、历史前导 `-`）；新增不要照抄，按当前规范与所在页前缀生成，改前先核对对象来源。

### B4 图框 / 表格模板 / 项目模板规则

**用哪个图框/表格/模板：一律查 `references/user-frames-templates.md` 登记表**（页类型→图框→表格绑定表 §1.1、资产文件与路径 §1.2、.zw9 模板清单 §1.3、用前核验 §3、PDF 断言素材 §4）。本节只记通用机制，不再列具体资产名。

- 规格与绑定：`PAGE_FORMPLOT`=图框（`.fn1`）、`PAGE_FORMULAR`=表格（封面/目录/箱柜清单/连接列表用 `.f26/.f06/.f18/.f27`）；Circuit 原理图、端子图表、PanelLayout 布局只绑图框不套报表表格（具体绑定以登记表 §1.1 为准）。
- **用前核验**：动手前按登记表 §3 做资产存在性断言（客机 PS2 兼容命令逐项核对文件名/大小），缺失立即报告，不静默回退。
- 表单名可能带与幅面不符的字样（登记表有标注的坑），以 `PlotFrame.Name` 与实际列宽为准，不要按名称判幅面；资产名称按完整名称精确匹配（含企业后缀与语言变体），不能只看前缀。
- 修改步骤：备份工程 `.edb/.elk` 与 `Data\图框/表格/模板\CASC` → 只改目标页属性绑定（或导入替换模板）→ 报表只逐页 `Reports().Update(page)` → 导出 PDF 并按登记表 §4 断言清单核对（四边/标题栏不越框、页数/页序不变）。
- 模板复用：`.zw9` 为整项目模板、`.ept` 页模板；首选模板见登记表 §1.3。工程 `.edb\Form.eod` 是内嵌副本，与全局同名源文件可能不同步：改全局源前备份并对比导出/页面属性；跨机器交付需确认目标机有同名全局模板。无同名 `.zw9` 时不要修改 `.edb` 文件名来“找模板”。
- **私有表单只能用同系列 `.zw9` 模板带入（2026-12-31 实测，规则见登记表 §2）**：`MY_*` 类私有表单在全局 `Data\表格\CASC` 不存在，仅内嵌在参考工程 `.edb\Form.eod` 与登记表列出的同系列 `.zw9` 里；整套新建按登记表首选模板 `CreateProject` 起工程，详见 `references/build-from-flexiv-template.md` 与 §7 流程 D。

### B5 已实测工程速查（细节见对应参考文件）

| 工程 | 页数 | 图框 | 表格（f26/f06/f18/f27） | 整项目模板 | 关键坑（详见参考） |
| --- | --- | --- | --- | --- | --- |
| 补苗（FLEXIV，样本一） | 52 | A3×48，A4×4（T1-01…04） | 1 / 2 / 3 / 6 | 无同名 `.zw9`；同系列模板另存 | A4 名表单套 A3 页；`GetProperty` 重名抛异常；缺失宏 `阀岛.ema`、`2PIN 对插接头.ema` |
| PG_粘度测试（FLEXIV，样本四） | 38 | A3×36，A4×2（T1-01/02） | 1 / 2 / 2 / 5 | 同名派生 `.zw9`（约 43 MB） | 同款 A4 名表单套 A3 页；`PILZ\PNOZ_SIGMA\750104.ema` 全树缺失；`-D2-01B21` 页前缀异常 |

> 各工程用到的宏/符号逐项清单、分页、缺失项、`MY_symbol` 使用数量等，全部归档在 B6 的参考文件里，**SKILL.md 不重复铺开**。

### B6 参考文档导航（按需读取，避免重复维护）

| 文件 | 角色（只读它该管的内容） |
| --- | --- |
| `references/user-frames-templates.md` | **图框/表格/模板登记表（唯一来源）**：用户规定资产套的页类型→图框→表格绑定、全局库文件与路径、.zw9 模板清单与首选/备选/禁用、私有表单规则、用前核验命令、PDF 断言素材；换资产只改此表 |
| `references/plc-io-workflow.md` | 流程 A 的 GUI 自动化细节、API 属性名与脚本结构、Standard 比对、报表/发布检查 |
| `references/bosch-v2-case.md` | 流程 A 回归基准案例一（K31:7→K31:8/I0.1、S31 回路、校验交付数字） |
| `references/xuepan-v11-case.md` | 流程 A 案例二（阀岛 7/8 号阀片新增 Q0.4/Q0.5 输出；报表陈旧刷新：T2/T3/目录可刷、T4 禁刷；页数 47→48 与还原交付核对） |
| `references/symbols-macros-flexiv.md` | 样本一（52 页）符号/宏实测：符号库与 4 个在用自定义符号、IEC/SPECIAL/GRAPHICS 边界、16 宏/897 功能分页清单、宏搜索范围完整目录清单（§1）、缺失宏与 `?` 设备名 |
| `references/symbols-macros-frames-pg.md` | 样本四（38 页）符号/宏/图框/模板实测：8 库、5 个在用自定义符号、14 宏/273 功能、A3×36/A4×2、f26×1/f06×2/f18×2/f27×5、缺失宏 750104、模板 `.zw9` |
| `references/frames-forms-flexiv.md` | 样本一（52 页）图框/表格/模板实测：A3×48/A4×4、f26×1/f06×2/f18×3/f27×6、无同名 `.zw9` 与同系列模板、`Form.eod`、API 反射重名坑、FX 风险清单 |
| `references/build-from-flexiv-template.md` | 流程 D 实测（2026-12-31~2027-01-01，图号 `MF-EL-02`，24 轮）：zw9 模板建工程、图框/表单来源错误→正确、删页残留 005-017、页名/图号写入、纯五段式标识、禁止自绘文本、`PropertyPlacement` 属性文本 API 片段、PDF 文本断言清单、未完成项（型号/规格属性文本） |
| `references/parts-db-workflow.md` | 流程 C 部件库实测：`ESS_part001.alk/.adb` 结构与备份回退、`MDPartsManagement`/`MDPartsDatabase`/`MDPart` API 与字段 ID 映射、多语言 `MultiLangString` 读写、G2 部件 `??_??`+`{{}}` 缺陷识别、客机编码/PS2/输出丢失等踩坑 |

## 5. 关键故障与修复速查

| 现象 | 根因 | 处理 |
| --- | --- | --- |
| 新 PLC 点不出现在总览交叉引用 | API 新建/复制出独立端子，`MAINXF/PAIRXF` 空、`ISPLACEDOV=0` | 回退该点，按 A2 在 EPLAN 界面复制已配对端子并“不改更”改地址 |
| 复制后自动生成 `...K81` | 插入模式选了“编号” | 重来，选“不改更(D)”保留原设备标识 |
| 改地址后报通道冲突 004-020 | 副本继承源通道代号（如 `0`） | 设 `FUNC_PLCCHANNEL_DESIGNATION_MANUAL` 为目标通道号，确认配对仍在 |
| 新增 004-085 警告 | 副本 `FUNC_PLCDATATYPE` 空 | 设 `FUNC_PLCDATATYPE="BOOL"` |
| 004-021 重复地址 / 017-007 / 007-005 | 在 API 新建点强写 `FUNC_PLCADDRESS` 产生重复 PlcIO 或无原生配对 | 不在 API 新建点上强写；走 GUI 复制，再 `Generate.Connections` |
| 复制后点击符号报“相同符号叠加不允许” | 仍在放置模式 | Enter 关提示，Esc 两次退出放置，再选中/`Alt+Enter` |
| `Reports.GenerateProject` 后页数变多 | 自动生成新报表页/模板页 | 回退；改用 `Reports.Update(page)` 逐页刷新既有报表 |
| 单刷 T4 报表后 T2/T4 页全丢（页数骤减）或抛 `InvalidHandleException S063175` | 该工程报表处于陈旧/句柄失效状态，刷新 T4 连带删除连接/清单报表页 | 用备份整目录回滚；**不刷新 T4**（内容未变时保持原样并在证据表说明）；只按安全顺序刷 T2/T3/目录 |
| 刷 T2 后同会话页数不变、关闭重开多 1 页 | 报表刷新触发关联报表重排/增续页（如 T3 电缆表 2→3 页） | 以“关闭重开”后页清单为准；核对页类型清单与 PDF 行差异，证据表说明页数变化并经用户确认 |
| 目录页没有新页/日期仍是旧值 | 目录页也是报表，需单独刷新 | 对 `AB-01`（等目录页）执行 `Reports().Update(page)`，重开后核对目录含新页 |
| 新 PLC 输出对齐后 CDP 线号/截面为空，赋 `CDP_CON_*` 报 S063113 | CDP 属性属 `ConnectionDefinitionPoint` 类且只读 | 保留 try/catch；`Generate.Connections` 后自动补齐（BU/0.5/=/mm²），回读 CDP 验收 |
| 参考工程找不到/找错 | 到别的路径另找参考 | 默认先到客机 `C:\Users\Public\EPLAN\Data\项目\<客户>\*.edb` 找；用户给定路径优先 |
| 还原检查 0/0 断言失败但接受基线错误 | 客户工程有继承基线错误 | 按用户确认的基线阈值/新增 delta 断言，不放宽检查项，证据记录对象转移 |
| `GetProperty("PAGE_FORMPLOT")` 抛 `AmbiguousMatchException` | 属性表有重名项 | 遍历 `GetProperties()` 按名称包含取值；图框用 `PlotFrame.Name/Size` |
| 判宏缺失但只搜了 `MY MACRO` | 宏分散在整棵 `CASC` 厂商目录 | 按 B2 全树递归搜索并核对插入中心树后再定论 |
| 西门子元件判无 2D/3D 宏 | 只搜了本机宏库，没查原厂图库 | 本机全树确认缺失后优先到 Siemens BildDB（EPLAN 数据库）检索下载：`https://www.automation.siemens.com/bilddb/search.aspx?multipleObjectTypes=61\|64\|63\|65\|60` |
| 按订货号查部件库返回空/误判缺件 | 原厂西门子条目带 `SIE.` 前缀（如 `SIE.6ES7214-1AH50-0XB0`） | 先关键字模糊搜（`db.Parts` 遍 PartNr/DESCR1/NOTE）再定论；命中时先问用户选新建/直接引用/只补全（见 C1） |
| 新代次部件中文列空白或描述带 `{{…}}` | 数据源 `ARTICLE_DESCR1` 写了 `??_??` 语言 + `{{}}` 重复串，`DESCR2/NOTE/QUANTITYUNIT` 缺 `zh_CN` | 按 C3 重写 DESCR1 为 zh_CN+en_US，其余字段保留原语种追加 zh_CN；`??_??` 技术字段属正常，勿批量改 |
| `eplan_run_module` 返回 OUTPUT 为空但 `EXE_EXIT=0`，或中文日志乱码疑似写坏 | MCP 回传截断；客机 GBK 控制台 + PS2 `Out-File` 双重转码 | 用 `eplan_fetch` 取 `C:\EplanMCP\jobs\j_<id>\out.txt`；中文落库在模块内做字符串/UTF-8 字节断言（见 C4），不靠日志 |
| 客机 PS 报 `找不到与参数名称“File/Raw/Depth”匹配的参数` | 客机 PowerShell 2.0 | `Get-ChildItem \| Where-Object {-not $_.PSIsContainer}`、`[IO.File]::ReadAllText()` |
| 新页 `PAGE_FORMPLOT`/`PAGE_FORMULAR` 写了却不生效，PDF 图框变成 `EPLAN GmbH & Co. KG`、占位 `0 76 / 8 93 / 5` | 干净模板（IEC_bas001）工程里引用了参考工程的私有 FLEXIV 表单（全局 `Data\表格\CASC` 无 `MY_*` 表单，写不进；构建日志 `NEWPAGE … form= frame=` 为空） | 改用同系列 `.zw9` 模板 `CreateProject(elk, zw9)` 起工程（§7 D1）；PDF 断言 `EPLAN GmbH`=0、`非夕科技`/`Flexiv Robotics`>0 |
| 删模板页后 Standard 报大量 `005-017 目标和/或源不存在`，`Connection.Remove` 抛 `S063124`，`CompressProject(p,"")`+`Reorganize(p,false)` 也不清 | 删页遗留孤立派生连接；API 打开工程不进 GUI、第二实例报 `CFG\install.xml doesn't exist`，GUI 压缩通道不可用 | 整套交付不删页（保留模板页逐页改名+清空+重建）；少量样张接受并在证据表记录残留、不作门槛 |
| 设备标识在 PDF 显示成 `-C1-10K11` 或 `=+-A0-01F11` | `SetTag` 拼了 `"-"+tag`；结构标识为空 `=+-` | 纯五段式写 `f.Name = tag`、`f.VisibleName = tag`；结构用 `=EFS+EC`；PDF 断言 `-C1-10K11`=0、`=+-`=0 |
| 封面标题栏图号仍是模板默认 `F20250826-01a` | 只改了工程属性，没改封面页 `PAGE_DRAWINGID`（旧值 `??_??@F20250826-01a;`） | 反射取封面页 `PAGE_DRAWINGID`，`PropertyValue.Set("MF-EL-02")` 写入；PDF 断言旧图号=0、新图号>0 |
| 图面文字靠自绘文本框/边框堆出来，被用户判「不要自己添加文本框」 | 用 `Page.DrawText/DrawLine/DrawRect` 自绘 | 自绘函数直接禁用；文字只用 EPLAN 原生符号、图框/表单字段、属性文本（§7 D4/D5） |
| 型号/规格文字（`3RT2015`/`LRD10C`/`YE3-90L`）在 PDF 计数为 0 | 未给符号建部件属性 `PropertyPlacement`；或建了但 `AnyPropertyId.Index=0`（部件属性 1 基，Index=0 时 Contents 为空、不渲染） | `aid=(AnyPropertyId)20919(FUNC_ARTICLE_ORDERNR); aid.Index=1; new PropertyPlacement().Create(f,aid)`；描述用 `20193`；`AddArticleReference` 需主功能（非主功能抛 `S063074`，样张可把该功能置 `IsMainFunction=true`） |

## 6. 工作流 C：部件库查询、新增与多语言补全（`ESS_part001.adb`）

> 字段 ID 全表、`MDPartsManagement`/`MDPartsDatabase`/`MDPart` API 实测成员、脚本骨架与踩坑见 `references/parts-db-workflow.md`。

### C1 先澄清、先搜库，再决定动作

- 用户说“新增部件库”时先区分：**新建库文件** 还是 **往现有库加/补部件**；客机 2022 生效库为 `C:\Users\Public\EPLAN\Data\部件\CASC\ESS_part001.adb\`（入口 `ESS_part001.alk` 指向，8570 部件），须经用户确认目标库与深度（仅主数据 / 完整功能模板）。
- **先搜库再判缺失**：西门子原厂条目带 `SIE.` 前缀（`SIE.6ES7214-1AH50-0XB0` 等），可能已带完整数据（37 个功能模板连接点、宏引用、图片、GTIN、尺寸/重量）。命中时用 `AskUserQuestion` 让用户选：新建无前缀独立部件号 / 直接引用现有件 / 只补全现有 SIE. 件；**不得擅自新建重复条目**。
- 只改用户确认的库；默认不挂任何工程（除非用户明确要求）；用户未指定字段一律不动。

### C2 写前备份（硬门禁）

- 客机整目录复制 `ESS_part001.adb\`（全部 eod/eox）+ `ESS_part001.alk` 到 `C:\EplanMCP\backup\parts_YYYYMMDD_HHMM\`，核对文件数与总字节一致；确认无 eplan/W3u 进程。
- 回退：关闭 EPLAN 后把备份目录覆盖回 `C:\Users\Public\EPLAN\Data\部件\CASC\`（部件库无 EPLAN Undo）。

### C3 API 写入与多语言

- `new MDPartsManagement().OpenDatabase(alk路径)` → 校验 `IsReadOnly=false`、`ExistsPart` 预检 → `db.CreateTransaction()` → 改字段 → `tx.Commit()`（catch 内 `Rollback()` 后 rethrow）→ `finally db.Close()`。
- 多语言字段（`ARTICLE_DESCR1/DESCR2/NOTE/QUANTITYUNIT`）：`MultiLangString` + `ISOCode.Language.L_zh_CN`（枚举是 `ISOCode+Language` 嵌套类型）。**追加语言**：`ToMultiLangString()` → `DeleteString(lang)`（try）→ `AddString(lang, text)` → `v.Set(m)`，保留 en/de/es/fr；**整字段重写**：`new MultiLangString()` 重新装配后 `Set`。
- 识别 G2 类数据缺陷：`ARTICLE_DESCR1` 存成 `??_??@{{…}};??_??@…;`（非法语言 + 重复占位）且其余描述缺 `zh_CN`；`??_??` 用于原厂单语技术字段属正常，**勿批量改写**。

### C4 验收（重开断言，不信日志）

- 重新 `OpenDatabase` 读回：目标字段 PASS（模块内字符串相等 + UTF-8 字节 hex 固化期望值，如 `件`=E4BBB6）；原语种保留；`ARTICLE_DESCR1` 不含 `??_??`/`{{`/`}}`；`FunctionTemplatePositions.Length` 与 `Parts.Length` 未变；`FAIL_COUNT=0`。
- 宿主机输出的中文乱码多由客机 GBK 控制台 + PS2 `Out-File` 双重转码导致，不等于写坏；MCP 回传丢失时用 `eplan_fetch` 取客机 `out.txt`。

### C5 实证基线（2026-12-30）

`SIE.6ES7214-1AH50-0XB0`（DC/DC/DC）与 `SIE.6ES7214-1HH50-0XB0`（DC/DC/RLY）：`ARTICLE_DESCR1` 修复为 zh_CN+en_US；`ARTICLE_DESCR2` 追加 `zh_CN@中央处理单元`；`ARTICLE_NOTE` 追加西门子官网中文描述；`ARTICLE_QUANTITYUNIT` 追加 `zh_CN@件`。部件总数 8570、每件 37 个连接点、宏/图片/GTIN/尺寸/重量/制造商均未变，`VERIFY_ALL_PASS`。脚本留档：`eplan-mcp\work\dev\{ProbePartDetail,ProbeMls,FixPartZh,VerifyPartZh}.cs`。

## 7. 工作流 D：按客户模板从零出整套图纸（实测，2026-12-31~2027-01-01）

> 详细实测、错误→正确对照、API 片段与 PDF 断言清单见 `references/build-from-flexiv-template.md`；图框/表单盘点见 `references/frames-forms-flexiv.md`。

### D1 先冻结「参考工程标准」，再选模板

- **资产选型和路径一律取 `references/user-frames-templates.md` 登记表**：页类型→图框/表格绑定取登记表 §1.1，`.zw9` 模板取登记表 §1.3（首选/备选/禁用已标明），动手前按登记表 §3 做存在性核验。
- 只读盘点参考工程（默认 `C:\Users\Public\EPLAN\Data\项目\<客户>\<工程>.edb`）：记录每类页的图框 `PlotFrame.Name/Size`、表单 `PAGE_FORMULAR`、页名结构与设备名写法，与登记表逐项比对，差异写入证据表后再动手（登记表未覆盖的新资产套按登记表 §5 流程先补登记）。
- **有私有表单需求 → 必须用登记表指定的同系列 `.zw9` 模板起工程**：`new ProjectManager().CreateProject(elk, zw9路径)`。不得用 `IEC_bas001` 干净模板 + 写 `PAGE_FORMPLOT/PAGE_FORMULAR` 指向私有表单（写不进、退回 EPLAN 默认图框，判定见登记表 §2/§4）。

### D2 模板页与页名

- 在模板工程上删页会残留孤立连接（`005-017`，API 不可清，见 §1 铁律 12）。样张可「留封面 + 删其余页」并记录残留；整套交付**不删页**：保留模板页逐页改名 + 清空 + 重建。
- 新页命名：`Page.Create` 忽略 `PAGE_FULLNAME`，必须新建后反射写 `PAGE_FULLNAME`（`PropertyValue pv; pv.Set("=EFS+EC/C1-10"); pi.SetValue(pg.Properties, pv, null)`）；中文页名写 `PAGE_NOMINATIOMN`。
- 在 zw9 工程中新建 Circuit 页：`PagePropertyList.PAGE_FORMPLOT = <登记表 §1.1 规定图框名>` → `Page.Create(project, DocumentType.Circuit, props)` → 再赋一次 `np.Properties.PAGE_FORMPLOT` → 改名。
- 标题栏图号：封面页 `PAGE_DRAWINGID` 默认值如 `??_??@F20250826-01a;`（模板默认图号，见登记表 §4 禁串），反射写入本项目图号（`PropertyValue.Set(...)`）；工程属性同时写 `PROJ_DRAWINGNUMBER/PROJ_PROJECTNUMBER/PROJ_DOCUMENTNUMBER/PROJ_RESPONSIBLEFORPROJECT/PROJ_CREATOR`。

### D3 元件与设备标识

- 标识一律**纯五段式**（`A0-01Q21`、`C1-10K11`、`C1-10X11`），无前缀、无前导 `-`、无空结构 `=+-`；`f.Name = tag`、`f.VisibleName = tag`（内部全名带 `=EFS+EC-` 属正常）。
- 符号用工程内嵌 `IEC_symbol`/`SPECIAL` 原生符号 + `Generate.Connections`；不造符号、不手绘方框/线条。
- 部件挂接：`Article.Create(project, "MF-"+partNr, "1")` + `ARTICLE_MANUFACTURER/ARTICLE_TYPENR/ARTICLE_ORDERNR/ARTICLE_DESCR1/ARTICLE_CHARACTERISTICS` + `f.AddArticleReference(pn, "1", qty)`（工程内部件号加前缀避免与系统部件库冲突）。

### D4 图面文字只用原生对象

- **禁止自绘文本框/线条/边框**（`DrawText`/`DrawLine` 直接禁用）；图面文字来源只允许：图框/表单字段、符号属性文本、连接点代号。
- 原生属性文本（已验证）：`NoLabels(sr)` 隐藏全部 → `ShowProp(sr, propId, dx, dy, h, align, color)` 显示指定属性（`new PropertyPlacement().Create(sr, propId)`；成员 `DisplayedProperty/IsVisible/IsDocked/UndockText()/Rotation/Height/Justification/Location/TextColorId`）；实测 ID：`20010` 设备标识、`20028` 连接点代号。
- **型号/规格/描述**必须用部件属性文本随符号显示。2027-01-01 第 25 轮探针实测可用：`var aid=(AnyPropertyId)20919; aid.Index=1;`（**部件属性是 1 基索引**，`Index=0` 取不到值、PDF 不渲染）→ `new PropertyPlacement().Create(f, aid)`；属性 ID：`20919=FUNC_ARTICLE_ORDERNR`、`20193=FUNC_ARTICLE_DESCR1`、`20194=FUNC_ARTICLE_DESCR2`、`20100=FUNC_ARTICLE_PARTNR`、`20921=FUNC_ARTICLE_MANUFACTURER`（`Properties.Article.ARTICLE_TYPENR` 等静态常量不存在）。`AddArticleReference` 需主功能（`FUNC_CANHAVEARTICLEDATA=1`，否则 `S063074`）。

### D5 验收（PDF 文本计数 + 元数据）

用宿主机 python312 + pypdf 逐项计数断言：页数/幅面（A3 842×595pt）/无空页；`Author/Creator=EPLAN_DESIGNER`、`Title=<工程图号>`；五段式标识各 1；**必须出现串与禁串一律取登记表 §4 断言清单**（客户标题栏字样、本项目图号、`EPLAN GmbH`=0、默认图框占位=0、模板默认图号=0、`=EFS+EC-`/`=+-`/前导 `-` 标识=0）；型号串出现；全文字符量无大段自绘说明。样张可接受删页残留（记录 Standard 数字、不作门槛），整套交付另行归零或按确认 delta。
