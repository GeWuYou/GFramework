---
title: "GFramework.Gameplay.Timing API 参考"
description: "GeWuYou.GFramework.Gameplay.Timing 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Gameplay.Timing"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Timing API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Gameplay.Timing` |
| 程序集 | `GFramework.Gameplay.Timing` |
| 目标框架 | `net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 18 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-gameplay-timing)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Timing`](#ns-gframework-gameplay-timing) | 18 |

## `GFramework.Gameplay.Timing` {#ns-gframework-gameplay-timing}

### `ActionClock<TActorId>` {#type-gframework-gameplay-timing-actionclock-1}

`public sealed class ActionClock<TActorId>`

确定性回合制 / ATB 能量条行动时钟调度器： 各单位按自身 `Speed` 积累能量至 `ActionClock<T>.ActionThreshold` 后触发行动， 支持平局确定性决胜、行动顺序前瞻预览（`ActionClock<T>.PeekTurnOrder(Span<T>)`）与无损状态快照恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActionClock(double actionThreshold, IEqualityComparer<TActorId>? comparer)` | 使用指定行动阈值初始化行动时钟。 |
| 属性 | `double ActionThreshold { get; }` | 获取单次行动所需的能量阈值。 |
| 属性 | `int ActorCount { get; }` | 获取当前已注册的行动单位数量。 |
| 方法 | `ActionClockActorState<TActorId>[] CaptureState()` | 导出当前所有单位状态的可序列化快照。 返回：按内部顺序排列的单位状态数组。 |
| 方法 | `bool AddEnergy(TActorId actorId, double delta)` | 为已注册单位增减行动能量（可用于拉条/推条效果）。 返回：单位存在并更新成功返回 `true`。 |
| 方法 | `bool AdvanceToNextActor(out TActorId readyActor, out double elapsedUnits)` | 推进时钟至下一个达到 `ActionClock<T>.ActionThreshold` 的单位，扣除其一次行动阈值能量并输出该单位与本次流逝的时间单位。 同帧并列达标时按较高剩余能量优先、其次按注册先后顺序确定性决胜。 返回：找到可行动单位返回 `true`；无单位或全部未达标且速度为 0 返回 `false`。 |
| 方法 | `bool SetSpeed(TActorId actorId, double speed)` | 修改已注册单位的速度。 返回：单位存在并更新成功返回 `true`。 |
| 方法 | `bool Unregister(TActorId actorId)` | 移除指定行动单位。 返回：原本存在并成功移除返回 `true`。 |
| 方法 | `double GetEnergy(TActorId actorId)` | 获取指定单位当前能量；未注册时返回 `0`。 返回：当前能量值。 |
| 方法 | `int PeekTurnOrder(Span<TActorId> destination)` | 在不修改当前时钟状态的前提下，前瞻模拟并填充未来最多 `destination.Length` 次行动的单位序列。 稳态复用内部草稿缓冲，避免重复前瞻产生托管堆分配。 返回：实际写入的行动次数。 |
| 方法 | `void Register(TActorId actorId, double speed, double initialEnergy)` | 注册一个行动单位；若已存在则更新其速度与能量。 |
| 方法 | `void RestoreState(ReadOnlySpan<ActionClockActorState<TActorId>> states)` | 从快照恢复全部单位状态与决胜序号。 若快照中存在重复的单位标识，则按确定性末项覆盖规则去重，确保内部索引与列表保持一对一映射； 所有条目会在修改当前状态前完成校验。 |

### `ActionClockActorState<TActorId>` {#type-gframework-gameplay-timing-actionclockactorstate-1}

`public readonly struct ActionClockActorState<TActorId>`

