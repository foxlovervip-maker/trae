---
name: "s7-plcsim-verify"
description: "Verifies TIA Portal PLC/FB logic on PLCSIM via raw S7 protocol from inside the VMware guest using a standard-access mirror DB, and can run the whole regression unattended through vmrun. Invoke when asked to verify PLC programs on PLCSIM, or when Openness online mode blocks block reads/writes."
---

# S7 闭环验证 TIA/PLCSIM 程序

用「标准访问镜像 DB + 裸 S7 客户端」在 VMware 客户机内闭环验证 PLC 逻辑，不依赖 GUI 监控表，也不需要 Openness 写在线值。
已在 S7-1200 G2 / PLCSIM Advanced V9 / TIA V21.1 / VMware 客户机环境验证通过（FB_AI_Test 10/10 用例）。

## 何时用

- 用户要求在 PLCSIM 上验证 FB/FC/OB 逻辑（按钮、状态机、定时器、闪烁等）
- GUI 监控表驱动不可行（输入注入不稳定、需要毫秒级时序）
- Openness 在线模式拒绝导出/写入块，无法直接读在线值

## 前置确认（缺一不可）

1. CPU 型号、固件、PLCSIM 版本（Standard 还是 Advanced）、TIA 版本 —— 不同组合结论不同
2. PLCSIM Advanced 的实例 IP 只在**客户机内**可达（虚拟网卡不桥接到主机），因此 S7 客户端必须跑在客户机里
3. TIA 处于离线状态才能用 Openness 读/写块；下载只能人工在 TIA 里操作（安全红线）
4. **客户机 Windows 账号名 + 密码**（用于 vmrun 自动执行）。账号名**不等于**用户目录名：
   `C:\Users\feng` 对应的账号可能是 `fengf`。必须用 `whoami`（形如 `DESKTOP-XXXX\fengf`）或 `net user` 核对，
   用错会一直报 `Invalid user name or password for the guest OS` / SMB `System error 1326`
5. 客户机账号必须**有非空密码**且在 Administrators 组：vmrun 明确拒绝空密码
   （`Error: The guest OS does not support empty passwords`），空密码也会被 `LimitBlankPasswordUse=1` 挡住 SMB
6. **先探测再动手**：宿主 `Test-Connection <guestIP>` + 扫 102 端口，确认宿主能到客户机、但到不了 PLCSIM 虚拟网卡


## 完整流程

### 1. 打通 Openness 通道（读源码用）

- 工程文件后缀：TIA 21.1 是 `.ap21_1`，`tia-mcp` **4.6.0 及更早不认**，必须 4.7.1+
- 4.6.0 升级会被文件锁挡住（`Access to ...\.store\tiamcpserver\4.6.0 is denied`），改用独立目录：
  ```powershell
  dotnet tool install TiaMcpServer --version 4.7.1 --tool-path C:\tia-mcp47
  npx -y supergateway --stdio "C:\tia-mcp47\tia-mcp.exe --access-mode read-write" --outputTransport streamableHttp --stateful --sessionTimeout 3600000 --host 0.0.0.0 --port 8000 --streamableHttpPath /mcp --healthEndpoint /healthz --logLevel info
  ```
- 绑定：`bind_project` 只传 `{forceRebind:true}`（不带路径），让它自选唯一打开的工程
- 在线状态下任何 `get_block_content` 都会失败：`This function is not supported in online mode` → 先转至离线

### 2. 读被测块源码

```
plc_read operations=[{operation:"get_block_content", blockPath:"PLC_1/Blocks/组/块名", format:"source"}]
```
返回 `content` + `contentHash`（后续 patch 必须带）。

### 3. 建标准访问镜像 DB（关键）

优化访问的 DB（`S7_Optimized_Access := 'TRUE'`，FB 实例 DB 都是）**不能用 S7 绝对地址读写**，必须建非优化全局 DB 做镜像。

