---
title: "GFramework.Gameplay.Common API 参考"
description: "GeWuYou.GFramework.Gameplay.Common 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Gameplay.Common"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Common API 参考 {#overview}

Embedded JSON data and event buffers.

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Gameplay.Common` |
| 程序集 | `GFramework.Gameplay.Common` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 4 |
| 已记录类型数 | 23 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Common`](#ns-gframework-gameplay-common) | 15 |
| [`GFramework.Gameplay.Common.Commands`](#ns-gframework-gameplay-common-commands) | 3 |
| [`GFramework.Gameplay.Common.Diagnostics`](#ns-gframework-gameplay-common-diagnostics) | 3 |
| [`GFramework.Gameplay.Common.Feedback`](#ns-gframework-gameplay-common-feedback) | 2 |

## `GFramework.Gameplay.Common` {#ns-gframework-gameplay-common}

### `BoundedExpressionEvaluator` {#type-gframework-gameplay-common-boundedexpressionevaluator}

纯 C#、AOT 兼容且带语法深度与词元数量上限的轻量数学/比较/布尔表达式求值器。 支持数值字面量、命名变量、四则与取模运算（`+ - * / %`）、一元 `+ - !`、 比较运算（`== != < <= > >=`）、逻辑运算（`&& ||`）、 三元条件（`?:`）以及内置函数（`min`、`max`、`clamp`、`abs`、`floor`、`ceil`、`round`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Evaluate(string expression, Func<string, double?> variableResolver, int maxDepth, int maxTokens)` | 使用自定义变量解析委托对表达式求值。 返回：求值结果。 |
| 方法 | `Evaluate(string expression, IReadOnlyDictionary<string, double> variables, int maxDepth, int maxTokens)` | 使用字典变量表对表达式求值。 返回：求值结果。 |
| 方法 | `TryEvaluate(string expression, ref double value, ref string error, IReadOnlyDictionary<string, double> variables, int maxDepth, int maxTokens)` | 尝试对表达式求值，捕获语法错误、未知变量、除零或超限异常并返回 `false`。 返回：求值成功返回 `true`。 |
| 字段 | `DefaultMaxDepth` | 默认最大递归求值深度。 |
| 字段 | `DefaultMaxTokens` | 默认最大词元数。 |

### `DeterministicRandom` {#type-gframework-gameplay-common-deterministicrandom}

轻量、零分配且状态可无损导出与恢复的确定性伪随机数发生器（基于 SplitMix64）。

> 适用于需要在纯 C# 规则模拟中进行局内存档恢复、确定性回放或跨平台一致随机序列的场景。 该实现非加密安全，请勿用于安全令牌或密钥生成。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DeterministicRandom(DeterministicRandomState state)` | 从已保存的状态快照恢复确定性伪随机数发生器。 |
| 构造函数 | `DeterministicRandom(int seed)` | 使用 32 位有符号种子初始化确定性伪随机数发生器。 |
| 构造函数 | `DeterministicRandom(ulong seed)` | 使用 64 位种子初始化确定性伪随机数发生器。 |
| 方法 | `CaptureState()` | 导出当前内部状态快照以便序列化保存。 返回：当前状态快照。 |
| 方法 | `NextChance(double probability)` | 按给定概率执行伯努利判定（`<= 0` 恒为 `false`，`>= 1` 恒为 `true`）。 返回：命中返回 `true`。 |
| 方法 | `NextChance(float probability)` | 按给定单精度概率执行伯努利判定。 返回：命中返回 `true`。 |
| 方法 | `NextDouble()` | 生成位于 `[0.0, 1.0)` 内的双精度随机浮点数（53 位尾数精度）。 返回：双精度随机值。 |
| 方法 | `NextInt(int maxExclusive)` | 生成位于 `[0, maxExclusive)` 内的无偏随机整数。 返回：位于 `[0, maxExclusive)` 内的随机整数。 |
| 方法 | `NextInt(int minInclusive, int maxExclusive)` | 生成位于 `[minInclusive, maxExclusive)` 内的无偏随机整数。 返回：位于区间内的随机整数。 |
| 方法 | `NextRange(double minInclusive, double maxExclusive)` | 生成位于 `[minInclusive, maxExclusive)` 内的双精度随机浮点数。 返回：位于区间内的双精度随机值。 |
| 方法 | `NextRange(float minInclusive, float maxExclusive)` | 生成位于 `[minInclusive, maxExclusive)` 内的单精度随机浮点数。 返回：位于区间内的单精度随机值。 |
| 方法 | `NextSingle()` | 生成位于 `[0.0, 1.0)` 内的单精度随机浮点数（24 位尾数精度）。 返回：单精度随机值。 |
| 方法 | `NextUInt64()` | 生成下一个均匀分布的 64 位无符号随机整数。 返回：64 位无符号随机值。 |
| 方法 | `Pick<T>(IReadOnlyList<T> items)` | 从非空只读列表中均匀随机抽取一个元素。 返回：随机抽取的元素。 |
| 方法 | `Pick<T>(ReadOnlySpan<T> items)` | 从非空只读切片中均匀随机抽取一个元素。 返回：随机抽取的元素。 |
| 方法 | `PickWeightedIndex(ReadOnlySpan<float> weights)` | 按非负有限浮点权重分布随机抽取一个索引（双精度累加以消除单精度和舍入漂移）。 返回：选中的正权重元素索引。 |
| 方法 | `PickWeightedIndex(ReadOnlySpan<int> weights)` | 按非负整数权重分布使用无偏拒绝采样随机抽取一个索引。 返回：选中的正权重元素索引。 |
| 方法 | `RestoreState(DeterministicRandomState state)` | 将内部状态恢复到指定快照，后续随机序列将与保存时刻完全一致。 |
| 方法 | `Shuffle<T>(IList<T> items)` | 使用 Fisher-Yates 算法原地打乱列表顺序。 |
| 方法 | `Shuffle<T>(Span<T> items)` | 使用 Fisher-Yates 算法原地打乱切片顺序。 |

### `DeterministicRandomState` {#type-gframework-gameplay-common-deterministicrandomstate}

`DeterministicRandom` 的可序列化内部状态快照，用于存档断点无损恢复随机序列。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DeterministicRandomState(ulong State)` | `DeterministicRandom` 的可序列化内部状态快照，用于存档断点无损恢复随机序列。 |
| 属性 | `State` | SplitMix64 当前内部状态值。 |

### `DeterministicSeed` {#type-gframework-gameplay-common-deterministicseed}

跨进程、跨平台的确定性种子派生与哈希混合工具（基于 FNV-1a 与 Murmur3/SplitMix64 终结混合）。

> 与 `string.GetHashCode()` 不同，本工具输出在进程重启与不同架构间始终稳定， 适合地图生成、关卡变体、局内子系统种子隔离与回放复现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Combine(int baseSeed, int[] parts)` | 将基础种子与一个或多个整数域参数确定性组合为新的 32 位派生种子。 返回：派生后的 32 位有符号种子。 |
| 方法 | `Combine(int baseSeed, ReadOnlySpan<char> salt, ReadOnlySpan<int> parts)` | 将基础种子与字符跨度标签及只读整数跨度确定性组合为新的 32 位派生种子（短盐值零堆分配）。 返回：派生后的 32 位有符号种子。 |
| 方法 | `Combine(int baseSeed, ReadOnlySpan<int> parts)` | 将基础种子与只读整数跨度确定性组合为新的 32 位派生种子（零堆分配）。 返回：派生后的 32 位有符号种子。 |
| 方法 | `Combine(int baseSeed, string salt, int[] parts)` | 将基础种子与字符串标签及可选整数参数确定性组合为新的 32 位派生种子。 返回：派生后的 32 位有符号种子。 |
| 方法 | `Combine64(ulong baseSeed, ReadOnlySpan<ulong> parts)` | 将 64 位基础种子与只读 64 位跨度参数组合为新的 64 位派生种子（零堆分配）。 返回：派生后的 64 位种子。 |
| 方法 | `Combine64(ulong baseSeed, ulong[] parts)` | 将 64 位基础种子与有序 64 位参数组合为新的 64 位派生种子。 返回：派生后的 64 位种子。 |
| 方法 | `FromString(ReadOnlySpan<char> text)` | 将字符跨度按 UTF-8 编码确定性哈希为 32 位有符号种子（短文本零堆分配）。 返回：跨进程稳定的 32 位种子。 |
| 方法 | `FromString(string text)` | 将 UTF-8 字符串确定性哈希为 32 位有符号种子。 返回：跨进程稳定的 32 位种子。 |
| 方法 | `FromString64(ReadOnlySpan<char> text)` | 将字符跨度按 UTF-8 编码确定性哈希为 64 位无符号种子（短文本零堆分配）。 返回：跨进程稳定的 64 位种子。 |
| 方法 | `FromString64(string text)` | 将 UTF-8 字符串确定性哈希为 64 位无符号种子。 返回：跨进程稳定的 64 位种子。 |
| 方法 | `Mix32(uint value)` | 对任意 32 位整数执行 Murmur3 雪崩终结混合，改善相邻种子间的比特分布均匀性。 返回：混合后的 32 位无符号值。 |
| 方法 | `Mix64(ulong value)` | 对任意 64 位整数执行 SplitMix64 雪崩终结混合。 返回：混合后的 64 位无符号值。 |

### `EmbeddedRules` {#type-gframework-gameplay-common-embeddedrules}

读取程序集内嵌的规则资源，不持有流或全局配置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ReadBytes(Assembly assembly, string name)` | 读取原始字节，可用于内容指纹计算。 返回：原始资源字节。 |
| 方法 | `ReadJson<T>(Assembly assembly, string name, JsonSerializerOptions options, Action<T> validate)` | 按调用方提供的序列化策略读取规则，返回前执行领域校验。 返回：非空规则对象。 |
| 方法 | `ReadJsonWithTypeInfo<T>(Assembly assembly, string name, JsonTypeInfo<T> jsonTypeInfo, Action<T> validate)` | 按源生成的 `JsonTypeInfo<T>` 读取规则，兼容 NativeAOT / 裁剪环境，返回前执行领域校验。 返回：非空规则对象。 |

### `EventBuffer` {#type-gframework-gameplay-common-eventbuffer}

由会话负责同步的有序事件缓冲工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Drain<T>(IList<T> events)` | 提取独立的有序批次，复用原列表容量。 返回：独立的事件数组。 |
| 方法 | `DrainTo<T>(List<T> events, List<T> destination)` | 将有序批次零分配地追加到调用方复用缓冲列表并清空源列表。 返回：本次转移的事件数量。 |

### `FrameBudgetGovernor` {#type-gframework-gameplay-common-framebudgetgovernor}

带迟滞防抖（Hysteresis）的帧预算质量治理器：根据帧耗时的平滑趋势在 `[0, MaxDegradationTier]` 之间自动升降级， 防止单帧抖动导致画质/特效档位频繁震荡。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FrameBudgetGovernor(FrameBudgetOptions options)` | 使用指定选项初始化帧预算治理器。 |
| 属性 | `CurrentTier` | 获取当前生效的降级档位（0 为满画质，值越大降级程度越高）。 |
| 属性 | `MaxDegradationTier` | 获取当前已配置的最高降级档位。 |
| 属性 | `SmoothedFrameMs` | 获取最近计算得到的平滑帧耗时（毫秒）。 |
| 方法 | `RecordFrameMs(double frameDeltaMs)` | 上报单帧持续时间（毫秒）并评估是否需要调整降级档位。 返回：本次上报导致 `FrameBudgetGovernor.CurrentTier` 变化时返回 `true`。 |
| 方法 | `RecordFrameSeconds(double frameDeltaSeconds)` | 上报单帧持续时间（秒）并评估降级档位。 返回：档位发生变化返回 `true`。 |
| 方法 | `Reset()` | 重置平滑帧耗时、连续计数与当前降级档位至满画质（0）。 |

### `FrameBudgetOptions` {#type-gframework-gameplay-common-framebudgetoptions}

配置 `FrameBudgetGovernor` 的降级阈值、恢复阈值与防抖迟滞参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DegradeConsecutiveFrames` | 获取或设置连续超标多少帧后执行降级，默认 `20` 帧。 |
| 属性 | `DegradeThresholdMs` | 获取或设置触发画质/特效降级的平滑帧耗时阈值（毫秒），默认 `20.0` ms。 |
| 属性 | `MaxDegradationTier` | 获取或设置最低质量档位（0 表示最高画质，数值越大降级越激进），默认 `2`。 |
| 属性 | `RecoverConsecutiveFrames` | 获取或设置连续低于恢复阈值多少帧后执行升级恢复，默认 `120` 帧。 |
| 属性 | `RecoverThresholdMs` | 获取或设置允许恢复更高质量档位的平滑帧耗时阈值（毫秒），必须严格小于 `FrameBudgetOptions.DegradeThresholdMs`，默认 `14.0` ms。 |
| 属性 | `SmoothingAlpha` | 获取或设置指数滑动平均（EMA）平滑系数 `(0, 1]`，默认 `0.2`。 |
| 方法 | `ForRefreshRate(double targetFps, double degradeRatio, double recoverRatio, int maxDegradationTier)` | 按目标刷新率（如 30/60/120/144 Hz）推导比例一致的帧预算降级与恢复参数。 返回：与目标刷新率匹配的 `FrameBudgetOptions`。 |

### `GameplayTag` {#type-gframework-gameplay-common-gameplaytag}

Represents an immutable, canonical dot-separated hierarchical gameplay tag (for example, `Status.Debuff.Burn`).

> Tag comparisons are case-sensitive ordinal comparisons. Segments must be non-empty and contain only ASCII letters, digits, underscores (`_`), or hyphens (`-`). A default-initialized tag has `GameplayTag.IsEmpty` equal to `true` and never matches any tag under `GameplayTag.Matches(GameplayTag)` or `GameplayTag.MatchesExact(GameplayTag)`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameplayTag(string value)` | Initializes a new `GameplayTag` from a validated canonical tag string. |
| 属性 | `Depth` | Gets the number of hierarchical segments in this tag (`0` for `GameplayTag.Empty`, `1` for a root tag, `3` for `A.B.C`). |
| 属性 | `Empty` | Gets the empty (unset) gameplay tag. |
| 属性 | `IsEmpty` | Gets a value indicating whether this tag is empty (unset). |
| 属性 | `Parent` | Gets the immediate parent tag, or `GameplayTag.Empty` if this tag is empty or a root segment. |
| 属性 | `Value` | Gets the canonical tag string, or `string.Empty` when `GameplayTag.IsEmpty` is `true`. |
| 方法 | `CompareTo(GameplayTag other)` | Compares this tag to `other` using ordinal string ordering. 返回：A signed integer indicating the relative ordinal order of this tag and `other`. |
| 方法 | `Equals(GameplayTag other)` | Determines whether this tag equals `other` using ordinal string comparison. 返回：`true` if both tags have the same canonical value; otherwise `false`. |
| 方法 | `Equals(object obj)` | Determines whether this tag equals `obj`. 返回：`true` if `obj` is a `GameplayTag` with the same value; otherwise `false`. |
| 方法 | `GetHashCode()` | Returns an ordinal hash code for this tag. 返回：The ordinal hash code of `GameplayTag.Value`. |
| 方法 | `IsAncestorOf(GameplayTag other)` | Determines whether this tag is a strict ancestor of `other`. 返回：`true` if `other` strictly descends from this tag; otherwise `false`. |
| 方法 | `IsDescendantOf(GameplayTag other)` | Determines whether this tag is a strict descendant of `other`. 返回：`true` if neither tag is empty and this tag is strictly nested beneath `other`; otherwise `false`. |
| 方法 | `IsParentOf(GameplayTag other)` | Determines whether this tag is the immediate parent of `other`. 返回：`true` if `other` has this tag as its immediate parent; otherwise `false`. |
| 方法 | `IsValid(ReadOnlySpan<char> value)` | Validates whether `value` is a well-formed canonical gameplay tag without allocating. 返回：`true` if `value` is a valid gameplay tag; otherwise `false`. |
| 方法 | `Matches(GameplayTag other)` | Determines whether this tag hierarchically matches `other` (that is, this tag is equal to or a descendant of `other`). 返回：`true` if neither tag is empty and this tag equals or descends from `other`; otherwise `false`. |
| 方法 | `MatchesExact(GameplayTag other)` | Determines whether this tag is non-empty and exactly equals `other` using ordinal comparison. 返回：`true` if this tag is non-empty and has the exact same canonical value as `other`; otherwise `false`. |
| 方法 | `operator !=(GameplayTag left, GameplayTag right)` | Determines whether two tags are not equal. 返回：`true` if the tags differ; otherwise `false`. |
| 方法 | `operator <(GameplayTag left, GameplayTag right)` | Determines whether `left` precedes `right` in ordinal order. 返回：`true` if `left` is less than `right`; otherwise `false`. |
| 方法 | `operator <=(GameplayTag left, GameplayTag right)` | Determines whether `left` precedes or equals `right` in ordinal order. 返回：`true` if `left` is less than or equal to `right`; otherwise `false`. |
| 方法 | `operator ==(GameplayTag left, GameplayTag right)` | Determines whether two tags are equal. 返回：`true` if the tags are equal; otherwise `false`. |
| 方法 | `operator >(GameplayTag left, GameplayTag right)` | Determines whether `left` follows `right` in ordinal order. 返回：`true` if `left` is greater than `right`; otherwise `false`. |
| 方法 | `operator >=(GameplayTag left, GameplayTag right)` | Determines whether `left` follows or equals `right` in ordinal order. 返回：`true` if `left` is greater than or equal to `right`; otherwise `false`. |
| 方法 | `Parse(ReadOnlySpan<char> value)` | Parses a canonical gameplay tag from a character span. 返回：The parsed `GameplayTag`. |
| 方法 | `Parse(string value)` | Parses a canonical gameplay tag from a string. 返回：The parsed `GameplayTag`. |
| 方法 | `ToString()` | Returns the canonical string representation of this tag. 返回：The canonical tag value, or `string.Empty` when empty. |
| 方法 | `TryParse(ReadOnlySpan<char> value, ref GameplayTag tag)` | Attempts to parse a gameplay tag from a character span, validating without allocation before materializing a valid tag. 返回：`true` if parsing succeeded; otherwise `false`. |
| 方法 | `TryParse(string value, ref GameplayTag tag)` | Attempts to parse a gameplay tag from a string without allocating on either success or failure. 返回：`true` if parsing succeeded; otherwise `false`. |

### `GameplayTagQuery` {#type-gframework-gameplay-common-gameplaytagquery}

An immutable, NativeAOT-compatible composable query over `GameplayTagSet` supporting `RequireAll`, `RequireAny`, `BlockAny`, and boolean combinators (`GameplayTagQuery.And(GameplayTagQuery)`, `GameplayTagQuery.Or(GameplayTagQuery)`, `GameplayTagQuery.Not()`).

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Empty` | Gets an empty query that matches every non-null `GameplayTagSet`. |
| 方法 | `All(ReadOnlySpan<GameplayTagQuery> queries)` | Combines multiple queries with logical conjunction (all must match). 返回：A composite conjunction query, or `GameplayTagQuery.Empty` when `queries` is empty. |
| 方法 | `And(GameplayTagQuery left, GameplayTagQuery right)` | Combines two queries with logical conjunction (both must match). 返回：A composite conjunction query. |
| 方法 | `And(GameplayTagQuery other)` | Combines this query with `other` using logical conjunction. 返回：A composite conjunction query. |
| 方法 | `Any(ReadOnlySpan<GameplayTagQuery> queries)` | Combines multiple queries with logical disjunction (at least one must match). 返回：A composite disjunction query. An empty span produces a query that evaluates to `false`. |
| 方法 | `BlockAny(GameplayTag[] tags)` | Creates a query requiring that none of the tags in `tags` are hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `BlockAny(IEnumerable<GameplayTag> tags)` | Creates a query requiring that none of the tags in `tags` are hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `BlockAny(ReadOnlySpan<GameplayTag> tags)` | Creates a query requiring that none of the tags in `tags` are hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `Create(ReadOnlySpan<GameplayTag> requireAll, ReadOnlySpan<GameplayTag> requireAny, ReadOnlySpan<GameplayTag> blockAny)` | Creates an immutable leaf query combining optional `RequireAll`, `RequireAny`, and `BlockAny` clauses. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `CreateBuilder()` | Creates a new mutable `GameplayTagQueryBuilder` for composing queries fluently. 返回：A fresh `GameplayTagQueryBuilder`. |
| 方法 | `Evaluate(GameplayTagSet tags)` | Evaluates whether `tags` satisfies this query. 返回：`true` if `tags` satisfies the query; otherwise `false`. |
| 方法 | `Matches(GameplayTagSet tags)` | Evaluates whether `tags` satisfies this query. 返回：`true` if `tags` satisfies the query; otherwise `false`. |
| 方法 | `Not()` | Returns the logical negation of this query. 返回：A negated query. |
| 方法 | `Not(GameplayTagQuery query)` | Negates a query so it matches if and only if `query` does not match. 返回：A negated query. |
| 方法 | `Or(GameplayTagQuery left, GameplayTagQuery right)` | Combines two queries with logical disjunction (at least one must match). 返回：A composite disjunction query. |
| 方法 | `Or(GameplayTagQuery other)` | Combines this query with `other` using logical disjunction. 返回：A composite disjunction query. |
| 方法 | `Require(GameplayTag tag)` | Creates a query requiring a single tag (or any descendant of it) to be present. 返回：A query matching sets that contain `tag` hierarchically. |
| 方法 | `RequireAll(GameplayTag[] tags)` | Creates a query requiring every tag in `tags` to be hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `RequireAll(IEnumerable<GameplayTag> tags)` | Creates a query requiring every tag in `tags` to be hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `RequireAll(ReadOnlySpan<GameplayTag> tags)` | Creates a query requiring every tag in `tags` to be hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `RequireAny(GameplayTag[] tags)` | Creates a query requiring at least one tag in `tags` to be hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `RequireAny(IEnumerable<GameplayTag> tags)` | Creates a query requiring at least one tag in `tags` to be hierarchically present. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `RequireAny(ReadOnlySpan<GameplayTag> tags)` | Creates a query requiring at least one tag in `tags` to be hierarchically present. 返回：An immutable `GameplayTagQuery`. |

### `GameplayTagQueryBuilder` {#type-gframework-gameplay-common-gameplaytagquerybuilder}

Fluent builder for composing an immutable `GameplayTagQuery` from `RequireAll`, `RequireAny`, `BlockAny`, and nested sub-queries.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `BlockAny(GameplayTag tag)` | Adds a tag that must not be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `BlockAny(GameplayTag[] tags)` | Adds tags of which none may be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `BlockAny(IEnumerable<GameplayTag> tags)` | Adds tags of which none may be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `BlockAny(ReadOnlySpan<GameplayTag> tags)` | Adds tags of which none may be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `Build()` | Builds an immutable `GameplayTagQuery` from the accumulated clauses and sub-queries. 返回：An immutable `GameplayTagQuery`. |
| 方法 | `RequireAll(GameplayTag tag)` | Adds a tag that must be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `RequireAll(GameplayTag[] tags)` | Adds tags that must all be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `RequireAll(IEnumerable<GameplayTag> tags)` | Adds tags that must all be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `RequireAll(ReadOnlySpan<GameplayTag> tags)` | Adds tags that must all be hierarchically present. 返回：This builder for fluent chaining. |
| 方法 | `RequireAny(GameplayTag tag)` | Adds a tag to the `RequireAny` clause (at least one tag in the clause must match). 返回：This builder for fluent chaining. |
| 方法 | `RequireAny(GameplayTag[] tags)` | Adds tags to the `RequireAny` clause (at least one tag in the clause must match). 返回：This builder for fluent chaining. |
| 方法 | `RequireAny(IEnumerable<GameplayTag> tags)` | Adds tags to the `RequireAny` clause (at least one tag in the clause must match). 返回：This builder for fluent chaining. |
| 方法 | `RequireAny(ReadOnlySpan<GameplayTag> tags)` | Adds tags to the `RequireAny` clause (at least one tag in the clause must match). 返回：This builder for fluent chaining. |
| 方法 | `WithSubQuery(GameplayTagQuery query)` | Adds a nested sub-query that must also match alongside the builder's clauses. 返回：This builder for fluent chaining. |

### `GameplayTagSet` {#type-gframework-gameplay-common-gameplaytagset}

A reference-counted, stackable container of `GameplayTag` values supporting O(1) exact and hierarchical queries.

> Adding a descendant tag such as `Status.Debuff.Burn` makes hierarchical lookups (`GameplayTagSet.HasTag(GameplayTag)`, `GameplayTagSet.HasAny(GameplayTagSet)`, `GameplayTagSet.HasAll(GameplayTagSet)`) succeed for `Status`, `Status.Debuff`, and `Status.Debuff.Burn`, while `GameplayTagSet.HasExactTag(GameplayTag)` and `GameplayTagSet.GetCount(GameplayTag)` inspect only explicitly added tags. This container has no internal locks; drive it from the owning simulation thread.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameplayTagSet()` | Initializes an empty `GameplayTagSet`. |
| 构造函数 | `GameplayTagSet(GameplayTag[] tags)` | Initializes a `GameplayTagSet` with one stack of each tag in `tags`. |
| 构造函数 | `GameplayTagSet(IEnumerable<GameplayTag> tags)` | Initializes a `GameplayTagSet` with one stack of each tag in `tags`. |
| 构造函数 | `GameplayTagSet(ReadOnlySpan<GameplayTag> tags)` | Initializes a `GameplayTagSet` with one stack of each tag in `tags`. |
| 属性 | `Count` | Gets the number of distinct explicitly added tags currently present. |
| 属性 | `IsEmpty` | Gets a value indicating whether the container holds no tags. |
| 属性 | `Tags` | Gets a live read-only view of all distinct explicitly added tags currently present. |
| 属性 | `TotalCount` | Gets the total reference count summed across all explicitly added tags. |
| 方法 | `Add(GameplayTag tag)` | Adds one reference count stack of `tag` to the set. 返回：The updated reference count for `tag`. |
| 方法 | `Add(GameplayTag tag, int count)` | Adds `count` reference count stacks of `tag` to the set. 返回：The updated reference count for `tag`. |
| 方法 | `CaptureSnapshot()` | Captures an immutable snapshot dictionary mapping each distinct tag to its current reference count. 返回：A read-only snapshot of exact tag counts. |
| 方法 | `Clear()` | Removes all tags and resets all reference counts to zero. |
| 方法 | `GetCount(GameplayTag tag)` | Gets the exact reference count of `tag` (excluding descendants). 返回：The exact stack count, or `0` if `tag` is empty or absent. |
| 方法 | `GetHierarchicalCount(GameplayTag tag)` | Gets the total reference count matching `tag` and all of its descendants. 返回：The hierarchical stack count, or `0` if `tag` is empty or unmatched. |
| 方法 | `HasAll(GameplayTag[] tags)` | Determines whether this set hierarchically matches every tag in `tags`. 返回：`true` if every tag in `tags` is matched (including when empty); otherwise `false`. |
| 方法 | `HasAll(GameplayTagSet other)` | Determines whether this set hierarchically matches every tag present in `other`. 返回：`true` if every tag in `other` is matched (including when `other` is empty); otherwise `false`. |
| 方法 | `HasAll(IEnumerable<GameplayTag> tags)` | Determines whether this set hierarchically matches every tag in `tags`. 返回：`true` if every tag in `tags` is matched (including when empty); otherwise `false`. |
| 方法 | `HasAll(ReadOnlySpan<GameplayTag> tags)` | Determines whether this set hierarchically matches every tag in `tags`. 返回：`true` if every tag in `tags` is matched (including when empty); otherwise `false`. |
| 方法 | `HasAny(GameplayTag[] tags)` | Determines whether this set hierarchically matches at least one tag in `tags`. 返回：`true` if any tag in `tags` is matched; otherwise `false`. |
| 方法 | `HasAny(GameplayTagSet other)` | Determines whether this set hierarchically matches at least one tag present in `other`. 返回：`true` if any tag in `other` is matched; otherwise `false`. |
| 方法 | `HasAny(IEnumerable<GameplayTag> tags)` | Determines whether this set hierarchically matches at least one tag in `tags`. 返回：`true` if any tag in `tags` is matched; otherwise `false`. |
| 方法 | `HasAny(ReadOnlySpan<GameplayTag> tags)` | Determines whether this set hierarchically matches at least one tag in `tags`. 返回：`true` if any tag in `tags` is matched; otherwise `false`. |
| 方法 | `HasExactTag(GameplayTag tag)` | Determines whether `tag` was explicitly added to the set. 返回：`true` if `tag` is explicitly present; otherwise `false`. |
| 方法 | `HasTag(GameplayTag tag)` | Determines whether `tag` or any of its descendants is currently present in the set. 返回：`true` if the tag or any descendant is present; otherwise `false`. |
| 方法 | `Remove(GameplayTag tag)` | Removes one reference count stack of `tag` if present. 返回：`true` if `tag` was present and decremented; otherwise `false`. |
| 方法 | `Remove(GameplayTag tag, int count)` | Removes up to `count` reference count stacks of `tag`. 返回：The actual number of stacks removed (`0` if `tag` was absent). |
| 方法 | `RemoveAll(GameplayTag tag)` | Removes all stacks of `tag` regardless of its current reference count. 返回：`true` if `tag` was present and removed; otherwise `false`. |
| 方法 | `ToTagArray()` | Captures a deterministic, ordinal-sorted snapshot array of distinct explicitly added tags. 返回：An independent array containing the current distinct tags in ordinal order. |
| 字段 | `TagEntry.Ancestors` | Gets or sets the cached ancestor tags for O(1) hierarchical reference updates. |
| 字段 | `TagEntry.Count` | Gets or sets the exact stack count for the tag. |

### `RunLengthCodec` {#type-gframework-gameplay-common-runlengthcodec}

带输出上限防 DoS 守卫的紧凑游程编解码器（Run-Length Encoding），适用于地形栅格、状态位图等高重复离散序列的线协议与存档压缩。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `EncodeBytes(ReadOnlySpan<byte> source)` | 将字节序列编码为 `[count(1..255), value]` 游程对序列。 返回：游程编码后的字节数组。 |
| 方法 | `EncodeRuns<T>(ReadOnlySpan<T> source, IEqualityComparer<T> comparer)` | 将通用值序列编码为 `(Count, Value)` 游程对列表。 返回：游程对列表。 |
| 方法 | `TryDecodeBytes(ReadOnlySpan<byte> encoded, int maxOutputLength, ref byte[] decoded, ref string error)` | 尝试将 `[count(1..255), value]` 游程编码字节流解码至新数组，严格校验奇偶长度、零计数与最大输出上限。 返回：解码成功返回 `true`。 |
| 方法 | `TryDecodeRuns<T>(IReadOnlyList<ValueTuple<int, T>> runs, int maxOutputLength, ref T[] decoded)` | 尝试将 `(Count, Value)` 游程对列表解码至新数组并校验上限。 返回：解码成功返回 `true`。 |

### `ShuffleBag<T>` {#type-gframework-gameplay-common-shufflebag-1}

基于 Fisher-Yates 洗牌算法的通用无放回随机抽取袋，支持避免跨轮连续重复。

> 适用于提示语轮播、随机音轨选择、无重复掉落池等场景；内部使用可复现的确定性伪随机状态，不依赖引擎或全局时钟。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ShuffleBag(IReadOnlyCollection<T> items, ulong seed, bool avoidConsecutiveRepeat, IEqualityComparer<T> comparer)` | 使用元素集合与可选种子初始化无放回抽取袋。 |
| 属性 | `Count` | 获取抽取袋中的候选元素总数。 |
| 方法 | `CaptureState()` | 导出当前抽取袋的完整确定性状态快照，供存档或回放保存。 返回：独立的状态快照。 |
| 方法 | `Next()` | 抽取下一个元素；当当前轮次耗尽时自动重新洗牌。 返回：抽取到的元素。 |
| 方法 | `Reset(ulong? seed)` | 重置伪随机序列与抽取游标至初始种子状态。 |
| 方法 | `RestoreState(ShuffleBagState state)` | 从先前导出的状态快照恢复抽取袋的伪随机序列、当前排列与游标。 |

### `ShuffleBagState` {#type-gframework-gameplay-common-shufflebagstate}

保存 `ShuffleBag<T>` 的可序列化确定性状态快照，支持局内存档与回放恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ShuffleBagState(DeterministicRandomState RandomState, int Cursor, int LastIndex, int[] Order)` | 保存 `ShuffleBag<T>` 的可序列化确定性状态快照，支持局内存档与回放恢复。 |
| 属性 | `Cursor` | 当前轮次抽取游标（位于 `[0, Order.Length]`）。 |
| 属性 | `LastIndex` | 上一次抽取的元素在初始集合中的索引；尚未抽取时为 `-1`。 |
| 属性 | `Order` | 当前轮次的元素索引排列副本。 |
| 属性 | `RandomState` | 底层确定性伪随机数状态。 |

## `GFramework.Gameplay.Common.Commands` {#ns-gframework-gameplay-common-commands}

### `SlashCommandDefinition` {#type-gframework-gameplay-common-commands-slashcommanddefinition}

描述一条注册到 `SlashCommandRegistry` 的斜杠命令元数据与处理器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SlashCommandDefinition(string name, string usage, string description, Func<IReadOnlyList<string>, SlashCommandResult> handler, IReadOnlyList<string> aliases, int minArguments, int? maxArguments)` | 初始化斜杠命令定义。 |
| 属性 | `Aliases` | 获取别名列表。 |
| 属性 | `ArgumentCompleter` | 获取或初始化可选的参数自动补全委托： 入参为当前命令已输入的前置参数列表与正在输入的当前参数前缀，返回匹配的候选参数文本列表。 |
| 属性 | `Description` | 获取功能描述文本。 |
| 属性 | `Handler` | 获取命令执行回调。 |
| 属性 | `IsHidden` | 获取或初始化该命令是否对默认命令补全与帮助列表隐藏（仍可通过 `SlashCommandRegistry.Execute(string)` 直接调用）。 |
| 属性 | `MaxArguments` | 获取最多参数个数；为空表示不限。 |
| 属性 | `MinArguments` | 获取最少参数个数。 |
| 属性 | `Name` | 获取规范化后的主命令名（不含前导斜杠）。 |
| 属性 | `Usage` | 获取用法说明文本。 |

### `SlashCommandRegistry` {#type-gframework-gameplay-common-commands-slashcommandregistry}

引擎无关的纯 C# 斜杠命令注册表：提供引号感知分词、参数数量校验、命令派发、帮助列出与前缀自动补全， 可复用于调试控制台、聊天指令与无头脚本运行器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Definitions` | 获取按注册顺序排列的全部主命令定义。 |
| 方法 | `Complete(string prefix)` | 按给定输入前缀返回匹配的补全建议列表： 若输入处于命令名位置，返回非隐藏主命令列表（带前导 `/`）； 若命令名后已包含空格且目标命令注册了 `SlashCommandDefinition.ArgumentCompleter`，返回补全后的完整命令行建议。 返回：匹配的补全建议列表（按 OrdinalIgnoreCase 升序）。 |
| 方法 | `CompleteArguments(string input)` | 当输入已包含命令名与空格时，返回当前参数位的原始候选参数列表（不含命令前缀）。 返回：按 OrdinalIgnoreCase 升序排列的候选参数列表；不可补全时返回空列表。 |
| 方法 | `Execute(string input)` | 执行一行原始命令行输入（允许带或不带前导 `/`），完成引号分词、参数个数校验并调用已注册处理器。 返回：命令执行结果。 |
| 方法 | `GetVisibleDefinitions()` | 获取按注册顺序排列的非隐藏主命令定义（适用于帮助页展示）。 返回：所有 `SlashCommandDefinition.IsHidden` 为 `false` 的命令定义列表。 |
| 方法 | `Register(SlashCommandDefinition definition)` | 注册一条斜杠命令及其别名。 返回：当前注册表实例（便于链式注册）。 |
| 方法 | `TryTokenize(string input, ref IReadOnlyList<string> tokens, ref string error)` | 对命令行输入执行引号与转义感知分词（支持双引号与单引号包裹含空格参数）。 返回：分词成功返回 `true`。 |

### `SlashCommandResult` {#type-gframework-gameplay-common-commands-slashcommandresult}

表示斜杠命令的一次执行结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SlashCommandResult(bool Succeeded, string Message)` | 表示斜杠命令的一次执行结果。 |
| 属性 | `Message` | 面向操作者的反馈或错误描述。 |
| 属性 | `Succeeded` | 命令是否执行成功。 |
| 方法 | `Fail(string message)` | 创建失败结果。 返回：失败的命令结果。 |
| 方法 | `Ok(string message)` | 创建成功结果。 返回：成功的命令结果。 |

## `GFramework.Gameplay.Common.Diagnostics` {#ns-gframework-gameplay-common-diagnostics}

### `ISimulationTimingSink` {#type-gframework-gameplay-common-diagnostics-isimulationtimingsink}

引擎无关的纯模拟层阶段计时接收器契约，允许纯 C# 领域逻辑在不依赖任何运行时或引擎包的前提下上报细分阶段耗时。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsActive` | 获取当前是否启用了细分阶段计时采集；为 `false` 时热路径可跳过计时器读取。 |
| 方法 | `BeginScope(string scopeName)` | 开启一个零堆分配的 RAII 阶段计时作用域，释放时自动上报持续耗时。 返回：可在 `using` 语句中自动结束计时的值类型作用域。 |
| 方法 | `RecordDuration(string scopeName, double milliseconds)` | 直接记录指定阶段的毫秒耗时。 |
| 方法 | `RecordElapsedTicks(string scopeName, long elapsedTimestampTicks)` | 直接记录指定阶段的高精度计时器刻度差。 |

### `NullSimulationTimingSink` {#type-gframework-gameplay-common-diagnostics-nullsimulationtimingsink}

无操作空实现，用于无需性能剖析的纯逻辑单测或默认关闭态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Instance` | 获取全局无状态单例。 |
| 属性 | `IsActive` | 继承自基类或接口文档。 |
| 方法 | `BeginScope(string)` | 继承自基类或接口文档。 |
| 方法 | `RecordDuration(string, double)` | 继承自基类或接口文档。 |
| 方法 | `RecordElapsedTicks(string, long)` | 继承自基类或接口文档。 |

### `SimulationTimingScope` {#type-gframework-gameplay-common-diagnostics-simulationtimingscope}

零托管堆分配的模拟阶段计时作用域；在 `SimulationTimingScope.Dispose()` 时自动向所属 `ISimulationTimingSink` 提交自构造以来经过的高精度计时器刻度。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulationTimingScope(ISimulationTimingSink sink, string scopeName, long startTimestamp)` | 零托管堆分配的模拟阶段计时作用域；在 `SimulationTimingScope.Dispose()` 时自动向所属 `ISimulationTimingSink` 提交自构造以来经过的高精度计时器刻度。 |
| 属性 | `Empty` | 获取无操作空作用域。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |

## `GFramework.Gameplay.Common.Feedback` {#ns-gframework-gameplay-common-feedback}

### `FeedbackDensityGovernor` {#type-gframework-gameplay-common-feedback-feedbackdensitygovernor}

引擎无关的自适应视听反馈密度控制器：根据活跃实体数与滑动窗口事件速率输出归一化拥挤度 `FeedbackDensityGovernor.Density`（`0..1`）， 采用快升慢降的非对称平滑避免高频抖动，用于联动调节粒子比例、震屏衰减、音频冷却拉长与动态增益压低。

> 适用于高并发场景下的视听可读性保护；内部仅维护纯托管队列与标量状态，不依赖任何引擎节点或全局时钟。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FeedbackDensityGovernor(FeedbackDensityOptions options)` | 使用指定配置初始化自适应反馈密度控制器。 |
| 属性 | `Density` | 获取当前平滑后的归一化拥挤度，范围 `[0, 1]`。 |
| 属性 | `RecentEventCount` | 获取当前滑动窗口内累计的有效反馈事件数（超出 `int.MaxValue` 时饱和至上限）。 |
| 方法 | `ComputeAudioIntervalMsec(ulong baseIntervalMsec, ulong maxAddedMsec)` | 根据当前拥挤度计算拉长后的音频最小触发间隔（毫秒）。 返回：调整后的最小触发间隔（毫秒）。 |
| 方法 | `ComputeGainAttenuationDb(float maxAttenuationDb)` | 根据当前拥挤度计算高密压低的分贝增益偏移（非正值，dB）。 返回：附加在播放增益上的非正分贝偏移。 |
| 方法 | `RecordEvents(int count)` | 记录当前帧观察到的可见反馈事件数量；单帧累计超过高密上限时自动截断。 |
| 方法 | `Reset()` | 清空滑动窗口并重置密度状态至 `0`。 |
| 方法 | `ScaleBetween(float sparseValue, float denseValue)` | 按当前 `FeedbackDensityGovernor.Density` 在稀疏值与高密值之间做线性插值。 返回：插值结果。 |
| 方法 | `Step(double deltaSeconds, int activeEntityCount)` | 以客户端帧时间推进滑动窗口并按非对称平滑更新 `FeedbackDensityGovernor.Density`。 返回：更新后的归一化拥挤度（`0..1`）。 |

### `FeedbackDensityOptions` {#type-gframework-gameplay-common-feedback-feedbackdensityoptions}

配置 `FeedbackDensityGovernor` 的实体数量阈值、事件速率阈值、统计滑动窗口与非对称平滑时长。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DenseEntityThreshold` | 获取或设置高密实体数量上限；达到或超过该值时实体负载贡献为 `1`。默认 `24`。 |
| 属性 | `DenseEventsPerWindow` | 获取或设置高密事件速率上限（窗口内事件数）；达到或超过该值时事件负载贡献为 `1`。默认 `60`。 |
| 属性 | `FallSeconds` | 获取或设置密度回落至稀疏所需的平滑时长（秒），默认 `1.50f`（缓慢恢复避免闪烁抖动）。 |
| 属性 | `RiseSeconds` | 获取或设置密度上升至满载所需的平滑时长（秒），默认 `0.30f`（快速响应突发高载）。 |
| 属性 | `SparseEntityThreshold` | 获取或设置稀疏实体数量下限；不高于该值时实体负载贡献为 `0`。默认 `6`。 |
| 属性 | `SparseEventsPerWindow` | 获取或设置稀疏事件速率下限（窗口内事件数）；不高于该值时事件负载贡献为 `0`。默认 `12`。 |
| 属性 | `WindowSeconds` | 获取或设置滑动统计事件速率的窗口时长（秒），默认 `1.0`。 |
| 方法 | `Validate(string paramName)` | 校验配置参数的合法性；当任一阈值或时长非法时抛出异常。 |
