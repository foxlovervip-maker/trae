# 按 FLEXIV 客户模板从零出整套图纸：实测与硬规则（EPLAN 2022.0.3）

> 来源：2026-12-31 ~ 2027-01-01「三相异步电机正反转」项目（图号 `MF-EL-02`，共 24 轮，样张 2 页 = 封面 `=EAA/AA-00` + 电机主回路 `=EFS+EC/C1-10`）。
> 工程/脚本留档：`D:\TRAE CN\teams\runs\20270101-1230-motor-fwd-rev\t2_ELAN绘图\`（`src\BuildV2.cs`、`evidence.md`、`sample_v3\evidence_sample.md`）。
> 本文只记录「新建整套图纸」路线的实测事实；符号/宏/图框盘点仍见 `frames-forms-flexiv.md`、`symbols-macros-flexiv.md`。

## 0. 一句话结论

要出与参考工程一致的 FLEXIV 图框 + 原生表单（封面/目录/清单/连接列表），**必须用同系列整项目模板 `.zw9` 新建工程**（`CreateProject(elk, zw9路径)`），图框/表单随模板内嵌进工程；**不要**在干净模板（`IEC_bas001`）新建工程后给页面写 `PAGE_FORMPLOT`/`PAGE_FORMULAR` 指向参考工程私有表单——写不进，PDF 会退回 EPLAN 默认图框。设备标识一律纯五段式（无前缀、无前导 `-`、无空结构），型号/规格只用原生属性文本随符号显示，**禁止自绘文本框/线条**。

## 1. 资产可用性（实测）

| 资产 | 实测结论 |
| --- | --- |
| 参考工程 | `C:\Users\Public\EPLAN\Data\项目\FLEXIV\国兴农补苗项目.edb`（52 页，只读）：图框 `A3_001 -FLEXIV`×48、`A4_001 -FLEXIV`×4（T1-01…04）；表单 `MY_firstpage-A3 - FLEXIV`(f26，封面 AA-00)、`F06_002`(f06，目录 AB-01/02)、`MY_F18_A4-两列`(f18，T4-01…03)、`MY_F27_004-V03_A3-sheet`(f27，T2/T3) |
| 全局图框库 | `C:\Users\Public\EPLAN\Data\图框\CASC\` 有 `A3_001 -FLEXIV.fn1`、`A4_001 -FLEXIV.fn1`、`… EN`、`…_firstpage` 等 |
| 全局表格库 | `C:\Users\Public\EPLAN\Data\表格\CASC\` **只有通用表**（`F06_002.f06`、`F18_001/002`、BRADY 系列 `.f27` 等），**没有 `MY_*` 系列表单**；参考工程的 `MY_*` 表单只存在于其 `.edb\Form.eod` 内嵌副本里，无 API 可导出/导入到干净工程 |
| 可用整项目模板 | `C:\Users\Public\EPLAN\Data\模板\CASC\国兴农AI识别单元.zw9`（18 页，内嵌同款 FLEXIV 图框/表单，约 45 MB）；同系列另有 `国兴农六盘上下料V1.0.zw9`、`国兴农穴盘移栽.zw9`、`PG_粘度测试_20250707.zw9` |

## 2. 硬规则：错误做法 → 正确做法

| # | 项 | 错误做法（前 16 轮，已被用户判为「图框与命名不匹配知识库」） | 正确做法（第 19–24 轮实测通过） |
| --- | --- | --- | --- |
| 1 | 图框/表单来源 | 干净模板 `IEC_bas001` 建工程 + 新建页写 `PAGE_FORMPLOT="A3_001 -FLEXIV"` / `PAGE_FORMULAR="MY_…"`。构建日志 `NEWPAGE … form= frame=`（两属性为空、未生效），PDF 渲染成 EPLAN 默认图框：`EPLAN GmbH & Co. KG`、占位 `0 76 / 8 93 / 5` | `new ProjectManager().CreateProject(elk, @"C:\Users\Public\EPLAN\Data\模板\CASC\国兴农AI识别单元.zw9")`；图框/表单随模板内嵌。在 zw9 工程里**新建** Circuit 页时写 `PAGE_FORMPLOT="A3_001 -FLEXIV"` 才生效 |
| 2 | 模板页处理 | 在模板工程上批量 `Page.Remove()` 删页后继续出图：残留孤立派生连接（52 页骨架删 49 页 → 56×`005-017 目标和/或源不存在`；zw9 样张删 17 页 → `13E/7W`）；`Connection.Remove` 抛 `S063124`；`CompressProject(p,"")` + `Reorganize(p,false)` 不清；API 打开的工程不进 GUI、第二实例报 `CFG\install.xml doesn't exist`，GUI 压缩通道不可用 | 少量样张：zw9 上「保留封面页（含 `MY_firstpage` 表单）+ 删其余页」可出图，但必须把删页残留（Standard 非 0/0）写进证据表、不作门槛。整套交付：**不要删页**——保留模板页逐页改名 + 清空 + 重建，或按用户确认的基线 delta 口径记录 |
| 3 | 页名 | 期望 `Page.Create` 时带 `PAGE_FULLNAME` 命名（被忽略，新页只得 `/n`） | 新建后用反射写 `PAGE_FULLNAME`（`PropertyValue pv; pv.Set("=EFS+EC/C1-10"); pi.SetValue(pg.Properties, pv, null)`）改名；页名中文用 `pg.Properties.PAGE_NOMINATIOMN = Zh("电机主回路（正反转）")` |
| 4 | 标题栏图号 | 依赖模板默认值，封面图号仍是 `F20250826-01a`（旧值 `??_??@F20250826-01a;`） | 对封面页 `=EAA/AA-00` 反射取 `PAGE_DRAWINGID`（无参属性），`PropertyValue.Set("MF-EL-02")` 写入；同时写工程属性 `PROJ_DRAWINGNUMBER` / `PROJ_PROJECTNUMBER` / `PROJ_DOCUMENTNUMBER` / `PROJ_RESPONSIBLEFORPROJECT` / `PROJ_CREATOR`。PDF 核验：`F20250826-01a`=0、`MF-EL-02`=7 |
| 5 | 设备标识 | `SetTag` 写 `f.Name = "-" + tag` → PDF 出现 `-C1-10K11`；结构写成空 `=+-` → `=+-A0-01F11` | 五段式**纯写**：`f.Name = tag`（内部全名会是 `=EFS+EC-C1-10K11`，属正常）、`f.VisibleName = tag`；结构标识必须是 `=EFS+EC`（不得 `=+-`）。PDF 断言：`C1-10K11` 等各 1；`=EFS+EC-`=0、`=+-`=0、`-C1-10K11`=0 |
| 6 | 说明文字/边框 | 用 `Page.DrawText/DrawLine/DrawRect` 自绘文本框、表头、边框补标题栏/型号文字（文字量 2089 字符） | **禁止自绘**：`DrawText`/`DrawLine` 直接 `return` 禁用（文字量降至 874 字符）。图面只留 EPLAN 原生符号、连线、图框/表单字段、原生属性文本 |
| 7 | 型号/规格文字 | 自绘文本或干脆不显示 | 原生属性文本随符号显示（见 §3）；部件与引用先挂好（`Article.Create` + `AddArticleReference`）。**未跑通前不得用自绘文本冒充**，如实标 fail 并写入 next_hint |
| 8 | 写入者 | 默认 OS 用户名进 PDF/标题栏 | `EPLAN_CUSTOM_USER=EPLAN_DESIGNER`；PDF `Author/Creator=EPLAN_DESIGNER`、`Title=MF-EL-02` |