`ActionClock<T>` 中单个行动单位的可序列化状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActionClockActorState(TActorId ActorId, double Speed, double Energy, long Order)` | `ActionClock<T>` 中单个行动单位的可序列化状态快照。 |
| 属性 | `double Energy { get; init; }` | 当前已累计的行动值。 |
| 属性 | `double Speed { get; init; }` | 单位速度（每时间单位获得的行动值）。 |
| 属性 | `long Order { get; init; }` | 确定性平局决胜序号。 |
| 属性 | `TActorId ActorId { get; init; }` | 行动单位标识。 |

### `CooldownSet<TKey>` {#type-gframework-gameplay-timing-cooldownset-1}

`public sealed class CooldownSet<TKey>`

纯 C# 确定性冷却集合管理器：统一管理技能、动作或交互冷却的启动、延长、缩减、进度查询、批量步进与快照恢复。

> 该类型不提供内部锁，约定在所属模拟会话线程驱动；稳态 `CooldownSet<T>.Tick(double, ICollection<T>)` 复用内部列表，不产生托管堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CooldownSet(IEqualityComparer<TKey>? comparer)` | 纯 C# 确定性冷却集合管理器：统一管理技能、动作或交互冷却的启动、延长、缩减、进度查询、批量步进与快照恢复。 |
| 属性 | `int ActiveCount { get; }` | 获取当前仍在冷却中的条目数量。 |
| 方法 | `bool Clear(TKey key)` | 立即清除指定键的冷却。 返回：原本处于冷却中并被移除返回 `true`。 |
| 方法 | `bool IsReady(TKey key)` | 判断指定键是否已就绪（无活动冷却）。 返回：未在冷却中返回 `true`。 |
| 方法 | `bool Reduce(TKey key, double deltaSeconds)` | 缩减指定键的剩余冷却时间；减至 0 或以下时自动移除冷却。 返回：若该冷却因此次缩减而就绪则返回 `true`。 |
| 方法 | `CooldownSnapshot<TKey>[] CaptureState()` | 导出全部活动冷却的可序列化快照。 返回：冷却快照数组。 |
| 方法 | `double GetNormalizedProgress(TKey key)` | 获取指定键的归一化冷却完成进度（`0` 表示刚开始冷却，`1` 表示已完全就绪）。 返回：位于 `[0, 1]` 的进度值。 |
| 方法 | `double GetRemaining(TKey key)` | 获取指定键的当前剩余冷却秒数；已就绪时返回 `0`。 返回：剩余秒数。 |
| 方法 | `int Tick(double deltaSeconds, ICollection<TKey>? expiredKeys)` | 推进全部活动冷却并返回本次到期的冷却数量。 返回：本次步进中到期的冷却条目数量。 |
| 方法 | `void ClearAll()` | 清空全部活动冷却。 |
| 方法 | `void RestoreState(ReadOnlySpan<CooldownSnapshot<TKey>> snapshots)` | 从先前导出的冷却快照恢复全部活动冷却状态。 |
| 方法 | `void Start(TKey key, double durationSeconds)` | 启动或重置指定键的冷却时长；若 `durationSeconds` 小于等于 0 则立即清除该冷却。 |
| 方法 | `void StartOrExtend(TKey key, double durationSeconds)` | 仅当新冷却时长大于当前剩余冷却时更新，避免短冷却覆盖长冷却。 |

### `CooldownSnapshot<TKey>` {#type-gframework-gameplay-timing-cooldownsnapshot-1}

`public readonly struct CooldownSnapshot<TKey>`

