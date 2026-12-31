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
- `rules/`：项目规则备份（`D:\TRAE CN\work\.trae\rules`）
  - `electrical-office-workflow.md`：电气专家办公室多角色编排规则
- `agents/`：电气专家办公室角色与团队定义（导入 TRAE 创建智能体 / Agent Team 时粘贴）
  - `team-electrical-office.md`、`role-01-tia-plc-programming.md`、`role-02-hmi-touchscreen-design.md`、`role-03-eplan-drawing.md`、`role-04-verification-test.md`、`role-05-requirements-analyst.md`

## 说明

本仓库为本地到云端（GitHub）的单向实时备份，本地为唯一权威源，云端改动不会回写到本地。

## 恢复

将 `skills/` 下对应技能目录复制回 `.trae/skills/` 或 `%USERPROFILE%\.trae-cn\skills\`，
将 `mcp/*.json` 复制回对应的 `mcp.json` 路径，
将 `knowledge-base/` 复制回 `D:\TRAE CN\Knowledge Bases`，
将 `rules/` 下规则文件复制回 `.trae/rules/`，
`agents/` 下的角色提示词与团队定义在 TRAE 中手动创建智能体 / Agent Team 时粘贴即可。