```
plc_write operations=[
  {operation:"create_block", blockPath:"PLC_1/Blocks/99_TRAE_FB/AI_S7_MON", blockType:"GlobalDB"},
  {operation:"update_block_logic", blockPath:".../AI_S7_MON", format:"source",
   expectedContentHash:"source:sha256:<读回的hash>",
   content:"DATA_BLOCK \"AI_S7_MON\"\r\n{ S7_Optimized_Access := 'FALSE' }\r\nVERSION : 0.1\r\nNON_RETAIN\r\n   VAR \r\n      btn1 : Bool;\r\n      btn2 : Bool;\r\n      output : Bool;\r\n      statState : Int;\r\n   END_VAR\r\n\r\n\r\nBEGIN\r\n\r\nEND_DATA_BLOCK\r\n"}
]
```
- `create_block` **不能指定块号**，TIA 自动分配（本例给过 DB1，删除重建后变 DB2991）→ 建完必须用 `browse_project_tree` 读 `details.Number` 确认实际块号
- 写回后读一次确认属性是 `S7_Optimized_Access := 'FALSE'`
- 布局：Bool,Bool,Bool → 0.0/0.1/0.2；Int 自动对齐到 2.0
- **Bool 是紧凑打包的，第二个字节不一定存在**：`btn1/btn2/output/run` 四个 Bool 全在 byte 0（0.0~0.3），
  `statState` 在 2.0，整个 DB 只有 **4 字节**。**务必先 `get_block_content format:"source"` 导出 DB 源码看真实声明顺序再推算偏移**，
  不要凭字段名猜。猜错的后果极隐蔽：S7 写仍返回 `rc=0xFF`（写成功），但写在了填充字节上，使能位永远为 FALSE
- 读长度不得超过 DB 实际长度，否则返回失败（本例读 6 字节 → 失败，读 4 字节 → 成功）


### 4. 在调用处做 IO 映射

```
plc_write patch_block_logic blockPath=.../FB_AI_CALL format=source
  expectedContentHash=<上一步读块的 hash>
  edits=[{oldText:"\"FB_AI_Test_DB\"();", newText:"\"FB_AI_Test_DB\".btn1 := \"AI_S7_MON\".btn1;\r\n\t...\r\n\t\"FB_AI_Test_DB\"();\r\n\t\"AI_S7_MON\".output := ...;"}]
```
`oldText` 必须在原文中唯一匹配；行尾 CRLF/LF 视为等价。

### 5. 编译

```
compile_check                     // args 为空
→ overallState=Success, totalErrorCount=0, totalWarningCount=0
```

### 6. 人工保存 + 下载（安全红线，必须人做）

- 关掉被改块的编辑器窗口再 `Ctrl+S`（否则编辑器缓冲区会覆盖 Openness 写入）
- 下载到 PLCSIM：勾「块」，「停止模块」→是 →完成后勾「启动模块」
- 「转至在线」≠ 下载；TIA 显示"在线状态是最新的"也可能没带新块
- 完整重建下载会清掉 `保护与安全 → 连接机制 → 允许来自远程伙伴的 PUT/GET 通信访问`，下载后要复查

### 7. 客户机内跑 S7 客户端

用 `assets/s7_verify_fbai.ps1`（裸 TCP 102：COTP 连接 → S7 setup → 读/写变量）。

#### 7.1 首选：vmrun 无人值守（有客户机账号密码时）

```powershell
$vmrun = 'C:\Program Files (x86)\VMware\VMware Workstation\vmrun.exe'
$vm    = 'D:\VM\xxx\xxx.vmx'          # 用 vmrun -T ws list 取真实路径
$gu='<账号>'; $gp='<密码>'

# 先验认证（3 行输出即通过；报 Invalid user name or password 说明账号名/密码不对）
& $vmrun -T ws -gu $gu -gp $gp listProcessesInGuest $vm

# 投脚本 → 跑 → 取回输出（可循环多轮做回归）
& $vmrun -T ws -gu $gu -gp $gp copyFileFromHostToGuest $vm <宿主脚本> 'C:\Users\<账号>\AppData\Local\Temp\s7v.ps1'
& $vmrun -T ws -gu $gu -gp $gp copyFileFromHostToGuest $vm <宿主cmd>   'C:\Users\<账号>\AppData\Local\Temp\run_s7.cmd'
& $vmrun -T ws -gu $gu -gp $gp runProgramInGuest $vm 'C:\Windows\System32\cmd.exe' '/c C:\Users\<账号>\AppData\Local\Temp\run_s7.cmd'
& $vmrun -T ws -gu $gu -gp $gp copyFileFromGuestToHost $vm 'C:\Users\<账号>\AppData\Local\Temp\s7out.txt' <宿主输出>
```

- `runProgramInGuest` 的 cmd 包装里用 `> out.txt 2>&1` 重定向，否则拿不到 PS 输出
- 读 D 盘 `.vmx` 需要放开沙箱（`dangerouslyDisableSandbox`），否则 `File permission denied`
- 多轮回归就循环「run → fetch」，每轮存 `roundN.txt`，便于比对漂移

#### 7.2 兜底：让用户粘一条命令（无凭据时）