单个冷却条目的可序列化快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CooldownSnapshot(TKey Key, double RemainingSeconds, double TotalSeconds)` | 单个冷却条目的可序列化快照。 |
| 属性 | `double RemainingSeconds { get; init; }` | 当前剩余冷却秒数。 |
| 属性 | `double TotalSeconds { get; init; }` | 本轮冷却初始总秒数（用于 UI 进度条计算）。 |
| 属性 | `TKey Key { get; init; }` | 冷却键。 |

### `CoyoteTime` {#type-gframework-gameplay-timing-coyotetime}

`public sealed class CoyoteTime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoyoteTime(double duration, bool initiallyGrounded)` | — |
| 属性 | `bool CanTrigger { get; }` | — |
| 属性 | `bool IsGrounded { get; }` | — |
| 属性 | `double Duration { get; }` | — |
| 属性 | `double RemainingTime { get; }` | — |
| 方法 | `bool TryConsume()` | — |
| 方法 | `void Advance(double deltaSeconds)` | — |
| 方法 | `void LeaveGround()` | — |
| 方法 | `void MarkGrounded()` | — |
| 方法 | `void Reset()` | — |

### `FixedTimestepClock` {#type-gframework-gameplay-timing-fixedtimestepclock}

`public sealed class FixedTimestepClock`

提供确定性的固定步长模拟时钟累加器，支持单次推进步数上限、时间倍率、暂停与状态重置。

> 该类型不依赖任何引擎主循环，适用于纯 C# 领域模拟会话将可变帧时间稳定切片为固定逻辑步长。 当单次推进累积时间超过 `FixedTimestepClock.MaxStepsPerAdvance` 允许的最大步数时，剩余溢出时间将被丢弃， 除非显式指定其它积压策略。以此限制卡顿后的工作量并保持插值因子 `FixedTimestepClock.InterpolationAlpha` 处于合法区间。 该类型不提供内部锁，应由所属模拟会话在同一线程或外层同步边界内驱动。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FixedTimestepClock(double stepSeconds, int maxStepsPerAdvance)` | 初始化固定步长时钟实例。 |
| 构造函数 | `FixedTimestepClock(FixedTimestepOptions options)` | 使用指定的输入、精度与积压策略创建时钟。 |
| 属性 | `bool IsPaused { get; set; }` | 获取或设置一个值，指示时钟是否处于暂停状态。 |
| 属性 | `double Accumulator { get; }` | 获取当前尚未消费的累积余量时间（秒）。 |
| 属性 | `double ElapsedSimulationSeconds { get; }` | 获取累计已推进的模拟时间（秒）。 |
| 属性 | `double InterpolationAlpha { get; }` | 获取当前渲染插值比例（位于 [0, 1] 区间）。 |
| 属性 | `double StepSeconds { get; }` | 获取单个固定模拟步长的持续时间（秒）。 |
| 属性 | `double TimeScale { get; set; }` | 获取或设置模拟时间倍率（必须为非负有限数值，默认 1.0）。 |
| 属性 | `int MaxStepsPerAdvance { get; }` | 获取单次推进允许执行的最大追帧步数。 |
| 属性 | `long TotalSteps { get; }` | 获取自创建或上次重置以来累计执行的固定步数。 |
| 方法 | `double StepOnce()` | 确定性推进单个固定逻辑步并递增 `FixedTimestepClock.TotalSteps`（不受 `FixedTimestepClock.IsPaused` 与 `FixedTimestepClock.TimeScale` 影响，也不修改未消费余量 `FixedTimestepClock.Accumulator`）， 适用于逐帧调试、无头测试步进与暂停态单步回放。 返回：本次推进的固定步长 `FixedTimestepClock.StepSeconds`。 |
| 方法 | `FixedTimestepState CaptureState()` | 捕获包括暂停、倍率及完整积压时间的运行状态。 返回：当前步长、步数、余量、暂停和倍率的副本。 |
| 方法 | `int Advance(double deltaSeconds)` | 按给定帧耗时推进时钟，并返回本次应当执行的固定步数。 返回：本次推进消费的固定步数。 |
| 方法 | `int Advance(double deltaSeconds, Action<double> onStep)` | 逐步回调；暂停时保留余量。 返回：实际执行的步数，含中止时已消费的一步。 |
| 方法 | `int Advance(double deltaSeconds, Action<double> onStep, int maxStepsOverride)` | 使用单帧覆写步数上限逐步回调；暂停时保留余量。 返回：实际执行的步数。 |
| 方法 | `int Advance(double deltaSeconds, int maxStepsOverride)` | 使用单帧覆写步数上限推进时钟（适用于动态降帧或追帧限流场景），返回本次应当执行的固定步数。 返回：本次推进消费的固定步数。 |
| 方法 | `int AdvanceWhile(double deltaSeconds, Func<double, bool> onStep)` | 执行每个固定步。回调返回 false 时停止本帧并保留积压。 返回：实际执行的步数，含中止时已消费的一步。 |
| 方法 | `int AdvanceWhile(double deltaSeconds, Func<double, bool> onStep, int maxStepsOverride)` | 使用单帧覆写步数上限执行每个固定步；回调返回 false 时停止本帧并保留积压。 返回：实际执行的步数。 |
| 方法 | `void Reset(long totalSteps, double accumulator)` | 重置累计步数与余量时间，适用于开局初始化或读取断点存档后恢复时钟状态。 |
| 方法 | `void RestoreState(FixedTimestepState state)` | 还原步长一致的时钟。允许暂停时积压多个完整步长。 |
| 方法 | `void StepOnce(Action<double> onStep)` | 确定性推进单个固定逻辑步、递增 `FixedTimestepClock.TotalSteps` 并向 `onStep` 派发 `FixedTimestepClock.StepSeconds`。 |

### `FixedTimestepOptions` {#type-gframework-gameplay-timing-fixedtimestepoptions}

`public sealed class FixedTimestepOptions`

