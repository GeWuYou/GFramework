---
title: "GFramework.Gameplay.Common API 参考"
description: "GeWuYou.GFramework.Gameplay.Common 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Gameplay.Common"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Common API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Gameplay.Common` |
| 程序集 | `GFramework.Gameplay.Common` |
| 目标框架 | `net10.0` |
| 命名空间数 | 7 |
| 已记录类型数 | 42 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-gameplay-common)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Common`](#ns-gframework-gameplay-common) | 20 |
| [`GFramework.Gameplay.Common.Commands`](#ns-gframework-gameplay-common-commands) | 3 |
| [`GFramework.Gameplay.Common.Display`](#ns-gframework-gameplay-common-display) | 8 |
| [`GFramework.Gameplay.Common.Feedback`](#ns-gframework-gameplay-common-feedback) | 2 |
| [`GFramework.Gameplay.Common.Input`](#ns-gframework-gameplay-common-input) | 3 |
| [`GFramework.Gameplay.Common.Localization`](#ns-gframework-gameplay-common-localization) | 4 |
| [`GFramework.Gameplay.Common.Persistence`](#ns-gframework-gameplay-common-persistence) | 2 |

## `GFramework.Gameplay.Common` {#ns-gframework-gameplay-common}

### `BoundedExpressionEvaluator` {#type-gframework-gameplay-common-boundedexpressionevaluator}

`public static class BoundedExpressionEvaluator`

纯 C#、AOT 兼容且带语法深度与词元数量上限的轻量数学/比较/布尔表达式求值器。 支持数值字面量、命名变量、四则与取模运算（`+ - * / %`）、一元 `+ - !`、 比较运算（`== != < <= > >=`）、逻辑运算（`&& ||`）、 三元条件（`?:`）、内置函数（`min`、`max`、`clamp`、`abs`、`floor`、`ceil`、`round`） 以及可选自定义数值函数与字符串参数函数扩展。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryEvaluate(string expression, out double value, out string? error, IReadOnlyDictionary<string, double>? variables, int maxDepth, int maxTokens)` | 尝试对表达式求值，捕获语法错误、未知变量、除零或超限异常并返回 `false`。 返回：求值成功返回 `true`。 |
| 方法 | `bool TryEvaluateWithResolvers(string expression, out double value, out string? error, BoundedExpressionResolvers resolvers, int maxDepth, int maxTokens)` | 使用组合解析器尝试对表达式求值，捕获语法错误、未知变量/函数、除零或超限异常并返回 `false`。 返回：求值成功返回 `true`。 |
| 方法 | `bool TryValidate(string expression, out string? error, int maxDepth, int maxTokens, bool allowCustomFunctions)` | 对表达式执行静态语法、词元预算与嵌套深度校验（不触发任何变量或自定义函数求值副作用）。 返回：表达式语法与预算合法返回 `true`。 |
| 方法 | `double Evaluate(string expression, Func<string, double?>? variableResolver, BoundedExpressionFunctionResolver? functionResolver, BoundedExpressionStringFunctionResolver? stringFunctionResolver, int maxDepth, int maxTokens)` | 使用自定义变量、数值函数与字符串参数函数解析委托对表达式求值。 返回：求值结果。 |
| 方法 | `double Evaluate(string expression, Func<string, double?>? variableResolver, int maxDepth, int maxTokens)` | 使用自定义变量解析委托对表达式求值。 返回：求值结果。 |
| 方法 | `double Evaluate(string expression, IReadOnlyDictionary<string, double>? variables, int maxDepth, int maxTokens)` | 使用字典变量表对表达式求值。 返回：求值结果。 |
| 字段 | `const int DefaultMaxDepth` | 默认最大递归求值深度。 |
| 字段 | `const int DefaultMaxTokens` | 默认最大词元数。 |

### `BoundedExpressionFunctionResolver` {#type-gframework-gameplay-common-boundedexpressionfunctionresolver}

`public delegate double? BoundedExpressionFunctionResolver(string name, ReadOnlySpan<double> arguments)`

用于解析 `BoundedExpressionEvaluator` 自定义数值函数的委托（接收函数名与只读数值参数切片）。

### `BoundedExpressionResolvers` {#type-gframework-gameplay-common-boundedexpressionresolvers}

`public readonly struct BoundedExpressionResolvers`

组合 `BoundedExpressionEvaluator` 求值所需的变量与自定义函数解析委托。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `BoundedExpressionFunctionResolver? FunctionResolver { get; init; }` | 获取或设置可选自定义数值函数解析委托。 |
| 属性 | `BoundedExpressionStringFunctionResolver? StringFunctionResolver { get; init; }` | 获取或设置可选自定义字符串参数函数解析委托。 |
| 属性 | `Func<string, double?>? VariableResolver { get; init; }` | 获取或设置可选变量解析委托。 |

### `BoundedExpressionStringFunctionResolver` {#type-gframework-gameplay-common-boundedexpressionstringfunctionresolver}

`public delegate double? BoundedExpressionStringFunctionResolver(string name, ReadOnlySpan<string> arguments)`

用于解析 `BoundedExpressionEvaluator` 自定义字符串参数函数的委托（如 `hasTag("fire")`）。

### `DeterministicRandom` {#type-gframework-gameplay-common-deterministicrandom}

`public sealed class DeterministicRandom`

轻量、零分配且状态可无损导出与恢复的确定性伪随机数发生器（基于 SplitMix64）。

> 适用于需要在纯 C# 规则模拟中进行局内存档恢复、确定性回放或跨平台一致随机序列的场景。 该实现非加密安全，请勿用于安全令牌或密钥生成。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DeterministicRandom(DeterministicRandomState state)` | 从已保存的状态快照恢复确定性伪随机数发生器。 |
| 构造函数 | `DeterministicRandom(int seed)` | 使用 32 位有符号种子初始化确定性伪随机数发生器。 |
| 构造函数 | `DeterministicRandom(ulong seed)` | 使用 64 位种子初始化确定性伪随机数发生器。 |
| 方法 | `bool NextChance(double probability)` | 按给定概率执行伯努利判定（`<= 0` 恒为 `false`，`>= 1` 恒为 `true`）。 返回：命中返回 `true`。 |
| 方法 | `bool NextChance(float probability)` | 按给定单精度概率执行伯努利判定。 返回：命中返回 `true`。 |
| 方法 | `DeterministicRandom Derive(string salt)` | 基于当前状态与语义字符串盐值派生一个统计独立的确定性子随机流（不修改当前发生器的内部状态）。 返回：新的确定性子伪随机数发生器实例。 |
| 方法 | `DeterministicRandom Fork(ulong salt)` | 基于当前状态与 64 位盐值派生一个统计独立的确定性子随机流（不修改当前发生器的内部状态， 因此以任意顺序派生多个子流均产生完全一致的结果）。 返回：新的确定性子伪随机数发生器实例。 |
| 方法 | `DeterministicRandomState CaptureState()` | 导出当前内部状态快照以便序列化保存。 返回：当前状态快照。 |
| 方法 | `double NextDouble()` | 生成位于 `[0.0, 1.0)` 内的双精度随机浮点数（53 位尾数精度）。 返回：双精度随机值。 |
| 方法 | `double NextRange(double minInclusive, double maxExclusive)` | 生成位于 `[minInclusive, maxExclusive)` 内的双精度随机浮点数。 返回：位于区间内的双精度随机值。 |
| 方法 | `float NextRange(float minInclusive, float maxExclusive)` | 生成位于 `[minInclusive, maxExclusive)` 内的单精度随机浮点数。 返回：位于区间内的单精度随机值。 |
| 方法 | `float NextSingle()` | 生成位于 `[0.0, 1.0)` 内的单精度随机浮点数（24 位尾数精度）。 返回：单精度随机值。 |
| 方法 | `int NextInt(int maxExclusive)` | 生成位于 `[0, maxExclusive)` 内的无偏随机整数。 返回：位于 `[0, maxExclusive)` 内的随机整数。 |
| 方法 | `int NextInt(int minInclusive, int maxExclusive)` | 生成位于 `[minInclusive, maxExclusive)` 内的无偏随机整数。 返回：位于区间内的随机整数。 |
| 方法 | `int PickWeightedIndex(ReadOnlySpan<float> weights)` | 按非负有限浮点权重分布随机抽取一个索引（双精度累加以消除单精度和舍入漂移）。 返回：选中的正权重元素索引。 |
| 方法 | `int PickWeightedIndex(ReadOnlySpan<int> weights)` | 按非负整数权重分布使用无偏拒绝采样随机抽取一个索引。 返回：选中的正权重元素索引。 |
| 方法 | `int PickWeightedIndex<TState>(int count, Func<int, TState, double> weightSelector, TState state)` | 使用无闭包回调投影按非负有限双精度权重分布执行零堆分配抽样并返回一个索引。 返回：选中的正权重元素索引。 |
| 方法 | `int PickWeightedIndex<TState>(int count, Func<int, TState, int> weightSelector, TState state)` | 使用无闭包回调投影按非负整数权重分布执行零堆分配的无偏拒绝采样并返回一个索引。 返回：选中的正权重元素索引。 |
| 方法 | `T Pick<T>(IReadOnlyList<T> items)` | 从非空只读列表中均匀随机抽取一个元素。 返回：随机抽取的元素。 |
| 方法 | `T Pick<T>(ReadOnlySpan<T> items)` | 从非空只读切片中均匀随机抽取一个元素。 返回：随机抽取的元素。 |
| 方法 | `ulong NextUInt64()` | 生成下一个均匀分布的 64 位无符号随机整数。 返回：64 位无符号随机值。 |
| 方法 | `void RestoreState(DeterministicRandomState state)` | 将内部状态恢复到指定快照，后续随机序列将与保存时刻完全一致。 |
| 方法 | `void Shuffle<T>(IList<T> items)` | 使用 Fisher-Yates 算法原地打乱列表顺序。 |
| 方法 | `void Shuffle<T>(Span<T> items)` | 使用 Fisher-Yates 算法原地打乱切片顺序。 |

### `DeterministicRandomState` {#type-gframework-gameplay-common-deterministicrandomstate}

`public readonly struct DeterministicRandomState`

`DeterministicRandom` 的可序列化内部状态快照，用于存档断点无损恢复随机序列。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DeterministicRandomState(ulong State)` | `DeterministicRandom` 的可序列化内部状态快照，用于存档断点无损恢复随机序列。 |
| 属性 | `ulong State { get; init; }` | SplitMix64 当前内部状态值。 |

### `DeterministicSeed` {#type-gframework-gameplay-common-deterministicseed}

`public static class DeterministicSeed`

跨进程、跨平台的确定性种子派生与哈希混合工具（基于 FNV-1a 与 Murmur3/SplitMix64 终结混合）。

> 与 `string.GetHashCode()` 不同，本工具输出在进程重启与不同架构间始终稳定， 适合地图生成、关卡变体、局内子系统种子隔离与回放复现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `int Combine(int baseSeed, params int[] parts)` | 将基础种子与一个或多个整数域参数确定性组合为新的 32 位派生种子。 返回：派生后的 32 位有符号种子。 |
| 方法 | `int Combine(int baseSeed, ReadOnlySpan<char> salt, ReadOnlySpan<int> parts)` | 将基础种子与字符跨度标签及只读整数跨度确定性组合为新的 32 位派生种子（短盐值零堆分配）。 返回：派生后的 32 位有符号种子。 |
| 方法 | `int Combine(int baseSeed, ReadOnlySpan<int> parts)` | 将基础种子与只读整数跨度确定性组合为新的 32 位派生种子（零堆分配）。 返回：派生后的 32 位有符号种子。 |
| 方法 | `int Combine(int baseSeed, string? salt, params int[] parts)` | 将基础种子与字符串标签及可选整数参数确定性组合为新的 32 位派生种子。 返回：派生后的 32 位有符号种子。 |
| 方法 | `int FromString(ReadOnlySpan<char> text)` | 将字符跨度按 UTF-8 编码确定性哈希为 32 位有符号种子（短文本零堆分配）。 返回：跨进程稳定的 32 位种子。 |
| 方法 | `int FromString(string? text)` | 将 UTF-8 字符串确定性哈希为 32 位有符号种子。 返回：跨进程稳定的 32 位种子。 |
| 方法 | `uint Mix32(uint value)` | 对任意 32 位整数执行 Murmur3 雪崩终结混合，改善相邻种子间的比特分布均匀性。 返回：混合后的 32 位无符号值。 |
| 方法 | `ulong Combine64(ulong baseSeed, params ulong[] parts)` | 将 64 位基础种子与有序 64 位参数组合为新的 64 位派生种子。 返回：派生后的 64 位种子。 |
| 方法 | `ulong Combine64(ulong baseSeed, ReadOnlySpan<ulong> parts)` | 将 64 位基础种子与只读 64 位跨度参数组合为新的 64 位派生种子（零堆分配）。 返回：派生后的 64 位种子。 |
| 方法 | `ulong FromString64(ReadOnlySpan<char> text)` | 将字符跨度按 UTF-8 编码确定性哈希为 64 位无符号种子（短文本零堆分配）。 返回：跨进程稳定的 64 位种子。 |
| 方法 | `ulong FromString64(string? text)` | 将 UTF-8 字符串确定性哈希为 64 位无符号种子。 返回：跨进程稳定的 64 位种子。 |
| 方法 | `ulong Mix64(ulong value)` | 对任意 64 位整数执行 SplitMix64 雪崩终结混合。 返回：混合后的 64 位无符号值。 |

### `DeterministicStateHasher` {#type-gframework-gameplay-common-deterministicstatehasher}

`public struct DeterministicStateHasher`

零稳态分配、跨平台一致的流式 FNV-1a 64 位确定性状态哈希器， 适用于局内状态校验、回放脱同步检测与确定性缓存键生成。

> 支持直接通过 `default` 或无参构造初始化；对 `-0.0` 与 `NaN` 浮点值执行规范化， 并对字符切片采用“长度前缀 + UTF-8 字节”编码以消除拼接边界碰撞。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DeterministicStateHasher()` | 使用标准 FNV-1a 64 位偏移基准值初始化哈希器。 |
| 构造函数 | `DeterministicStateHasher(ulong initialSeed)` | 使用自定义初始状态种子初始化哈希器。 |
| 属性 | `ulong Value { get; }` | 获取当前累计的 64 位 FNV-1a 哈希值。 |
| 方法 | `void Add(bool value)` | 向流式哈希器混入布尔值（`1` 或 `0`）。 |
| 方法 | `void Add(byte value)` | 向流式哈希器混入单个字节。 |
| 方法 | `void Add(double value)` | 向流式哈希器混入双精度浮点数（自动将 `-0.0` 规范化为 `+0.0`，将全部 `NaN` 规范化为统一静默 NaN）。 |
| 方法 | `void Add(float value)` | 向流式哈希器混入单精度浮点数（自动将 `-0.0f` 规范化为 `+0.0f`，将全部 `NaN` 规范化为统一静默 NaN）。 |
| 方法 | `void Add(int value)` | 向流式哈希器按小端字节序混入 32 位有符号整数。 |
| 方法 | `void Add(long value)` | 向流式哈希器按小端字节序混入 64 位有符号整数。 |
| 方法 | `void Add(ReadOnlySpan<char> value)` | 向流式哈希器混入 UTF-8 编码后的字符跨度（含长度前缀以防止相邻字段拼接碰撞，短文本零堆分配）。 |
| 方法 | `void Add(string? value)` | 向流式哈希器混入可空字符串（`null` 与空字符串分别编码以避免碰撞）。 |
| 方法 | `void Add(uint value)` | 向流式哈希器按小端字节序混入 32 位无符号整数。 |
| 方法 | `void Add(ulong value)` | 向流式哈希器按小端字节序混入 64 位无符号整数。 |
| 方法 | `void AddBytes(ReadOnlySpan<byte> bytes)` | 向流式哈希器混入原始字节切片。 |
| 方法 | `void Reset()` | 重置哈希器至标准 FNV-1a 64 位偏移基准值。 |
| 字段 | `const ulong OffsetBasis` | 标准 FNV-1a 64 位偏移基准值。 |

### `EmbeddedRules` {#type-gframework-gameplay-common-embeddedrules}

`public static class EmbeddedRules`

读取程序集内嵌的规则资源，不持有流或全局配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `byte[] ReadBytes(Assembly assembly, string name)` | 读取原始字节，可用于内容指纹计算。 返回：原始资源字节。 |
| 方法 | `T ReadJson<T>(Assembly assembly, string name, JsonTypeInfo<T> jsonTypeInfo, Action<T>? validate)` | 按源生成的 `JsonTypeInfo<T>` 读取规则，兼容 NativeAOT / 裁剪环境，返回前执行领域校验。 返回：非空规则对象。 |

### `EventBuffer` {#type-gframework-gameplay-common-eventbuffer}

`public static class EventBuffer`

由会话负责同步的有序事件缓冲工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `int DrainTo<T>(List<T> events, List<T> destination)` | 将有序批次零分配地追加到调用方复用缓冲列表并清空源列表。 返回：本次转移的事件数量。 |
| 方法 | `T[] Drain<T>(IList<T> events)` | 提取独立的有序批次，复用原列表容量。 返回：独立的事件数组。 |

### `FrameBudgetGovernor` {#type-gframework-gameplay-common-framebudgetgovernor}

`public sealed class FrameBudgetGovernor`

带迟滞防抖（Hysteresis）的帧预算质量治理器：根据帧耗时的平滑趋势在 `[0, MaxDegradationTier]` 之间自动升降级， 防止单帧抖动导致画质/特效档位频繁震荡。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FrameBudgetGovernor(FrameBudgetOptions? options)` | 使用指定选项初始化帧预算治理器。 |
| 属性 | `double SmoothedFrameMs { get; }` | 获取最近计算得到的平滑帧耗时（毫秒）。 |
| 属性 | `int CurrentTier { get; }` | 获取当前生效的降级档位（0 为满画质，值越大降级程度越高）。 |
| 属性 | `int MaxDegradationTier { get; }` | 获取当前已配置的最高降级档位。 |
| 方法 | `bool RecordFrameMs(double frameDeltaMs)` | 上报单帧持续时间（毫秒）并评估是否需要调整降级档位。 返回：本次上报导致 `FrameBudgetGovernor.CurrentTier` 变化时返回 `true`。 |
| 方法 | `bool RecordFrameSeconds(double frameDeltaSeconds)` | 上报单帧持续时间（秒）并评估降级档位。 返回：档位发生变化返回 `true`。 |
| 方法 | `void Reset()` | 重置平滑帧耗时、连续计数与当前降级档位至满画质（0）。 |

### `FrameBudgetOptions` {#type-gframework-gameplay-common-framebudgetoptions}

`public sealed class FrameBudgetOptions`

配置 `FrameBudgetGovernor` 的降级阈值、恢复阈值与防抖迟滞参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FrameBudgetOptions()` | — |
| 属性 | `double DegradeThresholdMs { get; init; }` | 获取或设置触发画质/特效降级的平滑帧耗时阈值（毫秒），默认 `20.0` ms。 |
| 属性 | `double RecoverThresholdMs { get; init; }` | 获取或设置允许恢复更高质量档位的平滑帧耗时阈值（毫秒），必须严格小于 `FrameBudgetOptions.DegradeThresholdMs`，默认 `14.0` ms。 |
| 属性 | `double SmoothingAlpha { get; init; }` | 获取或设置指数滑动平均（EMA）平滑系数 `(0, 1]`，默认 `0.2`。 |
| 属性 | `int DegradeConsecutiveFrames { get; init; }` | 获取或设置连续超标多少帧后执行降级，默认 `20` 帧。 |
| 属性 | `int MaxDegradationTier { get; init; }` | 获取或设置最低质量档位（0 表示最高画质，数值越大降级越激进），默认 `2`。 |
| 属性 | `int RecoverConsecutiveFrames { get; init; }` | 获取或设置连续低于恢复阈值多少帧后执行升级恢复，默认 `120` 帧。 |
| 方法 | `FrameBudgetOptions ForRefreshRate(double targetFps, double degradeRatio, double recoverRatio, int maxDegradationTier)` | 按目标刷新率（如 30/60/120/144 Hz）推导比例一致的帧预算降级与恢复参数。 返回：与目标刷新率匹配的 `FrameBudgetOptions`。 |

### `GameplayTag` {#type-gframework-gameplay-common-gameplaytag}

`public readonly struct GameplayTag`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameplayTag(string value)` | — |
| 属性 | `bool IsEmpty { get; }` | — |
| 属性 | `GameplayTag Empty { get; }` | — |
| 属性 | `GameplayTag Parent { get; }` | — |
| 属性 | `int Depth { get; }` | — |
| 属性 | `string Value { get; }` | — |
| 方法 | `bool Equals(GameplayTag other)` | — |
| 方法 | `bool Equals(object? obj)` | — |
| 方法 | `bool IsAncestorOf(GameplayTag other)` | — |
| 方法 | `bool IsDescendantOf(GameplayTag other)` | — |
| 方法 | `bool IsParentOf(GameplayTag other)` | — |
| 方法 | `bool IsValid(ReadOnlySpan<char> value)` | — |
| 方法 | `bool Matches(GameplayTag other)` | — |
| 方法 | `bool MatchesExact(GameplayTag other)` | — |
| 方法 | `bool operator !=(GameplayTag left, GameplayTag right)` | — |
| 方法 | `bool operator <(GameplayTag left, GameplayTag right)` | — |
| 方法 | `bool operator <=(GameplayTag left, GameplayTag right)` | — |
| 方法 | `bool operator ==(GameplayTag left, GameplayTag right)` | — |
| 方法 | `bool operator >(GameplayTag left, GameplayTag right)` | — |
| 方法 | `bool operator >=(GameplayTag left, GameplayTag right)` | — |
| 方法 | `bool TryParse(ReadOnlySpan<char> value, out GameplayTag tag)` | — |
| 方法 | `bool TryParse(string? value, out GameplayTag tag)` | — |
| 方法 | `GameplayTag Parse(ReadOnlySpan<char> value)` | — |
| 方法 | `GameplayTag Parse(string value)` | — |
| 方法 | `int CompareTo(GameplayTag other)` | — |
| 方法 | `int GetHashCode()` | — |
| 方法 | `string ToString()` | — |

### `GameplayTagQuery` {#type-gframework-gameplay-common-gameplaytagquery}

`public sealed class GameplayTagQuery`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `GameplayTagQuery Empty { get; }` | — |
| 方法 | `bool Evaluate(GameplayTagSet tags)` | — |
| 方法 | `bool Matches(GameplayTagSet tags)` | — |
| 方法 | `GameplayTagQuery All(ReadOnlySpan<GameplayTagQuery> queries)` | — |
| 方法 | `GameplayTagQuery And(GameplayTagQuery left, GameplayTagQuery right)` | — |
| 方法 | `GameplayTagQuery And(GameplayTagQuery other)` | — |
| 方法 | `GameplayTagQuery Any(ReadOnlySpan<GameplayTagQuery> queries)` | — |
| 方法 | `GameplayTagQuery BlockAny(GameplayTag[] tags)` | — |
| 方法 | `GameplayTagQuery BlockAny(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQuery BlockAny(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQuery Create(ReadOnlySpan<GameplayTag> requireAll, ReadOnlySpan<GameplayTag> requireAny, ReadOnlySpan<GameplayTag> blockAny)` | — |
| 方法 | `GameplayTagQuery Not()` | — |
| 方法 | `GameplayTagQuery Not(GameplayTagQuery query)` | — |
| 方法 | `GameplayTagQuery Or(GameplayTagQuery left, GameplayTagQuery right)` | — |
| 方法 | `GameplayTagQuery Or(GameplayTagQuery other)` | — |
| 方法 | `GameplayTagQuery Require(GameplayTag tag)` | — |
| 方法 | `GameplayTagQuery RequireAll(GameplayTag[] tags)` | — |
| 方法 | `GameplayTagQuery RequireAll(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQuery RequireAll(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQuery RequireAny(GameplayTag[] tags)` | — |
| 方法 | `GameplayTagQuery RequireAny(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQuery RequireAny(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQueryBuilder CreateBuilder()` | — |

### `GameplayTagQueryBuilder` {#type-gframework-gameplay-common-gameplaytagquerybuilder}

`public sealed class GameplayTagQueryBuilder`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameplayTagQueryBuilder()` | — |
| 方法 | `GameplayTagQuery Build()` | — |
| 方法 | `GameplayTagQueryBuilder BlockAny(GameplayTag tag)` | — |
| 方法 | `GameplayTagQueryBuilder BlockAny(GameplayTag[] tags)` | — |
| 方法 | `GameplayTagQueryBuilder BlockAny(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQueryBuilder BlockAny(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAll(GameplayTag tag)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAll(GameplayTag[] tags)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAll(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAll(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAny(GameplayTag tag)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAny(GameplayTag[] tags)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAny(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQueryBuilder RequireAny(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `GameplayTagQueryBuilder WithSubQuery(GameplayTagQuery query)` | — |

### `GameplayTagSet` {#type-gframework-gameplay-common-gameplaytagset}

`public sealed class GameplayTagSet`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameplayTagSet()` | — |
| 构造函数 | `GameplayTagSet(GameplayTag[] tags)` | — |
| 构造函数 | `GameplayTagSet(IEnumerable<GameplayTag> tags)` | — |
| 构造函数 | `GameplayTagSet(ReadOnlySpan<GameplayTag> tags)` | — |
| 属性 | `bool IsEmpty { get; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `int TotalCount { get; }` | — |
| 属性 | `IReadOnlyCollection<GameplayTag> Tags { get; }` | — |
| 方法 | `bool HasAll(GameplayTag[] tags)` | — |
| 方法 | `bool HasAll(GameplayTagSet other)` | — |
| 方法 | `bool HasAll(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `bool HasAll(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `bool HasAny(GameplayTag[] tags)` | — |
| 方法 | `bool HasAny(GameplayTagSet other)` | — |
| 方法 | `bool HasAny(IEnumerable<GameplayTag> tags)` | — |
| 方法 | `bool HasAny(ReadOnlySpan<GameplayTag> tags)` | — |
| 方法 | `bool HasExactTag(GameplayTag tag)` | — |
| 方法 | `bool HasTag(GameplayTag tag)` | — |
| 方法 | `bool Remove(GameplayTag tag)` | — |
| 方法 | `bool RemoveAll(GameplayTag tag)` | — |
| 方法 | `GameplayTag[] ToTagArray()` | — |
| 方法 | `int Add(GameplayTag tag)` | — |
| 方法 | `int Add(GameplayTag tag, int count)` | — |
| 方法 | `int GetCount(GameplayTag tag)` | — |
| 方法 | `int GetHierarchicalCount(GameplayTag tag)` | — |
| 方法 | `int Remove(GameplayTag tag, int count)` | — |
| 方法 | `IReadOnlyDictionary<GameplayTag, int> CaptureSnapshot()` | — |
| 方法 | `void Clear()` | — |

### `RunLengthCodec` {#type-gframework-gameplay-common-runlengthcodec}

`public static class RunLengthCodec`

带输出上限防 DoS 守卫的紧凑游程编解码器（Run-Length Encoding），适用于地形栅格、状态位图等高重复离散序列的线协议与存档压缩。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryDecodeBytes(ReadOnlySpan<byte> encoded, int maxOutputLength, out byte[] decoded, out string? error)` | 尝试将 `[count(1..255), value]` 游程编码字节流解码至新数组，严格校验奇偶长度、零计数与最大输出上限。 返回：解码成功返回 `true`。 |
| 方法 | `bool TryDecodeRuns<T>(IReadOnlyList<ValueTuple<int, T>> runs, int maxOutputLength, out T[] decoded)` | 尝试将 `(Count, Value)` 游程对列表解码至新数组并校验上限。 返回：解码成功返回 `true`。 |
| 方法 | `byte[] EncodeBytes(ReadOnlySpan<byte> source)` | 将字节序列编码为 `[count(1..255), value]` 游程对序列。 返回：游程编码后的字节数组。 |
| 方法 | `IReadOnlyList<ValueTuple<int, T>> EncodeRuns<T>(ReadOnlySpan<T> source, IEqualityComparer<T>? comparer)` | 将通用值序列编码为 `(Count, Value)` 游程对列表。 返回：游程对列表。 |

### `ShuffleBag<T>` {#type-gframework-gameplay-common-shufflebag-1}

`public sealed class ShuffleBag<T>`

基于 Fisher-Yates 洗牌算法的通用无放回随机抽取袋，支持避免跨轮连续重复。

> 适用于提示语轮播、随机音轨选择、无重复掉落池等场景；内部使用可复现的确定性伪随机状态，不依赖引擎或全局时钟。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ShuffleBag(IReadOnlyCollection<T> items, ulong seed, bool avoidConsecutiveRepeat, IEqualityComparer<T>? comparer)` | 使用元素集合与可选种子初始化无放回抽取袋。 |
| 属性 | `int Count { get; }` | 获取抽取袋中的候选元素总数。 |
| 方法 | `ShuffleBagState CaptureState()` | 导出当前抽取袋的完整确定性状态快照，供存档或回放保存。 返回：独立的状态快照。 |
| 方法 | `T Next()` | 抽取下一个元素；当当前轮次耗尽时自动重新洗牌。 返回：抽取到的元素。 |
| 方法 | `void Reset(ulong? seed)` | 重置伪随机序列与抽取游标至初始种子状态。 |
| 方法 | `void RestoreState(ShuffleBagState state)` | 从先前导出的状态快照恢复抽取袋的伪随机序列、当前排列与游标。 |

### `ShuffleBagState` {#type-gframework-gameplay-common-shufflebagstate}

`public readonly struct ShuffleBagState`

保存 `ShuffleBag<T>` 的可序列化确定性状态快照，支持局内存档与回放恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ShuffleBagState(DeterministicRandomState RandomState, int Cursor, int LastIndex, int[] Order)` | 保存 `ShuffleBag<T>` 的可序列化确定性状态快照，支持局内存档与回放恢复。 |
| 属性 | `DeterministicRandomState RandomState { get; init; }` | 底层确定性伪随机数状态。 |
| 属性 | `int Cursor { get; init; }` | 当前轮次抽取游标（位于 `[0, Order.Length]`）。 |
| 属性 | `int LastIndex { get; init; }` | 上一次抽取的元素在初始集合中的索引；尚未抽取时为 `-1`。 |
| 属性 | `int[] Order { get; init; }` | 当前轮次的元素索引排列副本。 |

### `WeightedDraftSampler` {#type-gframework-gameplay-common-weighteddraftsampler}

`public static class WeightedDraftSampler`

确定性无放回加权抽样器：支持按候选正整数权重不重复抽取多项结果， 并可选提供末槽保底谓词（当所有前序槽均未命中目标条件且剩余合法候选中存在满足条件的项时， 末槽强制从满足条件的子集中按权重抽取）。

> 当候选数不超过 `128` 时完全在栈上完成临时缓冲分配，稳态严格产生 0 字节托管堆分配； 大规模候选池自动回退至 `ArrayPool<T>.Shared` 复用缓冲。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `int DrawDistinct<T, TState>(DeterministicRandom rng, ReadOnlySpan<T> candidates, Span<T> destination, Func<T, TState, int> weightSelector, TState state, Func<T, TState, bool>? guaranteePredicate)` | 从 `candidates` 中按整数权重确定性无放回抽取至多 `destination.Length` 项写入 `destination`；当有效正权重候选不足时安全截断并返回实际抽取数量。 返回：实际写入 `destination` 的唯一候选项数量（位于 `[0, destination.Length]`）。 |

## `GFramework.Gameplay.Common.Commands` {#ns-gframework-gameplay-common-commands}

### `SlashCommandDefinition` {#type-gframework-gameplay-common-commands-slashcommanddefinition}

`public sealed class SlashCommandDefinition`

描述一条注册到 `SlashCommandRegistry` 的斜杠命令元数据、执行门控谓词、分类标签与同步/异步处理器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SlashCommandDefinition(string name, string usage, string description, Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>> asyncHandler, IReadOnlyList<string>? aliases, int minArguments, int? maxArguments)` | 初始化异步斜杠命令定义（通过 `SlashCommandRegistry.ExecuteAsync(string, CancellationToken)` 执行）。 |
| 构造函数 | `SlashCommandDefinition(string name, string usage, string description, Func<IReadOnlyList<string>, SlashCommandResult> handler, IReadOnlyList<string>? aliases, int minArguments, int? maxArguments)` | 初始化同步斜杠命令定义。 |
| 属性 | `bool IsAsync { get; }` | 获取当前命令是否为异步命令。 |
| 属性 | `bool IsHidden { get; init; }` | 获取或初始化该命令是否对默认命令补全与帮助列表隐藏（仍可通过 `SlashCommandRegistry.Execute(string)` 直接调用）。 |
| 属性 | `Func<bool>? CanExecute { get; init; }` | 获取或初始化可选的执行前置门控谓词；在 `SlashCommandRegistry.Execute(string)` 与 `SlashCommandRegistry.ExecuteAsync(string, CancellationToken)` 调用处理器前执行，返回 `false` 时拒绝执行该命令。 |
| 属性 | `Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>>? AsyncHandler { get; }` | 获取可选的异步命令执行回调；同步命令为 `null`。 |
| 属性 | `Func<IReadOnlyList<string>, SlashCommandResult> Handler { get; }` | 获取同步命令执行回调；异步命令同步调用时将返回明确提示改用 `SlashCommandRegistry.ExecuteAsync(string, CancellationToken)` 的失败结果。 |
| 属性 | `Func<IReadOnlyList<string>, string, IReadOnlyList<string>>? ArgumentCompleter { get; init; }` | 获取或初始化可选的参数自动补全委托： 入参为当前命令已输入的前置参数列表与正在输入的当前参数前缀，返回匹配的候选参数文本列表。 |
| 属性 | `int MinArguments { get; }` | 获取最少参数个数。 |
| 属性 | `int? MaxArguments { get; }` | 获取最多参数个数；为空表示不限。 |
| 属性 | `IReadOnlyList<string> Aliases { get; }` | 获取别名列表。 |
| 属性 | `IReadOnlySet<string> Tags { get; init; }` | 获取或初始化命令关联的只读标签集合（大小写不敏感，例如 `"diagnostics"`、`"cheat"`、`"session"`）， 便于宿主按标签筛选可见性、权限或分类帮助页而不向框架注入具体业务规则。 |
| 属性 | `string Description { get; }` | 获取功能描述文本。 |
| 属性 | `string Name { get; }` | 获取规范化后的主命令名（不含前导斜杠）。 |
| 属性 | `string Usage { get; }` | 获取用法说明文本。 |
| 属性 | `string? GuardFailureMessage { get; init; }` | 获取或初始化当 `SlashCommandDefinition.CanExecute` 返回 `false` 时向调用方展示的拒绝说明； 为空时自动生成默认不可用提示。 |
| 方法 | `bool HasTag(string? tag)` | 判断当前命令是否包含指定标签（大小写不敏感）。 返回：包含该标签返回 `true`。 |

### `SlashCommandRegistry` {#type-gframework-gameplay-common-commands-slashcommandregistry}

`public sealed class SlashCommandRegistry`

引擎无关的纯 C# 斜杠命令注册表：提供引号感知分词、参数数量校验、命令派发、帮助列出与前缀自动补全， 可复用于调试控制台、聊天指令与无头脚本运行器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SlashCommandRegistry()` | — |
| 属性 | `Func<SlashCommandDefinition, bool>? DefaultVisibilityFilter { get; set; }` | 获取或设置默认命令可见性过滤器；在 `SlashCommandRegistry.GetVisibleDefinitions()` 与 `SlashCommandRegistry.Complete(string)` 中生效。 返回 `false` 的命令将从帮助展示与自动补全中隐藏。 |
| 属性 | `IReadOnlyList<SlashCommandDefinition> Definitions { get; }` | 获取按注册顺序排列的全部主命令定义。 |
| 方法 | `bool TryTokenize(string? input, out IReadOnlyList<string> tokens, out string? error)` | 对命令行输入执行引号与转义感知分词（支持双引号与单引号包裹含空格参数）。 返回：分词成功返回 `true`。 |
| 方法 | `IReadOnlyList<SlashCommandDefinition> GetDefinitionsByTag(string tag, bool visibleOnly)` | 按标签筛选已注册的主命令定义（大小写不敏感）。 返回：匹配该标签的命令定义列表。 |
| 方法 | `IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions()` | 获取按注册顺序排列的非隐藏主命令定义（适用于帮助页展示）。 返回：所有可见命令定义列表。 |
| 方法 | `IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions(Func<SlashCommandDefinition, bool>? visibilityFilter)` | 获取按注册顺序排列且通过可见性过滤器的主命令定义。 返回：符合可见性条件的主命令定义列表。 |
| 方法 | `IReadOnlyList<string> Complete(string? prefix)` | 按给定输入前缀返回匹配的补全建议列表： 若输入处于命令名位置，返回非隐藏主命令列表（带前导 `/`）； 若命令名后已包含空格且目标命令注册了 `SlashCommandDefinition.ArgumentCompleter`，返回补全后的完整命令行建议。 返回：匹配的补全建议列表（按 OrdinalIgnoreCase 升序）。 |
| 方法 | `IReadOnlyList<string> Complete(string? prefix, Func<SlashCommandDefinition, bool>? visibilityFilter)` | 按给定输入前缀与可选可见性过滤器返回匹配的补全建议列表。 返回：匹配的补全建议列表（按 OrdinalIgnoreCase 升序）。 |
| 方法 | `IReadOnlyList<string> CompleteArguments(string? input)` | 当输入已包含命令名与空格时，返回当前参数位的原始候选参数列表（不含命令前缀）。 返回：按 OrdinalIgnoreCase 升序排列的候选参数列表；不可补全时返回空列表。 |
| 方法 | `SlashCommandRegistry Register(SlashCommandDefinition definition)` | 注册一条斜杠命令及其别名。 返回：当前注册表实例（便于链式注册）。 |
| 方法 | `SlashCommandRegistry RegisterAsync(string name, string usage, string description, Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>> asyncHandler, IReadOnlyList<string>? aliases, int minArguments, int? maxArguments, Func<bool>? canExecute, string? guardFailureMessage, IEnumerable<string>? tags, bool isHidden, Func<IReadOnlyList<string>, string, IReadOnlyList<string>>? argumentCompleter)` | 注册一条异步斜杠命令及其可选别名、门控谓词与标签元数据。 返回：当前注册表实例（便于链式注册）。 |
| 方法 | `SlashCommandResult Execute(string? input)` | 执行一行原始命令行输入（允许带或不带前导 `/`），完成引号分词、门控检查、参数个数校验并调用已注册同步处理器。 若目标命令为异步命令，则返回明确提示改用 `SlashCommandRegistry.ExecuteAsync(string, CancellationToken)` 的失败结果。 返回：命令执行结果。 |
| 方法 | `Task<SlashCommandResult> ExecuteAsync(string? input, CancellationToken cancellationToken)` | 异步执行一行原始命令行输入（允许带或不带前导 `/`），同时支持异步命令与同步命令， 并在调用处理器前统一完成引号分词、`SlashCommandDefinition.CanExecute` 门控检查与参数个数校验。 返回：命令执行结果。 |

### `SlashCommandResult` {#type-gframework-gameplay-common-commands-slashcommandresult}

`public readonly struct SlashCommandResult`

表示斜杠命令的一次执行结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SlashCommandResult(bool Succeeded, string Message)` | 表示斜杠命令的一次执行结果。 |
| 属性 | `bool Succeeded { get; init; }` | 命令是否执行成功。 |
| 属性 | `string Message { get; init; }` | 面向操作者的反馈或错误描述。 |
| 方法 | `SlashCommandResult Fail(string message)` | 创建失败结果。 返回：失败的命令结果。 |
| 方法 | `SlashCommandResult Ok(string message)` | 创建成功结果。 返回：成功的命令结果。 |

## `GFramework.Gameplay.Common.Display` {#ns-gframework-gameplay-common-display}

### `DisplayErgonomicsRecommendation` {#type-gframework-gameplay-common-display-displayergonomicsrecommendation}

`public sealed class DisplayErgonomicsRecommendation`

封装首次启动显示器人机工学评估的推荐结果，供设置初始化或界面缩放协调器消费。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DisplayErgonomicsRecommendation(DisplayTextSizePreset TextSizePreset, int TextScaleIndex, float RecommendedUiScale, float DiagonalInches, bool IsHandheldFormFactor, string ReasonCode)` | 封装首次启动显示器人机工学评估的推荐结果，供设置初始化或界面缩放协调器消费。 |
| 属性 | `bool IsHandheldFormFactor { get; init; }` | 是否识别为掌机形态（例如 Steam Deck 或 7 英寸级别高分小屏）。 |
| 属性 | `DisplayTextSizePreset TextSizePreset { get; init; }` | 推荐的文字字号档位枚举。 |
| 属性 | `float DiagonalInches { get; init; }` | 估算的屏幕物理对角线尺寸（英寸）；DPI 无效时为 `0`。 |
| 属性 | `float RecommendedUiScale { get; init; }` | 推荐的全局界面缩放倍率（已夹取至 `[0.75, 1.5]`）。 |
| 属性 | `int TextScaleIndex { get; init; }` | 与无障碍设置对齐的文字缩放档位索引（`0`=Standard，`1`=Large，`2`=ExtraLarge）。 |
| 属性 | `string ReasonCode { get; init; }` | 便于诊断日志与遥测记录的稳定推荐原因码。 |

### `DisplayErgonomicsRules` {#type-gframework-gameplay-common-display-displayergonomicsrules}

`public static class DisplayErgonomicsRules`

纯 C# 显示器人机工学推荐规则： 根据分辨率、屏幕 DPI、物理对角线英寸数与 Steam Deck / 掌机特征，计算首次启动时的默认字号档位与 UI 缩放倍率建议。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsLikelySteamDeckDisplay(int screenWidthPx, int screenHeightPx, int dpi, string? steamDeckEnvValue)` | 根据分辨率、DPI 与可选环境变量（如 `SteamDeck=1`）启发式判定当前显示输出是否属于 Steam Deck 或同规格掌机屏幕。 返回：命中 Steam Deck 环境变量或 1280×800 高密 7 英寸屏幕特征时返回 `true`。 |
| 方法 | `DisplayErgonomicsRecommendation RecommendFirstBoot(int screenWidthPx, int screenHeightPx, int dpi, bool isSteamDeck, bool isHandheld)` | 基于屏幕分辨率、DPI 与设备形态计算首次启动的字号档位与 UI 缩放倍率推荐。 返回：包含字号档位、档位索引、UI 缩放倍率与诊断原因码的推荐结果。 |
| 方法 | `float ComputeDiagonalInches(int screenWidthPx, int screenHeightPx, int dpi)` | 根据像素宽高与每英寸像素数（DPI）估算显示器物理对角线尺寸（英寸）。 返回：估算对角线英寸数；任一参数非正时返回 `0f`。 |
| 字段 | `const float MaxUiScale` | 推荐 UI 缩放倍率的允许上限。 |
| 字段 | `const float MinUiScale` | 推荐 UI 缩放倍率的允许下限。 |
| 字段 | `const int SteamDeckNativeHeight` | Steam Deck 原生屏幕像素高度。 |
| 字段 | `const int SteamDeckNativeWidth` | Steam Deck 原生屏幕像素宽度。 |

### `DisplayTextSizePreset` {#type-gframework-gameplay-common-display-displaytextsizepreset}

`public enum DisplayTextSizePreset`

表示基于显示器人机工学规则推荐的文字缩放档位。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ExtraLarge` | 超大字号模式，适合超紧凑掌机或远距客厅显示场景（档位索引 `2`）。 |
| 字段 | `Large` | 大字号模式，适合小尺寸高分屏或近距掌机设备（档位索引 `1`）。 |
| 字段 | `Standard` | 标准桌面可读字号（档位索引 `0`）。 |

### `ZoomLodEvaluator` {#type-gframework-gameplay-common-display-zoomlodevaluator}

`public static class ZoomLodEvaluator`

跨分辨率归一化的四档滞回二维缩放 LOD 求值器（纯托管、零分配）： 按当前等效视口高度将相机缩放折算至基准分辨率（默认 1080p），结合用户画质/性能偏好与外部帧率压力 （例如 `FrameBudgetGovernor.CurrentTier` &gt; 0）输出防抖动档位，同时支持大幅跳变缩放一步到位。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float ComputeEffectiveZoom(float actualCameraZoom, float effectiveViewportHeightPx, float referenceViewportHeightPx)` | 将实际相机缩放倍率按等效视口高度归一化至基准分辨率高度（纯托管数学辅助）。 返回：归一化后的等效缩放倍率；输入无效时安全回退为 `1f`。 |
| 方法 | `ZoomLodSnapshot Evaluate(ZoomLodTier previousTier, float actualCameraZoom, float unitWorldPx, float effectiveViewportHeightPx, ZoomLodMode mode, bool underFramePressure, ZoomLodOptions? options)` | 基于上一帧档位、当前相机缩放、世界参考单元像素尺寸、等效视口高度、模式偏好及帧率压力求值最新缩放 LOD 快照。 返回：本帧零分配缩放 LOD 求值快照。 |

### `ZoomLodMode` {#type-gframework-gameplay-common-display-zoomlodmode}

`public enum ZoomLodMode`

二维缩放细节分级（Zoom-LOD）用户策略偏好：在自动均衡、高细节优先与性能优先之间调节分级阈值偏移。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Auto` | 自动均衡模式：使用标准等效缩放阈值，并可响应持续帧率压力提前收紧细节档位。 |
| 字段 | `HighDetail` | 高细节优先：下移降级阈值，使更远镜头仍保留精细纹理、阴影与微装饰。 |
| 字段 | `Performance` | 性能优先：上移降级阈值，更早切入轻量合批与宏观战略视角以稳住帧率。 |

### `ZoomLodOptions` {#type-gframework-gameplay-common-display-zoomlodoptions}

`public sealed class ZoomLodOptions`

配置 `ZoomLodEvaluator` 的基准分辨率高度、四档缩放阈值、滞回死区宽度以及模式/帧率压力偏移。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ZoomLodOptions()` | — |
| 属性 | `float CloseToMediumThreshold { get; init; }` | 获取或设置 `ZoomLodTier.Close` 与 `ZoomLodTier.Medium` 的分界等效缩放（默认 `0.72f`）。 |
| 属性 | `float FarToStrategicThreshold { get; init; }` | 获取或设置 `ZoomLodTier.Far` 与 `ZoomLodTier.Strategic` 的分界等效缩放（默认 `0.33f`）。 |
| 属性 | `float FramePressureThresholdBias { get; init; }` | 获取或设置外部帧率压力（如 `FrameBudgetGovernor.CurrentTier` 大于 0）生效时的附加阈值偏移（默认 `0.10f`）。 |
| 属性 | `float HighDetailThresholdBias { get; init; }` | 获取或设置 `ZoomLodMode.HighDetail` 模式的阈值偏移（负值表示更晚降级，默认 `-0.15f`）。 |
| 属性 | `float HysteresisMargin { get; init; }` | 获取或设置升降级滞回死区半宽（等效缩放单位，默认 `0.04f`），避免镜头临界抖动导致闪档。 |
| 属性 | `float MaxStrategicHeightRatio { get; init; }` | 获取或设置 `ZoomLodTier.Far` 与 `ZoomLodTier.Strategic` 边界求值时允许应用的最大视口高度归一化倍率 （默认 `0f` 表示不封顶并沿用完整分辨率归一化；设为正值如 `1.0f` 时，可防止高分屏在相机最小缩放处因高度倍率放大而无法进入战略概览档位）。 |
| 属性 | `float MediumToFarThreshold { get; init; }` | 获取或设置 `ZoomLodTier.Medium` 与 `ZoomLodTier.Far` 的分界等效缩放（默认 `0.48f`）。 |
| 属性 | `float PerformanceThresholdBias { get; init; }` | 获取或设置 `ZoomLodMode.Performance` 模式的阈值偏移（正值表示更早降级，默认 `0.12f`）。 |
| 属性 | `float ReferenceViewportHeightPx { get; init; }` | 获取或设置用于跨分辨率归一化等效缩放的基准视口高度（像素，默认 `1080f`）。 |
| 属性 | `ZoomLodOptions Default { get; }` | 获取默认共享只读配置实例（1080p 基准、0.72 / 0.48 / 0.33 分档、0.04 滞回死区）。 |

### `ZoomLodSnapshot` {#type-gframework-gameplay-common-display-zoomlodsnapshot}

`public readonly struct ZoomLodSnapshot`

单帧只读二维缩放细节分级（Zoom-LOD）求值快照：零分配承载当前档位、等效缩放倍率、单世界单元屏幕像素与帧率压力状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ZoomLodSnapshot(ZoomLodTier Tier, ZoomLodMode Mode, float ActualZoom, float EffectiveZoom, float UnitScreenPx, bool UnderFramePressure)` | 单帧只读二维缩放细节分级（Zoom-LOD）求值快照：零分配承载当前档位、等效缩放倍率、单世界单元屏幕像素与帧率压力状态。 |
| 属性 | `bool UnderFramePressure { get; init; }` | 本次求值是否叠加了持续帧率压力偏移。 |
| 属性 | `float ActualZoom { get; init; }` | 原始相机缩放倍率。 |
| 属性 | `float EffectiveZoom { get; init; }` | 按基准视口高度归一化后的等效缩放倍率。 |
| 属性 | `float UnitScreenPx { get; init; }` | 单个参考世界单元在当前物理/等效视口下占据的屏幕像素宽度。 |
| 属性 | `int TierIndex { get; }` | 获取便于传递至着色器 Uniform（如 `u_lod_tier`）的整数档位索引（`0..3`）。 |
| 属性 | `ZoomLodMode Mode { get; init; }` | 当前生效的用户分级策略偏好。 |
| 属性 | `ZoomLodSnapshot FullDetail { get; }` | 获取默认近景全细节快照（1.0x 缩放、32px 参考单元）。 |
| 属性 | `ZoomLodTier Tier { get; init; }` | 当前生效的缩放细节档位。 |

### `ZoomLodTier` {#type-gframework-gameplay-common-display-zoomlodtier}

`public enum ZoomLodTier`

分辨率归一化的四档二维缩放细节层级（从近景全细节到极远景战略清晰模式）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Close` | 近景全细节档：保留完整材质细节、微装饰、完整光照与逐帧动效。 |
| 字段 | `Far` | 远景战区档：关闭高开销阴影、天气与细碎摆件，降低着色器采样与更新频率。 |
| 字段 | `Medium` | 中景运行档：裁剪次级微装饰并对低频地表/环境层适度降频。 |
| 字段 | `Strategic` | 极远景战略档：切入低开销宏观底图与等屏尺寸战略图标，旁路高开销离屏光照与体积特效。 |

## `GFramework.Gameplay.Common.Feedback` {#ns-gframework-gameplay-common-feedback}

### `FeedbackDensityGovernor` {#type-gframework-gameplay-common-feedback-feedbackdensitygovernor}

`public sealed class FeedbackDensityGovernor`

引擎无关的自适应视听反馈密度控制器：根据活跃实体数与滑动窗口事件速率输出归一化拥挤度 `FeedbackDensityGovernor.Density`（`0..1`）， 采用快升慢降的非对称平滑避免高频抖动，用于联动调节粒子比例、震屏衰减、音频冷却拉长与动态增益压低。

> 适用于高并发场景下的视听可读性保护；内部仅维护纯托管队列与标量状态，不依赖任何引擎节点或全局时钟。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FeedbackDensityGovernor(FeedbackDensityOptions? options)` | 使用指定配置初始化自适应反馈密度控制器。 |
| 属性 | `float Density { get; }` | 获取当前平滑后的归一化拥挤度，范围 `[0, 1]`。 |
| 属性 | `int RecentEventCount { get; }` | 获取当前滑动窗口内累计的有效反馈事件数（超出 `int.MaxValue` 时饱和至上限）。 |
| 方法 | `float ComputeGainAttenuationDb(float maxAttenuationDb)` | 根据当前拥挤度计算高密压低的分贝增益偏移（非正值，dB）。 返回：附加在播放增益上的非正分贝偏移。 |
| 方法 | `float ScaleBetween(float sparseValue, float denseValue)` | 按当前 `FeedbackDensityGovernor.Density` 在稀疏值与高密值之间做线性插值。 返回：插值结果。 |
| 方法 | `float Step(double deltaSeconds, int activeEntityCount)` | 以客户端帧时间推进滑动窗口并按非对称平滑更新 `FeedbackDensityGovernor.Density`。 返回：更新后的归一化拥挤度（`0..1`）。 |
| 方法 | `ulong ComputeAudioIntervalMsec(ulong baseIntervalMsec, ulong maxAddedMsec)` | 根据当前拥挤度计算拉长后的音频最小触发间隔（毫秒）。 返回：调整后的最小触发间隔（毫秒）。 |
| 方法 | `void RecordEvents(int count)` | 记录当前帧观察到的可见反馈事件数量；单帧累计超过高密上限时自动截断。 |
| 方法 | `void Reset()` | 清空滑动窗口并重置密度状态至 `0`。 |

### `FeedbackDensityOptions` {#type-gframework-gameplay-common-feedback-feedbackdensityoptions}

`public sealed class FeedbackDensityOptions`

配置 `FeedbackDensityGovernor` 的实体数量阈值、事件速率阈值、统计滑动窗口与非对称平滑时长。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FeedbackDensityOptions()` | — |
| 属性 | `double WindowSeconds { get; init; }` | 获取或设置滑动统计事件速率的窗口时长（秒），默认 `1.0`。 |
| 属性 | `float FallSeconds { get; init; }` | 获取或设置密度回落至稀疏所需的平滑时长（秒），默认 `1.50f`（缓慢恢复避免闪烁抖动）。 |
| 属性 | `float RiseSeconds { get; init; }` | 获取或设置密度上升至满载所需的平滑时长（秒），默认 `0.30f`（快速响应突发高载）。 |
| 属性 | `int DenseEntityThreshold { get; init; }` | 获取或设置高密实体数量上限；达到或超过该值时实体负载贡献为 `1`。默认 `24`。 |
| 属性 | `int DenseEventsPerWindow { get; init; }` | 获取或设置高密事件速率上限（窗口内事件数）；达到或超过该值时事件负载贡献为 `1`。默认 `60`。 |
| 属性 | `int SparseEntityThreshold { get; init; }` | 获取或设置稀疏实体数量下限；不高于该值时实体负载贡献为 `0`。默认 `6`。 |
| 属性 | `int SparseEventsPerWindow { get; init; }` | 获取或设置稀疏事件速率下限（窗口内事件数）；不高于该值时事件负载贡献为 `0`。默认 `12`。 |
| 方法 | `void Validate(string paramName)` | 校验配置参数的合法性；当任一阈值或时长非法时抛出异常。 |

## `GFramework.Gameplay.Common.Input` {#ns-gframework-gameplay-common-input}

### `ControllerGlyphFamily` {#type-gframework-gameplay-common-input-controllerglyphfamily}

`public enum ControllerGlyphFamily`

标识手柄按键提示（Glyph）的物理布局家族，用于在不同平台手柄间呈现一致的键位文案与图标。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Nintendo` | Nintendo Switch / Pro / Joy-Con 的 B / A / Y / X / L / R / ZL / ZR 布局。 |
| 字段 | `PlayStation` | PlayStation DualShock / DualSense 的 Cross / Circle / Square / Triangle / L1 / R1 / L2 / R2 布局。 |
| 字段 | `Xbox` | Xbox、XInput 与 Steam Deck 共用的 ABXY / LB / RB / LT / RT 布局。 |

### `GamepadStickMath` {#type-gframework-gameplay-common-input-gamepadstickmath}

`public static class GamepadStickMath`

纯 C#、零分配的手柄摇杆与扳机数学工具集： 提供控制器键位布局家族识别、径向死区与幂曲线整形、45° 八方向扇区量化以及扳机双阈值迟滞边沿评估。

> 本类型位于零引擎、零 DI 的 `GFramework.Gameplay.Common` 程序集中，可直接用于无头模拟、单元测试或任何引擎适配器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ControllerGlyphFamily DetectControllerFamily(string? joyName)` | 根据手柄设备名称推断所属的按键提示布局家族（Xbox/Steam Deck、PlayStation 或 Nintendo）。 返回：对应的 `ControllerGlyphFamily`；未命中时默认返回 `ControllerGlyphFamily.Xbox`。 |
| 方法 | `ControllerGlyphFamily DetectControllerFamily(string? joyName, string? joyGuid)` | 根据手柄设备名称与可选 SDL GUID 推断所属的按键提示布局家族（Xbox/Steam Deck、PlayStation 或 Nintendo）。 返回：对应的 `ControllerGlyphFamily`；未命中时默认返回 `ControllerGlyphFamily.Xbox`。 |
| 方法 | `TriggerHysteresisResult EvaluateTriggerHysteresis(float axisValue, bool wasPressed, float pressThreshold, float releaseThreshold)` | 基于双阈值施密特触发器评估模拟扳机轴的按压状态与上升/下降边沿，避免手指悬停在半程位置时产生高频误触。 返回：包含当前状态与边沿标志的 `TriggerHysteresisResult`。 |
| 方法 | `ValueTuple<float, float> ShapeAnalogVector(float x, float y, float deadzone, float responseExponent)` | 对二维模拟摇杆输入应用径向死区裁剪、单位圆归一化与幂曲线响应整形，消除轴向十字吸附并保持斜向最大模长不超过 `1`。 返回：整形后的二维摇杆向量；非有限输入或落在死区内时返回 `(0, 0)`。 |
| 方法 | `ValueTuple<int, int> QuantizeOctant(float x, float y, float deadzone)` | 将二维模拟摇杆向量按以 8 个主/对角方向为中心的 45° 等分扇区量化为整数方向网格向量（各分量取值 `-1`、`0` 或 `+1`）。 返回：量化后的八方向整数向量；非有限输入或模长低于死区时返回 `(0, 0)`。 |
| 字段 | `const float DefaultDeadzone` | 默认径向死区半径（范围 `[0, 1)`）。 |
| 字段 | `const float DefaultOctantDeadzone` | 八方向扇区量化默认的最小有效输入幅度阈值。 |
| 字段 | `const float DefaultResponseExponent` | 默认摇杆响应幂指数（`> 1` 时微操区更平缓、极值区保持满幅度）。 |
| 字段 | `const float DefaultTriggerPressThreshold` | 模拟扳机进入逻辑按压态的默认上升阈值。 |
| 字段 | `const float DefaultTriggerReleaseThreshold` | 模拟扳机退出逻辑按压态的默认下降阈值（低于上升阈值以消除半按抖动）。 |

### `TriggerHysteresisResult` {#type-gframework-gameplay-common-input-triggerhysteresisresult}

`public readonly struct TriggerHysteresisResult`

表示一次模拟扳机轴迟滞边沿评估的结果，包含当前按压状态及刚按下/刚松开边沿标志。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TriggerHysteresisResult(bool IsPressed, bool JustPressed, bool JustReleased)` | 表示一次模拟扳机轴迟滞边沿评估的结果，包含当前按压状态及刚按下/刚松开边沿标志。 |
| 属性 | `bool IsPressed { get; init; }` | 评估后扳机是否处于逻辑按压态。 |
| 属性 | `bool JustPressed { get; init; }` | 本帧是否首次跨越按下阈值进入按压态。 |
| 属性 | `bool JustReleased { get; init; }` | 本帧是否首次跌破释放阈值退出按压态。 |

## `GFramework.Gameplay.Common.Localization` {#ns-gframework-gameplay-common-localization}

### `LocaleDetectionRules` {#type-gframework-gameplay-common-localization-localedetectionrules}

`public static class LocaleDetectionRules`

纯 C# 区域语言检测与规范化规则： 支持 Steam 客户端语言名、OS 区域标识与常见显示别名规范化，以及基于最长前缀与书写体系亲和度的最佳语言匹配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string DetectBestLocale(IEnumerable<string?> candidates, IReadOnlyList<string> supportedLocales, string fallbackLocale)` | 按给定优先级依次评估多个候选语言，使用最长前缀与中文简繁书写体系亲和度从受支持列表中选出最佳匹配。 返回：受支持列表中最匹配的语言条目；无匹配时返回 `fallbackLocale`。 |
| 方法 | `string DetectBestLocale(string? steamLanguage, string? osLocale, IReadOnlyList<string> supportedLocales, string fallbackLocale)` | 按“Steam 客户端语言优先、其次操作系统语言、最后回退语言”的顺序，使用最长前缀匹配从受支持语言列表中选择最佳语言。 返回：受支持列表中最匹配的语言条目；无匹配时返回 `fallbackLocale`。 |
| 方法 | `string NormalizeLocaleTag(string? rawLocale)` | 将任意原始语言字符串（Steam 语言名、Godot locale、OS 区域字符串或本地化名称）规范化为连字符分隔的 BCP-47 风格标签。 返回：规范化后的语言标签；输入为空白时返回空字符串。 |

### `LocaleFontProfile` {#type-gframework-gameplay-common-localization-localefontprofile}

`public sealed class LocaleFontProfile`

描述特定区域语言对应的字体优先级与排版参数配置，使纯 C# 规则层无需依赖引擎字体资源即可统一字体回退与行距策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocaleFontProfile(LocaleScriptFamily ScriptFamily, string PrimaryFontTag, IReadOnlyList<string> FallbackFontTags, float LineHeightMultiplier, float BaseSizeScale, bool AllowWordBreakAnywhere)` | 描述特定区域语言对应的字体优先级与排版参数配置，使纯 C# 规则层无需依赖引擎字体资源即可统一字体回退与行距策略。 |
| 属性 | `bool AllowWordBreakAnywhere { get; init; }` | 是否允许在无空格字符边界处换行（中日文为 `true`，拉丁/西里尔/韩文按词折行）。 |
| 属性 | `float BaseSizeScale { get; init; }` | 基础字号微调系数。 |
| 属性 | `float LineHeightMultiplier { get; init; }` | 建议行高倍率（CJK 通常略高于拉丁字母以提升可读性）。 |
| 属性 | `IReadOnlyList<string> FallbackFontTags { get; init; }` | 按优先级排列的逻辑回退字体标签列表。 |
| 属性 | `LocaleScriptFamily ScriptFamily { get; init; }` | 语言对应的书写体系分类。 |
| 属性 | `string PrimaryFontTag { get; init; }` | 主字体槽位逻辑标签（例如 `"cjk-sc"`、`"latin"`）。 |
| 方法 | `LocaleFontProfile ResolveForLocale(string? locale)` | 根据语言标识（BCP-47、Godot locale、Steam 语言码或显示别名）解析对应的字体与排版配置文件。 返回：匹配的 `LocaleFontProfile`；空值或未知语言回退至拉丁默认配置。 |

### `LocaleScriptFamily` {#type-gframework-gameplay-common-localization-localescriptfamily}

`public enum LocaleScriptFamily`

标识语言对应的主要书写文字体系，用于驱动字体回退链、行距与断行排版策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cyrillic` | 西里尔字母体系（`ru` / `uk` / `bg` 等）。 |
| 字段 | `Japanese` | 日文体系（`ja` / `ja-JP`）。 |
| 字段 | `Korean` | 韩文谚文体系（`ko` / `ko-KR`）。 |
| 字段 | `Latin` | 拉丁字母体系（英语、法语、德语、西班牙语、葡萄牙语、意大利语、波兰语、土耳其语等）。 |
| 字段 | `SimplifiedChinese` | 简体中文汉字体系（`zh-Hans` / `zh-CN` / `zh-SG`）。 |
| 字段 | `TraditionalChinese` | 繁体中文汉字体系（`zh-Hant` / `zh-TW` / `zh-HK` / `zh-MO`）。 |

### `LocalizedDataText` {#type-gframework-gameplay-common-localization-localizeddatatext}

`public sealed class LocalizedDataText`

纯 C# 内联多语言数据文本容器，适用于配置表或内容包中直接携带多语言译文字典的条目， 按最长前缀匹配、默认语言回退、默认文本与首个有效译文的确定性链条解析文本。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizedDataText(IReadOnlyDictionary<string, string>? translations, string? defaultText)` | 使用多语言映射与可选默认回退文本初始化内联多语言数据文本。 |
| 属性 | `bool IsEmpty { get; }` | 获取当前是否未包含任何非空译文与默认文本。 |
| 属性 | `IReadOnlyDictionary<string, string> Translations { get; }` | 获取所有已录入的语言键到译文的只读字典。 |
| 属性 | `string DefaultText { get; }` | 获取显式配置的保底默认文本。 |
| 方法 | `bool TryResolve(string? locale, string? fallbackLocale, out string text)` | 尝试解析指定语言或回退链路对应的有效文本。 返回：成功解析到非空文本返回 `true`；否则返回 `false`。 |
| 方法 | `LocalizedDataText FromDictionary(IReadOnlyDictionary<string, string> translations, string? defaultText)` | 从多语言字典与可选保底文本创建 `LocalizedDataText`。 返回：新的 `LocalizedDataText` 实例。 |
| 方法 | `LocalizedDataText FromText(string? text)` | 从单一固定文本创建不依赖语言键的 `LocalizedDataText`。 返回：新的 `LocalizedDataText` 实例。 |
| 方法 | `string Resolve(string? locale, string? fallbackLocale)` | 解析指定语言对应的最佳文本；若未命中则依次回退至 `fallbackLocale`、 `LocalizedDataText.DefaultText` 与按字典序确定的首个非空译文。 返回：解析得到的本地化文本；无任何可用文本时返回空字符串。 |

## `GFramework.Gameplay.Common.Persistence` {#ns-gframework-gameplay-common-persistence}

### `DirtyFlushDebounceOptions` {#type-gframework-gameplay-common-persistence-dirtyflushdebounceoptions}

`public sealed class DirtyFlushDebounceOptions`

配置 `DirtyFlushDebouncePolicy` 的脏态防抖静默期、最小刷盘间隔与最大脏态滞留时长。

> 该值对象位于零引擎、零 DI 依赖的 `GFramework.Gameplay.Common` 程序集中， 可直接在纯领域层（`GF_Arch_001` 合规）内与 `DirtyFlushDebouncePolicy` 配合使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DirtyFlushDebounceOptions(double IdleSeconds, double MinIntervalSeconds, double MaxDirtyAgeSeconds)` | 配置 `DirtyFlushDebouncePolicy` 的脏态防抖静默期、最小刷盘间隔与最大脏态滞留时长。 |
| 属性 | `double IdleSeconds { get; init; }` | 自最近一次脏标记后需静默等待的秒数（默认 `2.0` 秒），用于在高频连续变更期间合并写入。 |
| 属性 | `double MaxDirtyAgeSeconds { get; init; }` | 数据处于脏状态的最长等待秒数（默认 `30.0` 秒；设为 `0` 表示不启用饥饿逃生超时）， 防止持续高频变更导致脏状态无限期无法刷盘。 |
| 属性 | `double MinIntervalSeconds { get; init; }` | 相邻两次常规刷盘预约之间的最小间隔秒数（默认 `5.0` 秒），用于限制持久化写入频率。 |
| 方法 | `void Validate(string paramName)` | 校验所有时间窗参数均为有限非负数；当任一参数非法时抛出异常。 |

### `DirtyFlushDebouncePolicy` {#type-gframework-gameplay-common-persistence-dirtyflushdebouncepolicy}

`public sealed class DirtyFlushDebouncePolicy`

纯托管、零依赖、确定性且零分配的脏态防抖刷盘策略状态机： 统一管理脏修订号追踪、防抖静默窗、最小刷盘间隔节流、最大脏龄饥饿逃生、高优先级直通以及在途刷盘成败回收。

> 本类型位于零引擎、零 DI 的 `GFramework.Gameplay.Common` 程序集中，严格遵守纯领域层隔离边界 （`GF_Arch_001`），可直接嵌入无头模拟、单元测试或独立纯 C# 核心库，而不引入任何文件 I/O、异步调度器或宿主容器依赖。
> 在完整游戏运行时中，本策略与 `GFramework.Game.Data.GuardedSaveWorkflow<TProfile, TCheckpoint>` 形成职责互补：前者在纯领域层负责确定性的“何时值得刷盘、当前应刷哪一修订号、失败后如何安全重试”窗口决策， 后者在应用/数据层负责双槽守卫落盘、指纹校验、代际隔离与并发队列编排。
> 本类型非线程安全；如在多线程环境中访问，请由调用方在外层同步。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DirtyFlushDebouncePolicy(DirtyFlushDebounceOptions? options)` | 使用可选防抖配置初始化脏态防抖策略状态机。 |
| 属性 | `bool HasFlushedRevision { get; }` | 获取是否已有至少一次成功落盘的修订号记录。 |
| 属性 | `bool HasInFlightRevision { get; }` | 获取当前是否存在已预约但尚未收到成败通知的在途刷盘修订号。 |
| 属性 | `bool IsDirty { get; }` | 获取当前是否存在尚未预约刷盘的脏状态。 |
| 属性 | `bool PendingHighPriorityFlush { get; }` | 获取当前脏状态是否带有绕过静默期与最小间隔的高优先级刷盘标记。 |
| 属性 | `DirtyFlushDebounceOptions? Options { get; set; }` | 获取或设置当前生效的防抖与节流配置；为 `null` 时表示无延迟立即刷盘模式。 |
| 属性 | `double DirtyAgeSeconds { get; }` | 获取当前脏周期自首次变脏以来累计滞留的秒数。 |
| 属性 | `double IdleElapsedSeconds { get; }` | 获取自最近一次脏标记以来已经过的静默秒数。 |
| 属性 | `double SinceLastFlushSeconds { get; }` | 获取自最近一次预约刷盘以来经过的秒数；在首次预约刷盘前（或 `DirtyFlushDebouncePolicy.Reset()` 后）为 `double.PositiveInfinity`，使首次常规刷盘不受最小间隔阻塞。 |
| 属性 | `long DirtyRevision { get; }` | 获取当前待刷盘脏状态对应的修订号。 |
| 属性 | `long InFlightRevision { get; }` | 获取当前在途刷盘对应的修订号；无在途刷盘时为 `0`。 |
| 属性 | `long LastFlushedRevision { get; }` | 获取最近一次已确认成功落盘的修订号；尚未成功落盘时为 `0`。 |
| 方法 | `bool ShouldFlush(double deltaSeconds)` | 先按给定时间步长推进计时器，再无副作用地判断当前是否满足刷盘条件（不消耗脏标记，便于纯判定与测试）。 返回：当前满足刷盘条件返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryReserveFlush(out long revision)` | 预约当前脏修订号进入在途刷盘状态；既可在 `DirtyFlushDebouncePolicy.ShouldFlush(double)` 返回 `true` 后调用， 也可在切场景、退出或显式保存时直接预约当前脏修订号而不等待防抖窗口结束。 返回：成功预约返回 `true`；无有效脏修订号、已落盘或同版本/更新版本已在途时返回 `false`。 |
| 方法 | `long MarkDirty(bool highPriority)` | 由策略内部分配下一个严格单调递增的修订号并标记状态为脏。 返回：本次分配的新修订号。 |
| 方法 | `void MarkDirty(long revision, bool highPriority)` | 使用显式单调修订号标记状态已变脏；若该修订号不高于已成功落盘的 `DirtyFlushDebouncePolicy.LastFlushedRevision`， 则自动短路跳过，避免触发重复持久化。 |
| 方法 | `void NotifyFlushFailed(long revision)` | 通知指定修订号的刷盘操作失败：清理匹配的在途状态，并在不存在更新的脏标记、在途修订号或已成功落盘修订号时， 安全恢复脏状态以允许后续重试，避免旧失败覆盖更新的脏修订号。 |
| 方法 | `void NotifyFlushSucceeded(long revision)` | 通知指定修订号的刷盘操作已成功提交：清理匹配的在途状态、单调推进 `DirtyFlushDebouncePolicy.LastFlushedRevision`， 并在当前脏修订号已被覆盖时清理过期脏标记。 |
| 方法 | `void Reset()` | 将策略状态完整重置回初始干净态，同时保留当前 `DirtyFlushDebouncePolicy.Options` 并将 `DirtyFlushDebouncePolicy.SinceLastFlushSeconds` 恢复为 `double.PositiveInfinity`。 |
| 方法 | `void Step(double deltaSeconds)` | 按确定性时间步长推进内部计时器。 |
