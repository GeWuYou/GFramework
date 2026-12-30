---
title: "贡献指南"
description: "GFramework 贡献流程、本地校验门禁、双语文档同步规范与 Conventional Commits 提交约定。"
packages:
  - "GeWuYou.GFramework"
host: "any-dotnet-or-godot"
key_apis:
  - "dotnet build"
  - "dotnet test"
  - "bun run build"
  - "bun run check"
difficulty: "beginner"
---

# 贡献指南 {#overview}

欢迎向 GFramework 贡献代码、测试与文档。请遵循以下协作流程，确保改动与仓库 CI 校验保持一致。

## 贡献流程 {#workflow}

1. **准备开发环境**：按 `global.json` 安装指定 .NET 10 SDK、Python 3.11+、Bun，并在涉及 Godot 模块或示例时准备 Godot 4.8 .NET。详见[开发环境配置](./contributor/development-environment.md)。
2. **创建单一职责分支**：每个 Pull Request 聚焦一个清晰的缺陷修复、功能增强、重构或文档改进。
3. **代码、测试与双语文档同步更新**：
   - 新增或修改 NUnit 测试时，请标注规范的 `[Category("...")]`（`Unit`、`Integration`、`Contract`、`Generator`、`PerformanceContract` 或 `NativeHost`）。
   - 凡涉及公开 API、选包路径或接入流程变更，请同步更新英文（`docs/`）与简体中文（`docs/zh-CN/`）文档以及 `Samples/` 中的受影响示例。
4. **提交 PR 前运行本地校验门禁**。

## 本地校验清单 {#validation}

在仓库根目录运行与改动范围对应的检查命令：

```bash
# 1. 构建并运行 .NET 解决方案测试
dotnet build GFramework.sln -c Release
dotnet test GFramework.sln -c Release

# 2. 检查 Apache-2.0 SPDX 许可证文件头
python3 scripts/license-header.py --check

# 3. 校验 C# 目录与命名空间 PascalCase 规范
bash scripts/validate-csharp-naming.sh

# 4. 校验所有 NUnit 测试类是否声明规范测试分层 Category
python3 scripts/validate-test-categories.py

# 5. 构建文档站点并校验双语一致、链接、锚点与 AI 产物
cd docs && bun run build && bun run check
```

如需为新建文件自动补齐 Apache-2.0 文件头：

```bash
python3 scripts/license-header.py --fix
```

::: warning 保持 `docs/` 双语完全对齐
`bun run check` 会强制校验 `docs/` 与 `docs/zh-CN/` 文件一一对应、YAML frontmatter（`title`、`description`）、相对链接与 `<<<` 代码片段引用、稳定锚点以及生成的 `.md` / `llms-*.txt` 镜像完整性。
:::

## 提交信息规范 {#commits}

请采用 [Conventional Commits](https://www.conventionalcommits.org/) 格式（`<type>(<scope>): <summary>`）：`summary` 使用简洁简体中文（保留 `API`、`CQRS`、`Schema`、`NuGet` 等既定英文技术术语），`body` 使用无序列表并以动词开头（`新增`、`修复`、`优化`、`更新`、`补充`、`重构`）：

| 类型 | 适用场景 | 示例 |
| --- | --- | --- |
| `feat` | 新增公开能力或模块特性 | `feat(networking): 新增重连宽限窗口指标` |
| `fix` | 修复运行时、生成器、分析器或工具缺陷 | `fix(godot): 修复重复进入时信号重复绑定问题` |
| `docs` | 纯文档更新（VitePress 文档、示例说明、注释） | `docs(source-generators): 补充 Schema 配置诊断说明` |
| `refactor` | 不改变外部行为的内部结构整理 | `refactor(cqrs): 简化调用描述符生成逻辑` |
| `test` | 补充测试或修复测试稳定性 | `test(game): 补充存档迁移回滚失败回归测试` |
| `chore` | 构建脚本、依赖版本调整、CI 维护 | `chore(deps): 对齐中央包管理依赖版本` |

## Pull Request 说明要求 {#pull-requests}

请在 PR 描述中包含：
- **变更摘要与动机**：改动内容及解决的问题。
- **验证证据**：本地执行的命令（如 `dotnet test`、`bun run check` 与校验脚本）及结果。
- **破坏性变更与迁移说明**：明确列出 API、诊断规则或包契约变化。
- **关联 Issue**：如有对应 GitHub Issue 请一并关联。

## 维护者参考 {#references}

- [开发环境配置](./contributor/development-environment.md)
- [仓库工程规范（`AGENTS.md`）](https://github.com/GeWuYou/GFramework/blob/main/AGENTS.md)
- [工程文档目录](https://github.com/GeWuYou/GFramework/tree/main/engineering)
