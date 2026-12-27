---
title: "GFramework.Game.Harmony API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Game.Harmony."
packages:
  - "GeWuYou.GFramework.Game.Harmony"
doc_type: "reference"
generated: true
---

# GFramework.Game.Harmony {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Game.Harmony` |
| Assembly | `GFramework.Game.Harmony` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 1 |
| Documented Types | 6 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Harmony`](#ns-gframework-game-harmony) | 6 |

## `GFramework.Game.Harmony` {#ns-gframework-game-harmony}

### `HarmonyEngine` {#type-gframework-game-harmony-harmonyengine}

Uses one pinned Default-ALC patch engine through its public API, independent of the engine host's own ALC.

> MonoMod creates helper assemblies with Assembly.Load(byte[]), whose dependencies resolve through Default. Keeping the engine there avoids duplicate generic constraint identities in self-contained engine exports. The adapter deliberately uses no statically typed Harmony classes, so it cannot bind an engine-private copy first.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HarmonyEngine(string)` | Loads a pinned, host-owned engine and binds only its documented public API. |
| Property | `Assembly` | Gets the single Default-ALC engine assembly shared with all code mods. |
| Method | `AddDiagnostics(List<ModPatchDiagnostic>, MethodBase, object, string, string, string)` | Reads documented public Patch/Patches fields without modifying library internals or caches. |
| Method | `Construct(ConstructorInfo, object[])` | Constructs only known public engine types while preserving underlying failures. |
| Method | `CreateMethod(ModPatchMethod)` | Applies only supplied overrides, retaining Harmony attributes when declarations omit them. |
| Method | `CreateOwner(string)` | Creates an owner instance without applying any patches. |
| Method | `Describe(MethodBase)` | Creates a readable target including overload parameter types. |
| Method | `GetPatches(string)` | Projects public engine diagnostics into adapter-owned records. |
| Method | `Invoke(MethodInfo, object, object[])` | Preserves the actual engine exception and stack instead of exposing reflection wrappers. |
| Method | `LoadEngine(string)` | Loads only the supported engine identity into Default, even when this adapter was loaded from memory. |
| Method | `Patch(object, MethodBase, ModPatchMethod, ModPatchMethod, ModPatchMethod, ModPatchMethod)` | Converts neutral declarations to native engine objects inside the bridge. |
| Method | `PatchAll(object, Assembly)` | Applies explicit assembly annotations in the Default-owned engine. |
| Method | `UnpatchAll(object, string)` | Removes exactly one owner, never every Harmony user's patches. |
| Method | `ValidateEngine(AssemblyName)` | Rejects a conflicting process-wide engine before any native patch is registered. |

### `HarmonyModExtension` {#type-gframework-game-harmony-harmonymodextension}

Opt-in adapter sharing one host Harmony library and giving each mod an independently owned patch scope.

> Add this extension to GameModHostOptions.Extensions. The base Game and Godot packages never load Harmony. The engine lives in the Default load context; this adapter can remain in an engine-owned context without duplicating Harmony types.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HarmonyModExtension(string harmonyAssemblyPath)` | Creates an adapter around one pinned Default-context Harmony engine. |
| Property | `Capability` | Inherited documentation. |
| Property | `SharedAssemblies` | Inherited documentation. |
| Method | `CreateScope(IGameModContext)` | Inherited documentation. |
| Method | `GetOwnerId(string gameId, string modId)` | Builds a collision-free owner identity for mod ordering annotations and diagnostics. Returns: The owner ID used by this adapter. |

### `HarmonyPatchScope` {#type-gframework-game-harmony-harmonypatchscope}

Owns one mod's patches and removes only its owner during normal or failed-start cleanup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HarmonyPatchScope(HarmonyEngine, string)` | Creates an owner scope without applying any patch. |
| Property | `OwnerId` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `GetPatches()` | Inherited documentation. |
| Method | `GetService(Type)` | Inherited documentation. |
| Method | `Patch(MethodBase, ModPatchMethod, ModPatchMethod, ModPatchMethod, ModPatchMethod)` | Inherited documentation. |
| Method | `PatchAll(Assembly)` | Inherited documentation. |
| Method | `RequireUsable()` | Prevents patch calls after failure or scope disposal. |
| Method | `RollBackFailedApplication()` | Removes partial registration after a failing PatchAll or manual patch request. |
| Method | `UnpatchAll()` | Inherited documentation. |

### `IModPatchService` {#type-gframework-game-harmony-imodpatchservice}

Mod-local patch ownership; the host removes this owner's patches after the mod stops.

> Only use this scope for patches that belong to the current mod. Patch mutation, inspection and disposal are synchronously serialized per scope. Harmony still owns priority/before/after semantics, and arbitrary patch side effects cannot be rolled back.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `OwnerId` | Gets the stable owner ID used by HarmonyBefore and HarmonyAfter annotations. |
| Method | `GetPatches()` | Inspects this owner's registered methods and native ordering declarations. Returns: A snapshot suitable for logs and diagnostic interfaces. |
| Method | `Patch(MethodBase original, ModPatchMethod prefix, ModPatchMethod postfix, ModPatchMethod transpiler, ModPatchMethod finalizer)` | Applies one method patch with Harmony's native ordering declarations. Returns: Harmony's generated replacement method. |
| Method | `PatchAll(Assembly assembly)` | Applies annotations from an explicit assembly, avoiding caller-assembly inference. |
| Method | `UnpatchAll()` | Removes only this owner's patches; other mods and Harmony users remain installed. |

### `ModPatchDiagnostic` {#type-gframework-game-harmony-modpatchdiagnostic}

Describes an installed patch without claiming to detect semantic conflicts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModPatchDiagnostic(string Target, string PatchMethod, string OwnerId, string Kind, int Priority, IReadOnlyList<string> Before, IReadOnlyList<string> After)` | Describes an installed patch without claiming to detect semantic conflicts. |
| Property | `After` | Owners requested before this patch. |
| Property | `Before` | Owners requested after this patch. |
| Property | `Kind` | Prefix, Postfix, Transpiler or Finalizer. |
| Property | `OwnerId` | Harmony owner ID. |
| Property | `PatchMethod` | Declaring type and patch method. |
| Property | `Priority` | Harmony priority. |
| Property | `Target` | Declaring type and original method. |

### `ModPatchMethod` {#type-gframework-game-harmony-modpatchmethod}

ABI-neutral declaration for a manual patch; Harmony-specific runtime objects never cross host load contexts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModPatchMethod(MethodInfo method)` | Creates a patch declaration for an exact managed method. |
| Property | `After` | Gets owner IDs to run before this patch; an empty list preserves method annotations. |
| Property | `Before` | Gets owner IDs to run after this patch; an empty list preserves method annotations. |
| Property | `Method` | Gets the exact patch method. |
| Property | `Priority` | Gets an optional priority override; null preserves Harmony's method annotation/default behavior. |
