# 案例基准二：国兴农穴盘移栽项目V1_1 新增阀岛两路输出（Q0.4/Q0.5）

本案例为流程 A 的第二个回归基准，重点贡献：① 参考工程取客户机 `Data\项目` 目录 + 新建 V1_x 不覆盖原件；② 阀岛/气缸输出列的同型画法复用与 CDP 自动补齐；③ **陈旧报表刷新的安全顺序（T4 禁刷）与页数 47→48**。

## 需求冻结

- 参考工程（用户指定）：客机 `C:\Users\Public\EPLAN\Data\项目\FLEXIV\国兴农穴盘移栽.edb`（47 页、525 连接，全程未修改）。
- 新工程：`国兴农穴盘移栽项目V1_1.edb/.elk`；目标 EPLAN 2022.0.3；图号沿用 `F20250826-01a`、项目编号 `S-CN-24-152`（用户确认不改）。
- 新增两个 PLC 输出：`Q0.4` 供苗线吹气清理、`Q0.5` 栽苗线吹气清理；电磁阀 = `D3-01Q11`（SMC 10 位阀岛 JSY3000）7 号/8 号阀片（`D3-01Q11-X:7` POS7 / `-X:8` POS8）。
- 用户补充指示：“阀岛输出可以参考项目里其它气缸的图纸绘制”→ 即沿用同页既有阀岛输出链，不新增阀体/部件。

## 工程结构（本工程速记）

- 47 页（A3/A4 混排，T1-01..04 为 A4）；PLC：S7-1200 CPU1214C `A5-01K31`（X12 输出 Q0.0–Q1.1，通道 conn 2..12 且跳过 7）、SM1223 `A5-01K51`、SM1222 `A5-01K61`；总览在 `=EFS+EC/A5-02`。
- 多线 PLC 输出列为 `PLC_OUT` 符号（库 `MY_symbol`）；页面 `D3-01` 列 x 间隔 24（1..8 列 x=78,102,…,246），PLC_OUT y=248/216 交替，CDP y=214/194 交替，`X21` 端子 y=180，DCPNG y=124，缆芯 W21（7=蓝、8=紫白，0.34）。
- 总览引脚 Q0.4/Q0.5 原已存在但 `pairXF` 为空（`conn=6/8`，`plug=X12:6/X12:8`），正好按“总览已存在、多线缺失”处理。

## 关键操作与修复

1. GUI（客机 `C:\EplanMCP\work\xuepan\gui\ui.ps1` + `cmd.txt`）：复制 D3-01 既有已配对阀片列 PLC_OUT 到右侧空白，插入模式选“不改更(D)”；属性改地址/连接点/描述/功能文本：
   - Q0.4：地址 `Q0.4`、连接点 `6`、描述 `DQ a.4`、插头 `X12`、功能文本 `供苗线吹气清理`；
   - Q0.5：地址 `Q0.5`、连接点 `8`、描述 `DQ a.5`、功能文本 `栽苗线吹气清理`。
   （地址派生规律先读同 CPU 其它点确认：`Q0.x`→`DQ a.x`、通道=x；`Q1.x`→`DQ b.x`、通道=8+x）
2. API 收尾（`FinishV11.cs`）：
   - `Location=new PointD(222,248)`（Q0.4）、`(246,216)`（Q0.5）；
   - `FUNC_PLCCHANNEL_DESIGNATION_MANUAL="4"/"5"`、`FUNC_PLCDATATYPE="BOOL"`；
   - CDP 对齐 `(228,214)→(222,214)`、`(246,192)→(246,194)`；
   - CDP 属性须转成 `ConnectionDefinitionPoint` 类（`cdp.Properties.CDP_CON_*`），赋值抛 `S063113`（只读）→ try/catch 日志；`new Generate().Connections(p)` 后 EPLAN 自动补齐 `BU / 0.5 / =+ / mm²`；
   - LockingStep + 反射检查 `WriteProtected` + catch `Eplan.EplApi.Base` 异常，日志写 `dev\finish_v11.log` 后 fetch。
