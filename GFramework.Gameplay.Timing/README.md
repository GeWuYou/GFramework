# GeWuYou.GFramework.Gameplay.Timing

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 .NET 8/9/10 的零引擎确定性计时与动作手感原语包（`IsAotCompatible`），专门解决固定步长模拟、技能冷却、状态持续计时以及动作游戏提前按键与离地容错手感问题。

- **动作手感原语（v4.0）**：`InputBuffer` / `InputBuffer<TAction>` 缓存落地或硬直结束前的提前输入，`CoyoteTime` 提供离开平台后的起跳宽限窗口并防止重复触发。
- **确定性模拟与计时**：`FixedTimestepClock`（同时由 `GeWuYou.GFramework.Core` 类型转发）、`CooldownSet<TKey>`、支持叠层策略/周期逐层衰减 `DecayStacksOnTick`/动态调层 `TryAdjustStacks`/快照恢复的 `TimedEffectTracker<TKey>`，以及回合/ATB 行动条 `ActionClock<TActorId>`。

全部类型位于 `GFramework.Core.Time` 命名空间，可直接安装到纯 C# 逻辑层，无需引擎或 DI 容器。

[玩法模块手册](https://gewuyou.github.io/GFramework/zh-CN/game/gameplay-packages.html)

## English

Standalone, engine-free deterministic timing and action-feel primitives for .NET 8, 9, and 10 (`IsAotCompatible`)—covering fixed-step simulation, cooldowns, timed effects, and responsive platformer/combat feel.

- **Action-feel primitives (v4.0)**: `InputBuffer` / `InputBuffer<TAction>` captures early inputs before landing or recovery ends, and `CoyoteTime` grants a single-consumption ledge-leave grace window.
- **Deterministic scheduling**: `FixedTimestepClock` (type-forwarded by `GeWuYou.GFramework.Core`), `CooldownSet<TKey>`, `TimedEffectTracker<TKey>` (stack policies including `DecayStacksOnTick`, dynamic `TryAdjustStacks`, periodic ticks, snapshots), and turn/ATB `ActionClock<TActorId>`.

All types live in `GFramework.Core.Time` and work directly in pure C# projects with zero engine or DI setup.

[Gameplay Packages Manual](https://gewuyou.github.io/GFramework/game/gameplay-packages.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Timing
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Core.Time;

var buffer = new InputBuffer(defaultDurationSeconds: 0.15);
var coyote = new CoyoteTime(duration: 0.12, initiallyGrounded: true);
coyote.LeaveGround();
buffer.Buffer("Jump");
if (coyote.CanTrigger && buffer.TryConsume("Jump"))
    coyote.TryConsume();
```
