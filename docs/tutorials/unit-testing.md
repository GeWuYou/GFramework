---
title: "Test Game Rules and Use Cases"
description: "Combine fast engine-free NUnit tests with explicit test doubles and headless Godot smoke tests to verify both business rules and native wiring."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Acceptance", "GeWuYou.GFramework.Testing", "GeWuYou.GFramework.Godot.Testing"]
host: ".NET 10 (Unit Tests) & Godot 4.8 .NET (Smoke Tests)"
key_apis: ["GodotAcceptance", "GodotHostLifecycle", "RunUseCases", "MonkeyFuzzRunner", "SimulationMatrixRunner", "SimulationMatrixReportFormatter", "ReflectionGateContractAssert", "HeadlessSceneHarness", "GodotInputSimulator"]
difficulty: "intermediate"
---

# Test Game Rules and Use Cases {#overview}

Effective game testing splits cleanly into two layers: **fast, deterministic pure-C# unit tests** for domain rules and application use cases (running in milliseconds with zero Godot runtime), and **focused headless Godot smoke tests** for real `SceneTree` nodes, signals, `PackedScene` binding, `AudioServer`, and `user://` persistence.

| Test Layer | What It Verifies | Tooling & Speed | Example in Repository |
| --- | --- | --- | --- |
| **Pure C# Unit Tests** | Gameplay rules, snapshot validation, save/delete failure recovery, async operation serialization, assembly dependency boundaries | `dotnet test` (NUnit), milliseconds, no Godot binary | `Samples/DodgeTheCreeps.Advanced.Tests/RunUseCasesTests.cs` |
| **Headless Godot Smoke Tests** | `PackedScene` root type checks, `GodotUiRoot` lifecycle, `GodotPauseHandler`, `GodotFileStorage`, cross-process save reload | `godot --headless --path ... -- --smoke` (with `GodotAcceptance`), seconds | `Samples/GodotIntegration` & `Samples/DodgeTheCreeps` |

## Prerequisites & Goal

- **Prerequisites**: Repository .NET SDK (plus Godot 4.8 .NET for the optional native smoke step).
- **Goal**: Learn how `RunUseCasesTests` tests observable use-case behavior using tiny explicit test doubles instead of heavy mocking frameworks, and run the suite locally.

## Pattern 1: Test Observable Use-Case Outcomes with Small Test Doubles

In `Samples/DodgeTheCreeps.Advanced.Tests/RunUseCasesTests.cs`, tests pass two minimal in-memory fakes (`Board : IRunBoard` and `Store : IRunStore`) that record a trace list (`List<string>`) and expose simple failure/barrier switches (`SaveFailure`, `DeleteFailure`, `SaveCompletion`):

```csharp
// Example pattern from Samples/DodgeTheCreeps.Advanced.Tests/RunUseCasesTests.cs
[Test]
public async Task SaveFailurePreservesUnsavedChanges()
{
    var trace = new List<string>();
    var session = new GameSession();
    session.Begin(restored: false);

    using var runs = new RunUseCases(
        session,
        new Board(trace),
        new Store(trace) { SaveFailure = true });

    Assert.ThrowsAsync<InvalidOperationException>(async () =>
        await runs.SaveAsync().ConfigureAwait(false));

    // Observable business invariant: failed IO never clears dirty state
    Assert.That(session.HasChanges, Is.True);
}
```

Key scenarios verified in `RunUseCasesTests` without touching disk or Godot:
- **Cancelled recovery**: Returning `null` from `IRunStore.LoadAsync` leaves any live board untouched.
- **Persistence failures**: Failed writes keep `session.HasChanges == true`; failed death-save deletions still retire the ended run so an IO error cannot revive a dead save.
- **Async serialization**: Using a `TaskCompletionSource` barrier inside `Store.SaveAsync` proves a queued `StartAsync` waits for the older save to finish and never confuses run generations.
- **Validation guards**: `RunRules.ValidateSnapshot` rejects `NaN` / `Infinity` positions or out-of-range fractional score timers before native nodes ever see them.

## Pattern 2: Enforce Architecture & NativeAOT Boundaries in Unit Tests

