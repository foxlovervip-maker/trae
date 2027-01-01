# EPLAN PLC IO 二次表示工作流参考

## 1. 环境与运行器

本机实测结构（适用于同类 VMware 客机环境）：

- 宿主机工作区：`D:\TRAE CN\Eplan_Work`；客机工程/脚本目录：`C:\EplanMCP\work\...`、`C:\EplanMCP\work\inspect\...`。
- 客机 `eplan-mcp.exe ps <hostScript>` 在客机执行 PowerShell；`eplan-mcp.exe fetch <guestPath> <name>` 下载到宿主机交换目录。
- 客机 `eplan-runenv.exe <Job> <src.cs> "ENV:EPLAN_CUSTOM_USER=EPLAN_DESIGNER" <args...>` 执行 C# EPLAN API 作业。
- 客机 PowerShell 版本可能是 PS2：不支持 `Get-ChildItem -Directory`、`-File`、`-Depth`、`-Tail`、`ConvertTo-Json` 等；使用 `Where-Object { $_.PSIsContainer }` / `Where-Object { -not $_.PSIsContainer }`。PS2 另有数组坑：`$x = Get-ChildItem ... | Where-Object ...` 为空时 `@($x).Count` 可能返回 1（`@($null).Count`），判空用 `$null -eq $x` 或给管道外包 `@(...)`。
- `eplan-mcp.exe run` 的模块 `Console.WriteLine` 可能不回显到宿主机；模块把关键日志**写文件**（如 `...\dev\xxx.log`）后再 `fetch` 回宿主机读取。
- `fetch` 只落宿主机 `eplan-mcp\exchange`；交付目录文件在宿主机再复制（用 python `shutil.copyfile` 等，避免 shell 的 copy 限制），并重算 SHA-256 与模块日志比对。
- 客机参考工程默认位置：`C:\Users\Public\EPLAN\Data\项目\<客户>\<工程>.edb/.elk`（用户指定优先，见 SKILL.md §1 铁律 7）。工程链接文件 `<工程>.elk` 是 UTF-16LE BOM 文本，内容为 `<工程>.edb\r\n14.0\n`。
- 宿主机 Shell 沙箱若拒绝 `eplan-mcp.exe ps/fetch` 或写文件，按环境规则使用 `dangerouslyDisableSandbox: true` 重试。

## 2. 判断二次表示是否真的配对

只读读取 `Function.Properties`：

```csharp
string addr   = Convert.ToString(f.Properties.FUNC_PLCADDRESS);
string main   = Convert.ToString(f.Properties.FUNC_MAINCROSSREFERENCE);
string pair   = Convert.ToString(f.Properties.FUNC_PLCPAIRCROSSREFERENCE);
string placed = Convert.ToString(f.Properties.FUNC_ISPLACEDIN_OVERVIEW);
string chanM  = Convert.ToString(f.Properties.FUNC_PLCCHANNEL_DESIGNATION_MANUAL);
string dt     = Convert.ToString(f.Properties.FUNC_PLCDATATYPE);
```

成功判据（以 H1-01/A5-01 为例）：

- 多线点 `h8`：`ADDR=I0.1`、`MAIN= =EFS+EC/A5-01.3`、`PAIR= =EFS+EC/A5-01.4`、`ISPLACEDOV=1`、`CH_MAN=1`、`DT=BOOL`。
- 总览点 `a8`：`PAIR= =EFS+EC/H1-01.8`，字符地址由配对自动派生为 `=EFS+EC-H1-01S31:12`。
- 总览页 PDF 文本出现倒排的竖排标签（PDF 抽取为 `停暂作动8.10-1H/` 即 `/H1-01.8 动作暂停` 的竖排抽取结果）。

禁止直接给 `FUNC_MANUALCROSSREFERENCE`、`FUNC_MAINCROSSREFERENCE`、`FUNC_ISPLACEDIN_PAIRCROSSREFERENCE`、`FUNC_PLCADDRESS` 新对象赋交叉引用值；只读属性会抛 `EmptyPropertyException`/`SettingValueFailedException S063113`，强设地址会产生重复 PlcIO。

### 2.1 阀岛 / 气缸类输出新增（实测补充，见 `references/xuepan-v11-case.md`）