固定步长模拟的不可变参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FixedTimestepOptions()` | — |
| 属性 | `bool DrainOnZeroDelta { get; init; }` | 是否允许零时长输入消费已有积压。 |
| 属性 | `double MaxDeltaSeconds { get; init; }` | 应用时间倍率之前的帧时长上限。 |
| 属性 | `double StepSeconds { get; init; }` | 每步模拟秒数。 |
| 属性 | `double ToleranceSeconds { get; init; }` | 额外允许的边界误差，单位为秒。 |
| 属性 | `FixedTimestepOverflow Overflow { get; init; }` | 积压处理策略。 |
| 属性 | `int MaxStepsPerAdvance { get; init; }` | 单帧追帧上限。 |

### `FixedTimestepOverflow` {#type-gframework-gameplay-timing-fixedtimestepoverflow}

`public enum FixedTimestepOverflow`

达到单帧追帧限制时的剩余时间策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ClampBeforeAdvance` | 在推进前将总时间限制为本帧可执行的时长。 |
| 字段 | `DropOverflow` | 余量不足一个步长时保留，否则全部丢弃。 |
| 字段 | `KeepOneStep` | 最多保留一个步长。 |

### `FixedTimestepState` {#type-gframework-gameplay-timing-fixedtimestepstate}

`public readonly struct FixedTimestepState`

固定步时钟的运行快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FixedTimestepState(long TotalSteps, double Accumulator, double TimeScale, bool IsPaused, double StepSeconds)` | 固定步时钟的运行快照。 |
| 属性 | `bool IsPaused { get; init; }` | 是否暂停。 |
| 属性 | `double Accumulator { get; init; }` | 未消费时长（秒）。 |
| 属性 | `double StepSeconds { get; init; }` | 每步时长（秒）。 |
| 属性 | `double TimeScale { get; init; }` | 非负时间倍率。 |
| 属性 | `long TotalSteps { get; init; }` | 已执行步数。 |

### `InputBuffer` {#type-gframework-gameplay-timing-inputbuffer}

`public sealed class InputBuffer`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBuffer(double defaultDurationSeconds, IEqualityComparer<string>? comparer)` | — |
| 构造函数 | `InputBuffer(IEqualityComparer<string>? comparer)` | — |
| 属性 | `double DefaultDurationSeconds { get; }` | — |
| 属性 | `int BufferedCount { get; }` | — |
| 方法 | `bool Clear(string action)` | 继承自基类或接口文档。 |
| 方法 | `bool HasBuffered(string action)` | 继承自基类或接口文档。 |
| 方法 | `bool TryConsume(string action)` | 继承自基类或接口文档。 |
| 方法 | `double GetRemaining(string action)` | 继承自基类或接口文档。 |
| 方法 | `int Advance(double deltaSeconds)` | 继承自基类或接口文档。 |
| 方法 | `void Buffer(string action)` | 继承自基类或接口文档。 |
| 方法 | `void Buffer(string action, double durationSeconds)` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | 继承自基类或接口文档。 |

### `InputBuffer<TAction>` {#type-gframework-gameplay-timing-inputbuffer-1}

`public sealed class InputBuffer<TAction>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBuffer(double defaultDurationSeconds, IEqualityComparer<TAction>? comparer)` | — |
| 构造函数 | `InputBuffer(IEqualityComparer<TAction>? comparer)` | — |
| 属性 | `double DefaultDurationSeconds { get; }` | — |
| 属性 | `int BufferedCount { get; }` | — |
| 方法 | `bool Clear(TAction action)` | — |
| 方法 | `bool HasBuffered(TAction action)` | — |
| 方法 | `bool TryConsume(TAction action)` | — |
| 方法 | `double GetRemaining(TAction action)` | — |
| 方法 | `int Advance(double deltaSeconds)` | — |
| 方法 | `void Buffer(TAction action)` | — |
| 方法 | `void Buffer(TAction action, double durationSeconds)` | — |
| 方法 | `void Clear()` | — |

### `TimedEffectSlot<TKey, TMetadata>` {#type-gframework-gameplay-timing-timedeffectslot-2}

`public struct TimedEffectSlot<TKey, TMetadata>`

