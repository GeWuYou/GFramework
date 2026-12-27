---
title: "Core 通用工具"
description: "聚焦 GeWuYou.GFramework.Core 内置的紧凑数值展示（NumericDisplayFormatter）与无引擎时间源（SystemTimeProvider、TimeProviderTimeSource），并清晰指引零引擎玩法规则包的归属。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["NumericDisplay", "NumericDisplayFormatter", "NumericSuffixFormatRule", "NumericFormatOptions", "NumericSuffixThreshold", "SystemTimeProvider", "TimeProviderTimeSource", "ITimeProvider", "ITimeSource"]
difficulty: "beginner"
---

# Core 通用工具 {#overview}

几乎每一款游戏都会反复遇到两类看似琐碎、自己手写却总踩边界坑的基础需求：

- **界面大数值展示**：玩家金币从 `999` 涨到 `12,500` 再涨到 `1,499,999`，你希望 UI 自动紧凑显示成 `12.5K`、`1.5M`，而不是被一长串数字撑爆按钮，更不能在 `999.95K` 四舍五入进位时错印成 `1000K` 而不是 `1M`。
- **可测试的时间抽象**：如果业务逻辑直接调用 `DateTime.UtcNow` 或把协程驱动死绑到游戏引擎主循环，你在写单元测试时就无法快进 24 小时验证每日签到刷新，也没法在无头服务端跑协程。

`GeWuYou.GFramework.Core` 把这两组纯基础设施工具收拢在 `GFramework.Core.Utility.Numeric` 与 `GFramework.Core.Time` 中，做到零引擎依赖、NativeAOT 友好、构造后无隐藏全局状态。

## 何时使用与何时不用 {#when-to-use}

- **留在 `GeWuYou.GFramework.Core` 工具里的内容**：
  - 数值缩写格式化（`NumericDisplay`、`NumericDisplayFormatter`、`NumericSuffixFormatRule`），与 [游戏文本本地化](./localization.md) 内置的 `compact` 格式化器共享同一实现。
  - 时间提供者与无引擎单调时间源（`SystemTimeProvider`、`TimeProviderTimeSource`），用于注入墙钟时间和无头协程驱动。
- **属于独立零引擎玩法包（`GeWuYou.GFramework.Gameplay.*`）的内容**：
  - 固定步长时钟、技能冷却、状态效果、行动条、输入缓冲、土狼时间、确定性随机、抽签袋、数值属性系统、网格与流场/A*/HPA* 寻路等玩法规则模块**全部位于独立的 `GFramework.Gameplay.*` 包中**，请直接查阅 [独立玩法规则包总览](../game/gameplay-packages.md)——本文不再重复展开它们的完整目录。
- **不需要引入工具类的场景**：
  - 只是给开发日志打印原始数字，直接用标准插值字符串 `$"{hp}"` 即可；不需要缩写进位逻辑时，不必绕一圈调用 `NumericDisplayFormatter`。

## 紧凑与自定义数值显示 {#numeric-display}

`NumericDisplay`（静态便捷入口）与 `NumericDisplayFormatter`（可注入/可定制实例）位于 `GFramework.Core.Utility.Numeric`，基于泛型的 `INumber<T>` 处理整数、浮点、`decimal` 与 `BigInteger`，并自动处理阈值进位（例如 `999_950` 按 1 位小数进位时直接晋升为 `1M` 而不会出现 `1000K`）。

默认规则 `NumericSuffixFormatRule.InternationalCompact` 使用国际缩写表（`K` / `M` / `B` / `T`）；你也可以为中文或其他语言自定义后缀规则表（例如 `万` / `亿`）：

```csharp
using System;
using System.Globalization;
using GFramework.Core.Abstractions.Utility.Numeric;
using GFramework.Core.Utility.Numeric;

// 1. 默认国际紧凑显示（K / M / B / T）
string gold = NumericDisplay.FormatCompact(12_500, maxDecimalPlaces: 1, CultureInfo.InvariantCulture); // "12.5K"
string dps = NumericDisplay.FormatCompact(1_999_999, maxDecimalPlaces: 1, CultureInfo.InvariantCulture); // "2M"

// 2. 自定义中文后缀规则（万 / 亿），构造后无状态，可注册为 Singleton 并发复用
var zhRule = new NumericSuffixFormatRule(
    "zh-compact",
    [
        new NumericSuffixThreshold(10_000m, "万"),
        new NumericSuffixThreshold(100_000_000m, "亿"),
    ]);

var zhFormatter = new NumericDisplayFormatter(zhRule);
string power = zhFormatter.Format(256_800, new NumericFormatOptions
{
    MaxDecimalPlaces = 2,
    FormatProvider = CultureInfo.InvariantCulture,
}); // "25.68万"

Console.WriteLine($"{gold} | {dps} | {power}");
```

