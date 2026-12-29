---
title: "Development environment"
description: "Install the pinned .NET 10 SDK, Godot 4.8 .NET, Bun, and Python 3.11+ toolchain to build, test, and preview GFramework."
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

# Development environment {#overview}

This page lists the exact toolchain versions and local commands used to build GFramework, run automated test and governance checks, and preview the VitePress documentation site.

## Required tools {#tools}

| Tool | Required version | Purpose |
| --- | --- | --- |
| **.NET SDK** | `10.0.403` (`rollForward: latestPatch` in `global.json`) | Builds all `net10.0` runtime/abstractions/sample/test projects and `netstandard2.0` analyzer/generator projects |
| **Godot .NET** | Godot `4.8` (.NET / C# build) | Opens and runs Godot samples under `Samples/` and native-host acceptance checks |
| **Bun** | Latest stable (`bun`) | Installs dependencies, runs local preview, builds VitePress docs, and validates AI bundles |
| **Python** | `3.11+` (stdlib only) | Runs repository validation scripts (`license-header.py`, `validate-test-categories.py`) and `tools/gframework-game-tools` tests |
| **Git & Bash** | Standard CLI (`git`, `bash`, `grep`) | Runs `validate-csharp-naming.sh` and revision-stamped doc builds |

Verify your local toolchain:

```bash
dotnet --info
python3 --version
bun --version
```

## Build and test the .NET solution {#dotnet-build-test}

From the repository root:

```bash
# Restore and build all projects in Release configuration
dotnet build GFramework.sln -c Release

# Run the full test suite
dotnet test GFramework.sln -c Release

# Run a targeted test project during iteration
dotnet test GFramework.Core.Tests/GFramework.Core.Tests.csproj -c Release
```

::: tip Filtering tests by NUnit category
All test fixtures declare a canonical category (`Unit`, `Integration`, `Contract`, `Generator`, `PerformanceContract`, `NativeHost`). Filter locally with `--filter`:

```bash
dotnet test GFramework.sln -c Release --filter "Category=Unit|Category=Generator"
```
:::

## Repository governance & hygiene checks {#repo-checks}

Run these repository-owned checks before opening a pull request:

```bash
# Check Apache-2.0 SPDX license headers (use --fix to add missing headers)
python3 scripts/license-header.py --check

# Validate C# directory and namespace PascalCase naming
bash scripts/validate-csharp-naming.sh

# Validate every NUnit fixture has a canonical [Category(...)]
python3 scripts/validate-test-categories.py
```

If you modify `tools/gframework-game-tools`:

```bash
cd tools/gframework-game-tools
python3 -m unittest discover
```

## Build and preview documentation {#docs-workflow}

Run documentation commands inside `docs/`:

```bash
cd docs

# Install exact locked devDependencies (VitePress, Vue, Mermaid)
bun install --frozen-lockfile

# Start hot-reloading local dev server
bun run dev

# Build production site + AI artifacts (llms*.txt, .md mirrors, llms-manifest.json) and validate
bun run build && bun run check
```

`bun run check` verifies:
- 1:1 EN (`docs/`) and ZH (`docs/zh-CN/`) parity and navigation coverage
- Required frontmatter (`title`, `description`) and stable anchors
- Valid relative links and `<<<` source-file region includes
- Expanded `.md` mirrors and locale-isolated `llms-*.txt` / `llms-manifest.json` outputs
- Automated version, `.csproj` TFM SSOT, and retired-symbol freshness gates

## Related pages {#related}

- [Contributing](../contributing.md)
- [Installation & requirements](../getting-started/installation.md#requirements)
- [Developer tools](../tools/index.md)