面向小规模实体状态列表（典型 `N <= 8`）的无字典轻量值类型定时状态槽， 配合 `TimedEffectStepper` 实现零字典与稳态零堆分配的确定性状态步进。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimedEffectSlot(TKey key, int stacks, int maxStacks, double remainingSeconds, double intervalSeconds, double intervalAccumulatorSeconds, TMetadata metadata, bool decayStacksOnTick, int minStacksAfterDecay, long instanceId)` | 面向小规模实体状态列表（典型 `N <= 8`）的无字典轻量值类型定时状态槽， 配合 `TimedEffectStepper` 实现零字典与稳态零堆分配的确定性状态步进。 |
| 属性 | `bool DecayStacksOnTick { get; set; }` | 获取或设置是否在每次周期触发后自动衰减 1 层叠加层数。 |
| 属性 | `double IntervalAccumulatorSeconds { get; set; }` | 获取或设置当前周期触发已累计秒数。 |
| 属性 | `double IntervalSeconds { get; set; }` | 获取或设置周期触发间隔秒数（0 表示非周期效果）。 |
| 属性 | `double RemainingSeconds { get; set; }` | 获取或设置当前剩余持续秒数。 |
| 属性 | `int MaxStacks { get; set; }` | 获取或设置允许的最大叠加层数。 |
| 属性 | `int MinStacksAfterDecay { get; set; }` | 获取或设置启用 `TimedEffectSlot<T1, T2>.DecayStacksOnTick` 后允许衰减到的最低保留层数下限。 |
| 属性 | `int Stacks { get; set; }` | 获取或设置当前叠加层数。 |
| 属性 | `long InstanceId { get; set; }` | 获取或设置效果实例代际标识，用于在回调期间原地替换同名效果时区分新旧实例。 |
| 属性 | `TKey Key { get; set; }` | 获取或设置状态效果唯一键。 |
| 属性 | `TMetadata Metadata { get; set; }` | 获取或设置附着于该效果的强类型元数据载荷。 |
| 方法 | `TimedEffectSnapshot<TKey, TMetadata> ToSnapshot()` | 将当前状态槽转换为不可变可序列化快照。 返回：对应的 `TimedEffectSnapshot<T1, T2>`。 |

### `TimedEffectSnapshot<TKey, TMetadata>` {#type-gframework-gameplay-timing-timedeffectsnapshot-2}

`public readonly struct TimedEffectSnapshot<TKey, TMetadata>`

携带强类型元数据载荷的单个定时状态效果可序列化快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimedEffectSnapshot(TKey Key, int Stacks, int MaxStacks, double RemainingSeconds, double IntervalSeconds, double IntervalAccumulatorSeconds, TMetadata Metadata)` | 携带强类型元数据载荷的单个定时状态效果可序列化快照。 |
| 属性 | `bool DecayStacksOnTick { get; init; }` | 获取或设置是否在每次周期触发后自动衰减 1 层叠加层数。 |
| 属性 | `double IntervalAccumulatorSeconds { get; init; }` | 当前周期触发已累计秒数。 |
| 属性 | `double IntervalSeconds { get; init; }` | 周期触发间隔秒数；0 表示无周期回调。 |
| 属性 | `double RemainingSeconds { get; init; }` | 当前剩余持续秒数。 |
| 属性 | `int MaxStacks { get; init; }` | 允许的最大层数。 |
| 属性 | `int MinStacksAfterDecay { get; init; }` | 获取或设置启用 `TimedEffectSnapshot<T1, T2>.DecayStacksOnTick` 后允许衰减到的最低保留层数（默认 `0` 表示衰减至 0 时提前移除； 设为正整数时衰减至该下限后保持存活直至持续时间到期）。 |
| 属性 | `int Stacks { get; init; }` | 当前叠加层数。 |
| 属性 | `TKey Key { get; init; }` | 效果唯一键。 |
| 属性 | `TMetadata Metadata { get; init; }` | 附着于该效果的元数据载荷。 |

### `TimedEffectSnapshot<TKey>` {#type-gframework-gameplay-timing-timedeffectsnapshot-1}

`public readonly struct TimedEffectSnapshot<TKey>`

