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
| 命名空间数 | 4 |
| 已记录类型数 | 26 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-gameplay-common)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Common`](#ns-gframework-gameplay-common) | 19 |
| [`GFramework.Gameplay.Common.Commands`](#ns-gframework-gameplay-common-commands) | 3 |
| [`GFramework.Gameplay.Common.Feedback`](#ns-gframework-gameplay-common-feedback) | 2 |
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

## `GFramework.Gameplay.Common.Commands` {#ns-gframework-gameplay-common-commands}

### `SlashCommandDefinition` {#type-gframework-gameplay-common-commands-slashcommanddefinition}

`public sealed class SlashCommandDefinition`

描述一条注册到 `SlashCommandRegistry` 的斜杠命令元数据与处理器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SlashCommandDefinition(string name, string usage, string description, Func<IReadOnlyList<string>, SlashCommandResult> handler, IReadOnlyList<string>? aliases, int minArguments, int? maxArguments)` | 初始化斜杠命令定义。 |
| 属性 | `bool IsHidden { get; init; }` | 获取或初始化该命令是否对默认命令补全与帮助列表隐藏（仍可通过 `SlashCommandRegistry.Execute(string)` 直接调用）。 |
| 属性 | `Func<IReadOnlyList<string>, SlashCommandResult> Handler { get; }` | 获取命令执行回调。 |
| 属性 | `Func<IReadOnlyList<string>, string, IReadOnlyList<string>>? ArgumentCompleter { get; init; }` | 获取或初始化可选的参数自动补全委托： 入参为当前命令已输入的前置参数列表与正在输入的当前参数前缀，返回匹配的候选参数文本列表。 |
| 属性 | `int MinArguments { get; }` | 获取最少参数个数。 |
| 属性 | `int? MaxArguments { get; }` | 获取最多参数个数；为空表示不限。 |
| 属性 | `IReadOnlyList<string> Aliases { get; }` | 获取别名列表。 |
| 属性 | `string Description { get; }` | 获取功能描述文本。 |
| 属性 | `string Name { get; }` | 获取规范化后的主命令名（不含前导斜杠）。 |
| 属性 | `string Usage { get; }` | 获取用法说明文本。 |

### `SlashCommandRegistry` {#type-gframework-gameplay-common-commands-slashcommandregistry}

`public sealed class SlashCommandRegistry`

引擎无关的纯 C# 斜杠命令注册表：提供引号感知分词、参数数量校验、命令派发、帮助列出与前缀自动补全， 可复用于调试控制台、聊天指令与无头脚本运行器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SlashCommandRegistry()` | — |
| 属性 | `Func<SlashCommandDefinition, bool>? DefaultVisibilityFilter { get; set; }` | 获取或设置默认命令可见性过滤器；在 `SlashCommandRegistry.GetVisibleDefinitions()` 与 `SlashCommandRegistry.Complete(string)` 中生效。 返回 `false` 的命令将从帮助展示与自动补全中隐藏。 |
| 属性 | `IReadOnlyList<SlashCommandDefinition> Definitions { get; }` | 获取按注册顺序排列的全部主命令定义。 |
| 方法 | `bool TryTokenize(string? input, out IReadOnlyList<string> tokens, out string? error)` | 对命令行输入执行引号与转义感知分词（支持双引号与单引号包裹含空格参数）。 返回：分词成功返回 `true`。 |
| 方法 | `IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions()` | 获取按注册顺序排列的非隐藏主命令定义（适用于帮助页展示）。 返回：所有可见命令定义列表。 |
| 方法 | `IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions(Func<SlashCommandDefinition, bool>? visibilityFilter)` | 获取按注册顺序排列且通过可见性过滤器的主命令定义。 返回：符合可见性条件的主命令定义列表。 |
| 方法 | `IReadOnlyList<string> Complete(string? prefix)` | 按给定输入前缀返回匹配的补全建议列表： 若输入处于命令名位置，返回非隐藏主命令列表（带前导 `/`）； 若命令名后已包含空格且目标命令注册了 `SlashCommandDefinition.ArgumentCompleter`，返回补全后的完整命令行建议。 返回：匹配的补全建议列表（按 OrdinalIgnoreCase 升序）。 |
| 方法 | `IReadOnlyList<string> Complete(string? prefix, Func<SlashCommandDefinition, bool>? visibilityFilter)` | 按给定输入前缀与可选可见性过滤器返回匹配的补全建议列表。 返回：匹配的补全建议列表（按 OrdinalIgnoreCase 升序）。 |
| 方法 | `IReadOnlyList<string> CompleteArguments(string? input)` | 当输入已包含命令名与空格时，返回当前参数位的原始候选参数列表（不含命令前缀）。 返回：按 OrdinalIgnoreCase 升序排列的候选参数列表；不可补全时返回空列表。 |
| 方法 | `SlashCommandRegistry Register(SlashCommandDefinition definition)` | 注册一条斜杠命令及其别名。 返回：当前注册表实例（便于链式注册）。 |
| 方法 | `SlashCommandResult Execute(string? input)` | 执行一行原始命令行输入（允许带或不带前导 `/`），完成引号分词、参数个数校验并调用已注册处理器。 返回：命令执行结果。 |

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