Use `ReflectionGateContractAssert` from `GeWuYou.GFramework.Testing` (`GFramework.Testing.Contracts`) to guard pure domain layers and NativeAOT compatibility in a single call—checking both compiled assembly references and static C# source directories for unexempted `dynamic`, runtime `System.Reflection` calls, reflection-based `JsonSerializer.*` calls without `JsonTypeInfo`/`JsonSerializerContext`, and forbidden namespace imports such as `using Godot`:

```csharp
using GFramework.Testing.Contracts;

[Test]
public void CoreMeetsLayerAndAotContracts()
{
    ReflectionGateContractAssert.AssertAssemblyDoesNotReference(
        typeof(GameSession).Assembly,
        ["Godot", "GFramework.Godot"]);

    ReflectionGateContractAssert.AssertNoViolations(
        coreSourceDirectory,
        ReflectionGateOptions.ForPureDomainLayer());
}
```

## Fuzz Testing, Monte-Carlo Simulation Matrix, and Headless Scene Harness {#fuzzing-simulation-headless}

Complement deterministic unit tests with `GeWuYou.GFramework.Testing` and the dedicated `GeWuYou.GFramework.Godot.Testing` package for seeded fuzzing, balance matrix simulations, and headless Godot scene stepping (reference these packages only from test or acceptance projects):

```bash
dotnet add package GeWuYou.GFramework.Testing
dotnet add package GeWuYou.GFramework.Godot.Testing
```

- **Seeded fuzzing (`MonkeyFuzzRunner<TState, TAction>`)**: Drives deterministic action streams with `FuzzRandom`, evaluates `IInvariantOracle<TState>` after every step, and emits a reproducible `FuzzReproLog<TAction>` capturing the seed and action history on failure.
- **Monte-Carlo simulation matrix & dimension reports (`SimulationMatrixRunner<TScenario, TResult>` + `SimulationMatrixReportFormatter`)**: Executes seeded scenario cohorts in parallel, reports win-rate bands (`SimulationWinBand`) alongside `PercentileSummary` statistics (Min/Mean/P10/P50/P90/P95/P99/Max), and aggregates results across arbitrary dimensions (`GroupBy` -> `SimulationDimensionSummary` with runs, win rate, P10/P50/P90, anomaly counts, and custom metric means) into deterministic Markdown (`RenderMarkdown`) or zero-reflection `Utf8JsonWriter` JSON (`RenderJson`).
- **Headless scene stepping & input simulation (`HeadlessSceneHarness` + `GodotInputSimulator`)**: Use `DeterministicSceneDriver` + `RecordingInputEventSink` in engine-free unit tests, or swap in `GodotSceneTreeDriver` + `GodotNativeInputEventSink` under `godot --headless`. Note the clean split in v5.0: `GeWuYou.GFramework.Godot.Testing` provides unit-test scene/input drivers, while runtime acceptance isolation, dev scripts, debug console, and UI readability probes live in `GeWuYou.GFramework.Godot.Acceptance` (included in `GeWuYou.GFramework.Godot.All`).

```csharp
using GFramework.Godot.Testing;

var driver = new DeterministicSceneDriver();
var inputSink = new RecordingInputEventSink();
using var harness = new HeadlessSceneHarness(driver, inputSink);

await harness.Input.TapActionAsync("ui_accept", holdFrames: 2);
var wait = await harness.StepUntilAsync(() => driver.ProcessFrameCount >= 5, maxFrames: 10);
```

## Verification

Run the pure-C# unit test suite from the repository root:

```bash
dotnet test Samples/DodgeTheCreeps.Advanced.Tests -c Release
```

For native Godot nodes, signals, UI subscriptions, and file paths, complement unit tests with headless smoke runs (using [`GodotAcceptance`](../godot/architecture.md) for isolated memory storage and audio suppression):

```bash
godot --headless --path Samples/GodotIntegration res://GettingStarted/QuickStart.tscn -- --quickstart-smoke
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Structure an Advanced Godot Project", "description": "Inspect the Core / Godot / Tests three-project layout behind RunUseCasesTests.", "href": "/tutorials/godot-advanced-project", "badge": "Architecture" },
  { "title": "Compose a Godot Host", "description": "Use GodotAcceptance for isolated smoke runs and rendered screenshot captures.", "href": "/godot/architecture", "badge": "Acceptance" },
  { "title": "Run the Godot Runtime Sample", "description": "Run headless native smoke tests and cross-process save continuation.", "href": "/godot/runtime-sample", "badge": "Smoke Test" }
]' />