单个定时状态效果的可序列化快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimedEffectSnapshot(TKey Key, int Stacks, int MaxStacks, double RemainingSeconds, double IntervalSeconds, double IntervalAccumulatorSeconds)` | 单个定时状态效果的可序列化快照。 |
| 属性 | `bool DecayStacksOnTick { get; init; }` | 获取或设置是否在每次周期触发后自动衰减 1 层叠加层数。 |
| 属性 | `double IntervalAccumulatorSeconds { get; init; }` | 当前周期触发已累计秒数。 |
| 属性 | `double IntervalSeconds { get; init; }` | 周期触发间隔秒数；0 表示无周期回调。 |
| 属性 | `double RemainingSeconds { get; init; }` | 当前剩余持续秒数。 |
| 属性 | `int MaxStacks { get; init; }` | 允许的最大层数。 |
| 属性 | `int MinStacksAfterDecay { get; init; }` | 获取或设置启用 `TimedEffectSnapshot<T>.DecayStacksOnTick` 后允许衰减到的最低保留层数（默认 `0` 表示衰减至 0 时提前移除； 设为正整数如 `1` 时衰减至该下限后停止继续扣减，仅在剩余持续时间归零或显式移除时结束）。 |
| 属性 | `int Stacks { get; init; }` | 当前叠加层数。 |
| 属性 | `TKey Key { get; init; }` | 效果唯一键。 |

### `TimedEffectStackPolicy` {#type-gframework-gameplay-timing-timedeffectstackpolicy}

`public enum TimedEffectStackPolicy`

定义同名定时状态效果（Buff / Debuff / DoT）重复施加时的叠加与续期策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AddStackAndRefresh` | 叠加层数（受上限约束）并刷新剩余持续时间。 |
| 字段 | `DecayStacksOnTick` | 叠加层数并刷新持续时间，且在每次周期触发后自动衰减 1 层（层数归零时提前移除并触发过期回调）。 |
| 字段 | `ExtendDuration` | 在原剩余持续时间基础上累加新施加时长。 |
| 字段 | `RefreshDuration` | 保留原有层数并将剩余持续时间刷新为新施加时长与剩余时长的较大值。 |
| 字段 | `Replace` | 以新施加参数直接替换原有层数与持续时间。 |

### `TimedEffectStepper` {#type-gframework-gameplay-timing-timedeffectstepper}

`public static class TimedEffectStepper`

