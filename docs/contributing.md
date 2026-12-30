---
title: "Contributing"
description: "Contribution workflow, validation gates, bilingual documentation parity, and Conventional Commits guidelines for GFramework."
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

# Contributing {#overview}

Thank you for contributing to GFramework. Follow this workflow so code changes, tests, and bilingual documentation stay consistent with repository CI gates.

## Contribution workflow {#workflow}

1. **Set up your toolchain**: Install the pinned .NET 10 SDK (`global.json`), Python 3.11+, Bun, and Godot 4.8 .NET (when touching Godot modules or samples). See [Development environment](./contributor/development-environment.md).
2. **Create a focused branch**: Keep each pull request scoped to one clear bug fix, feature, refactor, or documentation improvement.
3. **Update tests and docs together**:
   - Add or update NUnit tests with a canonical `[Category("...")]` attribute (`Unit`, `Integration`, `Contract`, `Generator`, `PerformanceContract`, or `NativeHost`).
   - Whenever public APIs, packages, or adoption flows change, update **both** English (`docs/`) and Simplified Chinese (`docs/zh-CN/`) documentation and any affected sample under `Samples/`.
4. **Run local validation gates** before opening a pull request.

## Local validation checklist {#validation}

Run the checks relevant to the areas you changed from the repository root:

```bash
# 1. Build and test .NET solution
dotnet build GFramework.sln -c Release
dotnet test GFramework.sln -c Release

# 2. License header verification (Apache-2.0 SPDX headers)
python3 scripts/license-header.py --check

# 3. C# directory and namespace PascalCase check
bash scripts/validate-csharp-naming.sh

# 4. NUnit test layer category check
python3 scripts/validate-test-categories.py

# 5. Documentation build, link, anchor, parity, and AI-artifact validation
cd docs && bun run build && bun run check
```

To automatically insert missing Apache-2.0 headers into newly created files:

```bash
python3 scripts/license-header.py --fix
```

::: warning Keep `docs/` bilingual parity intact
`bun run check` enforces 1:1 file parity between `docs/` and `docs/zh-CN/`, required YAML frontmatter (`title`, `description`), valid relative links and `<<<` code includes, required stable anchors, and clean `.md` / `llms-*.txt` build mirrors.
:::

## Commit message conventions {#commits}

Use [Conventional Commits](https://www.conventionalcommits.org/) (`<type>(<scope>): <summary>`) with a concise Simplified Chinese summary (keeping established English technical terms such as `API`, `CQRS`, `Schema`, and `NuGet`) and unordered Chinese verb bullets (`新增`, `修复`, `优化`, `更新`, `补充`, `重构`) in the commit body:

| Type | When to use | Example |
| --- | --- | --- |
| `feat` | New public capability or package feature | `feat(networking): 新增重连宽限窗口指标` |
| `fix` | Bug fix in runtime, generator, analyzer, or tool | `fix(godot): 修复重复进入时信号重复绑定问题` |
| `docs` | Documentation-only updates (VitePress pages, samples docs, comments) | `docs(source-generators): 补充 Schema 配置诊断说明` |
| `refactor` | Internal restructuring with no behavior change | `refactor(cqrs): 简化调用描述符生成逻辑` |
| `test` | Test additions or reliability fixes | `test(game): 补充存档迁移回滚失败回归测试` |
| `chore` | Build scripts, dependency bumps, CI maintenance | `chore(deps): 对齐中央包管理依赖版本` |

## Pull request expectations {#pull-requests}

Include in every pull request description:
- **Summary & motivation**: What changed and why.
- **Verification evidence**: Exact commands run (`dotnet test`, `bun run check`, validation scripts) and their outcomes.
- **Breaking changes / migration notes**: Highlight any API, diagnostic, or package contract impact.
- **Related issues**: Link matching GitHub issues when applicable.

## Additional maintainer references {#references}

- [Development environment](./contributor/development-environment.md)
- [Repository engineering rules (`AGENTS.md`)](https://github.com/GeWuYou/GFramework/blob/main/AGENTS.md)
- [Engineering documentation directory](https://github.com/GeWuYou/GFramework/tree/main/engineering)