- **画法参照原型**：同页其它阀岛输出列（或同工程其它气缸页）就是模板，链路为：`PLC_OUT` 多线点（地址如 `Q0.4`，插头 `X12:6`，连接点描述 `DQ a.4`，通道 `4`，功能文本）→ `CDP`（连接定义点，线号/截面）→ 中间端子排 `X21`（`A;B` 跨页/桥接）→ 第二 CDP/DCPNG → 阀岛引脚（如 `D3-01Q11-X:7`，POS7）。阀体黑盒与阀片已在工程内时**不新增黑盒、不挂新部件号、不重复建缆**（Q11-X 引脚 ↔ X21 阀岛缆芯如 `W21` 7=蓝/8=紫白 0.34 为基线既有行）。
- **坐标规律**：先只读 dump 同页同型对象清单（x/y、连接点代号、符号名）。实测某阀岛页：列 x 间隔 24（78,102,…,246），PLC_OUT 的 y 在 248/216 交替，CDP 在 214/194 交替，端子排 `X21` 在 y=180，DCPNG 在 y=124。复制副本后用 `Location = new PointD(x,y)` 对齐到最小列（如上例 48 页工程中 Q0.4→(222,248)、Q0.5→(246,216)）。
- **地址/描述派生规律**：CPU 1214C 数字输出 `Q0.x`=描述 `DQ a.x`、通道号=x（`Q0.4`→`DQ a.4`、ch=4；`Q1.0`→`DQ b.0`、ch=8）；先读同 CPU 其它 Q 点确认规律再填，不要凭编号猜。
- **CDP 属性**：CDP 专属属性只在 `ConnectionDefinitionPoint` 类上（`cdp.Properties.CDP_CON_TYPE/DT/WIRENUMBER/WIRECROSSSECTION/UNIT`）；`Function.Properties` 上没有 `CDP_CON_*`（会编译失败）。这类赋值实测抛 `S063113`（只读）→ try/catch 记日志即可，`new Generate().Connections(p)` 后 EPLAN 自动补齐为 `BU / 0.5 / =+ / mm²`（即 0.5 mm² 蓝线），验收时读回 CDP 属性确认。
- **生成结果应看到的连接**：多线 `A5-01K31:6:1 → D3-01X21:7:2`（BU，0.5）与 `A5-01K31:8:1 → D3-01X21:8:2`；导出 PDF 的 T2 出现 `A5-01K31:X12:6 D3-01X21:7:B BU 0.5 D3-01` 等行。
- **配对字段读回**：新多线点 `FUNC_PLCDATATYPE=BOOL`、`FUNC_PLCCHANNEL_DESIGNATION_MANUAL=4/5`、`PAIRXF` 指向总览页、`FUNC_ISPLACEDIN_OVERVIEW=1`；总览引脚 `PAIRXF` 指向本页；PDF 总览页出现 `/D3-01.5` 与功能文本。
- 校验口径提醒：配对新点后 Warning 可能**减少**（`004-030`/`004-085` 各减 2 条），属正常；`004-020` 对象由总览引脚转移到新多线点、总数不变，需在证据表记录。

## 3. EPLAN 界面操作细节

### 3.1 打开工程与页面

- 客机 `Start-Process 'C:\EplanMCP\work\dev\<项目名>.elk'` 打开工程；等约 10 s。
- 若停在启动图，按 Esc 后展开页树；每次操作后抓屏验证，不要盲点。
- 截图实际分辨率通常比 Read 显示图小/不同；**界面点击坐标必须以实际截图或 PIL 像素扫描为准**，不能把 Read 缩放后的视觉坐标直接用于点击。
- 截图文件名频繁读取可能被缓存，复制到新文件名或直接读取交换目录最新文件。

### 3.2 复制、粘贴、插入模式

1. 选中已有已配对端子（如屏幕 K31:7）`Ctrl+C`、`Ctrl+V`。
2. 点击目标空白放置。
3. 弹出“插入模式”对话框时选 **不改更(D)**；自动编号会导致设备名变化、配对丢失。键盘 `Up` 可切换单选，截图确认选中后再 Enter/确认。
4. 放置后按 Esc 两次退出放置模式；如果点副本报“取消该操作：相同符号上下叠加地放置”，先 Enter 关闭提示，再 Esc 两次，然后重新单击副本。
5. `Alt+Enter` 打开属性；已知快捷键：`Alt+D` 显示设备标识符、`Alt+C` 连接点代号、`Alt+P` 插头代号、`Alt+O` 连接点描述、`Alt+U` 功能文本、`Alt+A` 地址。字段旁省略号可打开“选择以使用现有设备”列表核对目标设备行。
6. 改完字段后 Enter 提交；`Ctrl+S` 保存；`Alt+F4` 退出。若属性对话框标题带 `*` 说明未提交。