面向小规模实体状态列表（典型 `N <= 8`）的无字典、无状态确定性状态步进算法： 直接操作调用方持有的 `List<T>`（元素为值类型 `TimedEffectSlot<T1, T2>`）， 在数量不超过 16 时使用栈内联键快照缓冲实现严格 0 字节托管堆分配，并原生安全支持周期/过期回调期间对列表的原地增删改。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool Remove<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, TKey key, IEqualityComparer<TKey>? comparer)` | 从状态列表中按 swap-back 方式移除指定效果键（不保留列表尾部顺序，零额外分配）。 返回：原本存在并成功移除返回 `true`。 |
| 方法 | `int FindIndex<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, TKey key, IEqualityComparer<TKey>? comparer)` | 在状态列表中线性查找指定键的索引；未找到返回 `-1`。 返回：命中索引或 `-1`。 |
| 方法 | `int Tick<TKey, TMetadata, TState>(List<TimedEffectSlot<TKey, TMetadata>> slots, double deltaSeconds, TState state, Action<TKey, int, TMetadata, TState>? onPeriodicTick, Action<TKey, TMetadata, TState>? onExpired, IEqualityComparer<TKey>? comparer)` | 使用显式状态上下文无闭包、无字典、零堆分配地推进实体状态列表， 并原生安全支持周期/过期回调期间对 `slots` 的原地增删改。 返回：本次步进中过期的效果数量。 |
| 方法 | `int Tick<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, double deltaSeconds, Action<TKey, int, TMetadata>? onPeriodicTick, Action<TKey, TMetadata>? onExpired, IEqualityComparer<TKey>? comparer)` | 无字典、零堆分配地推进实体状态列表，并安全支持回调期间对 `slots` 的原地增删改。 返回：本次步进中过期的效果数量。 |
| 方法 | `void Apply<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, TKey key, double durationSeconds, TMetadata metadata, ref long nextInstanceId, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds, int minStacksAfterDecay, bool updateMetadataOnRefresh, IEqualityComparer<TKey>? comparer)` | 向无字典状态列表施加或刷新指定状态效果。 |
| 字段 | `const double MinimumIntervalSeconds` | 周期触发效果允许的最小正间隔秒数（1 微秒），与 `TimedEffectTracker<T>.MinimumIntervalSeconds` 对齐。 |

### `TimedEffectTracker<TKey, TMetadata>` {#type-gframework-gameplay-timing-timedeffecttracker-2}

`public sealed class TimedEffectTracker<TKey, TMetadata>`

携带强类型元数据载荷的纯 C# 确定性定时状态效果追踪器： 将来源实体、技能参数或效果载荷内联保存在连续条目结构中，支持叠加策略、周期衰减最低保留层数下限、 零分配稳态 `TimedEffectTracker<T1, T2>.Tick(double, Action<T, int, T2>, Action<T, T2>)` 派发与无损快照恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimedEffectTracker(IEqualityComparer<TKey>? comparer)` | 携带强类型元数据载荷的纯 C# 确定性定时状态效果追踪器： 将来源实体、技能参数或效果载荷内联保存在连续条目结构中，支持叠加策略、周期衰减最低保留层数下限、 零分配稳态 `TimedEffectTracker<T1, T2>.Tick(double, Action<T, int, T2>, Action<T, T2>)` 派发与无损快照恢复。 |
| 属性 | `int ActiveCount { get; }` | 获取当前生效中的状态效果数量。 |
| 方法 | `bool HasEffect(TKey key)` | 判断指定状态效果当前是否处于激活状态。 返回：处于激活状态返回 `true`。 |
| 方法 | `bool Remove(TKey key)` | 主动移除指定状态效果。 返回：原本存在并成功移除返回 `true`。 |
| 方法 | `bool TryAdjustStacks(TKey key, int delta)` | 动态增减已激活状态效果的叠加层数；若扣减后层数不大于 `0` 则立即移除该状态效果。 返回：目标效果存在并完成调整返回 `true`。 |
| 方法 | `bool TryAdjustStacks(TKey key, int delta, out int resultingStacks)` | 动态增减已激活状态效果的叠加层数并输出调整后的剩余层数。 返回：目标效果存在并完成调整返回 `true`。 |
| 方法 | `bool TryGetMetadata(TKey key, out TMetadata metadata)` | 尝试获取指定活动状态效果附着的元数据。 返回：效果处于激活状态返回 `true`。 |
| 方法 | `bool TrySetMetadata(TKey key, TMetadata metadata)` | 就地更新指定活动状态效果的元数据而不重置其层数、持续时间或周期计时。 返回：目标效果存在并完成更新返回 `true`。 |
| 方法 | `double GetRemaining(TKey key)` | 获取指定状态效果的剩余持续秒数；不存在时返回 `0`。 返回：剩余秒数。 |
| 方法 | `int CopyActiveTo(Span<TimedEffectSnapshot<TKey, TMetadata>> destination)` | 零堆分配地将当前活动状态效果快照（含元数据）复制到调用方提供的目标切片（写满即停止）。 返回：实际写入 `destination` 的快照数量。 |
| 方法 | `int GetMinStacksAfterDecay(TKey key)` | 获取指定状态效果的周期衰减最低保留层数下限；不存在或未设置时返回 `0`。 返回：最低保留层数下限。 |
| 方法 | `int GetStacks(TKey key)` | 获取指定状态效果的当前叠加层数；不存在时返回 `0`。 返回：当前层数。 |
| 方法 | `int Tick(double deltaSeconds, Action<TKey, int, TMetadata>? onPeriodicTick, Action<TKey, TMetadata>? onExpired)` | 推进全部活动状态效果，并在适当时机派发携带元数据的周期触发与过期回调。 稳态非重入调用复用内部键快照缓冲，不产生托管堆分配。 返回：本次步进中过期的效果数量。 |
| 方法 | `TimedEffectSnapshot<TKey, TMetadata>[] CaptureState()` | 导出当前全部活动状态效果的可序列化快照（含元数据与衰减下限）。 返回：状态效果快照数组。 |
| 方法 | `TMetadata? GetMetadataOrDefault(TKey key)` | 获取指定活动状态效果的元数据；不存在时返回 `TMetadata` 的默认值。 返回：元数据载荷或默认值。 |
| 方法 | `void Apply(TKey key, double durationSeconds, TMetadata metadata, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds, int minStacksAfterDecay, bool updateMetadataOnRefresh)` | 施加或刷新指定状态效果并附着强类型元数据。 |
| 方法 | `void Clear()` | 清空全部状态效果。 |
| 方法 | `void ForEachActive<TState>(Action<TimedEffectSnapshot<TKey, TMetadata>, TState> visitor, TState state)` | 零堆分配地遍历全部当前活动状态效果（含元数据）并回调 `visitor`。 遍历期间禁止对当前追踪器执行任何修改（如施加、移除、调层、改元数据、清空、步进或恢复快照）， 否则将通过版本守卫立即抛出 `InvalidOperationException`。 |
| 方法 | `void RestoreState(ReadOnlySpan<TimedEffectSnapshot<TKey, TMetadata>> snapshots)` | 从快照无损恢复全部活动状态效果与元数据载荷（重复键按末项覆盖去重）。 |
| 字段 | `const double MinimumIntervalSeconds` | 周期触发效果允许的最小正间隔秒数（1 微秒），防止极小间隔在浮点容差下无限触发。 |