## 3. 已验证 API 片段（`src\BuildV2.cs`）

```csharp
// 1) zw9 模板建工程
project = new ProjectManager().CreateProject(elk, @"C:\Users\Public\EPLAN\Data\模板\CASC\国兴农AI识别单元.zw9");

// 2) 封面页写图号
PropertyInfo pdi = null;
foreach (PropertyInfo c in cover.Properties.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
    if (c.Name == "PAGE_DRAWINGID" && c.GetIndexParameters().Length == 0) { pdi = c; break; }
var pv2 = new PropertyValue(); pv2.Set("MF-EL-02");
pdi.SetValue(cover.Properties, pv2, null);

// 3) 新建 Circuit 页（zw9 工程内图框生效）+ 改名
var props = new PagePropertyList(); props.PAGE_FORMPLOT = "A3_001 -FLEXIV";
var np = new Page(); np.Create(project, DocumentTypeManager.DocumentType.Circuit, props);
np.Properties.PAGE_FORMPLOT = "A3_001 -FLEXIV";
np.Properties.PAGE_NOMINATIOMN = Zh("电机主回路（正反转）");
RenamePage(np, "=EFS+EC/C1-10");   // 反射写 PAGE_FULLNAME（PropertyValue）

// 4) 纯五段式设备标识
f.Name = tag;            // 内部全名 =EFS+EC-C1-10K11
f.VisibleName = tag;     // 显示标识符 = C1-10K11

// 5) 挂部件（工程内部件号加 MF- 前缀避免与系统部件库冲突）
var art = new Article(); art.Create(project, "MF-" + partNr, "1");
art.Properties.ARTICLE_MANUFACTURER = maker;
art.Properties.ARTICLE_TYPENR = typeNr;
art.Properties.ARTICLE_ORDERNR = typeNr;
art.Properties.ARTICLE_DESCR1 = Zh(descr);
art.Properties.ARTICLE_CHARACTERISTICS = Zh(tech);
f.AddArticleReference("MF-" + partNr, "1", 1);

// 6) 原生属性文本（本地属性文本）：先全隐，再按需显示
static void NoLabels(SymbolReference sr)
{
    if (!sr.UseLocalPropertyPlacements) sr.SwitchLocalPropertyPlacements(true);
    foreach (var t in sr.PropertyPlacements) t.IsVisible = false;
}
static void ShowProp(SymbolReference sr, AnyPropertyId propId, double dx, double dy, double h, Align align, short color = 0)
{
    var t = sr.PropertyPlacements.FirstOrDefault(k => k.DisplayedProperty == propId);
    if (t == null) { t = new PropertyPlacement(); t.Create(sr, propId); }
    if (t.IsDocked) t.UndockText();
    t.IsVisible = true; t.Rotation = 0; t.Height = h;
    t.Justification = align; t.Location = P(dx, dy); t.TextColorId = color;
}
// 实测属性 ID：20010 = 设备标识（标签，labelDx=-6, labelDy=1.4, Height=2.75, MiddleRight）；20028 = 连接点代号（Height=1.5）
```