### 3.3 客机 GUI 自动化（PowerShell P/Invoke）

在 CUA 转发失败的环境中，可在客机 PowerShell 用 `user32.SetCursorPos/mouse_event/keybd_event` 注入鼠标键盘，并用 `System.Windows.Forms.Screen.CopyFromScreen` 抓全屏：

- 点击：SetCursorPos 后 left down/up；双击见 dclick；右键同 rclick。
- 组合键：`keybd_event` Ctrl/Alt 按下 + 字符键 + 释放；粘贴文本时用 STA 子进程 `[Windows.Forms.Clipboard]::SetText` 写入剪贴板再 `Ctrl+V`；`Ctrl+A` 清空旧值后再粘贴。
- 等待：对话框打开/属性提交后留 800–1600 ms。
- 每步抓屏保存新文件名，查看确认后再发下一批操作；避免一次长序列无人值守导致误点。

## 4. API 收尾最小脚本结构

```csharp
using Eplan.EplApi.Base;
using Eplan.EplApi.DataModel;
// ...
Project p = new ProjectManager().OpenProject(elkPath);
Page h1 = p.Pages.First(x => x.Name == "=EFS+EC/H1-01");
Function h8 = h1.Functions.First(x => x.Name == "=EFS+EC-A5-01K31:8");
// 仅移动放置位置，保留配对
h8.Location = new PointD(368.0, 78.0);
// 可写字段补齐（先读回确认，失败记录日志但不要强写只读交叉引用）
try { h8.Properties.FUNC_PLCCHANNEL_DESIGNATION_MANUAL = "1"; } catch (Exception ex) { Log(ex); }
try { h8.Properties.FUNC_PLCDATATYPE = "BOOL"; } catch (Exception ex) { Log(ex); }
// 生成连接
new Generate().Connections(p);
p.Close(); // 持久化
p = null;
```

注意：

- `Project` 没有 `Save()` 方法；`Close()` 会保存修改（写完置空避免 finally 二次 Close）。
- `Generate().Connections(p)` 基于当前放置位置生成导线；确保新 PLC 点与上/下游端子纵向对齐（如同 x=368、源 y=138、PLC 点 y=78）。
- 重算连接可能规范化原来工程中的端子桥/自环异常记录；逐条记录 `only-in-base`/`only-in-dev`，确认实际电气连接未丢。
- `Synchronize.MultilineToSinglelineAndOverview` / `OverviewToMultilineAndSingleline` 在此类工程中曾报 `S029127` 或增加警告，不要作为创建新二次表示的首选；`GenerateSchematicConfiguration` 对已有通道缺 MultiLinePage 时 `changed=0`。

## 5. Standard 基线比较示例

```python
import csv, collections
base = list(csv.DictReader(open(base_detail, encoding='utf-8-sig'), delimiter='\t'))
dev  = list(csv.DictReader(open(dev_check, encoding='utf-8-sig'), delimiter='\t'))
def key(r): return (r['category'], r['code'], r.get('object1',''), r.get('object2',''), r.get('message',''))
bc, dc = collections.Counter(key(r) for r in base), collections.Counter(key(r) for r in dev)
# 逐条查看新增/减少；配对使原有 004-020 冲突从总览点转移到多线点时，需如实记录对象差异
```

同时按 `(category, code)` 做计数聚合，确认没有新规则代码、Warning 不增加、Error 总数不超过冻结基线；不得修改规则集。

## 6. 报表与发布检查

### 6.1 单页刷新安全顺序（实测教训，脚本 `UpdateOneReport.cs`）