### `TimedEffectTracker<TKey>` {#type-gframework-gameplay-timing-timedeffecttracker-1}

`public sealed class TimedEffectTracker<TKey>`

纯 C# 确定性定时状态效果追踪器：支持叠加策略、最大层数钳制、周期性 DoT/HoT 触发回调、过期通知与无损快照恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimedEffectTracker(IEqualityComparer<TKey>? comparer)` | 纯 C# 确定性定时状态效果追踪器：支持叠加策略、最大层数钳制、周期性 DoT/HoT 触发回调、过期通知与无损快照恢复。 |
| 属性 | `int ActiveCount { get; }` | 获取当前生效中的状态效果数量。 |
| 方法 | `bool HasEffect(TKey key)` | 判断指定状态效果当前是否处于激活状态。 返回：处于激活状态返回 `true`。 |
| 方法 | `bool Remove(TKey key)` | 主动移除指定状态效果。 返回：原本存在并成功移除返回 `true`。 |
| 方法 | `bool TryAdjustStacks(TKey key, int delta)` | 动态增减已激活状态效果的叠加层数：正增量受 `MaxStacks` 上限约束； 若扣减后层数不大于 `0` 则立即移除该状态效果。 返回：目标效果存在并完成调整返回 `true`；效果不存在返回 `false`。 |
| 方法 | `bool TryAdjustStacks(TKey key, int delta, out int resultingStacks)` | 动态增减已激活状态效果的叠加层数并输出调整后的剩余层数；若扣减后层数不大于 `0` 则立即移除该效果并输出 `0`。 返回：目标效果存在并完成调整返回 `true`；效果不存在返回 `false`。 |
| 方法 | `double GetRemaining(TKey key)` | 获取指定状态效果的剩余持续秒数；不存在时返回 `0`。 返回：剩余秒数。 |
| 方法 | `int CopyActiveTo(Span<TimedEffectSnapshot<TKey>> destination)` | 零堆分配地将当前活动状态效果快照复制到调用方提供的目标切片（写满即停止）。 返回：实际写入 `destination` 的快照数量。 |
| 方法 | `int GetMinStacksAfterDecay(TKey key)` | 获取指定状态效果的周期衰减最低保留层数下限；不存在或未设置时返回 `0`。 返回：最低保留层数下限。 |
| 方法 | `int GetStacks(TKey key)` | 获取指定状态效果的当前叠加层数；不存在时返回 `0`。 返回：当前层数。 |
| 方法 | `int Tick(double deltaSeconds, Action<TKey, int>? onPeriodicTick, Action<TKey>? onExpired)` | 推进全部活动状态效果，并在适当时机派发周期触发与过期回调。 稳态非重入调用复用内部键快照缓冲，不产生托管堆分配。 返回：本次步进中过期的效果数量。 |
| 方法 | `TimedEffectSnapshot<TKey>[] CaptureState()` | 导出当前全部活动状态效果的可序列化快照。 返回：状态效果快照数组。 |
| 方法 | `void Apply(TKey key, double durationSeconds, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds)` | 施加或刷新指定状态效果。 |
| 方法 | `void Apply(TKey key, double durationSeconds, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds, int minStacksAfterDecay)` | 施加或刷新指定状态效果，并支持配置周期衰减最低保留层数下限（如中毒衰减至 1 层后保持直至到期）。 |
| 方法 | `void Clear()` | 清空全部状态效果。 |
| 方法 | `void ForEachActive<TState>(Action<TimedEffectSnapshot<TKey>, TState> visitor, TState state)` | 零堆分配地遍历全部当前活动状态效果并回调 `visitor`。 遍历期间禁止对当前追踪器执行任何修改（如施加、移除、调层、清空、步进或恢复快照）， 否则将通过版本守卫立即抛出 `InvalidOperationException`。 |
| 方法 | `void RestoreState(ReadOnlySpan<TimedEffectSnapshot<TKey>> snapshots)` | 从快照恢复全部活动状态效果。 若快照中存在重复键，则按确定性末项覆盖规则去重，确保内部索引与列表始终保持一对一映射； 任何空键都会在修改当前状态前被拒绝。 |
| 字段 | `const double MinimumIntervalSeconds` | 周期触发效果允许的最小正间隔秒数（1 微秒），防止极小间隔在浮点容差下无限触发。 |
