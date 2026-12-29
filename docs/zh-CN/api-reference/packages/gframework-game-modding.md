---
title: "GFramework.Game.Modding API 参考"
description: "GeWuYou.GFramework.Game.Modding 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Game.Modding"
doc_type: "reference"
generated: true
---

# GFramework.Game.Modding API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Game.Modding` |
| 程序集 | `GFramework.Game.Modding` |
| 目标框架 | `net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 4 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-game-modding)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Modding`](#ns-gframework-game-modding) | 4 |

## `GFramework.Game.Modding` {#ns-gframework-game-modding}

### `CodeModAdmission` {#type-gframework-game-modding-codemodadmission}

`public sealed class CodeModAdmission`

### `GameModException` {#type-gframework-game-modding-gamemodexception}

`public sealed class GameModException`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameModException(string packId, string phase, Exception innerException)` | — |
| 属性 | `string PackId { get; }` | — |
| 属性 | `string Phase { get; }` | — |

### `GameModHost` {#type-gframework-game-modding-gamemodhost}

`public sealed class GameModHost`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsStarted { get; }` | — |
| 属性 | `CodeModAdmission Admission { get; }` | — |
| 属性 | `IReadOnlyList<ContentPackStamp> Packages { get; }` | — |
| 方法 | `Task StartAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<GameModHost> PrepareAsync(ContentLoadPlan plan, GameModHostOptions options, CancellationToken cancellationToken)` | — |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |

### `GameModHostOptions` {#type-gframework-game-modding-gamemodhostoptions}

`public sealed class GameModHostOptions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameModHostOptions()` | — |
| 属性 | `Func<ContentPackStamp, bool>? TrustPolicy { get; init; }` | — |
| 属性 | `Func<IGameModContext, IServiceProvider>? CreateServices { get; init; }` | — |
| 属性 | `IGameDispatcher Dispatcher { get; init; }` | — |
| 属性 | `ILoggerFactory LoggerFactory { get; init; }` | — |
| 属性 | `IReadOnlyList<Assembly> SharedAssemblies { get; init; }` | — |
| 属性 | `IReadOnlyList<IGameModExtension> Extensions { get; init; }` | — |
| 属性 | `IServiceProvider Services { get; init; }` | — |
| 属性 | `string CodeApiVersion { get; init; }` | — |
| 属性 | `string GameId { get; init; }` | — |