- `PropertyPlacement` 已验证成员：`DisplayedProperty`、`IsVisible`、`IsDocked`、`UndockText()`、`Rotation`、`Height`、`Justification`、`Location`、`TextColorId`；新建用 `new PropertyPlacement().Create(sr, propId)`（`sr` 为 `SymbolReference`/`Function` 的 `PropertyPlacements` 集合宿主）。
- **部件属性文本（型号/描述）——第 25 轮探针实测通过（ProbePPArt 1~5）**：
```csharp
// AnyPropertyId：int 隐式转换可用（op_Implicit(Int32)->AnyPropertyId）；另有 AnyPropertyId() / AnyPropertyId(Project,string)
// PropertyPlacement.Create 重载：Create(SymbolReference, AnyPropertyId) / (…, Boolean bFromDevice) / (…, RelationType, Int32 iRelIndex)
// Function 属性表实测的部件属性 ID（Properties.Article.ARTICLE_TYPENR 等静态常量不存在，反射 0 命中）：
//   20919 = FUNC_ARTICLE_ORDERNR（订货号/型号）  20193 = FUNC_ARTICLE_DESCR1（描述1）
//   20194 = FUNC_ARTICLE_DESCR2                20100 = FUNC_ARTICLE_PARTNR
//   20921 = FUNC_ARTICLE_MANUFACTURER
static void ShowArtProp(Function f, int propId, double dx, double dy, double h, Align align, short color = 0)
{
    var aid = (AnyPropertyId)propId;
    aid.Index = 1;                      // ★ 部件属性是 1 基索引：Index=0 时 Contents 为空、PDF 不渲染
    var t = f.PropertyPlacements.FirstOrDefault(k => k.DisplayedProperty.AsInt == propId && k.DisplayedProperty.Index == 1);
    if (t == null) { t = new PropertyPlacement(); t.Create(f, aid); }
    if (t.IsDocked) t.UndockText();
    t.IsVisible = true; t.Rotation = 0; t.Height = h;
    t.Justification = align; t.Location = P(dx, dy); t.TextColorId = color;
}
```
- 读值验证：`f.Properties[(AnyPropertyId)20919, 1]` → `3RT2015-2KB42`（`Index=0` 抛 `S063172`）；`Index=1` 建出的 `PropertyPlacement.Contents` = `??_??@3RT2015-2KB42;`，PDF 实测出现 `3RT2015`/`交流接触器`。
- 写值不可行：`f.Properties[(AnyPropertyId)20919, 0] = pv` 抛 `SettingValueFailedException S063113`（部件属性为只读派生）。
- 挂件前提：`AddArticleReference` 需功能定义 `FUNC_CANHAVEARTICLEDATA=1`（主功能）。SL3 主触点作非主功能时抛 `CannotAddArticleException S063074`；仅 2 页样张时把 C1-10 的 K11/K21 置 `IsMainFunction=true` 再挂件即可（整套时主功能是 H2-01 线圈，C1-10 触点保持非主功能、不挂件）。
- 规格 `ARTICLE_CHARACTERISTICS` 在 Function 属性表没有对应 `FUNC_ARTICLE_*` ID，无法直接显示；需要时写 `ARTICLE_DESCR2` 并显示 `20194`。
- 版式（C1-10 实测不压线）：标签 `MiddleRight` 锚点 `(-6.5, 1.6)`、`h=2.75`；型号行 `(-6.5, -2.0)`、`h=2.0`；描述行 `(-6.5, -4.8)`、`h=1.8`（M11 标签 dy=0 时改用 `(-6.0, -3.8)`）。

