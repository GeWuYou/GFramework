# Gameplay Common

Embedded JSON data, event buffers, and deterministic randomness helpers (`ShuffleBag<T>`, `DeterministicSeed`, `DeterministicRandom`) for .NET 8, 9 and 10. Install GeWuYou.GFramework.Gameplay.Common directly in a pure C# project. No engine, DI container or startup registration is required.

Read typed data with `EmbeddedRules.ReadJson<T>`, drain a session-owned list with `EventBuffer.Drain`, mix seeds with `DeterministicSeed`, draw non-repeating shuffled items with `ShuffleBag<T>`, capture/restore replayable RNG streams with `DeterministicRandom`, and throttle audiovisual intensity with `FeedbackDensityGovernor` (`GFramework.Gameplay.Common.Feedback`). See [Simulation and rules](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/core/utility.md).
