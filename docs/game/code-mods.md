---
title: "Code mods and Harmony"
description: "Load trusted .NET code mods into desktop games with explicit player approval, isolated load contexts, and opt-in Harmony patching."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Game.Harmony"]
host: ".NET 8/9/10 (Desktop)"
key_apis: ["IGameMod", "IGameModContext", "GameModHost", "GameModHostOptions", "CodeModAdmission", "HarmonyModExtension", "IModPatchService"]
difficulty: "advanced"
---

# Code mods and Harmony {#overview}

Code mods extend a desktop .NET game with compiled C# assemblies when declarative [content packs](./content-packs.md) are not enough. `GameModHost` enforces an explicit trust gate (denied by default unless `TrustPolicy` approves each package's exact version and fingerprint), isolates each mod's private dependencies via `GameModLoadContext`, shares only host-declared contract assemblies, and serializes `InitializeAsync`, `StartAsync`, and `StopAsync` on your host `IGameDispatcher`.

```mermaid
sequenceDiagram
    participant Host as "Game Startup"
    participant Resolver as "ContentPackResolver"
    participant ModHost as "GameModHost"
    participant Catalog as "ContentCatalogLoader"
    participant Mod as "IGameMod (Host Thread)"

    Host->>Resolver: Resolve(packs, profile, compatibility + CodeApiVersion)
    Resolver-->>Host: ContentLoadPlan
    Host->>Host: Prompt player & persist stamp approval
    Host->>ModHost: PrepareAsync(plan, options + TrustPolicy)
    ModHost-->>Host: modHost (with Admission)
    Host->>Catalog: LoadAsync(plan, modHost.Admission)
    Catalog-->>Host: ContentCatalog
    Host->>Host: Prepare native assets
    Host->>ModHost: StartAsync()
    ModHost->>Mod: InitializeAsync(context) -> StartAsync()
    Note over Host,Mod: Gameplay runs...
    Host->>ModHost: StopAsync() / DisposeAsync()
    ModHost->>Mod: StopAsync() in reverse order + release scopes/patches
```

## Write a mod {#authoring}

1. Place your game's public extension interfaces in a dedicated shared contract assembly (for example, `Samples/DodgeTheCreeps.ModApi`).
2. Have each mod project reference a compatible version of that shared contract assembly without copying host internals.
3. Declare the compiled DLL path, entry type name, and compatible `CodeApiVersion` range in the `code` section of `content-pack.json`.
4. Implement `IGameMod` as a `public`, concrete, non-generic class with a public parameterless constructor:

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Modding;

public sealed class BonusScoreMod : IGameMod
{
    public Task InitializeAsync(IGameModContext context, CancellationToken cancellationToken)
    {
        // Register gameplay extensions and track disposables via context without entering gameplay.
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // Activate runtime behavior after ContentCatalog and native resources are ready.
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        // Stop business activity; invoked even if InitializeAsync failed partway.
        return Task.CompletedTask;
    }
}
```

See the [Dodge the Creeps mod contracts](../../Samples/DodgeTheCreeps.ModApi) sample for a complete shared API layout.

## Start a trusted session {#session}

1. Resolve a `ContentLoadPlan` with `ContentPackResolver.Resolve` and set `ContentHostCompatibility.CodeApiVersion`.
2. Inform the player explicitly that code mods execute with the game's full OS process permissions. Persist player approval keyed to each package's exact `ContentPackStamp` (package ID, version, and content fingerprint).
3. Call `GameModHost.PrepareAsync(plan, options)` with `SharedAssemblies`, `Services`, `Dispatcher`, and `TrustPolicy`. If `TrustPolicy` is omitted, all code packages are denied by default.
4. Pass `modHost.Admission` to `ContentCatalogLoader.LoadAsync(plan, modHost.Admission)` so content loading verifies that code packages in the plan were approved by the active mod host.
5. Prepare native engine assets, then call `await modHost.StartAsync()`.
6. At session end, stop gameplay first and await `modHost.StopAsync()` / `modHost.DisposeAsync()`.

```csharp
using GFramework.Game.Harmony;
using GFramework.Game.Modding;

