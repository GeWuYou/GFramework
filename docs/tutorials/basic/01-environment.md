---
title: "1. Prepare the Environment"
description: "Verify the .NET SDK required by global.json and inspect MinimalApp.csproj before running the sample."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 10 Console"
key_apis: ["GFramework.Core"]
difficulty: "beginner"
---

# 1. Prepare the Environment {#overview}

## Learning Goal {#goal}

Confirm that your local `.NET` SDK matches the repository toolchain and understand why `MinimalApp` needs only a single GFramework reference (`GFramework.Core`) plus standard `Microsoft.Extensions.Logging`.

## Concept & Why {#concept}

GFramework separates **building this repository** from **consuming NuGet packages in your own project**:

- **Consuming NuGet packages**: All runtime and `.Abstractions` packages (`GeWuYou.GFramework.Core`, `Cqrs`, `Game`, `Game.Modding`, `Gameplay.*`, `Ecs.Arch`, `Networking`, `Networking.Steam`, `Godot.*`, `Testing`) target `net10.0` (source generators and analyzers target `netstandard2.0`).
- **Building repository samples (`Samples/MinimalApp`)**: The repository root `global.json` pins `.NET` SDK `10.0.403` with `rollForward: "latestPatch"` so builds and analyzer checks stay deterministic across machines and CI.

See [Requirements](../../getting-started/installation.md#requirements) for the full compatibility matrix.

## Code Walkthrough {#walkthrough}

Inspect `Samples/MinimalApp/MinimalApp.csproj`:

<<< ../../../Samples/MinimalApp/MinimalApp.csproj{xml}

Key observations:

1. **Single framework dependency**: Only `GFramework.Core` is referenced—no CQRS, Game, Godot, or source generator packages are pulled in.
2. **Explicit `.NET` console logging**: `GeWuYou.GFramework.Core` does not pull `Microsoft.Extensions.Logging.Console` transitively. Console apps install `Microsoft.Extensions.Logging.Console` explicitly and register `AddSimpleConsole()` (or `AddConsole()`) in both the standalone DI path (`Program.cs`) and `OrderArchitecture.ConfigureServices`.
3. **Explicit compiler hygiene**: `<Nullable>enable</Nullable>` and `<ImplicitUsings>disable</ImplicitUsings>` keep every type import explicit and easy to trace.

::: info Standalone project setup
In a standalone console project of your own, replace `<ProjectReference Include="..\..\GFramework.Core\GFramework.Core.csproj" />` with:

```bash
dotnet add package GeWuYou.GFramework.Core
dotnet add package Microsoft.Extensions.Logging.Console
```

Engine hosts (such as Godot using `GodotLoggerProvider`) or non-console apps can omit `Microsoft.Extensions.Logging.Console`.
:::

## How to Verify {#verify}

From the repository root, check your active SDK version and build `MinimalApp`:

```bash
dotnet --version
dotnet build Samples/MinimalApp -c Release
```

Expected result:
- `dotnet --version` prints `10.0.403` or a newer patch in the `10.0.4xx` band.
- `dotnet build` completes with `0 Warning(s)` and `0 Error(s)`.

::: warning SDK version mismatch (`global.json`)
If `dotnet --version` fails with an error about SDK `10.0.403` not being found, install `.NET` SDK `10.0.403` (or a newer `10.0.4xx` patch) from the official `.NET` download page before running repository samples.
:::

## Next Step {#next}

Continue to [Step 2: Understand the Entry Point](./02-project-setup.md) to run the app and compare plain `.NET` DI against `Architecture`.
