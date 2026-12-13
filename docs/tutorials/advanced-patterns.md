---
title: "Extend an Existing Game"
description: "Choose CQRS pipelines, centralized immutable state stores, or content packs and code mods when evolving an existing GFramework game."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game"]
host: ".NET 8 / 9 / 10 (Host-agnostic) & Godot 4.8 .NET"
key_apis: ["ICqrsRuntime", "AddScopedCqrsRuntime", "AddCqrsPipelineBehavior", "StoreBuilder", "IStore", "SaveMigrationGraph"]
difficulty: "advanced"
---

# Extend an Existing Game {#overview}

Adding new mechanics, cross-cutting request concerns, multi-view UI state, or user-authored DLC/mods should never force you to rewrite a working game. Start by identifying the exact friction in an existing use case, then adopt only the GFramework capability that solves that specific problem.

## Extension Decision Matrix

| Friction in Your Existing Game | Recommended Capability | Why It Helps |
| --- | --- | --- |
| Multiple commands/queries repeat logging, tracing, authorization, or per-request scoping | [CQRS pipelines](../core/cqrs.md) (`GeWuYou.GFramework.Cqrs`) | Centralizes cross-cutting behaviors (`IPipelineBehavior<TRequest, TResponse>`) around generated handlers without bloating each use case |
| Several HUD panels, menus, and audio cues react to the same derived state | [Centralized state store](../core/state-management.md) (`StoreBuilder` / `IStore`) | Replaces scattered mutable fields with immutable snapshots, reducers, and selector notifications |
| Designers or players need to add new levels, enemies, or assets without recompiling | [Content packs](../game/content-packs.md) (`GeWuYou.GFramework.Game`) | Separates data/asset records under stable IDs with manifest validation and save-compatibility checks |
| Modders need custom C# scoring or gameplay hooks | [Code mods](../game/code-mods.md) | Isolates third-party DLLs behind an explicit mod API contract and explicit player authorization |

## Pattern 1: Add Scoped Cross-Cutting Behaviors with CQRS

When an existing game accumulates repetitive request validation, structured logging, or per-request unit-of-work scopes, wire `GeWuYou.GFramework.Cqrs` with open-generic pipeline behaviors (`LoggingBehavior<,>`, `ScopeBehavior<,>`). `Samples/CqrsPipelineDemo/Program.cs` demonstrates a complete scoped pipeline with source-generated handler registration:

```csharp
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Cqrs.Behaviors;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddScopedCqrsRuntime();
services.AddScoped<RequestScope>();
services.AddCqrsHandlers(GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry());
services.AddCqrsPipelineBehavior(typeof(LoggingBehavior<,>));
services.AddCqrsPipelineBehavior(typeof(ScopeBehavior<,>), ServiceLifetime.Scoped);
```

Run the sample from the repository root to verify generated handlers and scoped disposal:

```bash
dotnet run --project Samples/CqrsPipelineDemo/CqrsPipelineDemo.csproj -c Release
```

## Pattern 2: Share Immutable Snapshots Across Multiple Views

When two or more UI screens (for example an inventory screen, quick-bar HUD, and crafting panel) read and react to overlapping state, introduce a `Store` built with `StoreBuilder` and pure `IReducer` functions so every view subscribes to derived `IStateSelector` slices instead of polling each other. Keep transient animation/input state local to each Godot `Control` and place only shared application state in the store.

## Pattern 3: Open Up Stable Content IDs for DLC & Mods

Before exposing a [content pack](../game/content-packs.md) or [code mod](../game/code-mods.md) entry point (as implemented in `Samples/DodgeTheCreeps` and `Samples/DodgeTheCreeps.Advanced`):
1. **Assign stable namespaced IDs** (such as `"base:yard"`, `"pack:arena_moon"`) to every record referenced by saves.
2. **Keep save migration & recovery explicit**: When a player disables a pack referenced by an existing save, surface a recovery dialog (`PrepareLoadAsync` + backup) rather than crashing during world restore.
3. **Require explicit authorization** before loading third-party code mod DLLs, and keep the mod API project (`Samples/DodgeTheCreeps.ModApi`) minimal and versioned.

::: tip Extend Incrementally
Adopt one mechanism at a time on a concrete vertical slice (for example one dialog flow, one shared state slice, or one content type) and confirm tests stay green before migrating unrelated features.
:::

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "CQRS Pipelines", "description": "Configure source-generated handlers, notifications, and pipeline behaviors.", "href": "/core/cqrs", "badge": "CQRS" },
  { "title": "Centralized State Management", "description": "Use StoreBuilder, reducers, middleware, and selectors.", "href": "/core/state-management", "badge": "State" },
  { "title": "Content Packs", "description": "Load and validate user-supplied arenas, records, and assets.", "href": "/game/content-packs", "badge": "DLC" },
  { "title": "Organize a Large Project by Feature", "description": "Keep new extensions cleanly isolated inside feature folders and ports.", "href": "/tutorials/large-project-organization", "badge": "Architecture" }
]' />
