# trae

TRAE 个人配置备份仓库。

## 目录

- `skills/`：TRAE 自定义技能备份
  - `eplan-electrical-schematic/`：EPLAN Electric P8 出图技能（来自 `D:\TRAE CN\Eplan_Work\.trae\skills`）
  - `plc-watch-modify/`：TIA Portal 在线修改 DB 监视值技能（来自 `D:\TRAE CN\work\.trae\skills`）
  - `s7-plcsim-verify/`：S7 协议 PLCSIM 程序验证技能（来自 `D:\TRAE CN\work\.trae\skills`）
- `mcp/`：TRAE MCP 配置备份
  - `trae-user-mcp.json`：用户全局 MCP 配置（`%APPDATA%\Trae CN\User\mcp.json`）
  - `work-project-mcp.json`：work 项目 MCP 配置（`D:\TRAE CN\work\.trae\mcp.json`）
- `knowledge-base/`：电气设计与 TIA 知识库备份（`D:\TRAE CN\Knowledge Bases`）
- `rules/`：项目规则源
  - `electrical-office-workflow.md`：电气专家办公室多角色编排规则
- `agents/`：电气专家办公室角色与团队定义（导入 TRAE 创建智能体 / Agent Team 时粘贴）
  - `team-electrical-office.md`、`role-01-tia-plc-programming.md`、`role-02-hmi-touchscreen-design.md`、`role-03-eplan-drawing.md`、`role-04-verification-test.md`、`role-05-requirements-analyst.md`

## 作为团队根目录使用

本仓库检出到 `D:\TRAE CN\teams\`，作为「电气专家办公室」的本地团队根目录。
TRAE 的 Agent 运行环境切到「本地」并指向该目录后，实际生效路径为：

```
D:\TRAE CN\teams\
├── .trae\skills\      # 由 skills\ 映射而来，TRAE 只在这里读技能
├── .trae\rules\       # 由 rules\ 映射而来，TRAE 只在这里读规则
├── agents\            # 角色提示词与团队定义，在 TRAE UI 里粘贴使用
├── skills\            # 技能源（含 tia-plc-programming、hmi-touchscreen-design）
├── mcp\               # MCP 配置备份
└── knowledge-base\    # 知识库
```

`.trae\` 已被 `.gitignore` 忽略，映射动作在本地完成，不进仓库。

## 说明

本仓库为本地到云端（GitHub）的单向实时备份，本地为唯一权威源，云端改动不会回写到本地。

## 恢复

在 `D:\TRAE CN\teams\` 下把技能与规则映射进 `.trae\`：

```powershell
cd "D:\TRAE CN\teams"
New-Item -ItemType Directory -Force .trae\skills, .trae\rules | Out-Null
Copy-Item skills\* .trae\skills\ -Recurse -Force
Copy-Item rules\*.md .trae\rules\ -Force
```

- 全局技能则复制到 `%USERPROFILE%\.trae-cn\skills\`
- `mcp\*.json` 复制回对应的 `mcp.json` 路径
- `knowledge-base\` 复制回 `D:\TRAE CN\Knowledge Bases`
- `agents\` 下的角色提示词与团队定义在 TRAE 中手动创建智能体 / Agent Team 时粘贴
