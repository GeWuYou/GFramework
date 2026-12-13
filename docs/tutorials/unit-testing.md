---
title: "Test Game Rules and Use Cases"
description: "Combine fast engine-free NUnit tests with explicit test doubles and headless Godot smoke tests to verify both business rules and native wiring."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Godot"]
host: ".NET 8 / 9 / 10 (Unit Tests) & Godot 4.8 .NET (Smoke Tests)"
key_apis: ["GodotAcceptance", "GodotHostLifecycle", "RunUseCases"]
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

## Pattern 2: Enforce Architecture Boundaries in Unit Tests

A five-line reflection test prevents accidental `Godot` or `GFramework` references from creeping into your pure domain library:

```csharp
[Test]
public void CoreHasNoEngineOrFrameworkReferences()
{
    var forbidden = typeof(GameSession).Assembly.GetReferencedAssemblies()
        .Select(static reference => reference.Name ?? string.Empty)
        .Where(static name =>
            name.StartsWith("Godot", StringComparison.Ordinal) ||
            name.StartsWith("GFramework", StringComparison.Ordinal));

    Assert.That(forbidden, Is.Empty);
}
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