## 4. PDF 文本断言清单（pypdf，宿主机 python312）

| 检查项 | 期望（2 页样张 r24 实测） |
| --- | --- |
| 页数 / 尺寸 / 空页 | 2 页、842×595 pt（A3 横向）、无空页 |
| 元数据 | `Author/Creator=EPLAN_DESIGNER`、`Title=MotorFwdRev_MF-EL-02` |
| 五段式标识 | `C1-10K11`=1、`C1-10K21`=1、`C1-10F21`=1、`C1-10M11`=1、`C1-10X11`=1 |
| 禁串 | `=EFS+EC-`=0、`=+-`=0、`-C1-10K11`=0、`F20250826-01a`=0、`EPLAN GmbH`=0 |
| FLEXIV 图框/表单 | `非夕科技`=4、`Flexiv Robotics`=4、`MF-EL-02`=7 |
| 型号/规格属性文本 | `3RT2015-2KB42`≥2、`LRD10C`≥1、`YE3-90L-4`≥1（r25 已达成，见 §3.1）；r24 及以前为 0 |
| 自绘文字 | 全文 ~874 字符，无大段说明文字 |
| Standard | 样张（删 17 页模板页）口径 `Pages=2 Functions=8 Conns=21 Errors=13 Warnings=7 Others=15`，不作门槛；整套交付必须另行归零或按确认 delta |

## 5. 遗留与后续

- 样张（第 25 轮）`status=pass`：型号/描述属性文本已显示（`3RT2015-2KB42`=2、`LRD10C`=1、`YE3-90L-4`=1），r24 各项不回归；详见 `sample_v3\evidence_sample.md`。
- 样张 Standard 口径 `Errors=11 Warnings=7 Others=15`（r24 为 13E/7W/15O，K11/K21 变主功能后少 2 错），残留为删 17 张模板页遗留，不作门槛。
- 规格 `ARTICLE_CHARACTERISTICS` 无对应 `FUNC_ARTICLE_*` ID，本轮未显示；13 页整套的 K11/K21 型号文字应放到 H2-01 线圈主功能侧（未做/未验证该页布局）。
- 13 页整套（AA-00/AA-02/AB-01/A0-01/A0-04/A5-01/A5-02/C1-10/H1-01/H2-01/T4-01/T1-01/T2-01）**未**按新路线重建；`deliver_v2\` 仍是路线 A（IEC_bas001 + A3 文本表）产物，不得作为交付版。
- 若用户确认样张样式后铺满 13 页：不删模板页（避免 005-017 残留），逐页改名+清空+重建；或按确认的基线 delta 口径出证据表。