await using var modHost = await GameModHost.PrepareAsync(
    plan,
    new GameModHostOptions
    {
        GameId = "my-game",
        CodeApiVersion = "1.0.0",
        Services = serviceProvider,
        Dispatcher = gameDispatcher,
        LoggerFactory = loggerFactory,
        SharedAssemblies = [typeof(IMyGameModApi).Assembly],
        TrustPolicy = stamp => approvedStamps.Contains(stamp),
        Extensions = [new HarmonyModExtension()] // Optional: only when Harmony patching is supported
    }).ConfigureAwait(false);

var catalog = await catalogLoader.LoadAsync(plan, modHost.Admission).ConfigureAwait(false);
// Prepare native assets using catalog...
await modHost.StartAsync().ConfigureAwait(false);
```

### Opt-in Harmony patching

The core `GeWuYou.GFramework.Game` and `GeWuYou.GFramework.Godot` packages never load Harmony. When a desktop host wants to allow method patching:

- Install `GeWuYou.GFramework.Game.Harmony` in the host and register `new HarmonyModExtension()` in `GameModHostOptions.Extensions` (capability name: `"harmony"`).
- Each mod receives an isolated `IModPatchService` scoped to a deterministic, collision-free `OwnerId` (`HarmonyModExtension.GetOwnerId(gameId, modId)`).
- Mods apply patches via `PatchAll(assembly)` or `Patch(...)` and inspect them with `GetPatches()`. When the mod stops, the host removes only that owner's patches via `UnpatchAll()` without disturbing other mods.
- Prefer public contract interfaces whenever the game API already exposes an extension hook; reserve Harmony patches for behaviors not yet modeled in the contract assembly.

## Shutdown threading and process restart {#shutdown}

- Await `StopAsync` (or `DisposeAsync`) while the host `IGameDispatcher` can still accept work.
- If the dispatcher rejects execution before cleanup runs, restore dispatching and call `StopAsync` or `DisposeAsync` again; stop callbacks and scope disposals that already completed are not executed twice.
- A stopped or failed `GameModHost` cannot be restarted.
- Disposing mod registrations and service scopes does **not** unload loaded .NET assemblies from the process. Changing enabled code mods, mod versions, or load order always requires restarting the game process.

::: danger Security and process isolation boundary
`GameModLoadContext` isolates private assembly dependencies to prevent version collisions—it is **not** a security sandbox. Never auto-approve unverified DLLs or skip explicit player consent.
:::

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `IGameMod` | `GFramework.Game.Abstractions.Modding` | Mod entry-point contract (`InitializeAsync`, `StartAsync`, `StopAsync`) | Invoked sequentially on `GameModHostOptions.Dispatcher` |
| `GameModHost` | `GFramework.Game.Modding` | Approves stamps, loads assemblies, runs mod lifecycle, exposes `Admission` | One host per process session; caller awaits `DisposeAsync()` |
| `GameModHostOptions` | `GFramework.Game.Modding` | Declares `GameId`, `CodeApiVersion`, `TrustPolicy`, `SharedAssemblies`, `Extensions` | Caller retains ownership of `Services`, `Dispatcher`, and `LoggerFactory` |
| `HarmonyModExtension` | `GFramework.Game.Harmony` | Opt-in `IGameModExtension` (`"harmony"`) sharing one Default-context Harmony engine | Creates per-mod `HarmonyPatchScope` (`IModPatchService`) |
| `IModPatchService` | `GFramework.Game.Harmony` | Mod-local `PatchAll`, `Patch`, `UnpatchAll`, `GetPatches`, and `OwnerId` | Synchronously serialized per scope; host calls `UnpatchAll` on stop |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "DLC and data mods", "description": "Use declarative content packs first when no custom C# code is needed.", "href": "/game/content-packs", "badge": "Data"},
  {"title": "Data and versioned saves", "description": "Persist per-mod save blocks safely with ModSavePolicy and SaveDocumentAsync.", "href": "/game/data#mod-data", "badge": "Persistence"}
]' />
