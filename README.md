# trae

TRAE 个人配置备份仓库。

## 目录

- `skills/`：TRAE 自定义技能备份
  - `eplan-electrical-schematic/`：EPLAN Electric P8 出图技能 v2.2.1（来自全局技能 `D:\TRAE CN\skills`）
  - `fox-eplan-skill/`：EPLAN 四项工作流技能（来自全局技能 `D:\TRAE CN\skills`）
  - `tia-plc-programming/`：TIA Portal PLC 编程技能（来自全局技能 `D:\TRAE CN\skills`）
  - `plc-watch-modify/`：TIA Portal 在线修改 DB 监视值技能（来自 `D:\TRAE CN\work\.trae\skills`）
  - `s7-plcsim-verify/`：S7 协议 PLCSIM 程序验证技能（来自 `D:\TRAE CN\work\.trae\skills`）
- `mcp/`：TRAE MCP 配置备份
  - `trae-user-mcp.json`：用户全局 MCP 配置（`%APPDATA%\Trae CN\User\mcp.json`）
  - `work-project-mcp.json`：work 项目 MCP 配置（`D:\TRAE CN\work\.trae\mcp.json`）
- `knowledge-base/`：电气设计与 TIA 知识库备份（`D:\TRAE CN\Knowledge Bases`）
- `.trae/`：本项目编排规则（`rules/`）、项目技能（`skills/`）与 MCP 配置（`mcp.json`）
- `agents/`：电气专家办公室角色卡与编排手册
- `runs/`：任务目录与回执契约（模板在 `runs/_template/`）

## 说明

本仓库为本地到云端（GitHub）的单向实时备份，本地为唯一权威源，云端改动不会回写到本地。

## 恢复

将 `skills/` 下对应技能目录复制回 `.trae/skills/` 或 `%USERPROFILE%\.trae-cn\skills\`，
将 `mcp/*.json` 复制回对应的 `mcp.json` 路径，
将 `knowledge-base/` 复制回 `D:\TRAE CN\Knowledge Bases` 即可。
