# VM 客户机双网卡与 MCP 标准 v1

适用：在 VMware Workstation 客户机（Windows）内运行 TIA Portal，用宿主机 Trae 通过 MCP/Openness 操作工程，同时客户机用 TIA 连接真实 PLC 的场景。2026-12-26 在 VM-TIA19 / VM-TIA21.1 上落地验证。

## 1. 网络架构

```
宿主机 Trae ──HTTP 8000──▶ VMnet8 NAT 网卡 (192.168.128.x) ──▶ 客户机 MCP 服务 ──▶ TIA Openness
TIA Portal ──TCP102/DCP──▶ 桥接网卡 (192.168.2.x) ──────────▶ 真实 PLC（2 网段）
```

| 项 | 标准值 | 说明 |
|---|---|---|
| VMnet8（NAT）子网 | `192.168.128.0/24` | 不要与宿主物理网卡/PLC 网段重叠 |
| 宿主 VMnet8 网卡 | `192.168.128.1/24` | 宿主机访问客户机 MCP 用 |
| NAT 网关 / DNS | `192.168.128.2` | 客户机 NAT 网卡配置 |
| VMnet8 DHCP 池 | `192.168.128.128–254` | 客户机建议静态 IP，避免漂移 |
| 桥接 VMnet | `VMnet0` 显式桥接到有线物理网卡（如 Intel I219-LM） | **不要用自动桥接**；WiFi 桥接 DHCP 广播不可靠 |
| PLC 网段 | `192.168.2.0/24` | 实施例：宿主机有线 `192.168.2.218`，PLC `192.168.2.150` |

### 客户机双网卡地址约定（按编号顺延）

| 客户机 | 网卡1 桥接（PLC） | 网卡2 NAT（MCP） |
|---|---|---|
| VM-TIA19 | `192.168.2.229/24`，**无网关/无 DNS** | `192.168.128.229/24`，网关/DNS `192.168.128.2` |
| VM-TIA21.1 | `192.168.2.228/24`，**无网关/无 DNS** | `192.168.128.228/24`，网关/DNS `192.168.128.2` |

Trae `mcp.json` 的 MCP URL 一律填 **NAT 网卡 IP**：`http://192.168.128.228:8000/mcp`、`http://192.168.128.229:8000/mcp`。

## 2. 配置步骤

1. **改 VMnet8 为 128 网段**（宿主）：`IPSubnetAddress=192.168.128.0`，`vmnetnat.conf` 设 `ip=192.168.128.2/24`、`hostIp=192.168.128.1`，同步 `vmnetdhcp.conf`，宿主 VMnet8 网卡 `192.168.128.1/24`，重启 `VMnetDHCP` 与 `VMware NAT Service`。
2. **桥接绑定**：虚拟网络编辑器把 VMnet0 改为「桥接到：有线物理网卡」，不用“自动”。
3. **加第二张网卡**（虚拟机必须关机）：`.vmx` 追加 `ethernet1`（e1000e、`vnet`=VMnet8、`startConnected=TRUE`）。
4. **客户机内配置**（管理员 PowerShell）：
   - 原桥接网卡设 `192.168.2.x/24`，**清掉默认网关与 DNS**；
   - 新 NAT 网卡设 `192.168.128.x/24` + 网关/DNS `192.168.128.2`；
   - NAT 网卡网络配置文件设为「专用」；入站防火墙放行 TCP 8000（所有配置文件）。
5. **验证**：客户机 `ping 192.168.128.1`、`ping 192.168.2.x(PLC)`、`Test-NetConnection <PLC> -Port 102`；宿主机 `curl http://192.168.128.<x>:8000/healthz` 返回 `ok`。
6. 更新 Trae `mcp.json` 两个门户 URL 并重载 MCP。

## 3. MCP 服务约定

- 监听 `0.0.0.0:8000`（`http://+:8000/`），**不能只绑 127.0.0.1 或桥接 IP**，否则 NAT 侧进不来。
- 健康检查走 `127.0.0.1:8000/healthz`；配 watchdog 看护进程，异常退出自动拉起。
- 新增全局 DB / 新网卡后若虚拟机是冷启动/挂起恢复，可能需要在客户机执行 `pnputil /scan-devices` 让新网卡被枚举。
- 写操作门槛：TIA 在线连 PLC 时 Openness 拒绝读写块，改程序前必须先在 TIA 转至离线。

## 4. `s7_read` 在线读值工具（内置于 server.ps1）

- 协议：原生 S7comm over TCP 102（TPKT + COTP CR/CC + S7 Setup Communication + Read Var），无第三方依赖。
- 参数：`plcIp`（必填）、`area`(DB/M/I/Q)、`db`、`start`、`length`(1..200)、`type`(BYTE/INT/UINT/WORD/DINT/UDINT/DWORD/REAL/BOOL)、`bit`、`rack`(默认0)、`slot`(默认1，S7-300/400 用 2)、`timeoutMs`。
- 实测：M/I/Q 区可读（实时值变化）；**优化访问的 DB 返回 `0x05`**（地址越界），不存在的 DB 返回 `0x0A`；需读 DB 时在工程中关闭「优化的块访问」后重新下载。
- 响应解析要点：S7 Ack_Data 头为 **12 字节**（比 Job 头多 ErrorClass/ErrorCode 2 字节），数据项起点 = `4(TPKT)+COTP+COTP长度 + 12 + ParamLen`；数据项格式 `FF <transportSize> <bitLen(2)> <data>`。
- 宿主机 Trae 重载 MCP 后才能看到新工具。

## 5. 已知坑与检查清单

- 两块网卡网段不能重叠（PLCSIM 虚拟适配器 / 客户机其他虚拟适配器也要核对 `route print`，避免出现两个默认路由）。
- 桥接到的物理网卡必须有真实链路（有线优先；Disconnected 时客户机出不去）。
- VMnet8 子网别选成宿主局域网/PLC 网段（例如宿主 Ethernet 在 2 网段时，NAT 用 128 网段）。
- 3 秒 MCP 探测超时会被长耗时 Openness 操作阻塞，快请求与 Openness 调用分线程。
- 修改客户机网络后无需重部署 MCP 服务，只改 Trae `mcp.json` URL。
