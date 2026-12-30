# AGENTS.md — `GFramework.Analyzers/`

Scoped rules for the `netstandard2.0` Roslyn analyzer, CodeFix, preset, and passive NuGet AI SSOT package (`GeWuYou.GFramework.Analyzers`). Read root [AGENTS.md](../AGENTS.md) and [csharp-and-testing.md](../engineering/development/csharp-and-testing.md).

## Analyzer, CodeFix & Preset Contracts

- **Pure compile-time payload**: Keep `TargetFramework=netstandard2.0`, `IncludeBuildOutput=false`, `DevelopmentDependency=true`, and `EnforceExtendedAnalyzerRules=true`. Ship zero runtime DLLs and discover framework/Godot symbols dynamically via compilation metadata so analyzers work across versions.
- **Release tracking (`RS2000`–`RS2008`)**: Record every added, changed, or removed `GF_*` diagnostic in `AnalyzerReleases.Unshipped.md` (moving entries to `AnalyzerReleases.Shipped.md` on release).
- **Preset & doc count sync**: Keep `Presets/GodotGameStrict.globalconfig`, `Presets/GodotStrict.globalconfig`, `Presets/CoreAot.globalconfig`, `docs/{,zh-CN/}analyzers/index.md`, root `README*.md`, and `docs/.vitepress/theme/DocsHome.vue` rule/CodeFix counts synchronized.
- **Fix-All & determinism**: Every `CodeFixProvider` must support IDE lightbulb and Solution/Project Fix-All cleanly without hidden environment or I/O dependencies.

## Passive NuGet AI SSOT (`../ai/`)

- `ai/capability-map.json` and `ai/skills/gframework-*/SKILL.md` are packed passively into the NuGet package (`PackagePath="ai"` and `"skills/..."`) with zero `buildTransitive` writes to consumer repos.
- Keep `capabilities[*].entryTypes` and `generatedSymbols` aligned with compiled Release APIs and active skills. Modifying `ai/capability-map.json` triggers full CI validation (`scripts/ci_impact.py`).

## Verification

```bash
dotnet test GFramework.Analyzers.Tests -c Release
python3 scripts/validate-runtime-generator-boundaries.py
python3 scripts/validate-repo-docs.py
```
