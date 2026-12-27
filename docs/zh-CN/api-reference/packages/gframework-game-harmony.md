---
title: "GFramework.Game.Harmony API 参考"
description: "GeWuYou.GFramework.Game.Harmony 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Game.Harmony"
doc_type: "reference"
generated: true
---

# GFramework.Game.Harmony API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Game.Harmony` |
| 程序集 | `GFramework.Game.Harmony` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 6 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Harmony`](#ns-gframework-game-harmony) | 6 |

## `GFramework.Game.Harmony` {#ns-gframework-game-harmony}

### `HarmonyEngine` {#type-gframework-game-harmony-harmonyengine}

Uses one pinned Default-ALC patch engine through its public API, independent of the engine host's own ALC.

> MonoMod creates helper assemblies with Assembly.Load(byte[]), whose dependencies resolve through Default. Keeping the engine there avoids duplicate generic constraint identities in self-contained engine exports. The adapter deliberately uses no statically typed Harmony classes, so it cannot bind an engine-private copy first.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HarmonyEngine(string)` | Loads a pinned, host-owned engine and binds only its documented public API. |
| 属性 | `Assembly` | Gets the single Default-ALC engine assembly shared with all code mods. |
| 方法 | `AddDiagnostics(List<ModPatchDiagnostic>, MethodBase, object, string, string, string)` | Reads documented public Patch/Patches fields without modifying library internals or caches. |
| 方法 | `Construct(ConstructorInfo, object[])` | Constructs only known public engine types while preserving underlying failures. |
| 方法 | `CreateMethod(ModPatchMethod)` | Applies only supplied overrides, retaining Harmony attributes when declarations omit them. |
| 方法 | `CreateOwner(string)` | Creates an owner instance without applying any patches. |
| 方法 | `Describe(MethodBase)` | Creates a readable target including overload parameter types. |
| 方法 | `GetPatches(string)` | Projects public engine diagnostics into adapter-owned records. |
| 方法 | `Invoke(MethodInfo, object, object[])` | Preserves the actual engine exception and stack instead of exposing reflection wrappers. |
| 方法 | `LoadEngine(string)` | Loads only the supported engine identity into Default, even when this adapter was loaded from memory. |
| 方法 | `Patch(object, MethodBase, ModPatchMethod, ModPatchMethod, ModPatchMethod, ModPatchMethod)` | Converts neutral declarations to native engine objects inside the bridge. |
| 方法 | `PatchAll(object, Assembly)` | Applies explicit assembly annotations in the Default-owned engine. |
| 方法 | `UnpatchAll(object, string)` | Removes exactly one owner, never every Harmony user's patches. |
| 方法 | `ValidateEngine(AssemblyName)` | Rejects a conflicting process-wide engine before any native patch is registered. |

### `HarmonyModExtension` {#type-gframework-game-harmony-harmonymodextension}

Opt-in adapter sharing one host Harmony library and giving each mod an independently owned patch scope.

> Add this extension to GameModHostOptions.Extensions. The base Game and Godot packages never load Harmony. The engine lives in the Default load context; this adapter can remain in an engine-owned context without duplicating Harmony types.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HarmonyModExtension(string harmonyAssemblyPath)` | Creates an adapter around one pinned Default-context Harmony engine. |
| 属性 | `Capability` | 继承自基类或接口文档。 |
| 属性 | `SharedAssemblies` | 继承自基类或接口文档。 |
| 方法 | `CreateScope(IGameModContext)` | 继承自基类或接口文档。 |
| 方法 | `GetOwnerId(string gameId, string modId)` | Builds a collision-free owner identity for mod ordering annotations and diagnostics. 返回：The owner ID used by this adapter. |

### `HarmonyPatchScope` {#type-gframework-game-harmony-harmonypatchscope}

Owns one mod's patches and removes only its owner during normal or failed-start cleanup.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HarmonyPatchScope(HarmonyEngine, string)` | Creates an owner scope without applying any patch. |
| 属性 | `OwnerId` | 继承自基类或接口文档。 |
| 方法 | `DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `GetPatches()` | 继承自基类或接口文档。 |
| 方法 | `GetService(Type)` | 继承自基类或接口文档。 |
| 方法 | `Patch(MethodBase, ModPatchMethod, ModPatchMethod, ModPatchMethod, ModPatchMethod)` | 继承自基类或接口文档。 |
| 方法 | `PatchAll(Assembly)` | 继承自基类或接口文档。 |
| 方法 | `RequireUsable()` | Prevents patch calls after failure or scope disposal. |
| 方法 | `RollBackFailedApplication()` | Removes partial registration after a failing PatchAll or manual patch request. |
| 方法 | `UnpatchAll()` | 继承自基类或接口文档。 |

### `IModPatchService` {#type-gframework-game-harmony-imodpatchservice}

Mod-local patch ownership; the host removes this owner's patches after the mod stops.

> Only use this scope for patches that belong to the current mod. Patch mutation, inspection and disposal are synchronously serialized per scope. Harmony still owns priority/before/after semantics, and arbitrary patch side effects cannot be rolled back.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `OwnerId` | Gets the stable owner ID used by HarmonyBefore and HarmonyAfter annotations. |
| 方法 | `GetPatches()` | Inspects this owner's registered methods and native ordering declarations. 返回：A snapshot suitable for logs and diagnostic interfaces. |
| 方法 | `Patch(MethodBase original, ModPatchMethod prefix, ModPatchMethod postfix, ModPatchMethod transpiler, ModPatchMethod finalizer)` | Applies one method patch with Harmony's native ordering declarations. 返回：Harmony's generated replacement method. |
| 方法 | `PatchAll(Assembly assembly)` | Applies annotations from an explicit assembly, avoiding caller-assembly inference. |
| 方法 | `UnpatchAll()` | Removes only this owner's patches; other mods and Harmony users remain installed. |

### `ModPatchDiagnostic` {#type-gframework-game-harmony-modpatchdiagnostic}

Describes an installed patch without claiming to detect semantic conflicts.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ModPatchDiagnostic(string Target, string PatchMethod, string OwnerId, string Kind, int Priority, IReadOnlyList<string> Before, IReadOnlyList<string> After)` | Describes an installed patch without claiming to detect semantic conflicts. |
| 属性 | `After` | Owners requested before this patch. |
| 属性 | `Before` | Owners requested after this patch. |
| 属性 | `Kind` | Prefix, Postfix, Transpiler or Finalizer. |
| 属性 | `OwnerId` | Harmony owner ID. |
| 属性 | `PatchMethod` | Declaring type and patch method. |
| 属性 | `Priority` | Harmony priority. |
| 属性 | `Target` | Declaring type and original method. |

### `ModPatchMethod` {#type-gframework-game-harmony-modpatchmethod}

ABI-neutral declaration for a manual patch; Harmony-specific runtime objects never cross host load contexts.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ModPatchMethod(MethodInfo method)` | Creates a patch declaration for an exact managed method. |
| 属性 | `After` | Gets owner IDs to run before this patch; an empty list preserves method annotations. |
| 属性 | `Before` | Gets owner IDs to run after this patch; an empty list preserves method annotations. |
| 属性 | `Method` | Gets the exact patch method. |
| 属性 | `Priority` | Gets an optional priority override; null preserves Harmony's method annotation/default behavior. |
