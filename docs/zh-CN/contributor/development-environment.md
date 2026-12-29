---
title: "开发环境配置"
description: "安装固定版本 .NET 10 SDK、Godot 4.8 .NET、Bun 与 Python 3.11+，在本地构建、测试并预览 GFramework。"
packages:
  - "GeWuYou.GFramework"
host: "any-dotnet-or-godot"
key_apis:
  - "global.json"
  - "GFramework.sln"
  - "bun run build"
  - "bun run check"
difficulty: "beginner"
---

# 开发环境 {#overview}

本页列出在本地构建 GFramework、运行测试与治理脚本以及预览 VitePress 文档所需的工具链版本与标准命令。

## 所需工具链 {#tools}

| 工具 | 要求版本 | 用途 |
| --- | --- | --- |
| **.NET SDK** | `10.0.403`（`global.json` 配置 `rollForward: latestPatch`） | 构建全部 `net10.0` 运行时/抽象/示例/测试项目与 `netstandard2.0` 分析器/源码生成器项目 |
| **Godot .NET** | Godot `4.8`（.NET / C# 版本） | 打开并运行 `Samples/` 下的 Godot 示例以及本地宿主验收检查 |
| **Bun** | 最新稳定版（`bun`） | 安装文档依赖、启动本地预览、构建 VitePress 站点并校验 AI 汇总产物 |
| **Python** | `3.11+`（仅需标准库） | 运行仓库校验脚本（`license-header.py`、`validate-test-categories.py`）与 `tools/gframework-game-tools` 测试 |
| **Git 与 Bash** | 标准命令行工具（`git`、`bash`、`grep`） | 运行 `validate-csharp-naming.sh` 及带 Git revision 的文档构建 |

检查本地工具版本：

```bash
dotnet --info
python3 --version
bun --version
```

## 构建与测试 .NET 解决方案 {#dotnet-build-test}

在仓库根目录执行：

```bash
# 以 Release 配置还原并构建全部项目
dotnet build GFramework.sln -c Release

# 运行完整测试套件
dotnet test GFramework.sln -c Release

# 迭代期间运行单个测试项目
dotnet test GFramework.Core.Tests/GFramework.Core.Tests.csproj -c Release
```

::: tip 按 NUnit Category 过滤测试
所有测试类均声明了标准分层类别（`Unit`、`Integration`、`Contract`、`Generator`、`PerformanceContract`、`NativeHost`），本地可通过 `--filter` 精准执行：

```bash
dotnet test GFramework.sln -c Release --filter "Category=Unit|Category=Generator"
```
:::

## 仓库治理与规范检查 {#repo-checks}

提交 Pull Request 前建议运行全部仓库自带校验：

```bash
# 校验 Apache-2.0 SPDX 许可证头（加 --fix 可自动补齐）
python3 scripts/license-header.py --check

# 校验 C# 目录与命名空间 PascalCase 规范
bash scripts/validate-csharp-naming.sh

# 校验所有 NUnit 测试类是否包含标准 [Category(...)]
python3 scripts/validate-test-categories.py
```

若修改了 `tools/gframework-game-tools`：

```bash
cd tools/gframework-game-tools
python3 -m unittest discover
```

## 构建与预览文档站点 {#docs-workflow}

在 `docs/` 目录中执行文档命令：

```bash
cd docs

# 按锁文件安装 VitePress、Vue 与 Mermaid 依赖
bun install --frozen-lockfile

# 启动本地热重载预览服务器
bun run dev

# 构建生产站点与 AI 产物（llms*.txt、.md 镜像、llms-manifest.json）并执行校验
bun run build && bun run check
```

`bun run check` 会自动检查：
- 英文（`docs/`）与简体中文（`docs/zh-CN/`）页面一一对应及导航覆盖完整
- 必填 YAML frontmatter（`title`、`description`）与稳定锚点存在
- 相对链接与 `<<<` 源码区域引用全部有效
- 展开后的 `.md` 镜像、严格语言隔离的 `llms-*.txt` 与 `llms-manifest.json` 合法性
- 自动化版本号、`.csproj` TFM 单一事实源与退役符号新鲜度门禁

## 相关文档 {#related}

- [贡献指南](../contributing.md)
- [安装与环境要求](../getting-started/installation.md#requirements)
- [开发工具集](../tools/index.md)
