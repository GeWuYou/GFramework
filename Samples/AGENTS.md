# AGENTS.md — `Samples/`

Scoped rules for consumer-facing runnable C# and Godot `4.8` `.NET` sample projects (`Samples/**`). Read root [AGENTS.md](../AGENTS.md) and [docs-style-guide.md](../engineering/development/docs-style-guide.md).

## Sample & Documentation Embed Contracts

- **Game-first & framework-neutral**: Build onboarding and tutorial samples around real game mechanics (waves, HP, saves, UI routing, Godot scenes — e.g., `Samples/MinimalGameLoop`, `Samples/GodotIntegration`, `Samples/DodgeTheCreeps`). Keep `Samples/MinimalApp` as an optional non-game DI reference, and never name downstream games.
- **VitePress `#region` safety**: Keep `#region` markers **non-nested** so VitePress `<<<` includes and `docs/.vitepress/llms.mts` extract cleanly. Before renaming or deleting any sample file or `#region`, update all matching `<<<` references under `docs/` in the same change.
- **Consumer source-generator opt-in**: Unlike framework runtime/abstraction packages, projects under `Samples/**` act as **consumer projects** and MAY reference `*.SourceGenerators` and `GFramework.Analyzers` to demonstrate real compile-time integration.

## Verification

- Build touched sample projects in Release (`dotnet build Samples/<Name>/<Name>.csproj -c Release`) and run `dotnet test Samples/DodgeTheCreeps.Advanced.Tests -c Release` when touching advanced-sample rules.
- For mod samples, verify via `python3 scripts/build-dodge-mods.py`; for Godot samples, treat managed build and live Godot `4.8` `.NET` execution as distinct evidence.
- When modifying embedded `#region` snippets, run `cd docs && bun run build && bun run check`.