- **搭配本地化模板**：在 JSON 文本表中直接写 `{coins:compact:1}` 即可调用内置 `CompactNumberLocalizationFormatter`，详见 [游戏文本本地化](./localization.md)。
- **搭配扩展方法**：引入 `GFramework.Core.Extensions` 后，还可以使用 `12500.ToCompactString()` 与 `ToDisplayString(...)` 简写，详见 [通用扩展方法](./extensions.md)。

## 无引擎时间抽象 {#time-providers}

`GFramework.Core.Time` 提供两个轻量的时间适配器，帮你把业务代码与 `DateTime.UtcNow` 或引擎帧时钟解耦：

- **`SystemTimeProvider`**（实现 `GFramework.Core.Abstractions.Time.ITimeProvider`）：对外只暴露 `DateTime UtcNow`。在生产环境通过 DI 注入 `SystemTimeProvider`，在单元测试中替换成自定义的假 `ITimeProvider`，就能零等待验证跨天签到、限时商店刷新或存档时间戳逻辑。
- **`TimeProviderTimeSource`**（实现 `GFramework.Core.Abstractions.Coroutine.ITimeSource`）：基于 .NET 8+ 标准 `System.TimeProvider` 单调时间戳驱动 `CurrentTime` 与 `DeltaTime`，无需任何游戏引擎即可驱动 [协程调度](./coroutine.md)。首次 `Update()` 仅建立基准点（`DeltaTime == 0`），后续自动按单调经过时间累加，且底层时钟若出现回拨会将增量安全钳制为 `0`。

```csharp
using System;
using GFramework.Core.Time;

// 生产环境默认使用 TimeProvider.System；单元测试中可直接传入 FakeTimeProvider！
var timeSource = new TimeProviderTimeSource(TimeProvider.System);
timeSource.Update(); // 建立基准时间，DeltaTime = 0
timeSource.Update(); // 推进单调经过秒数

Console.WriteLine($"CurrentTime={timeSource.CurrentTime:F4}s, Delta={timeSource.DeltaTime:F4}s");
```

::: info 关于 `FixedTimestepClock` 的命名空间转发
如果你在已引用 `GeWuYou.GFramework.Core` 的项目中看到 `GFramework.Core.Time.FixedTimestepClock`，它实际归属于独立的 `GeWuYou.GFramework.Gameplay.Timing` 包，Core 通过 `[assembly: TypeForwardedTo(...)]` 保留了命名空间兼容性。关于固定步长时钟、溢出策略与断点恢复的完整指南，请直接阅读 [独立玩法规则包总览](../game/gameplay-packages.md)。
:::

## Core 其余基础能力导览 {#core-ecosystem}

`GeWuYou.GFramework.Core` 的其他基础能力已各自拆分为独立手册，按需直达：

| 需求 | 对应手册 | 核心类型 |
| --- | --- | --- |
| 字符串、集合、Span 与 `ArrayPool` 扩展 | [通用扩展方法](./extensions.md) | `ToCompactString`、`ArrayPoolExtensions.GetScoped`、`SpanExtensions` |
| 用类型安全表达缺席值或业务失败 | [Option 与 Result](./functional.md) | `Option<T>`、`Result<T>` |
| 多语言文本表与延迟结构化消息 | [游戏文本本地化](./localization.md) | `LocalizationManager`、`LocalizedMessage` |
| 高频引用对象与 `StringBuilder` 复用 | [对象池](./pool.md) | `ObjectPool<T>`、`PooledObject<T>`、`StringBuilderPool` |
| 多组件共享只读资产的引用计数释放 | [资源租约](./resource.md) | `ResourceManager`、`IResourceHandle<T>` |

## 独立玩法规则包（零引擎依赖） {#gameplay-packages-redirect}

如果你正在寻找**固定步长模拟时钟、技能冷却、输入缓冲、土狼时间、确定性伪随机数、抽签袋、属性数值计算，或网格/流场/A\*/HPA\* 寻路**，它们已经全部模块化为零引擎、零 DI 依赖的 `GeWuYou.GFramework.Gameplay.*` 独立包，可直接引入纯 C# 领域库、专用服务器或无头测试：

