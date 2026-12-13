---
title: "Project practices"
description: "Engineering guidelines for dependency boundaries, error handling, performance profiling, mobile verification, and authoritative multiplayer in GFramework."
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Analyzers"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Networking"
host: "any-dotnet-or-godot"
key_apis:
  - "IArchitecture"
  - "Result<T>"
  - "IResourceHandle<T>"
  - "IObjectPoolSystem<TKey, TValue>"
  - "IHostSeatAuthority"
difficulty: "intermediate"
---

# Project practices {#overview}

These guides distill production patterns for structuring GFramework projects that stay testable, predictable under failure, fast on target hardware, and cleanly separated from engine details.

## Choose a practice area {#practice-areas}

| Concern | What you will learn | Guide |
| --- | --- | --- |
| Project structure & DI boundaries | Layered dependency rules, constructor injection vs service locator, and `.editorconfig` enforcement via `GeWuYou.GFramework.Analyzers` | [Organize project dependencies](./architecture-patterns.md) |
| Failures, saves & cancellation | `Result<T>` vs exceptions, `CancellationToken` propagation, atomic save commits, and actionable player errors | [Handle failures and cancellation](./error-handling.md) |
| Frame pacing & allocations | Zero-allocation hot paths, BenchmarkDotNet workflows, object/node pooling, and resource lease lifetimes | [Measure game performance](./performance.md) |
| Mobile & constrained devices | Frame budgets, background/resume lifecycle, storage recovery, and export verification checklists | [Verify mobile behavior](./mobile-optimization.md) |
| Authoritative multiplayer | Transport/authority separation, versioned binary codecs, reconnect & sequence safety, and CQRS vs EventBus boundaries | [Integrate network synchronization](./multiplayer.md) |

## Cross-cutting principles {#principles}

1. **Keep domain rules engine-free**: Pure C# gameplay rules referencing only `*.Abstractions` (or standalone `Gameplay.*` packages) run in milliseconds under NUnit without booting Godot.
2. **Make ownership explicit**: Every resource lease (`IResourceHandle<T>`), event subscription, pause scope, and async operation has a single clear owner responsible for disposal or cancellation.
3. **Measure before optimizing**: Profile realistic workloads on target hardware and use BenchmarkDotNet for framework/hot-path changes before trading readability for micro-optimizations.
4. **Automate architectural guardrails**: Turn conventions into compiler errors using [Roslyn analyzers](../analyzers/index.md) and [source generators](../source-generators/index.md) instead of relying on code review alone.

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Organize Project Dependencies","description":"Structure domain, application, host adapter, and composition root boundaries.","href":"/best-practices/architecture-patterns","badge":"Architecture"},
  {"title":"Handle Failures & Cancellation","description":"Separate expected Result failures from unexpected faults and propagate CancellationToken.","href":"/best-practices/error-handling","badge":"Reliability"},
  {"title":"Measure Game Performance","description":"Profile frame spikes, eliminate hot-path allocations, and verify with BenchmarkDotNet.","href":"/best-practices/performance","badge":"Performance"},
  {"title":"Integrate Network Synchronization","description":"Build host-authoritative multiplayer over zero-reflection codecs and pluggable transports.","href":"/best-practices/multiplayer","badge":"Multiplayer"}
]' />