| 步骤 | 实测行为（2026-12-30，47 页陈旧报表工程） | 规则 |
| --- | --- | --- |
| 备份 | — | 刷新前整目录备份 `.edb/.elk`（如 `dev_bak3`），可整目录 robocopy /MIR 回滚 |
| 单刷 `T2-01` | 同会话返回 47 页；**关闭重开后 48 页**，`T3-03` 自动出现 | 每刷一页必须 Close→重开核对页清单 |
| 单刷 `T3-01` | BEFORE=47（重开后）→ AFTER=48，页稳定 | 可按序继续 |
| 单刷 `T4-01` | 报 `InvalidHandleException S063175`（脚本却显示 UPDATE OK），**T2/T4 页全部丢失，48→45 页** | **禁止刷新 T4**；T4 内容未变保持原样，证据表注明 |
| 单刷 `AB-01` 目录 | 页数不变；目录出现 `T3-03` 行与最新更改日期 | 目录页可安全刷新，否则目录缺新页 |
| `T1` | 刷新后 funcs 不变；T1 内容不含变更端子 | 可不刷，但需核对 T1 无失效引用（如已删页） |

- **刷新后绝不能只信同会话内存页清单**：脚本的 `AFTER pages` 与重开后不符（EPLAN 延迟重排报表）。
- **陈旧报表刷新会真实增删内容**：该工程 T3 基线陈旧（残留已删页 C1-01/C1-15/C2-01/C3-15 的旧电缆 41 行、缺现行 A0-00~H4-01 118 行），刷新后增页 1 张；做法：用 PDF 行抽取做 base/final 集合差（`^[A-Z0-9-]+W\d+ ` 行），把增删清单与页数变化写入证据表并请用户确认编号习惯。
- 禁用 `Reports().GenerateProject(p)`：会新增/重排报表页。

### 6.2 发布/还原验证要点（`ReleaseV11.cs` 模式）

- 参数：`<srcElk> <projectTitle> <deliverDir> <restoreDir> <zw1Name> <pdfName>`；`deliverDir`/`restoreDir` 均须新建且不与源重叠，`File.Exists` 时拒绝覆盖。
- `new Backup().Project(srcElk, title, deliverDir, zw1Name, Backup.Type.MakeBackup, 0, Backup.Amount.All, false, true, true, true)`（eplan-mcp 编译未定义 `EPLAN_LEGACY_2X`，走该重载）；`new Restore().Project(new StringCollection{zw1Path}, restoreDir, title, false, true)`。
- 还原后断言：`Pages`、`Functions`、`Conns` 与目标值精确相等；Standard 计数 ≤ 基线阈值；遍历连接断言新增连接命中数=2；导出 PDF 后验 `%PDF-` 头；模块内自行 `SHA256` 输出 zw1/pdf。
- 备份日志与结果都在模块内写文件（Console 不回显）。

## 7. PDF 门禁实操要点

- `page_manifest_gate.py` observed JSON 从最终 PDF 独立解析：
  - 每页用 pdfplumber 取底部页脚区（`top > height-45 and x0 > width*0.72`）；
  - 页号 token 两种形态：A3 页拆成 `n/` + `N`，A4 页合并为 `n/N` → 用正则 `^(\d+)/(\d*)$`；断言每页分子==物理页序；
  - 页符代码位于 `x0≈790–806, y≈566–573`，正则 `^[A-Z0-9]{2,4}-\d{2}$`（如 `AA-00`、`D3-01`、`T3-03`）；observed 列表形如 `"25|D3-01"`；
  - expected 用“基线 PDF 实测顺序 + 新页插入位置”重建（如 T3-02 后插 `T3-03`），再按序补序号；两者 revision 相同 → `manifest_match`。
- `visual_qa_audit.py`：混合 A3/A4 工程必须 `--format ANY`（默认 A3 会把 A4 页判图幅不符）；渲染目录放工作区（`--out-dir`），DPI 100 足够计数比对；
- 与基线比较用“逐页计数 + 问题类别”：本例最终与基线均为 48 条文字重叠（T6 布局页 12 条×4 页，页号因插入 T3-03 整体 +1），属继承项；`--forbid` 对 `Author=ADMINISTRATOR`（EPLAN 导出环境）在基线与最终均存在，按继承记录不谎报 0。
- 样张目检：D3-01 新增两列、A5-02 对应行交叉引用、T2 新导线行、T3 对应缆芯行、T3 续页首行、目录行——逐项截图/文本抽取写入证据表。