宿主起一个只读文件服务（见「已知坑 6」，必须校验发出去的字节数），把整条命令塞进宿主剪贴板，
让用户在客户机 PowerShell 里 `Ctrl+V` + 回车：

```powershell
Set-Clipboard -Value 'powershell -NoProfile -ExecutionPolicy Bypass -Command "iwr http://<宿主VMnet8 IP>:<port>/s7_verify_fbai.ps1 -OutFile $env:TEMP\s7v.ps1; & $env:TEMP\s7v.ps1 -Target <PLCSIM IP> -Db <块号>"'
```

- 命令里先串一句 `tnc <宿主IP> -Port <port> -InformationLevel Quiet` 做连通性预检，输出 `True/False` 一眼定位
- 宿主防火墙默认拦入站端口，需 `New-NetFirewallRule -Direction Inbound -Protocol TCP -LocalPort <port> -Action Allow`
- GUI 注入客户机不可行：`Ctrl+G` 能定向，但 `type_text`/单键是后台投递进不去客户机，Win 键被工具禁用

#### 7.3 脚本实现要点

- TPKT(4) + COTP(3) + S7 头(10 发送 / 12 接收)
- 读请求参数：`04 01 12 0A 10 02 <count2> <db2> <area> <addr3>`，`area 0x84`=DB、`0x83`=M，地址单位是**位**
- 写请求参数：`05 01 ...`，数据段 `00 04 <bits2> <payload>`（奇数补 0）
- 响应解析：S7-1200 把返回码放在**数据段**，直接扫 `FF 04 <lenHi> <lenLo>` 取 payload，不要按固定偏移
- **大端**：`Int = hi*256 + lo`
- `itemRc`：`0xFF` 成功、`0x05` 地址越界（块不在 CPU / 块号错）、`0x0A` 对象不存在（常见于优化块）
- 助手函数返回值属性名各不相同，别混用：`ReadArea` → `.ItemRc/.DataLen/.Data/.Raw`；`WriteDbBytes` → `.Rc/.S7Err`。
  取错属性只会打印空值（诊断行 `rc= dl=` 全空就是这么来的），不会报错，容易误判
- **镜像使能位必须与按钮位一起写**：`Put` 每次写 byte0 都会把同一字节里的 `run` 位清零，
  所以 `Put` 要写 `$b0 -bor $RunMask`，否则第一轮之后镜像就静默失效

### 8. 判读与取证

- 先做自检：读 `MB0` 1 字节（验证链路）+ 读目标 DB（验证块已下载）
- 用例按时序写 btn/读状态，带 `pass` 布尔判定，输出到结果文件
- 定时器/闪烁类用例按边沿时间戳算半周期（本例 460~560 ms 波动，均值≈513 ms → 周期≈1s 通过）
- **不要只凭单次采样判闪烁态**：亮灭交替时单点采样可能落在灭相位，会误判成「没响应」。
  正确做法是**连续采样 + 唯一性判据**：16×80 ms 采样后看 pattern 的唯一字符，
  `'1'`=稳定常亮、`'0'`=关断、`01` 混合=仍在闪烁
- **优先判状态变量而不是只判输出**：镜像 `statState` 通了以后，`state=1/2/0` 才是状态机的直接证据；
  输出只能证明「有电平」
- **无复位引脚的被测块要自愈复位**：进测试前循环「读状态 → 长按 3.6 s → 复读」，最多 4 次，
  直到 `statState=0 且 output=FALSE` 再开跑；否则上一轮遗留的 state=2 会让基线用例假失败


### 9. 清理验证产物

```
plc_write operations=[
  {operation:"update_block_logic", blockPath:".../FB_AI_CALL", format:"source",
   expectedContentHash:<当前hash>, content:<原始单行调用源码>},
  {operation:"delete_block", blockPath:".../AI_S7_MON"}
]
compile_check
```
然后人工保存 + 下载（删除块也要下载才会从 CPU 移除）。

同时清理**宿主机侧**临时资源，别留在系统里：

```powershell
# 停掉临时文件服务（只停 powershell 进程，别碰 pid=4 的 System 残留条目）
Get-NetTCPConnection -LocalPort <port> -State Listen | ForEach-Object { $p=Get-Process -Id $_.OwningProcess; if($p.ProcessName -eq 'powershell'){ Stop-Process -Id $p.Id -Force } }
Remove-NetFirewallRule -DisplayName 'TRAE_<port>_S7'
```

