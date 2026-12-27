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
| 已记录类型数 | 4 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-game-harmony)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Harmony`](#ns-gframework-game-harmony) | 4 |

## `GFramework.Game.Harmony` {#ns-gframework-game-harmony}

### `HarmonyModExtension` {#type-gframework-game-harmony-harmonymodextension}

`public sealed class HarmonyModExtension`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HarmonyModExtension(string? harmonyAssemblyPath)` | — |
| 属性 | `IReadOnlyList<Assembly> SharedAssemblies { get; }` | 继承自基类或接口文档。 |
| 属性 | `string Capability { get; }` | 继承自基类或接口文档。 |
| 方法 | `IGameModServiceScope CreateScope(IGameModContext context)` | 继承自基类或接口文档。 |
| 方法 | `string GetOwnerId(string gameId, string modId)` | — |

### `IModPatchService` {#type-gframework-game-harmony-imodpatchservice}

`public interface IModPatchService`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `string OwnerId { get; }` | — |
| 方法 | `IReadOnlyList<ModPatchDiagnostic> GetPatches()` | — |
| 方法 | `MethodInfo? Patch(MethodBase original, ModPatchMethod? prefix, ModPatchMethod? postfix, ModPatchMethod? transpiler, ModPatchMethod? finalizer)` | — |
| 方法 | `void PatchAll(Assembly assembly)` | — |
| 方法 | `void UnpatchAll()` | — |

### `ModPatchDiagnostic` {#type-gframework-game-harmony-modpatchdiagnostic}

`public sealed class ModPatchDiagnostic`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ModPatchDiagnostic(string Target, string PatchMethod, string OwnerId, string Kind, int Priority, IReadOnlyList<string> Before, IReadOnlyList<string> After)` | — |
| 属性 | `int Priority { get; init; }` | — |
| 属性 | `IReadOnlyList<string> After { get; init; }` | — |
| 属性 | `IReadOnlyList<string> Before { get; init; }` | — |
| 属性 | `string Kind { get; init; }` | — |
| 属性 | `string OwnerId { get; init; }` | — |
| 属性 | `string PatchMethod { get; init; }` | — |
| 属性 | `string Target { get; init; }` | — |

### `ModPatchMethod` {#type-gframework-game-harmony-modpatchmethod}

`public sealed class ModPatchMethod`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ModPatchMethod(MethodInfo method)` | — |
| 属性 | `int? Priority { get; init; }` | — |
| 属性 | `IReadOnlyList<string> After { get; init; }` | — |
| 属性 | `IReadOnlyList<string> Before { get; init; }` | — |
| 属性 | `MethodInfo Method { get; }` | — |
