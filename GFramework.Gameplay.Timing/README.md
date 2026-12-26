# Gameplay Timing

Fixed timing, deterministic simulation steps, cooldowns, timed status effects, and turn/ATB action clocks for .NET 8, 9 and 10 (`IsAotCompatible`). Install GeWuYou.GFramework.Gameplay.Timing directly in a pure C# project. No engine, DI container or startup registration is required.

Construct `GFramework.Core.Time.FixedTimestepClock` (supporting per-call `maxStepsOverride` overloads) and pass frame seconds to `Advance`. Use `CooldownSet<TKey>`, `TimedEffectTracker<TKey>` (with `TimedEffectStackPolicy`, periodic ticks, and snapshot restore), and `ActionClock<TActorId>` in `GFramework.Core.Time` for deterministic gameplay scheduling. Core forwards the existing clock type to this assembly. See [Gameplay packages overview](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/game/gameplay-packages.md).
