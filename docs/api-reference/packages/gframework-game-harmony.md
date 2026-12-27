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
| Documented Types | 4 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Harmony`](#ns-gframework-game-harmony) | 4 |

## `GFramework.Game.Harmony` {#ns-gframework-game-harmony}

### `HarmonyModExtension` {#type-gframework-game-harmony-harmonymodextension}

`public sealed class HarmonyModExtension`

Opt-in adapter sharing one host Harmony library and giving each mod an independently owned patch scope.

> Add this extension to GameModHostOptions.Extensions. The base Game and Godot packages never load Harmony. The engine lives in the Default load context; this adapter can remain in an engine-owned context without duplicating Harmony types.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HarmonyModExtension(string? harmonyAssemblyPath)` | Creates an adapter around one pinned Default-context Harmony engine. |
| Property | `IReadOnlyList<Assembly> SharedAssemblies { get; }` | Inherited documentation. |
| Property | `string Capability { get; }` | Inherited documentation. |
| Method | `IGameModServiceScope CreateScope(IGameModContext context)` | Inherited documentation. |
| Method | `string GetOwnerId(string gameId, string modId)` | Builds a collision-free owner identity for mod ordering annotations and diagnostics. Returns: The owner ID used by this adapter. |

### `IModPatchService` {#type-gframework-game-harmony-imodpatchservice}

`public interface IModPatchService`

Mod-local patch ownership; the host removes this owner's patches after the mod stops.

> Only use this scope for patches that belong to the current mod. Patch mutation, inspection and disposal are synchronously serialized per scope. Harmony still owns priority/before/after semantics, and arbitrary patch side effects cannot be rolled back.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `string OwnerId { get; }` | Gets the stable owner ID used by HarmonyBefore and HarmonyAfter annotations. |
| Method | `IReadOnlyList<ModPatchDiagnostic> GetPatches()` | Inspects this owner's registered methods and native ordering declarations. Returns: A snapshot suitable for logs and diagnostic interfaces. |
| Method | `MethodInfo? Patch(MethodBase original, ModPatchMethod? prefix, ModPatchMethod? postfix, ModPatchMethod? transpiler, ModPatchMethod? finalizer)` | Applies one method patch with Harmony's native ordering declarations. Returns: Harmony's generated replacement method. |
| Method | `void PatchAll(Assembly assembly)` | Applies annotations from an explicit assembly, avoiding caller-assembly inference. |
| Method | `void UnpatchAll()` | Removes only this owner's patches; other mods and Harmony users remain installed. |

### `ModPatchDiagnostic` {#type-gframework-game-harmony-modpatchdiagnostic}

`public sealed class ModPatchDiagnostic`

Describes an installed patch without claiming to detect semantic conflicts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModPatchDiagnostic(string Target, string PatchMethod, string OwnerId, string Kind, int Priority, IReadOnlyList<string> Before, IReadOnlyList<string> After)` | Describes an installed patch without claiming to detect semantic conflicts. |
| Property | `int Priority { get; init; }` | Harmony priority. |
| Property | `IReadOnlyList<string> After { get; init; }` | Owners requested before this patch. |
| Property | `IReadOnlyList<string> Before { get; init; }` | Owners requested after this patch. |
| Property | `string Kind { get; init; }` | Prefix, Postfix, Transpiler or Finalizer. |
| Property | `string OwnerId { get; init; }` | Harmony owner ID. |
| Property | `string PatchMethod { get; init; }` | Declaring type and patch method. |
| Property | `string Target { get; init; }` | Declaring type and original method. |

### `ModPatchMethod` {#type-gframework-game-harmony-modpatchmethod}

`public sealed class ModPatchMethod`

ABI-neutral declaration for a manual patch; Harmony-specific runtime objects never cross host load contexts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModPatchMethod(MethodInfo method)` | Creates a patch declaration for an exact managed method. |
| Property | `int? Priority { get; init; }` | Gets an optional priority override; null preserves Harmony's method annotation/default behavior. |
| Property | `IReadOnlyList<string> After { get; init; }` | Gets owner IDs to run before this patch; an empty list preserves method annotations. |
| Property | `IReadOnlyList<string> Before { get; init; }` | Gets owner IDs to run after this patch; an empty list preserves method annotations. |
| Property | `MethodInfo Method { get; }` | Gets the exact patch method. |
