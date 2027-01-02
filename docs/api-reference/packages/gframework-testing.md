---
title: "GFramework.Testing API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Testing."
packages:
  - "GeWuYou.GFramework.Testing"
doc_type: "reference"
generated: true
---

# GFramework.Testing {#overview}

Test-framework-agnostic, AOT-compatible test doubles and harnesses for GFramework: TestArchitectureHarness, ManualTimeSource, fault-injectable InMemoryStorage, EventRecorder, and InMemorySettingsRepository.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Testing` |
| Assembly | `GFramework.Testing` |
| Target Frameworks | `net10.0` |
| Namespaces | 8 |
| Documented Types | 31 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-testing) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Testing.Architectures`](#ns-gframework-testing-architectures) | 1 |
| [`GFramework.Testing.Contracts`](#ns-gframework-testing-contracts) | 5 |
| [`GFramework.Testing.Events`](#ns-gframework-testing-events) | 1 |
| [`GFramework.Testing.Fuzzing`](#ns-gframework-testing-fuzzing) | 9 |
| [`GFramework.Testing.Settings`](#ns-gframework-testing-settings) | 1 |
| [`GFramework.Testing.Simulation`](#ns-gframework-testing-simulation) | 9 |
| [`GFramework.Testing.Storage`](#ns-gframework-testing-storage) | 4 |
| [`GFramework.Testing.Time`](#ns-gframework-testing-time) | 1 |

## `GFramework.Testing.Architectures` {#ns-gframework-testing-architectures}

### `TestArchitectureHarness` {#type-gframework-testing-architectures-testarchitectureharness}

`public sealed class TestArchitectureHarness`

Manages creation, service registration, startup, lookup, and deterministic teardown of a test `IArchitecture` instance without requiring a specific test runner.

> When no explicit `IArchitectureConfiguration` is supplied, the harness configures `NullLoggerFactory.Instance` so tests do not spin up console logging noise. Both `TestArchitectureHarness.DisposeAsync()` and `TestArchitectureHarness.Dispose()` are idempotent and delegate to `DestroyAsync` on the underlying architecture.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TestArchitectureHarness(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | Creates a harness that owns a fresh test `Architecture`. |
| Constructor | `TestArchitectureHarness(IArchitecture architecture)` | Creates a harness that manages the lifecycle of an externally constructed `IArchitecture`. |
| Property | `bool IsDisposed { get; }` | Gets a value indicating whether this harness has been disposed. |
| Property | `bool IsInitialized { get; }` | Gets a value indicating whether initialization has been started through this harness. |
| Property | `IArchitecture Architecture { get; }` | Gets the underlying `IArchitecture` managed by this harness. |
| Property | `IEventBus EventBus { get; }` | Gets the default `IEventBus` registered in the architecture container. |
| Property | `IServiceProvider Services { get; }` | Gets the root `IServiceProvider` exposed by `TestArchitectureHarness.Architecture`. |
| Method | `EventRecorder<TEvent> RecordEvents<TEvent>(int priority)` | Creates an `EventRecorder<T>` subscribed to the architecture's `TestArchitectureHarness.EventBus`. Returns: A disposable recorder capturing events published on `TestArchitectureHarness.EventBus`. |
| Method | `IReadOnlyList<TService> GetServices<TService>()` | Resolves all registered instances of `TService` in registration order. Returns: A read-only snapshot of all matching services. |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | Asynchronously initializes the managed architecture. Returns: A task representing initialization completion. |
| Method | `Task<TestArchitectureHarness> CreateStartedAsync(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration, CancellationToken cancellationToken)` | Creates and asynchronously initializes a test architecture harness. Returns: An initialized `TestArchitectureHarness` ready for service resolution. |
| Method | `TestArchitectureHarness AddComponent<TComponent>(int order)` | Registers a container-owned lifecycle component under its concrete type before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddComponent<TService, TImplementation>(int order)` | Registers a container-owned lifecycle component under its service contract before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddComponent<TService>(TService instance, int order)` | Registers a caller-owned lifecycle component instance before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddModule(IArchitectureModule module)` | Registers an `IArchitectureModule` before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddSingleton<TService, TImplementation>()` | Registers a container-owned singleton implementation before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness AddSingleton<TService>(TService instance)` | Registers a caller-owned singleton instance before startup. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness ConfigureServices(Action<IServiceCollection> configure)` | Appends a service registration callback executed when the owned test architecture builds its container. Returns: This harness for fluent chaining. |
| Method | `TestArchitectureHarness CreateStarted(Action<IServiceCollection>? configureServices, IArchitectureConfiguration? configuration)` | Creates and synchronously initializes a test architecture harness. Returns: An initialized `TestArchitectureHarness` ready for service resolution. |
| Method | `TService GetRequiredService<TService>()` | Resolves a required service from `TestArchitectureHarness.Services`. Returns: The resolved service instance. |
| Method | `TService? GetService<TService>()` | Resolves an optional service from `TestArchitectureHarness.Services`. Returns: The resolved service instance, or `null` when not registered. |
| Method | `ValueTask DestroyAsync()` | Destroys the underlying architecture idempotently and marks the harness as disposed. Returns: A `ValueTask` representing shutdown completion. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Method | `void Dispose()` | Synchronously destroys the managed architecture and releases its DI container. |
| Method | `void Initialize()` | Synchronously initializes the managed architecture. |

## `GFramework.Testing.Contracts` {#ns-gframework-testing-contracts}

### `ReflectionGateContractAssert` {#type-gframework-testing-contracts-reflectiongatecontractassert}

`public static class ReflectionGateContractAssert`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ReflectionGateReport Evaluate(string rootDirectory, ReflectionGateOptions? options)` | — |
| Method | `ReflectionGateReport EvaluateSource(string relativePath, string sourceText, ReflectionGateOptions? options)` | — |
| Method | `ReflectionGateReport EvaluateSources(IEnumerable<KeyValuePair<string, string>> sources, ReflectionGateOptions? options)` | — |
| Method | `void AssertAssemblyDoesNotReference(Assembly assembly, IEnumerable<string> forbiddenAssemblyPrefixes)` | — |
| Method | `void AssertNoViolations(IEnumerable<KeyValuePair<string, string>> sources, ReflectionGateOptions? options)` | — |
| Method | `void AssertNoViolations(string rootDirectory, ReflectionGateOptions? options)` | — |

### `ReflectionGateOptions` {#type-gframework-testing-contracts-reflectiongateoptions}

`public sealed class ReflectionGateOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReflectionGateOptions()` | — |
| Property | `bool ForbidDynamic { get; set; }` | — |
| Property | `bool ForbidReflectionJsonSerializer { get; set; }` | — |
| Property | `bool ForbidRuntimeReflection { get; set; }` | — |
| Property | `bool SkipGeneratedFiles { get; set; }` | — |
| Property | `Func<string, string, bool>? IsExempt { get; set; }` | — |
| Property | `IReadOnlyList<string> AllowedJsonMetadataMarkers { get; set; }` | — |
| Property | `IReadOnlyList<string> AllowedPathPrefixes { get; set; }` | — |
| Property | `IReadOnlyList<string> AllowedRelativeFiles { get; set; }` | — |
| Property | `IReadOnlyList<string> ExcludedDirectoryNames { get; set; }` | — |
| Property | `IReadOnlyList<string> ForbiddenNamespacePrefixes { get; set; }` | — |
| Method | `ReflectionGateOptions ForHostLayer()` | — |
| Method | `ReflectionGateOptions ForPureDomainLayer(params string[] extraForbiddenNamespaces)` | — |
| Field | `const string DynamicRuleId` | — |
| Field | `const string ForbiddenNamespaceRuleId` | — |
| Field | `const string ReflectionJsonRuleId` | — |
| Field | `const string RuntimeReflectionRuleId` | — |

### `ReflectionGateReport` {#type-gframework-testing-contracts-reflectiongatereport}

`public sealed class ReflectionGateReport`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReflectionGateReport(string RootDirectory, int ScannedFileCount, int SkippedFileCount, IReadOnlyList<ReflectionGateViolation> Violations)` | — |
| Property | `bool Passed { get; }` | — |
| Property | `int ScannedFileCount { get; init; }` | — |
| Property | `int SkippedFileCount { get; init; }` | — |
| Property | `IReadOnlyList<ReflectionGateViolation> Violations { get; init; }` | — |
| Property | `string RootDirectory { get; init; }` | — |
| Method | `string FormatSummary()` | — |

### `ReflectionGateViolation` {#type-gframework-testing-contracts-reflectiongateviolation}

`public sealed class ReflectionGateViolation`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReflectionGateViolation(string RuleId, string RelativePath, int LineNumber, string MatchedText, string Message)` | — |
| Property | `int LineNumber { get; init; }` | — |
| Property | `string MatchedText { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string RelativePath { get; init; }` | — |
| Property | `string RuleId { get; init; }` | — |
| Method | `string FormatLine()` | — |

### `ReflectionGateViolationException` {#type-gframework-testing-contracts-reflectiongateviolationexception}

`public sealed class ReflectionGateViolationException`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReflectionGateViolationException(ReflectionGateReport report)` | — |
| Constructor | `ReflectionGateViolationException(string message)` | — |
| Property | `ReflectionGateReport? Report { get; }` | — |

## `GFramework.Testing.Events` {#ns-gframework-testing-events}

### `EventRecorder<TEvent>` {#type-gframework-testing-events-eventrecorder-1}

`public sealed class EventRecorder<TEvent>`

Records published events of type `TEvent` in publication order for deterministic assertions without coupling tests to a specific test framework.

> All read and mutation operations are thread-safe. Disposing the recorder unsubscribes from the underlying event source idempotently so subsequent publications are ignored.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EventRecorder(Event<TEvent> source)` | Subscribes to a standalone `Event<T>` source. |
| Constructor | `EventRecorder(FilterableEvent<TEvent> source)` | Subscribes to a standalone `FilterableEvent<T>` source. |
| Constructor | `EventRecorder(Func<Action<TEvent>, IDisposable> subscribe)` | Subscribes using a custom registration delegate for any event source that exposes an `IDisposable` subscription handle. |
| Constructor | `EventRecorder(IEventBus eventBus, int priority)` | Subscribes to an `IEventBus` channel for `TEvent`. |
| Constructor | `EventRecorder(PriorityEvent<TEvent> source, int priority)` | Subscribes to a standalone `PriorityEvent<T>` source. |
| Property | `bool HasEvents { get; }` | Gets a value indicating whether at least one event has been recorded. |
| Property | `bool IsDisposed { get; }` | Gets a value indicating whether this recorder has been disposed and detached from its source. |
| Property | `int Count { get; }` | Gets the number of currently recorded events. |
| Property | `IReadOnlyList<TEvent> Events { get; }` | Gets an immutable point-in-time snapshot of all recorded events in arrival order. |
| Property | `TEvent Last { get; }` | Gets the most recently recorded event. |
| Method | `bool TryGetLast(out TEvent value)` | Attempts to retrieve the most recently recorded event without throwing when empty. Returns: `true` when at least one event has been recorded; otherwise `false`. |
| Method | `TEvent Single()` | Returns the sole recorded event, throwing if zero or more than one event was captured. Returns: The single recorded event. |
| Method | `void Clear()` | Clears all recorded events while keeping the underlying subscription active. |
| Method | `void Dispose()` | Unsubscribes from the event source idempotently. Previously recorded events remain readable. |

## `GFramework.Testing.Fuzzing` {#ns-gframework-testing-fuzzing}

### `DelegateInvariantOracle<TState>` {#type-gframework-testing-fuzzing-delegateinvariantoracle-1}

`public sealed class DelegateInvariantOracle<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DelegateInvariantOracle(string name, Func<TState, bool> predicate, string failureMessage)` | — |
| Constructor | `DelegateInvariantOracle(string name, Func<TState, int, string?> evaluator)` | — |
| Property | `string Name { get; }` | Inherited documentation. |
| Method | `InvariantViolation? Evaluate(TState state, int stepIndex)` | Inherited documentation. |

### `FuzzRandom` {#type-gframework-testing-fuzzing-fuzzrandom}

`public sealed class FuzzRandom`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FuzzRandom(ulong seed)` | — |
| Property | `ulong Seed { get; }` | — |
| Method | `bool NextBool(double probability)` | — |
| Method | `double NextDouble()` | — |
| Method | `int NextInt(int maxExclusive)` | — |
| Method | `int NextInt(int minInclusive, int maxExclusive)` | — |
| Method | `T Pick<T>(IReadOnlyList<T> items)` | — |
| Method | `ulong NextUInt64()` | — |

### `FuzzReproLog<TAction>` {#type-gframework-testing-fuzzing-fuzzreprolog-1}

`public sealed class FuzzReproLog<TAction>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FuzzReproLog(ulong seed, IReadOnlyList<FuzzStepRecord<TAction>> steps, IReadOnlyList<InvariantViolation> violations, Exception? unhandledException, DateTimeOffset startedAtUtc, TimeSpan elapsed)` | — |
| Property | `bool Passed { get; }` | — |
| Property | `DateTimeOffset StartedAtUtc { get; }` | — |
| Property | `Exception? UnhandledException { get; }` | — |
| Property | `IReadOnlyList<FuzzStepRecord<TAction>> Steps { get; }` | — |
| Property | `IReadOnlyList<InvariantViolation> Violations { get; }` | — |
| Property | `TimeSpan Elapsed { get; }` | — |
| Property | `ulong Seed { get; }` | — |
| Method | `string ToJson(bool indented)` | — |
| Method | `string ToSummaryString(int tailSteps)` | — |

### `FuzzStepRecord<TAction>` {#type-gframework-testing-fuzzing-fuzzsteprecord-1}

`public sealed class FuzzStepRecord<TAction>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FuzzStepRecord(int StepIndex, TAction Action, string Description)` | — |
| Property | `int StepIndex { get; init; }` | — |
| Property | `string Description { get; init; }` | — |
| Property | `TAction Action { get; init; }` | — |

### `IInvariantOracle<TState>` {#type-gframework-testing-fuzzing-iinvariantoracle-1}

`public interface IInvariantOracle<TState>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `string Name { get; }` | — |
| Method | `InvariantViolation? Evaluate(TState state, int stepIndex)` | — |

### `InvariantViolation` {#type-gframework-testing-fuzzing-invariantviolation}

`public sealed class InvariantViolation`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InvariantViolation(string OracleName, int StepIndex, string Message, string? Detail)` | — |
| Property | `int StepIndex { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string OracleName { get; init; }` | — |
| Property | `string? Detail { get; init; }` | — |

### `MonkeyFuzzOptions` {#type-gframework-testing-fuzzing-monkeyfuzzoptions}

`public sealed class MonkeyFuzzOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MonkeyFuzzOptions()` | — |
| Property | `bool CatchActionExceptions { get; init; }` | — |
| Property | `bool CheckInvariantsBeforeFirstStep { get; init; }` | — |
| Property | `bool StopOnFirstViolation { get; init; }` | — |
| Property | `int MaxSteps { get; init; }` | — |
| Property | `ulong Seed { get; init; }` | — |

### `MonkeyFuzzResult<TState, TAction>` {#type-gframework-testing-fuzzing-monkeyfuzzresult-2}

`public sealed class MonkeyFuzzResult<TState, TAction>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MonkeyFuzzResult(ulong Seed, int ExecutedSteps, TState FinalState, FuzzReproLog<TAction> ReproLog)` | — |
| Property | `bool Passed { get; }` | — |
| Property | `Exception? UnhandledException { get; }` | — |
| Property | `FuzzReproLog<TAction> ReproLog { get; init; }` | — |
| Property | `int ExecutedSteps { get; init; }` | — |
| Property | `IReadOnlyList<InvariantViolation> Violations { get; }` | — |
| Property | `TState FinalState { get; init; }` | — |
| Property | `ulong Seed { get; init; }` | — |

### `MonkeyFuzzRunner<TState, TAction>` {#type-gframework-testing-fuzzing-monkeyfuzzrunner-2}

`public sealed class MonkeyFuzzRunner<TState, TAction>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MonkeyFuzzRunner(Func<ulong, TState> stateFactory, Func<TState, FuzzRandom, TAction> actionSelector, Action<TState, TAction> applyAction, IEnumerable<IInvariantOracle<TState>>? oracles, Func<TAction, string>? actionFormatter)` | — |
| Constructor | `MonkeyFuzzRunner(Func<ulong, TState> stateFactory, Func<TState, FuzzRandom, ValueTuple<bool, TAction>> actionSelector, Action<TState, TAction> applyAction, IEnumerable<IInvariantOracle<TState>>? oracles, Func<TAction, string>? actionFormatter)` | — |
| Method | `IReadOnlyList<MonkeyFuzzResult<TState, TAction>> RunSeeds(IEnumerable<ulong> seeds, MonkeyFuzzOptions? baseOptions, CancellationToken cancellationToken)` | — |
| Method | `MonkeyFuzzResult<TState, TAction> Run(MonkeyFuzzOptions? options, CancellationToken cancellationToken)` | — |

## `GFramework.Testing.Settings` {#ns-gframework-testing-settings}

### `InMemorySettingsRepository` {#type-gframework-testing-settings-inmemorysettingsrepository}

`public sealed class InMemorySettingsRepository`

Fast, thread-safe in-memory implementation of `ISettingsDataRepository` for settings unit tests.

> Stores typed `IData` instances in memory without serialization overhead or reflection, keeping settings tests deterministic and NativeAOT-compatible. Optional fault-injection hooks allow simulating load, save, or delete failures cleanly.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemorySettingsRepository()` | — |
| Property | `bool RequireRegisteredTypesOnLoadAll { get; set; }` | Gets or sets a value indicating whether `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` returns only keys that were registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. Defaults to `false` so standalone tests can save and load entries without extra registration boilerplate. |
| Property | `Func<string, Exception?>? FaultOnDelete { get; set; }` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)`. |
| Property | `Func<string, Exception?>? FaultOnLoad { get; set; }` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` (with an empty key for `InMemorySettingsRepository.LoadAllAsync(CancellationToken)`). |
| Property | `Func<string, Exception?>? FaultOnSave { get; set; }` | Gets or sets an optional fault-injection callback evaluated on `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)`. |
| Property | `int Count { get; }` | Gets the number of stored settings entries. |
| Property | `int DeleteCount { get; }` | Gets the total number of `InMemorySettingsRepository.DeleteAsync(IDataLocation, CancellationToken)` invocations. |
| Property | `int LoadCount { get; }` | Gets the total number of `InMemorySettingsRepository.LoadAsync<T>(IDataLocation, CancellationToken)` and `InMemorySettingsRepository.LoadAllAsync(CancellationToken)` invocations. |
| Property | `int SaveCount { get; }` | Gets the total number of `InMemorySettingsRepository.SaveAsync<T>(IDataLocation, TMethod, CancellationToken)` and `InMemorySettingsRepository.SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>>, CancellationToken)` invocations. |
| Property | `IReadOnlyDictionary<string, Type> RegisteredTypes { get; }` | Gets an immutable snapshot of all key-to-type mappings registered via `InMemorySettingsRepository.RegisterDataType(IDataLocation, Type)`. |
| Method | `bool TryGet<T>(IDataLocation location, out T data)` | Attempts to inspect a stored entry without incrementing `InMemorySettingsRepository.LoadCount` or creating a default instance. Returns: `true` when a matching entry exists; otherwise `false`. |
| Method | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Clear()` | Clears all stored settings entries without modifying registered types, counters, or fault hooks. |
| Method | `void RegisterDataType(IDataLocation location, Type type)` | Inherited documentation. |
| Method | `void Reset()` | Clears all stored entries, registered types, counters, and fault hooks. |
| Method | `void Seed(IDataLocation location, IData data)` | Seeds an entry directly into memory without incrementing `InMemorySettingsRepository.SaveCount` or triggering `InMemorySettingsRepository.FaultOnSave`. |

## `GFramework.Testing.Simulation` {#ns-gframework-testing-simulation}

### `PercentileSummary` {#type-gframework-testing-simulation-percentilesummary}

`public sealed class PercentileSummary`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PercentileSummary(int Count, double Min, double P10, double P25, double P50, double P75, double P90, double P95, double P99, double Max, double Mean, double StandardDeviation)` | — |
| Property | `double Max { get; init; }` | — |
| Property | `double Mean { get; init; }` | — |
| Property | `double Min { get; init; }` | — |
| Property | `double P10 { get; init; }` | — |
| Property | `double P25 { get; init; }` | — |
| Property | `double P50 { get; init; }` | — |
| Property | `double P75 { get; init; }` | — |
| Property | `double P90 { get; init; }` | — |
| Property | `double P95 { get; init; }` | — |
| Property | `double P99 { get; init; }` | — |
| Property | `double StandardDeviation { get; init; }` | — |
| Property | `int Count { get; init; }` | — |
| Property | `PercentileSummary Empty { get; }` | — |
| Method | `double InterpolatePercentile(double[] sortedValues, double percentile)` | — |
| Method | `PercentileSummary Compute(IEnumerable<double> samples)` | — |

### `SimulationCohortReport<TScenario, TResult>` {#type-gframework-testing-simulation-simulationcohortreport-2}

`public sealed class SimulationCohortReport<TScenario, TResult>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationCohortReport(TScenario Scenario, string ScenarioName, int TotalRuns, int WinCount, double WinRate, SimulationWinBand? WinBand, bool IsWithinWinBand, PercentileSummary ScorePercentiles, PercentileSummary DurationPercentiles, IReadOnlyList<TResult> Results)` | — |
| Property | `bool IsWithinWinBand { get; init; }` | — |
| Property | `double WinRate { get; init; }` | — |
| Property | `int TotalRuns { get; init; }` | — |
| Property | `int WinCount { get; init; }` | — |
| Property | `IReadOnlyList<TResult> Results { get; init; }` | — |
| Property | `PercentileSummary DurationPercentiles { get; init; }` | — |
| Property | `PercentileSummary ScorePercentiles { get; init; }` | — |
| Property | `SimulationWinBand? WinBand { get; init; }` | — |
| Property | `string ScenarioName { get; init; }` | — |
| Property | `TScenario Scenario { get; init; }` | — |

### `SimulationDimensionSummary` {#type-gframework-testing-simulation-simulationdimensionsummary}

`public sealed class SimulationDimensionSummary`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationDimensionSummary(string DimensionKey, int TotalRuns, int WinCount, double WinRate, PercentileSummary ScorePercentiles, PercentileSummary DurationPercentiles, int AnomalyCount, IReadOnlyDictionary<string, double> CustomMetricMeans)` | — |
| Property | `double P10 { get; }` | — |
| Property | `double P50 { get; }` | — |
| Property | `double P90 { get; }` | — |
| Property | `double WinRate { get; init; }` | — |
| Property | `int AnomalyCount { get; init; }` | — |
| Property | `int TotalRuns { get; init; }` | — |
| Property | `int WinCount { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, double> CustomMetricMeans { get; init; }` | — |
| Property | `PercentileSummary DurationPercentiles { get; init; }` | — |
| Property | `PercentileSummary ScorePercentiles { get; init; }` | — |
| Property | `string DimensionKey { get; init; }` | — |

### `SimulationMatrixOptions` {#type-gframework-testing-simulation-simulationmatrixoptions}

`public sealed class SimulationMatrixOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationMatrixOptions()` | — |
| Property | `int MaxDegreeOfParallelism { get; init; }` | — |
| Property | `int RunsPerScenario { get; init; }` | — |
| Property | `SimulationWinBand? DefaultWinBand { get; init; }` | — |
| Property | `ulong BaseSeed { get; init; }` | — |
| Method | `ulong DeriveSeed(ulong baseSeed, int scenarioIndex, int runIndex)` | — |

### `SimulationMatrixReport<TScenario, TResult>` {#type-gframework-testing-simulation-simulationmatrixreport-2}

`public sealed class SimulationMatrixReport<TScenario, TResult>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationMatrixReport(IReadOnlyList<SimulationCohortReport<TScenario, TResult>> cohorts, ulong baseSeed, TimeSpan elapsed)` | — |
| Property | `bool AllWithinWinBand { get; }` | — |
| Property | `IReadOnlyList<SimulationCohortReport<TScenario, TResult>> Cohorts { get; }` | — |
| Property | `TimeSpan Elapsed { get; }` | — |
| Property | `ulong BaseSeed { get; }` | — |
| Method | `string ToJson(bool indented)` | — |
| Method | `string ToMarkdownSummary()` | — |

### `SimulationMatrixReportFormatter` {#type-gframework-testing-simulation-simulationmatrixreportformatter}

`public static class SimulationMatrixReportFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyList<SimulationDimensionSummary> GroupBy<TScenario, TResult>(SimulationMatrixReport<TScenario, TResult> report, Func<TScenario, string> dimensionKeySelector, Func<TResult, SimulationRunMetrics> metricsExtractor, Func<TResult, bool>? anomalyPredicate, IReadOnlyDictionary<string, Func<TResult, double>>? customMetricExtractors)` | — |
| Method | `IReadOnlyList<SimulationDimensionSummary> GroupBy<TScenario, TResult>(SimulationMatrixReport<TScenario, TResult> report, Func<TScenario, TResult, string> dimensionKeySelector, Func<TResult, SimulationRunMetrics> metricsExtractor, Func<TResult, bool>? anomalyPredicate, IReadOnlyDictionary<string, Func<TResult, double>>? customMetricExtractors)` | — |
| Method | `string RenderJson(IReadOnlyList<SimulationDimensionSummary> summaries, string dimensionName, bool indented)` | — |
| Method | `string RenderMarkdown(IReadOnlyList<SimulationDimensionSummary> summaries, string dimensionHeader, string? title)` | — |

### `SimulationMatrixRunner<TScenario, TResult>` {#type-gframework-testing-simulation-simulationmatrixrunner-2}

`public sealed class SimulationMatrixRunner<TScenario, TResult>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationMatrixRunner(Func<TScenario, ulong, CancellationToken, TResult> executor, Func<TResult, SimulationRunMetrics> metricsExtractor, Func<TScenario, string>? scenarioNameSelector, Func<TScenario, SimulationWinBand?>? winBandSelector)` | — |
| Method | `SimulationMatrixReport<TScenario, TResult> Run(IEnumerable<TScenario> scenarios, SimulationMatrixOptions? options, CancellationToken cancellationToken)` | — |

### `SimulationRunMetrics` {#type-gframework-testing-simulation-simulationrunmetrics}

`public readonly struct SimulationRunMetrics`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationRunMetrics(bool IsWin, double Score, double Duration)` | — |
| Property | `bool IsWin { get; init; }` | — |
| Property | `double Duration { get; init; }` | — |
| Property | `double Score { get; init; }` | — |

### `SimulationWinBand` {#type-gframework-testing-simulation-simulationwinband}

`public sealed class SimulationWinBand`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulationWinBand(double? MinWinRate, double? MaxWinRate)` | — |
| Property | `double? MaxWinRate { get; init; }` | — |
| Property | `double? MinWinRate { get; init; }` | — |
| Method | `bool Contains(double winRate)` | — |
| Method | `void Validate()` | — |

## `GFramework.Testing.Storage` {#ns-gframework-testing-storage}

### `InMemoryStorage` {#type-gframework-testing-storage-inmemorystorage}

`public sealed class InMemoryStorage`

Deterministic, thread-safe in-memory test double implementing `IStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests.

> Storage semantics (key normalization, `user://` scheme preservation, path-traversal rejection, and virtual directories) delegate directly to `InMemoryStorage` so test behavior stays aligned with runtime storage contracts.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryStorage(ISerializer? serializer)` | Deterministic, thread-safe in-memory test double implementing `IStorage` with fault-injection hooks, operation recording, and raw byte seeding for save/load failure tests. |
| Property | `Func<StorageFaultContext, Exception?>? FaultInjector { get; set; }` | Gets or sets an optional custom fault-injection callback evaluated before every storage operation. Returning a non-`null` `Exception` aborts the operation by throwing it. |
| Property | `int Count { get; }` | Gets the number of stored entries currently present in memory. |
| Property | `IReadOnlyList<StorageOperationRecord> Operations { get; }` | Gets an immutable point-in-time snapshot of all recorded storage operations. |
| Method | `byte[]? TryGetRawBytes(string key)` | Inspects raw stored bytes for `key` without triggering fault injection or recording an operation. Returns: A copy of the stored bytes, or `null` when the key does not exist. |
| Method | `int GetOperationCount(StorageOperation operation)` | Returns the number of recorded invocations of `operation`. Returns: The number of recorded invocations matching `operation`. |
| Method | `string? TryGetText(string key)` | Inspects UTF-8 decoded text for `key` without triggering fault injection or recording an operation. Returns: The decoded text, or `null` when the key does not exist. |
| Method | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Clear()` | Clears all stored entries and virtual directories while preserving fault rules and operation logs. |
| Method | `void ClearFaults()` | Removes all queued fault rules and clears `InMemoryStorage.FaultInjector`. |
| Method | `void ClearOperations()` | Clears the recorded operation log without modifying stored data or active fault rules. |
| Method | `void FailAll(StorageOperation operation, Exception exception, string? keyFilter)` | Schedules a persistent fault rule that throws `exception` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| Method | `void FailAll(StorageOperation operation, Func<StorageFaultContext, Exception> exceptionFactory, string? keyFilter)` | Schedules a persistent fault rule that invokes `exceptionFactory` on every matching operation until `InMemoryStorage.ClearFaults()` or `InMemoryStorage.Reset()` is called. |
| Method | `void FailNext(StorageOperation operation, Exception exception, string? keyFilter)` | Schedules a one-shot fault that throws `exception` on the next matching operation. |
| Method | `void Reset()` | Clears all stored entries, virtual directories, recorded operations, and fault rules. |
| Method | `void SeedRawBytes(string key, byte[] bytes)` | Seeds raw bytes directly into memory without triggering fault injection or recording an operation. |
| Method | `void SeedText(string key, string text)` | Seeds UTF-8 text directly into memory without triggering fault injection or recording an operation. |

### `StorageFaultContext` {#type-gframework-testing-storage-storagefaultcontext}

`public readonly struct StorageFaultContext`

Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StorageFaultContext(StorageOperation Operation, string Key, bool IsAsync)` | Describes a pending operation on `InMemoryStorage` passed to fault-injection hooks. |
| Property | `bool IsAsync { get; init; }` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| Property | `StorageOperation Operation { get; init; }` | The storage operation being invoked. |
| Property | `string Key { get; init; }` | The storage key or directory path associated with the operation, or an empty string when not applicable. |

### `StorageOperation` {#type-gframework-testing-storage-storageoperation}

`public enum StorageOperation`

Identifies the storage operation being executed on `InMemoryStorage` for fault injection and operation recording.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `CreateDirectory` | Directory creation (`CreateDirectoryAsync`). |
| Field | `Delete` | Key deletion (`DeleteAsync`). |
| Field | `DirectoryExists` | Directory existence check (`DirectoryExistsAsync`). |
| Field | `Exists` | Key existence check (`ExistsAsync`). |
| Field | `ListDirectories` | Child directory enumeration (`ListDirectoriesAsync`). |
| Field | `ListFiles` | Child file enumeration (`ListFilesAsync`). |
| Field | `Read` | Typed value read (`ReadAsync`). |
| Field | `ReadSnapshot` | Raw lossless snapshot read (`ReadSnapshotAsync`). |
| Field | `TryCreateSnapshot` | Atomic exclusive snapshot creation (`TryCreateSnapshotAsync`). |
| Field | `Write` | Typed value write (`WriteAsync`). |
| Field | `WriteSnapshot` | Raw lossless snapshot write (`WriteSnapshotAsync`). |

### `StorageOperationRecord` {#type-gframework-testing-storage-storageoperationrecord}

`public readonly struct StorageOperationRecord`

Records one observed operation on `InMemoryStorage`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StorageOperationRecord(StorageOperation Operation, string Key, bool IsAsync, bool Faulted)` | Records one observed operation on `InMemoryStorage`. |
| Property | `bool Faulted { get; init; }` | `true` if an injected fault aborted the operation; otherwise `false`. |
| Property | `bool IsAsync { get; init; }` | `true` for asynchronous API calls; `false` for synchronous API calls. |
| Property | `StorageOperation Operation { get; init; }` | The storage operation that was invoked. |
| Property | `string Key { get; init; }` | The storage key or directory path associated with the operation, or an empty string when not applicable. |

## `GFramework.Testing.Time` {#ns-gframework-testing-time}

### `ManualTimeSource` {#type-gframework-testing-time-manualtimesource}

`public sealed class ManualTimeSource`

Deterministic, manually controlled clock that acts simultaneously as a BCL `TimeProvider`, a coroutine `ITimeSource`, and a framework `ITimeProvider`.

> Time never advances on its own unless `ManualTimeSource.AutoStepDelta` is configured and `ManualTimeSource.Update()` is called. Timers created through `ManualTimeSource.CreateTimer(TimerCallback, object, TimeSpan, TimeSpan)` (including `Task.Delay(TimeSpan, TimeProvider)`) fire deterministically in chronological order when `ManualTimeSource.Advance(double)`, `ManualTimeSource.Advance(TimeSpan)`, or `ManualTimeSource.StepFrames(int, double)` moves the clock past their due time.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ManualTimeSource(DateTimeOffset? startUtc, TimeZoneInfo? localTimeZone, double? autoStepDelta)` | Initializes a deterministic manual time source. |
| Property | `DateTime UtcNow { get; }` | Inherited documentation. |
| Property | `double CurrentTime { get; }` | Inherited documentation. |
| Property | `double DeltaTime { get; }` | Inherited documentation. |
| Property | `double? AutoStepDelta { get; set; }` | Gets or sets an optional fixed delta in seconds applied when `ManualTimeSource.Update()` is invoked. |
| Property | `int FrameCount { get; }` | Gets the total number of manual steps applied since construction or the last `ManualTimeSource.Reset(DateTimeOffset?)`. |
| Property | `long TimestampFrequency { get; }` | Inherited documentation. |
| Property | `TimeZoneInfo LocalTimeZone { get; }` | Inherited documentation. |
| Method | `DateTimeOffset GetUtcNow()` | Inherited documentation. |
| Method | `ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)` | Inherited documentation. |
| Method | `long GetTimestamp()` | Inherited documentation. |
| Method | `void Advance(double seconds)` | Advances the clock by `seconds`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| Method | `void Advance(TimeSpan duration)` | Advances the clock by `duration`, updating `ManualTimeSource.DeltaTime`, `ManualTimeSource.CurrentTime`, `ManualTimeSource.FrameCount`, and firing any due timers. |
| Method | `void Reset(DateTimeOffset? startUtc)` | Resets elapsed time, frame count, and active timers back to zero, disposing all previously created timer handles. |
| Method | `void StepFrames(int count, double dt)` | Advances the clock by `count` consecutive frames of duration `dt` seconds. |
| Method | `void StepFrames(int count, double dt, Action<int> onFrame)` | Advances the clock by `count` frames of duration `dt` seconds, invoking `onFrame` after each frame advance with the zero-based frame index. |
| Method | `void Update()` | Inherited documentation. |
| Field | `static readonly DateTimeOffset DefaultStartUtc` | Default deterministic UTC starting timestamp (`2026-01-01T00:00:00Z`). |