3. 结果（`xp_dev_io3.tsv` 读回）：
   - `Q0.4 | =EFS+EC-A5-01K31:6 | X12:6 | DQ a.4 | chM=4 | dt=BOOL | main= =EFS+EC/A5-01.2 | pair= =EFS+EC/A5-02.2 | ov=1`；
   - `Q0.5 | =EFS+EC-A5-01K31:8 | X12:8 | DQ a.5 | chM=5 | dt=BOOL | main/pair/ov 同上`；
   - 新增连接：`=EFS+EC-A5-01K31:6:1 → =EFS+EC-D3-01X21:7:2`、`=EFS+EC-A5-01K31:8:1 → =EFS+EC-D3-01X21:8:2`（BU，0.5）；总连接 525→527。
   - D3-01 阀芯缆芯（`D3-01Q11:7/8 ↔ X21:7/8`，蓝/紫白 0.34）为基线既有，未动。

## 报表刷新（本案例最重要教训）

| 操作（脚本 `UpdateOneReport.cs`，参数 elk+页名+日志） | 实测 |
| --- | --- |
| 刷 `T2-01` | 同会话 47 页；Close→重开变 **48 页**（`T3-03` 出现且内容更新） |
| 刷 `T3-01` | 重开后 47 → AFTER 48，页稳定 |
| 刷 `T4-01` | 报 `InvalidHandleException S063175`（脚本仍显示 UPDATE OK），**T2/T4 页全丢、48→45 页** → 用 `dev_bak3` robocopy /MIR 回滚；结论：**禁止刷新 T4**（内容未变，保持原样） |
| 刷 `AB-01` 目录 | 页数不变；目录出现 `T3-03` 行与 `2026/12/30` 日期 |
| 刷 `T1` | funcs 不变；T1 内容无失效引用 → 未刷 |

- T3 基线陈旧证据（base/final PDF 行集合差）：基线 T3 残留已删页 `C1-01/C1-15/C2-01/C3-15` 的 41 行、缺现行 `A0-00~H4-01` 118 行；刷新后 T3 2→3 页（`T3-03` 为 H2/H3/H4 缆芯续页）。用户确认“47→48 符合编号习惯”。
- 最终页序 48 页：1 AA-00、2 AA-02、3 AB-01、4 AB-02、5 A0-00…25 D3-01…35–38 T1-01..04、39–41 T2-01..03、42–44 T3-01..03、45–48 T6-02..05。
- 最终 Standard：`Errors=295 Warnings=151 Hints=62 Pages=48 Conns=527`；基线 295/155/62/47/525；无新增规则代码，Warning 减 4（004-030 13→11、004-085 40→38）；004-020 两条对象由 A5-02 总览引脚转移到 D3-01 新多线点。
- 发布（`ReleaseV11.cs`）：zw1 备份 → `release_r1\restore` 全新目录还原（Pages=48/Functions=1643/Conns=527/新增连接命中 2/2）→ 从还原工程导出 PDF。
  - zw1 `e489838363d30492f15f309fb5fb3a326cab02655b6ae2af38e8c0bbc6f5eafe`（45,438,897 字节）
  - pdf `3d83e821d2fba1afb72c984e6478df54c90ff331d7e49b30aa228cbdf948b2dc`（1,560,022 字节，48 页）
  - 交付目录：宿主机 `交付\国兴农穴盘移栽项目V1_1\`（zw1/pdf/restored-check.tsv/release-evidence.md/approved_manifest.json/observed_manifest.json）；客机工程另放 `C:\Users\Public\EPLAN\Data\项目\FLEXIV\国兴农穴盘移栽项目V1_1.edb/.elk`。
- PDF 门禁：页脚解析 observed（`25|D3-01`…，A4 页 `35/48` 合并 token）→ `page_manifest_gate.py` `manifest_match`；`visual_qa_audit.py --format ANY` 最终与基线均 48 条重叠（T6 布局页继承，页偏移 +1），新增/修改页 0 告警。

## 用户偏好/经验

- 用户明确：“直接参考 `C:\Users\Public\EPLAN\Data\项目\FLEXIV\国兴农穴盘移栽.edb` 这个项目来画 V1_1，不用再从别的路径找参考项目。”→ 已写入 SKILL.md §1 铁律 7（参考项目默认优先客机 `Data\项目` 目录）。
- 用户关注编号习惯（页数变化需先说明并确认）、图号沿用原模板、阀片接线需现场确认；交付证据表须列出确认项。
- 回滚点保留：`dev_bak1`（GUI 前）、`dev_bak2`（API 前）、`dev_bak3`（报表前）、`dev_v11_final_bak`（发布态）。