| 玩法子域 | NuGet 包 | 代表能力 | 完整文档 |
| --- | --- | --- | --- |
| **时间与手感** | `GeWuYou.GFramework.Gameplay.Timing` | `FixedTimestepClock`、`CooldownSet<TKey>`、`TimedEffectTracker<TKey>`、`ActionClock<TActorId>`、`InputBuffer`、`CoyoteTime` | [独立玩法规则包总览](../game/gameplay-packages.md) |
| **属性与数值修饰** | `GeWuYou.GFramework.Gameplay.Stats` | `StatEvaluator`、`StatContainer`、`StatEvaluationTrace`、`StatContainerSnapshot` | [游戏属性求值](../game/gameplay-stats.md) |
| **二维网格与寻路** | `GeWuYou.GFramework.Gameplay.Grid` | `GridPoint`、`UniformSpatialHashGrid<T>`、`GridLineOfSight`、`FlowFieldWorkspace`、`FlatAStarWorkspace`、`HierarchicalGridPathfinder` | [独立玩法规则包总览](../game/gameplay-packages.md) |
| **确定性随机与通用规则** | `GeWuYou.GFramework.Gameplay.Common` | `DeterministicSeed`、`DeterministicRandom`、`ShuffleBag<T>`、`GameplayTag`、`EmbeddedRules`、`EventBuffer`、`BoundedExpressionEvaluator` | [独立玩法规则包总览](../game/gameplay-packages.md) |

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 线程与所有权契约 |
| --- | --- | --- | --- |
| `NumericDisplay` / `NumericDisplayFormatter` | `GFramework.Core.Utility.Numeric` | 静态与可定制的 `INumber<T>` 紧凑数值格式化器 | 构造后无状态，可安全并发调用 |
| `NumericSuffixFormatRule` / `NumericSuffixThreshold` | `GFramework.Core.Utility.Numeric` / `GFramework.Core.Abstractions.Utility.Numeric` | 基于升序阈值表的后缀缩写规则（内置 `InternationalCompact`） | 构造时校验阈值表，之后只读线程安全 |
| `SystemTimeProvider` (`ITimeProvider`) | `GFramework.Core.Time` / `GFramework.Core.Abstractions.Time` | 可注入的系统 UTC 墙钟提供者 | 无状态，线程安全 |
| `TimeProviderTimeSource` (`ITimeSource`) | `GFramework.Core.Time` / `GFramework.Core.Abstractions.Coroutine` | 基于 .NET `TimeProvider` 单调时间戳的无引擎协程时间源 | 持有可变基准时间戳，应在驱动循环单线程更新 |

## 常见踩坑 {#pitfalls}

::: warning 格式化选项中的 `CompactThreshold` 与小数位数范围校验
`NumericFormatOptions` 要求 `CompactThreshold > 0`、`MinDecimalPlaces >= 0`、`MaxDecimalPlaces >= MinDecimalPlaces`。非法配置会在 `Format` 时立即抛出 `ArgumentOutOfRangeException` 或 `ArgumentException`，建议把常用选项定义为只读静态实例并在启动期校验。
:::

::: warning `TimeProviderTimeSource` 的第一次 `Update()` 返回 `DeltaTime == 0`
首次 `Update()` 用来锚定单调时钟起点，不会把进程启动到此刻的耗时当成第一帧的 `DeltaTime`。如果你在单元测试里用 `FakeTimeProvider` 驱动协程，记得先调用一次 `Update()` 建立基准，再推进假时钟并调用第二次 `Update()`。
:::

::: tip 不要为纯规则项目强行安装整个 `GeWuYou.GFramework.Core`
如果你的纯 C# 领域库只需要确定性随机、输入缓冲、属性求值或寻路，请直接只安装对应的 `GeWuYou.GFramework.Gameplay.*` 包，保持零容器依赖。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"独立玩法规则包总览","description":"查看 Timing、Stats、Grid、Common 四个零引擎玩法包的完整用法与示例。","href":"/game/gameplay-packages.html","badge":"玩法包"},
  {"title":"通用扩展方法","description":"使用 ToCompactString、ArrayPoolExtensions.GetScoped 与 SpanExtensions。","href":"/core/extensions.html","badge":"Core"},
  {"title":"游戏文本本地化","description":"在多语言文案模板中直接复用内置 compact 数值格式化器。","href":"/core/localization.html","badge":"本地化"},
  {"title":"协程调度","description":"将 TimeProviderTimeSource 接入无引擎协程调度器进行自动化测试。","href":"/core/coroutine.html","badge":"时序"}
]' />
