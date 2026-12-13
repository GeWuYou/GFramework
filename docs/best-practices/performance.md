---
title: "Measure game performance"
description: "Profile frame budgets, eliminate hot-path allocations, pool high-churn nodes, and validate changes with BenchmarkDotNet."
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
host: "any-dotnet-or-godot"
key_apis:
  - "IObjectPoolSystem<TKey, TValue>"
  - "IResourceManager"
  - "IArchRuntime"
  - "CqrsRegistration.CreateRegistry"
difficulty: "intermediate"
---

# Measure game performance {#overview}

Effective performance work follows a strict loop: define a repeatable workload, record a baseline on target hardware, change one variable at a time, and re-measure frame times, GC allocations, and load times.

## Measurement workflow {#workflow}

1. **Pick a repeatable scenario**: A fixed seed, scripted camera/input run, or dedicated stress scene so numbers are comparable across runs.
2. **Capture baseline metrics**:
   - **Godot Profiler & Monitors**: Frame time (p50 / p95 / p99), physics tick time, active object/node count, video/static memory.
   - **.NET GC & allocation profilers**: `dotnet-counters`, `dotnet-trace`, or Rider/Visual Studio memory profiling for Gen0/Gen1/Gen2 pauses.
   - **Microbenchmarks**: BenchmarkDotNet (`[MemoryDiagnoser]`) for pure-C# rules, serialization, CQRS dispatch, and ECS loops.
3. **Isolate one change**: Avoid bundling allocation fixes, pooling, and threading changes in one unmeasured patch.

## Zero-allocation hot-path practices {#hot-path}

Per-frame loops (`_Process`, `_PhysicsProcess`, ECS tick systems, and high-frequency EventBus handlers) should aim for **zero bytes allocated per tick**.

### Avoid: Per-frame LINQ, boxing, and repeated lookups {#avoid-hot-path}

```csharp
// DON'T: Allocates enumerator/closure and repeats GetNode every frame
public override void _Process(double delta)
{
    var label = GetNode<Label>("%ScoreLabel");
    var activeCount = _enemies.Where(e => e.IsAlive).Count();
    label.Text = $"Enemies: {activeCount}";
}
```

### Prefer: Cached node references, dirty flags, and allocation-free loops {#prefer-hot-path}

```csharp
// DO: Cache node via [GetNode], iterate directly, and update UI only on change
private int _lastActiveCount = -1;

public override void _Process(double delta)
{
    var activeCount = 0;
    for (var i = 0; i < _enemies.Count; i++)
    {
        if (_enemies[i].IsAlive)
            activeCount++;
    }

    if (activeCount != _lastActiveCount)
    {
        _lastActiveCount = activeCount;
        _scoreLabel.Text = $"Enemies: {activeCount}";
    }
}
```

## Framework levers for performance {#framework-levers}

| Bottleneck symptom | GFramework mechanism | Why it helps |
| --- | --- | --- |
| Frequent projectile / VFX / UI item instantiation spikes | [Object pools](../core/pool.md) and [Godot node pools](../godot/pool.md) | Reuses initialized instances instead of hitting `PackedScene.Instantiate()` and GC every frame. |
| Startup reflection stalls or slow CQRS dispatch | [CQRS handler registry generator](../source-generators/cqrs-handler-registry-generator.md) | Emits compile-time handler registrations and typed `InvokeRequestHandler` delegates (zero reflection on hot path). |
| Slow string-based node lookups or duplicate signal leaks | [`[GetNode]`](../source-generators/get-node-generator.md) & [`[BindNodeSignal]`](../source-generators/bind-node-signal-generator.md) | Resolves node references once in `_Ready()` and guarantees deterministic unbinding in `_ExitTree()`. |
| Unbounded memory growth across scene transitions | [Resource leases (`IResourceHandle<T>`)](../core/resource.md) | Deterministic reference counting releases cached assets as soon as the last owning scene/page disposes its lease. |
| Large entity counts (thousands of bullets, units, particles) | [Arch ECS integration](../ecs/arch.md) | Cache-friendly archetype chunks avoid OOP virtual dispatch and pointer chasing. |

## Running BenchmarkDotNet in this repository {#benchmarks}

GFramework maintains dedicated BenchmarkDotNet suites (`GFramework.Benchmarks`, `GFramework.Cqrs.Benchmarks`, `GFramework.SourceGenerators.Benchmarks`) to catch regressions in core infrastructure:

```bash
# Run a filtered Release benchmark with allocation diagnostics
dotnet run -c Release --project GFramework.Cqrs.Benchmarks -- --filter "*RequestBenchmarks*"
```

::: warning Always benchmark in `Release` configuration
Debug builds disable JIT inlining and optimizations, producing misleading latency and allocation numbers. BenchmarkDotNet enforces `Release` mode by default—never override it for performance decisions.
:::

## Related pages {#related}

- [Object pools](../core/pool.md)
- [Reuse Godot nodes](../godot/pool.md)
- [Resource leases](../core/resource.md)
- [Verify mobile behavior](./mobile-optimization.md)
