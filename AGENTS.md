# AGENTS.md

Single source of truth for repository-wide coding invariants, progressive-disclosure routes, and verification commands in `GFramework` (`.NET 10` / `net10.0` NativeAOT core, Godot `4.8` `.NET`, Roslyn `netstandard2.0` generators & analyzers, Python 3.11+ `gft` CLI, VitePress 2 docs).

## Progressive Disclosure & Budgets

Keep root `AGENTS.md` slim (`<= 120` lines, `<= 7.5 KB`, prose lines `<= 350` chars), `CLAUDE.md <= 12` lines / `<= 500 B`, and nested `AGENTS.md <= 50` lines / `<= 3.5 KB`. Read the scoped guide for the area you edit:

| Area / Topic | Authoritative Entrypoint |
| --- | --- |
| Engineering index & architecture boundaries | [engineering/README.md](engineering/README.md), [engineering/architecture/current-architecture.md](engineering/architecture/current-architecture.md) |
| Git/WSL workflow, release commits, CI & PR AI review | [engineering/development/workflow.md](engineering/development/workflow.md) |
| C# style, XML docs, NUnit layers, SourceGen & Godot rules | [engineering/development/csharp-and-testing.md](engineering/development/csharp-and-testing.md) |
| Docs SSoT, style guide & release freshness gate | [engineering/development/documentation.md](engineering/development/documentation.md), [engineering/development/docs-style-guide.md](engineering/development/docs-style-guide.md) |
| Roadmap & deferred follow-ups | [engineering/roadmap/README.md](engineering/roadmap/README.md), [engineering/roadmap/retained-followups.md](engineering/roadmap/retained-followups.md) |
| VitePress site, bilingual parity & `llms*.txt` (`docs/`) | [docs/AGENTS.md](docs/AGENTS.md) |
| Python `gft` CLI & quality gates (`tools/gframework-game-tools/`) | [tools/gframework-game-tools/AGENTS.md](tools/gframework-game-tools/AGENTS.md) |
| Compiled consumer samples & `#region` embeds (`Samples/`) | [Samples/AGENTS.md](Samples/AGENTS.md) |
| Roslyn analyzers, CodeFixes & NuGet `ai/` SSOT (`GFramework.Analyzers/`) | [GFramework.Analyzers/AGENTS.md](GFramework.Analyzers/AGENTS.md) |

## Non-Negotiable Universal Invariants

- **Startup & Environment**: Read `.ai/environment/tools.ai.yaml` first; inspect branch, HEAD, and diff while preserving unrelated work. Never recreate `ai-plan/` or commit task plans, traces, recovery docs, or execution diaries (ephemeral notes stay in ignored `.local/`).
- **Framework Neutrality**: `GFramework` is consumer-neutral. Never mention private or specific downstream game titles, repository names, or codenames in any tracked or public artifact (code, XML docs, tests, samples, commits, PRs, issues, `docs/**`, `engineering/**`). Treat `ai-libs/` as read-only reference only.
- **Runtime & Generator Isolation**: Framework runtime, abstractions, and meta-package projects MUST NOT reference `*.SourceGenerators*` or `GFramework.Analyzers` or apply generator attributes (`scripts/validate-runtime-generator-boundaries.py`).
- **Build & Unsandboxed Truth**: Run Release builds for every directly affected project and resolve touched-module warnings in the same change. Warning audits require a clean baseline (`dotnet clean && dotnet build`). If sandboxed `.NET` commands fail with environment-only noise, rerun directly outside the sandbox as repository truth.
- **License Headers & Code Quality**: Keep compliant Apache-2.0 SPDX headers (`python3 scripts/license-header.py --check|--fix`). Follow `.editorconfig`, `Meziantou.Analyzer`, `scripts/validate-csharp-naming.sh`, XML docs (`GenerateDocumentationFile` + `scripts/validate-authored-xml-docs.py`), and keep C# files roughly `<= 800–1000` lines.
- **Testing & Docs Sync**: Public API or behavior changes require owning-module NUnit tests with canonical `[Category("...")]` (`scripts/validate-test-categories.py`) plus synchronized XML docs, 30-second module `README.md` cards (canonical filename `README.md`), bilingual `docs/zh-CN/**` + `docs/**`, and `engineering/**` updates.
- **Git & Commits**: Branch new work off updated `main` as `<type>/<topic-or-scope>`. Use Conventional Commits `<type>(<scope>): <simplified Chinese summary>` with verb bullets (`新增`/`修复`/`优化`/`更新`/`补充`/`重构`); `type` reflects release semantics (`docs`/`test`/`chore`/`build`/`ci`/`style` never use `feat`).
- **Release Cadence**: Merging a PR does not publish immediately; batch each wave and manually run `auto-tag.yml` (Train Release; see [workflow.md](engineering/development/workflow.md)).
- **Major Backlog Freeze**: During `v5.x`, never commit `BREAKING CHANGE` or `<type>!:` without explicit approval; record deferred breaking changes in [retained-followups.md](engineering/roadmap/retained-followups.md).
- **Subagents**: Default to one agent unless parallel delegation is requested; agree on disjoint ownership and validate all integrated results locally.
- **PR AI Review**: Before delivery or handoff, inspect all available PR AI review bodies/threads against current HEAD, fix valid in-scope findings, and record disposition with evidence ([workflow.md#pr-ai-review](engineering/development/workflow.md#pr-ai-review)).
- **Security**: Validate untrusted inputs at file, serialization, reflection, codegen, and process boundaries; keep generators deterministic; avoid new dependencies unless necessary; never log or commit secrets.

## Minimal Verification Commands

Run the smallest set that proves your change from the repository root (`global.json` SDK):

```bash
# Affected build & targeted tests (or full solution for cross-cutting changes)
dotnet build GFramework.sln -c Release
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~<Target>"

# Repository governance & hygiene gates
python3 scripts/license-header.py --check
bash scripts/validate-csharp-naming.sh
python3 scripts/validate-runtime-generator-boundaries.py
python3 scripts/validate-test-categories.py
python3 scripts/validate-repo-docs.py

# Script, gft CLI, and VitePress docs validation (when those surfaces change)
python3 -m unittest discover -s scripts -p 'test_*.py'
python3 -m unittest discover -s tools/gframework-game-tools -p 'test_*.py'
cd docs && bun run test && bun run build && bun run check
```

## Delivery Checklist

- Required XML docs, tests (with canonical `[Category]`), and Apache-2.0 headers pass cleanly.
- Touched-module Release build and scoped governance gates pass with no suppressed regressions.
- Public docs (`docs/zh-CN/` + `docs/`), module `README.md`, and `engineering/` reflect all API/behavior changes.
- All tracked/public artifacts remain strictly framework-neutral and free of `ai-plan/` or `.local/` leaks.
- Available PR AI review comments are reconciled against the latest commit before merge or handoff.
