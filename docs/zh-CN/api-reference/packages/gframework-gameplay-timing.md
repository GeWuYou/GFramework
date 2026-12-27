---
title: "GFramework.Gameplay.Timing API 参考"
description: "GeWuYou.GFramework.Gameplay.Timing 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Gameplay.Timing"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Timing API 参考 {#overview}

Fixed timing and deterministic simulation steps.

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Gameplay.Timing` |
| 程序集 | `GFramework.Gameplay.Timing` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 14 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Core.Time`](#ns-gframework-core-time) | 14 |

## `GFramework.Core.Time` {#ns-gframework-core-time}

### `ActionClock<TActorId>` {#type-gframework-core-time-actionclock-1}

确定性回合制 / ATB 能量条行动时钟调度器： 各单位按自身 `Speed` 积累能量至 `ActionClock<T>.ActionThreshold` 后触发行动， 支持平局确定性决胜、行动顺序前瞻预览（`ActionClock<T>.PeekTurnOrder(Span<T>)`）与无损状态快照恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActionClock(double actionThreshold, IEqualityComparer<TActorId> comparer)` | 使用指定行动阈值初始化行动时钟。 |
| 属性 | `ActionThreshold` | 获取单次行动所需的能量阈值。 |
| 属性 | `ActorCount` | 获取当前已注册的行动单位数量。 |
| 方法 | `AddEnergy(TActorId actorId, double delta)` | 为已注册单位增减行动能量（可用于拉条/推条效果）。 返回：单位存在并更新成功返回 `true`。 |
| 方法 | `AdvanceToNextActor(ref TActorId readyActor, ref double elapsedUnits)` | 推进时钟至下一个达到 `ActionClock<T>.ActionThreshold` 的单位，扣除其一次行动阈值能量并输出该单位与本次流逝的时间单位。 同帧并列达标时按较高剩余能量优先、其次按注册先后顺序确定性决胜。 返回：找到可行动单位返回 `true`；无单位或全部未达标且速度为 0 返回 `false`。 |
| 方法 | `CaptureState()` | 导出当前所有单位状态的可序列化快照。 返回：按内部顺序排列的单位状态数组。 |
| 方法 | `GetEnergy(TActorId actorId)` | 获取指定单位当前能量；未注册时返回 `0`。 返回：当前能量值。 |
| 方法 | `IsBetterCandidate(ActorEntry, double, ActorEntry, double)` | 使用严格可传递的字典序比较两个候选单位： 先按精确所需推进时间升序；当双方均已达标（所需时间为 `0`）时按当前能量降序； 最终按单调决胜序号 `Order` 升序确定性决胜。 |
| 方法 | `PeekTurnOrder(Span<TActorId> destination)` | 在不修改当前时钟状态的前提下，前瞻模拟并填充未来最多 `destination.Length` 次行动的单位序列。 稳态复用内部草稿缓冲，避免重复前瞻产生托管堆分配。 返回：实际写入的行动次数。 |
| 方法 | `Register(TActorId actorId, double speed, double initialEnergy)` | 注册一个行动单位；若已存在则更新其速度与能量。 |
| 方法 | `RestoreState(ReadOnlySpan<ActionClockActorState<TActorId>> states)` | 从快照恢复全部单位状态与决胜序号。 若快照中存在重复的单位标识，则按确定性末项覆盖规则去重，确保内部索引与列表保持一对一映射； 所有条目会在修改当前状态前完成校验。 |
| 方法 | `SetSpeed(TActorId actorId, double speed)` | 修改已注册单位的速度。 返回：单位存在并更新成功返回 `true`。 |
| 方法 | `Unregister(TActorId actorId)` | 移除指定行动单位。 返回：原本存在并成功移除返回 `true`。 |

### `ActionClockActorState<TActorId>` {#type-gframework-core-time-actionclockactorstate-1}

`ActionClock<T>` 中单个行动单位的可序列化状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActionClockActorState(TActorId ActorId, double Speed, double Energy, long Order)` | `ActionClock<T>` 中单个行动单位的可序列化状态快照。 |
| 属性 | `ActorId` | 行动单位标识。 |
| 属性 | `Energy` | 当前已累计的行动值。 |
| 属性 | `Order` | 确定性平局决胜序号。 |
| 属性 | `Speed` | 单位速度（每时间单位获得的行动值）。 |

### `CooldownSet<TKey>` {#type-gframework-core-time-cooldownset-1}

纯 C# 确定性冷却集合管理器：统一管理技能、动作或交互冷却的启动、延长、缩减、进度查询、批量步进与快照恢复。

> 该类型不提供内部锁，约定在所属模拟会话线程驱动；稳态 `CooldownSet<T>.Tick(double, ICollection<T>)` 复用内部列表，不产生托管堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CooldownSet(IEqualityComparer<TKey> comparer)` | 纯 C# 确定性冷却集合管理器：统一管理技能、动作或交互冷却的启动、延长、缩减、进度查询、批量步进与快照恢复。 |
| 属性 | `ActiveCount` | 获取当前仍在冷却中的条目数量。 |
| 方法 | `CaptureState()` | 导出全部活动冷却的可序列化快照。 返回：冷却快照数组。 |
| 方法 | `Clear(TKey key)` | 立即清除指定键的冷却。 返回：原本处于冷却中并被移除返回 `true`。 |
| 方法 | `ClearAll()` | 清空全部活动冷却。 |
| 方法 | `GetNormalizedProgress(TKey key)` | 获取指定键的归一化冷却完成进度（`0` 表示刚开始冷却，`1` 表示已完全就绪）。 返回：位于 `[0, 1]` 的进度值。 |
| 方法 | `GetRemaining(TKey key)` | 获取指定键的当前剩余冷却秒数；已就绪时返回 `0`。 返回：剩余秒数。 |
| 方法 | `IsReady(TKey key)` | 判断指定键是否已就绪（无活动冷却）。 返回：未在冷却中返回 `true`。 |
| 方法 | `Reduce(TKey key, double deltaSeconds)` | 缩减指定键的剩余冷却时间；减至 0 或以下时自动移除冷却。 返回：若该冷却因此次缩减而就绪则返回 `true`。 |
| 方法 | `RestoreState(ReadOnlySpan<CooldownSnapshot<TKey>> snapshots)` | 从先前导出的冷却快照恢复全部活动冷却状态。 |
| 方法 | `Start(TKey key, double durationSeconds)` | 启动或重置指定键的冷却时长；若 `durationSeconds` 小于等于 0 则立即清除该冷却。 |
| 方法 | `StartOrExtend(TKey key, double durationSeconds)` | 仅当新冷却时长大于当前剩余冷却时更新，避免短冷却覆盖长冷却。 |
| 方法 | `Tick(double deltaSeconds, ICollection<TKey> expiredKeys)` | 推进全部活动冷却并返回本次到期的冷却数量。 返回：本次步进中到期的冷却条目数量。 |

### `CooldownSnapshot<TKey>` {#type-gframework-core-time-cooldownsnapshot-1}

单个冷却条目的可序列化快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CooldownSnapshot(TKey Key, double RemainingSeconds, double TotalSeconds)` | 单个冷却条目的可序列化快照。 |
| 属性 | `Key` | 冷却键。 |
| 属性 | `RemainingSeconds` | 当前剩余冷却秒数。 |
| 属性 | `TotalSeconds` | 本轮冷却初始总秒数（用于 UI 进度条计算）。 |

### `CoyoteTime` {#type-gframework-core-time-coyotetime}

Tracks a grace ("coyote time") window immediately after leaving a grounded or valid state, allowing an action such as a jump to trigger cleanly just after stepping off a ledge while preventing double triggers.

> Calling `CoyoteTime.LeaveGround()` while already ungrounded does not reset `CoyoteTime.RemainingTime`. Calling `CoyoteTime.TryConsume()` closes the trigger/grace window until `CoyoteTime.MarkGrounded()` is called again (even if `CoyoteTime.LeaveGround()` occurs on a subsequent tick after consuming while grounded).

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoyoteTime(double duration, bool initiallyGrounded)` | Initializes a new `CoyoteTime` tracker with the specified grace window duration. |
| 属性 | `CanTrigger` | Gets a value indicating whether the action can currently trigger (either grounded and unconsumed, or within an active unconsumed grace window). |
| 属性 | `Duration` | Gets the configured grace window duration in seconds. |
| 属性 | `IsGrounded` | Gets a value indicating whether the actor is currently grounded. |
| 属性 | `RemainingTime` | Gets the remaining grace time in seconds (`CoyoteTime.Duration` while grounded and unconsumed, decaying to `0` after leaving ground or immediately upon consumption). |
| 方法 | `Advance(double deltaSeconds)` | Advances the grace window timer by `deltaSeconds` when ungrounded. |
| 方法 | `LeaveGround()` | Marks the actor as having left the ground. Transitioning from grounded to ungrounded starts the grace window unless the grounded cycle was already consumed; calling this while already ungrounded has no effect. |
| 方法 | `MarkGrounded()` | Marks the actor as grounded, re-arming the trigger state and refilling `CoyoteTime.RemainingTime`. |
| 方法 | `Reset()` | Resets all state to ungrounded with zero remaining grace time. |
| 方法 | `TryConsume()` | Attempts to consume the grounded or coyote grace window. On success, closes the window until `CoyoteTime.MarkGrounded()` is called again. 返回：`true` if `CoyoteTime.CanTrigger` was `true` and has been consumed; otherwise `false`. |

### `FixedTimestepClock` {#type-gframework-core-time-fixedtimestepclock}

提供确定性的固定步长模拟时钟累加器，支持单次推进步数上限、时间倍率、暂停与状态重置。

> 该类型不依赖任何引擎主循环，适用于纯 C# 领域模拟会话将可变帧时间稳定切片为固定逻辑步长。 当单次推进累积时间超过 `FixedTimestepClock.MaxStepsPerAdvance` 允许的最大步数时，剩余溢出时间将被丢弃， 除非显式指定其它积压策略。以此限制卡顿后的工作量并保持插值因子 `FixedTimestepClock.InterpolationAlpha` 处于合法区间。 该类型不提供内部锁，应由所属模拟会话在同一线程或外层同步边界内驱动。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FixedTimestepClock(double stepSeconds, int maxStepsPerAdvance)` | 初始化固定步长时钟实例。 |
| 构造函数 | `FixedTimestepClock(FixedTimestepOptions options)` | 使用指定的输入、精度与积压策略创建时钟。 |
| 属性 | `Accumulator` | 获取当前尚未消费的累积余量时间（秒）。 |
| 属性 | `ElapsedSimulationSeconds` | 获取累计已推进的模拟时间（秒）。 |
| 属性 | `InterpolationAlpha` | 获取当前渲染插值比例（位于 [0, 1] 区间）。 |
| 属性 | `IsPaused` | 获取或设置一个值，指示时钟是否处于暂停状态。 |
| 属性 | `MaxStepsPerAdvance` | 获取单次推进允许执行的最大追帧步数。 |
| 属性 | `StepSeconds` | 获取单个固定模拟步长的持续时间（秒）。 |
| 属性 | `TimeScale` | 获取或设置模拟时间倍率（必须为非负有限数值，默认 1.0）。 |
| 属性 | `TotalSteps` | 获取自创建或上次重置以来累计执行的固定步数。 |
| 方法 | `Advance(double deltaSeconds)` | 按给定帧耗时推进时钟，并返回本次应当执行的固定步数。 返回：本次推进消费的固定步数。 |
| 方法 | `Advance(double deltaSeconds, Action<double> onStep)` | 逐步回调；暂停时保留余量。 返回：实际执行的步数，含中止时已消费的一步。 |
| 方法 | `Advance(double deltaSeconds, Action<double> onStep, int maxStepsOverride)` | 使用单帧覆写步数上限逐步回调；暂停时保留余量。 返回：实际执行的步数。 |
| 方法 | `Advance(double deltaSeconds, int maxStepsOverride)` | 使用单帧覆写步数上限推进时钟（适用于动态降帧或追帧限流场景），返回本次应当执行的固定步数。 返回：本次推进消费的固定步数。 |
| 方法 | `AdvanceWhile(double deltaSeconds, Func<double, bool> onStep)` | 执行每个固定步。回调返回 false 时停止本帧并保留积压。 返回：实际执行的步数，含中止时已消费的一步。 |
| 方法 | `AdvanceWhile(double deltaSeconds, Func<double, bool> onStep, int maxStepsOverride)` | 使用单帧覆写步数上限执行每个固定步；回调返回 false 时停止本帧并保留积压。 返回：实际执行的步数。 |
| 方法 | `CaptureState()` | 捕获包括暂停、倍率及完整积压时间的运行状态。 返回：当前步长、步数、余量、暂停和倍率的副本。 |
| 方法 | `Reset(long totalSteps, double accumulator)` | 重置累计步数与余量时间，适用于开局初始化或读取断点存档后恢复时钟状态。 |
| 方法 | `RestoreState(FixedTimestepState state)` | 还原步长一致的时钟。允许暂停时积压多个完整步长。 |

### `FixedTimestepOptions` {#type-gframework-core-time-fixedtimestepoptions}

固定步长模拟的不可变参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DrainOnZeroDelta` | 是否允许零时长输入消费已有积压。 |
| 属性 | `MaxDeltaSeconds` | 应用时间倍率之前的帧时长上限。 |
| 属性 | `MaxStepsPerAdvance` | 单帧追帧上限。 |
| 属性 | `Overflow` | 积压处理策略。 |
| 属性 | `StepSeconds` | 每步模拟秒数。 |
| 属性 | `ToleranceSeconds` | 额外允许的边界误差，单位为秒。 |

### `FixedTimestepOverflow` {#type-gframework-core-time-fixedtimestepoverflow}

达到单帧追帧限制时的剩余时间策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ClampBeforeAdvance` | 在推进前将总时间限制为本帧可执行的时长。 |
| 字段 | `DropOverflow` | 余量不足一个步长时保留，否则全部丢弃。 |
| 字段 | `KeepOneStep` | 最多保留一个步长。 |

### `FixedTimestepState` {#type-gframework-core-time-fixedtimestepstate}

固定步时钟的运行快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FixedTimestepState(long TotalSteps, double Accumulator, double TimeScale, bool IsPaused, double StepSeconds)` | 固定步时钟的运行快照。 |
| 属性 | `Accumulator` | 未消费时长（秒）。 |
| 属性 | `IsPaused` | 是否暂停。 |
| 属性 | `StepSeconds` | 每步时长（秒）。 |
| 属性 | `TimeScale` | 非负时间倍率。 |
| 属性 | `TotalSteps` | 已执行步数。 |

### `InputBuffer` {#type-gframework-core-time-inputbuffer}

String-keyed convenience `InputBuffer<T>` defaulting to `StringComparer.Ordinal`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBuffer(double defaultDurationSeconds, IEqualityComparer<string> comparer)` | Initializes an empty `InputBuffer` with a positive default expiration window. |
| 构造函数 | `InputBuffer(IEqualityComparer<string> comparer)` | Initializes an empty `InputBuffer` without a default expiration window. |

### `InputBuffer<TAction>` {#type-gframework-core-time-inputbuffer-1}

Deterministic, zero-steady-state-allocation action input buffer that retains recent action presses for a configurable expiration window until consumed or expired.

> This type has no internal locks; drive it from the owning simulation thread. Steady-state `InputBuffer<T>.Advance(double)` and `InputBuffer<T>.TryConsume(T)` reuse internal storage without managed heap allocations.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBuffer(double defaultDurationSeconds, IEqualityComparer<TAction> comparer)` | Initializes an empty `InputBuffer<T>` with a positive default expiration window. |
| 构造函数 | `InputBuffer(IEqualityComparer<TAction> comparer)` | Initializes an empty `InputBuffer<T>` without a default buffer window. |
| 属性 | `BufferedCount` | Gets the number of actions currently buffered and unexpired. |
| 属性 | `DefaultDurationSeconds` | Gets the configured default buffer duration in seconds, or `0` if none was specified. |
| 方法 | `Advance(double deltaSeconds)` | Advances all buffered timers by `deltaSeconds` and removes expired entries. 返回：The number of buffered actions that expired during this step. |
| 方法 | `Buffer(TAction action)` | Buffers `action` using `InputBuffer<T>.DefaultDurationSeconds`. |
| 方法 | `Buffer(TAction action, double durationSeconds)` | Buffers `action` for `durationSeconds` seconds. If the action is already buffered with a longer remaining window, the longer remaining window is preserved. |
| 方法 | `Clear()` | Clears all currently buffered actions. |
| 方法 | `Clear(TAction action)` | Clears the buffered state for `action` without consuming it. 返回：`true` if the action was buffered and removed; otherwise `false`. |
| 方法 | `GetRemaining(TAction action)` | Gets the remaining expiration time in seconds for `action`, or `0` if not buffered. 返回：Remaining buffer time in seconds. |
| 方法 | `HasBuffered(TAction action)` | Determines whether `action` currently has an unexpired buffered press. 返回：`true` if buffered; otherwise `false`. |
| 方法 | `TryConsume(TAction action)` | Attempts to consume a currently buffered press of `action`. 返回：`true` if `action` was buffered and has now been consumed; otherwise `false`. |
| 字段 | `BufferedEntry.Action` | Gets or sets the buffered action key. |
| 字段 | `BufferedEntry.Remaining` | Gets or sets the remaining expiration time in seconds. |

### `TimedEffectSnapshot<TKey>` {#type-gframework-core-time-timedeffectsnapshot-1}

单个定时状态效果的可序列化快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimedEffectSnapshot(TKey Key, int Stacks, int MaxStacks, double RemainingSeconds, double IntervalSeconds, double IntervalAccumulatorSeconds)` | 单个定时状态效果的可序列化快照。 |
| 属性 | `IntervalAccumulatorSeconds` | 当前周期触发已累计秒数。 |
| 属性 | `IntervalSeconds` | 周期触发间隔秒数；0 表示无周期回调。 |
| 属性 | `Key` | 效果唯一键。 |
| 属性 | `MaxStacks` | 允许的最大层数。 |
| 属性 | `RemainingSeconds` | 当前剩余持续秒数。 |
| 属性 | `Stacks` | 当前叠加层数。 |

### `TimedEffectStackPolicy` {#type-gframework-core-time-timedeffectstackpolicy}

定义同名定时状态效果（Buff / Debuff / DoT）重复施加时的叠加与续期策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AddStackAndRefresh` | 叠加层数（受上限约束）并刷新剩余持续时间。 |
| 字段 | `ExtendDuration` | 在原剩余持续时间基础上累加新施加时长。 |
| 字段 | `RefreshDuration` | 保留原有层数并将剩余持续时间刷新为新施加时长与剩余时长的较大值。 |
| 字段 | `Replace` | 以新施加参数直接替换原有层数与持续时间。 |

### `TimedEffectTracker<TKey>` {#type-gframework-core-time-timedeffecttracker-1}

纯 C# 确定性定时状态效果追踪器：支持叠加策略、最大层数钳制、周期性 DoT/HoT 触发回调、过期通知与无损快照恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TimedEffectTracker(IEqualityComparer<TKey> comparer)` | 纯 C# 确定性定时状态效果追踪器：支持叠加策略、最大层数钳制、周期性 DoT/HoT 触发回调、过期通知与无损快照恢复。 |
| 属性 | `ActiveCount` | 获取当前生效中的状态效果数量。 |
| 方法 | `Apply(TKey key, double durationSeconds, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds)` | 施加或刷新指定状态效果。 |
| 方法 | `CaptureState()` | 导出当前全部活动状态效果的可序列化快照。 返回：状态效果快照数组。 |
| 方法 | `Clear()` | 清空全部状态效果。 |
| 方法 | `GetRemaining(TKey key)` | 获取指定状态效果的剩余持续秒数；不存在时返回 `0`。 返回：剩余秒数。 |
| 方法 | `GetStacks(TKey key)` | 获取指定状态效果的当前叠加层数；不存在时返回 `0`。 返回：当前层数。 |
| 方法 | `HasEffect(TKey key)` | 判断指定状态效果当前是否处于激活状态。 返回：处于激活状态返回 `true`。 |
| 方法 | `Remove(TKey key)` | 主动移除指定状态效果。 返回：原本存在并成功移除返回 `true`。 |
| 方法 | `RestoreState(ReadOnlySpan<TimedEffectSnapshot<TKey>> snapshots)` | 从快照恢复全部活动状态效果。 若快照中存在重复键，则按确定性末项覆盖规则去重，确保内部索引与列表始终保持一对一映射； 任何空键都会在修改当前状态前被拒绝。 |
| 方法 | `Tick(double deltaSeconds, Action<TKey, int> onPeriodicTick, Action<TKey> onExpired)` | 推进全部活动状态效果，并在适当时机派发周期触发与过期回调。 稳态非重入调用复用内部键快照缓冲，不产生托管堆分配。 返回：本次步进中过期的效果数量。 |
| 字段 | `MinimumIntervalSeconds` | 周期触发效果允许的最小正间隔秒数（1 微秒），防止极小间隔在浮点容差下无限触发。 |
