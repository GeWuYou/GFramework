---
title: "GFramework.Game.Modding API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Game.Modding."
packages:
  - "GeWuYou.GFramework.Game.Modding"
doc_type: "reference"
generated: true
---

# GFramework.Game.Modding {#overview}

Isolated AssemblyLoadContext code-mod hosting, explicit admission, and lifecycle orchestration for GFramework.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Game.Modding` |
| Assembly | `GFramework.Game.Modding` |
| Target Frameworks | `net10.0` |
| Namespaces | 1 |
| Documented Types | 4 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Modding`](#ns-gframework-game-modding) | 4 |

## `GFramework.Game.Modding` {#ns-gframework-game-modding}

### `CodeModAdmission` {#type-gframework-game-modding-codemodadmission}

`public sealed class CodeModAdmission`

Opaque proof that a particular content plan's code packages were approved and loaded by a live host.

### `GameModException` {#type-gframework-game-modding-gamemodexception}

`public sealed class GameModException`

Identifies the exact mod and lifecycle phase that failed without hiding its original exception.

> Creates a package-local lifecycle failure.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModException(string packId, string phase, Exception innerException)` | Identifies the exact mod and lifecycle phase that failed without hiding its original exception. |
| Property | `string PackId { get; }` | Gets the responsible package. |
| Property | `string Phase { get; }` | Gets the failed lifecycle phase. |

### `GameModHost` {#type-gframework-game-modding-gamemodhost}

`public sealed class GameModHost`

Prepares trusted DLLs once, then starts and stops game-owned extension contracts on the host thread.

> Prepare before native resource loading; start after the catalog and native resources validate. Stop gameplay before stopping this host. Host service providers and dispatcher remain caller-owned. A changed selection or failed startup requires a new process, not an attempted hot reload.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsStarted { get; }` | Gets whether all selected mods reached startup. |
| Property | `CodeModAdmission Admission { get; }` | Gets the proof required by ContentCatalogLoader when a plan contains code. |
| Property | `IReadOnlyList<ContentPackStamp> Packages { get; }` | Gets approved code packages in dependency-resolved order. |
| Method | `Task StartAsync(CancellationToken cancellationToken)` | Initializes and starts selected mods in effective order; partial failure cleans every entered scope. |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | Stops each entered mod and scope in reverse order, continuing after cleanup failures. |
| Method | `Task<GameModHost> PrepareAsync(ContentLoadPlan plan, GameModHostOptions options, CancellationToken cancellationToken)` | Approves the whole selection before loading any DLL; no mod lifecycle callbacks run here. Returns: A prepared host; call StartAsync only after native resources are prepared. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |

### `GameModHostOptions` {#type-gframework-game-modding-gamemodhostoptions}

`public sealed class GameModHostOptions`

Startup-owned mod configuration; configure once before preparing a session.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModHostOptions()` | — |
| Property | `Func<ContentPackStamp, bool>? TrustPolicy { get; init; }` | Gets the exact-stamp approval policy. A missing policy denies all code. |
| Property | `Func<IGameModContext, IServiceProvider>? CreateServices { get; init; }` | Gets an optional per-mod provider, resolved before shared services; its ownership stays with the game. |
| Property | `IGameDispatcher Dispatcher { get; init; }` | Gets the native host dispatcher; standalone .NET hosts can use InlineGameDispatcher. |
| Property | `ILoggerFactory LoggerFactory { get; init; }` | Gets a caller-owned logger factory. |
| Property | `IReadOnlyList<Assembly> SharedAssemblies { get; init; }` | Gets host-owned API assemblies shared with all mods; private dependencies remain isolated. |
| Property | `IReadOnlyList<IGameModExtension> Extensions { get; init; }` | Gets optional adapters, such as HarmonyModExtension. |
| Property | `IServiceProvider Services { get; init; }` | Gets shared, caller-owned game services. The mod host never disposes this provider. |
| Property | `string CodeApiVersion { get; init; }` | Gets the running game's explicitly published code API version. |
| Property | `string GameId { get; init; }` | Gets the host game identity. |
