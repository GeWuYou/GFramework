---
title: "Installation"
description: "Choose NuGet packages and set up the source build and Godot environment."
---

# Installation {#overview}

## Choose a runtime {#packages}

| Need | NuGet package |
| --- | --- |
| Lifecycle, events, state, resources, and coroutines | `GeWuYou.GFramework.Core` |
| Requests, notifications, and streams | `GeWuYou.GFramework.Cqrs` |
| Configuration, content packs, mods, saves, scenes, and UI | `GeWuYou.GFramework.Game` |
| Use Game features in Godot | `GeWuYou.GFramework.Godot` |
| Run ECS systems on Arch | `GeWuYou.GFramework.Ecs.Arch` |
| Add Harmony method patches to code mods | `GeWuYou.GFramework.Game.Harmony` |
| Host seat authority, JSON packet codecs, and loopback transport | `GeWuYou.GFramework.Networking` |
| Standalone Godot ENet peer transport adapter | `GeWuYou.GFramework.Godot.Networking` |
| Engine-independent Steam peer transport, lobby platform, and loopback test runtime | `GeWuYou.GFramework.Networking.Steam` |

```bash
dotnet add package GeWuYou.GFramework.Core
```

`Game` brings in `Core`, and `Godot` brings in `Game`. A project that defines contracts can reference the relevant `.Abstractions` package directly. The `GeWuYou.GFramework` metapackage bundles the Core, Game, and CQRS runtimes.

## Requirements {#requirements}

Non-Godot runtime packages target `net8.0`, `net9.0`, and `net10.0`; `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Godot.Networking` target `net10.0` to match the Godot 4.8 .NET baseline. Check the target frameworks and dependencies of the NuGet version you choose. Existing Godot 4.7 or `net8.0` / `net9.0` projects should see [Upgrading from Godot 4.7 / 1.x](#migration-godot-4-8). To build the repository or run its examples, use .NET SDK 10.0.403 or a newer patch in the same feature band, as specified in `global.json`. The Godot examples use Godot .NET 4.8.

## Upgrading from Godot 4.7 / 1.x {#migration-godot-4-8}

- **Previous usage**: `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Godot.Networking` `1.5.x` and earlier targeted Godot .NET 4.7.x with `net8.0`, `net9.0`, and `net10.0`.
- **When it applies**:
  - Projects staying on Godot .NET 4.7.x or `net8.0` / `net9.0` should remain pinned on `1.5.x` (for example, `1.5.2`); non-Godot runtime packages continue to support `net8.0`, `net9.0`, and `net10.0`.
  - Upgrading to `2.0.0` or later for the Godot integration packages requires upgrading the Godot host to Godot .NET 4.8 and targeting `net10.0` in the Godot project and any project that directly references those packages.
- **Migration example**:

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot" Version="2.0.0" />
    <!-- Optional standalone ENet peer transport adapter -->
    <PackageReference Include="GeWuYou.GFramework.Godot.Networking" Version="2.0.0" />
  </ItemGroup>
</Project>
```

```ini
; project.godot
config/features=PackedStringArray("4.8", "C#")
```

After upgrading, follow [Integrate Godot](../tutorials/godot-integration.md) to verify scene composition and the smoke workflow.

## Source generation {#generators}

Add the `.SourceGenerators` package for the feature you use. The [generator guide](../source-generators/index.md) lists the entry points for enums, configuration, CQRS, and Godot.

To enforce file and partial-type size budgets, namespace layer boundaries, composition-root discipline, and resource/subscription lifecycle safety at compile time, install the zero-runtime-dependency analyzer package `GeWuYou.GFramework.Analyzers` and configure rules in `.editorconfig`. See the [analyzer guide](../analyzers/index.md).

NuGet consumers can set `<EnableGFrameworkGlobalUsings>true</EnableGFrameworkGlobalUsings>` in the project properties to enable package-provided global imports. Exclude a namespace with a `GFrameworkExcludedUsing` item.

Next, [run the minimal example](../getting-started/quick-start.md).
