# 案例基准：博西项目 DEMO v2 新增急停按钮并接 PLC I0.1

本案例为 fox EPLAN PLC IO 技能的实测回归基准；用户最终要求直接在既有 `博西项目DEMO v2` 上修改，不新建项目、不另建交付目录副本。

## 需求冻结

- 工程名：`博西项目DEMO v2`；目标 EPLAN 2022；原始参考工程快照 `base_copy`（原工程 `博西Demo` 已被污染，不作构建源）。
- 新增急停按钮 `=EFS+EC-H1-01S31`，功能文本“动作暂停”，1NC 常闭，`IEC_symbol:SONOT2` 变体 0，引脚 11/12，不挂部件号。
- 放置：现有 `=EFS+EC/H1-01` 页右侧，`S31` 位置 `(368,138)`；新增 PLC 输入点在 `(368,78)`；既有端子 `A0-01X21:213` 新增分布式放置 D 在 `(368,276)`。
- 接线：24V → 既有端子 `A0-01X21:213:D` → `S31:11`；`S31:12` → PLC `K31:8`（`I0.1`）。
- 图号 `F20261229-02b` 更新全 23 页；项目编号 `4-26-167` 保持。
- 验收口径：只保证本次新增不引入新 Error/Warning，现有基线错误保持原样（用户明确“改回只保新增”）。

## 关键问题与最终修复

1. 先期误用 API 新建 H1 `K31:8`，虽地址/插头文本一致，但 `MAINCROSSREFERENCE`、`PLCPAIRCROSSREFERENCE` 空、`ISPLACEDIN_OVERVIEW=0`，导致：
   - A5-01 PLC 总览 `I0.1` 无 `/H1-01.8 动作暂停`；
   - Standard 新增 4 条错误：`004-021`×2、`007-005`、`017-007`；总 `129 Errors / 25 Warnings`。
2. 用户指令：“在 EPLAN 界面中复制已有的 K31:7 输入点后再改地址”。
3. 在 EPLAN 界面：
   - 打开 H1-01，选中已有已配对 `K31:7`，`Ctrl+C/Ctrl+V`，放置副本；
   - 插入模式选“不改更(D)”，保留显示设备标识符 `A5-01K31`；
   - 属性中改地址 `I0.1`、连接点代号 `8`、连接点描述 `DI a.1`、功能文本 `动作暂停`（插头保持 `X10`，完整 DT `=EFS+EC-A5-01K31:8`）；
   - 保存退出。
4. API 收尾：
   - `h8.Location = new PointD(368.0,78.0)` 对齐；
   - `FUNC_PLCCHANNEL_DESIGNATION_MANUAL = "1"`；`FUNC_PLCDATATYPE = "BOOL"`；
   - `new Generate().Connections(p)`；`p.Close()`。
5. 结果：
   - `h8 MAINXF= =EFS+EC/A5-01.3`，`PAIRXF= =EFS+EC/A5-01.4`，`ISPLACEDOV=1`；
   - 总览 `a8 PAIRXF= =EFS+EC/H1-01.8`；
   - 新增连接 `S31:11→X21:213:D`、`S31:12→H1-01K31:8:8`；总连接 192；
   - A5-01 PDF 竖排标签实测出现 `/H1-01.8 动作暂停`（抽取倒排字符 `停暂作动8.10-1H/` 与 `1.0I`）。

## 校验与交付结果

- 基线 Standard：`125 Errors / 25 Warnings / 30 Hints`，Pages=23，Conns=192。
- 最终还原工程 Standard：`125 Errors / 23 Warnings / 30 Hints`，Pages=23，Conns=192。
  - 按规则代码计数：无新增 Error/Warning 代码，Warning 减 2（`004-030` 2→1，`004-085` 7→6）；
  - 说明：原基线通道 1 的 `004-020` 冲突对象随配对从 A5-01 总览 `K31:8` 转移到多线 `H1-01K31:8`，总数与根因未变；属于原基线问题。
- 报表：对 `=EPA+EC/T4-01`、`=ETB+EC/T1-01`、`=ETB+EC/T2-01`、`=ETB+EC/T3-01` 逐页 `Reports.Update`，页数保持 23、Functions=402；T2-01 新增两条 S31 连接。禁止用 `GenerateProject`（实测变 25 页）。
- 连接比对：新增 2 条实际 S31 连接；原有可见连接保留；全局重算将原工程 3 条端子自环/桥接记录规范化。
- 交付：`交付\博西项目DEMO v2`（唯一交付目录）：`博西项目DEMO v2_F20261229-02b.pdf/.zw1`、`restored-check.tsv`、`release-evidence.md`；`还原核验\博西项目DEMO v2` 保存 gate/audit/conns 证据。
  - PDF SHA-256 `34e8b6b4755e55db62a0fd5b613a8f939c3aedf91a67fa71dd9565f162a87dac`
  - .zw1 SHA-256 `f7d49a3b9f006204540f3a4e63183db7ce148c765efc7a73e4ec4852130bd88a`
  - `page_manifest_gate.py` 返回 `manifest_match`：23 页、23 条目录链接均落正确印出页号。
- visual_qa_audit：最终与基线问题数均 100（仅页脚日期变化），均为基线继承（A4/布局页非 A3 图幅、页脚日期越框、原 T4/T6 布局文字碰撞、PDF 元数据 Author=ADMINISTRATOR）；新增内容 0 新问题，按“只保新增”记录，不谎报清零。

## 用户偏好/经验

- 不要另建 `_终版` 或新工程副本；最终直接写回 `博西项目DEMO v2` 同名目录。
- 用户说话简洁、重视结果与速度；回复用简短表格列出关键差异与交付链接。
- 修改后必须跑 `CheckOnly`/还原校验并给实测数字，不只口头说明。
