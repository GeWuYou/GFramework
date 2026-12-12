# Gameplay Timing

Fixed timing and deterministic simulation steps for .NET 8, 9 and 10. Install GeWuYou.GFramework.Gameplay.Timing directly in a pure C# project. No engine, DI container or startup registration is required.

Construct `GFramework.Core.Time.FixedTimestepClock` and pass frame seconds to `Advance`. Core forwards the existing clock type to this assembly. See [Simulation and rules](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/core/utility.md).