最后把脚本与各轮输出归档到知识库项目区 `D:\TRAE CN\TIA_KB\projects\<项目>\test`（脚本 + roundN_output.txt）。
新的 `.ps1` 一律以 **UTF-8 with BOM** 保存后再交付（见已知坑 1）。


## 已知坑

1. **PowerShell 5.1 按 ANSI 读无 BOM 的 `.ps1`**：脚本里写中文注释会变乱码并破坏函数体（表现为 `The property 'X' cannot be found on this object`）。
   更隐蔽的后果：UTF-8 中文字节被按 GBK 解码后，尾字节可能落在 `0x40~0x7E`，被还原成 `{` `}` `` ` `` 直接破坏语法（报 `Try 语句缺少 Catch 或 Finally`，行号指向无辜的行）。
   自动化脚本一律**纯 ASCII + 保存为 UTF-8 with BOM**；在宿主侧先用
   `[System.Management.Automation.PSParser]::Tokenize()` 做一次语法预检再投递。
2. 客户机输入定向会掉（VMware 状态栏回到"要将输入定向到该虚拟机"），此时 computer-use 的点击/按键会落到 TIA 上误触保存/在线。要做 GUI 操作前先确认状态栏是"要返回到您的计算机"。
3. computer-use 的 `click` 只发左键，`button:'right'` 被忽略 → 右键菜单（修改操作数）无法自动化，GUI 改值必须人工。
4. 同一网段双网卡（客户机主网卡 + PLCSIM 虚拟网卡都在 192.168.2.0/24）能 ping 通，但主机侧不可达，S7 只能在客户机内闭环。
   实测判据：宿主能 ping 通客户机主网卡、`445` 也 OPEN，但 `.20/.151:102` 全 CLOSED —— 说明宿主可达客户机、却到不了 PLCSIM 虚拟交换机。
5. FB 实例 DB 是优化访问，S7 绝对地址必然失败，别浪费时间排查 CPU 设置。
6. **宿主临时 HTTP 服务必须校验发出去的字节数**：曾出现服务发的是旧副本（磁盘 9624 B，实际只发 7668 B），
   导致连续多轮跑的都是未打补丁的旧脚本、结论全错。投递前必做：
   `(Invoke-WebRequest \$url).Content.Length` 与磁盘 `(Get-Item).Length` 比对 + 内容里带版本标记（如 `[VER4]`）并在输出里确认出现。
   端口被旧进程占用时**换端口重起服务**，不要去追旧进程。
7. 宿主防火墙默认拦入站端口，客户机会报 `iwr : 无法连接到远程服务器`；连带的下一条 `无法将 ... 项识别为 cmdlet` 只是文件没落地的结果，不要当成脚本错误。
8. PLCSIM 实例没点「▶」启动时，S7 表现为连接被立即关闭（`FATAL: connection closed`）；截图里状态栏是黑色方块即未 RUN。
9. 不要用 `-Target` 盲试多个 IP：`192.168.2.20`（PLCSIM 基础虚拟网卡）不是 S7 端点，只有实例 X1 地址（如 `.151`）可用。

## 附录：在 LAD 块里加调用/镜像段时的 XML 硬规则

- `CallInfo` 的 `Name` 必须是 **FB 块名**（`FB_AI_Test_LAD`），实例 DB 名放在 `Instance/Component`；写成 DB 名会报「该名称不能用于 Call」
- 箱体的 `IN`/`EN` **不能直连位变量或裸电源线**，中间必须先串触点，否则报 `A preceding Boolean logic operation is missing`
- 一个程序段只能有**一条 Powerrail**，多分支从同一根线扇出或用 OR
- TON 的 `Q` 和 `ET` 引脚**必须接线**，否则导入直接被拒（`ET 未连接`）
- 块一旦因此类问题处于不一致状态，TIA 会**拒绝导出 SimaticML**，`patch_block_logic` 随之失效，只能整块 `update_block_logic` 覆盖
- 整块改写时保留原有 `MultilingualText` 的 ID，`Number` 显式写目标块号即可原地改语言（SCL→LAD）而不必删除重建
- `create_block` 造不出 InstanceDB：做法是向一个**已存在的实例 DB** 导入一份 `InstanceDB` XML，TIA 会按 XML 里的 `Name`/`Number`/`InstanceOfName` 生成新实例 DB，原块不受影响

## 安全边界

- 只改工程副本；写工程前必须人工确认
- 下载只允许 PLCSIM，且必须人工在 TIA 里操作
- 安全相关逻辑（急停、互锁、限位、安全输出）只给建议，必须人工评审
- 验证完成后恢复工程原状，或明确记录遗留的镜像 DB/映射
