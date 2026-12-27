---
title: "Synchronous Event Bus and Lightweight Events"
description: "Broadcast priority-ordered game facts with IEventBus, pick Event<T>, PriorityEvent<T>, FilterableEvent<T>, WeakEvent<T>, or instance-scoped EasyEvents when needed, and eliminate subscription leaks with SubscriptionScope and GF_Life_002."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Analyzers"]
host: "any-dotnet"
key_apis: ["IEventBus", "EventBus", "EventPropagation", "EventContext<T>", "SubscriptionScope", "EventListenerScope<TEvent>", "Event<T>", "PriorityEvent<T>", "FilterableEvent<T>", "WeakEvent<T>", "EasyEvents", "StoreEventBusExtensions", "IEventStatistics", "GF_Life_002"]
difficulty: "beginner"
---

# Synchronous Event Bus and Lightweight Events {#overview}

When your hero takes a critical hit in combat, five systems want to react at once: the HUD flashes the health bar, audio plays a hit sound, the camera shakes, achievements count damage taken, and a shield buff might even intercept and nullify the blow before HP drops. If your combat resolver holds direct references to all five systems, your codebase quickly turns into a tangled web—and worse, the moment a scene transition frees the old HUD, any forgotten event handler keeps that dead node alive in memory and crashes with `ObjectDisposedException` on the next hit.

GFramework gives you two complementary layers of synchronous events: an instance-scoped **`IEventBus`** for decoupled cross-subsystem broadcasts, plus lightweight local event primitives (**`Event<T>`**, **`PriorityEvent<T>`**, **`FilterableEvent<T>`**, **`WeakEvent<T>`**, and **`EasyEvents`**). Every subscription follows one consistent rule: **it returns an `IDisposable` token** so you can track and cleanly unsubscribe everything when a view or component exits.

## When to Use vs When Not to Use {#when-to-use}

Pick the tool that fits the signal:

- **Use `IEventBus` when:**
  - Multiple independent subsystems need to react to a transient gameplay fact (damage dealt, wave cleared, achievement unlocked, item picked up).
  - You need priority-ordered interception (for example, an invulnerability or shield listener at `priority: 100` cancels damage before lower-priority HP and VFX handlers run).
- **Use local event classes (`Event<T>`, `PriorityEvent<T>`, `FilterableEvent<T>`, `WeakEvent<T>`) when:**
  - The signal belongs to one specific object instance (a single weapon firing, one enemy switching aggro) and doesn't belong on an application-wide typed channel.
- **Do NOT force these into `IEventBus`:**
  - **Operations that return a value or run async I/O** (saving a slot, purchasing from a shop): use [CQRS Requests and Notifications](./cqrs.md).
  - **Persistent scalar state** (current HP, gold, master volume): use [Bindable Properties](./property.md) (`BindableProperty<T>`) so newly opened UI panels immediately receive the current value.
  - **Tightly coupled 60Hz hot loops**: direct method calls or [Arch ECS](../ecs/arch.md) are simpler and easier to profile.

## Minimal Working Example {#example}

`Architecture` automatically registers a singleton `IEventBus` (backed by `EventBus`), and you can also instantiate `new EventBus()` directly in pure rules or unit tests:

```csharp
using System;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;

var events = new EventBus();
using var subscriptions = new SubscriptionScope();

// Higher-priority shield handler runs first and can stop propagation via MarkAsHandled().
subscriptions.Add(events.SubscribeWithContext<DamageEvent>(
    context =>
    {
        if (context.Data.Amount <= 0)
        {
            context.MarkAsHandled();
        }
    },
    priority: 100));

subscriptions.Add(events.Subscribe<DamageEvent>(
    damage => Console.WriteLine($"Hero took {damage.Amount} damage"),
    priority: 0));

events.Publish(new DamageEvent(0), EventPropagation.UntilHandled);   // Intercepted by shield
events.Publish(new DamageEvent(25), EventPropagation.UntilHandled);  // Output: Hero took 25 damage

public readonly record struct DamageEvent(int Amount);
```

## Delivery and Propagation Modes {#delivery}

`EventBus` maintains a separate priority-ordered channel per exact event type `typeof(T)` (`ConcurrentDictionary<Type, object>`), with five core guarantees:

1. **Deterministic priority ordering**: Higher `priority` values run first; equal priorities strictly preserve registration order.
2. **Lock-free snapshot iteration**: Adding or removing subscriptions locks only that event type's channel and swaps an immutable ordered snapshot array. `Publish<T>` reads the snapshot lock-free with zero extra array allocations—mutating subscriptions inside a callback never corrupts the in-flight dispatch and takes effect on subsequent publishes.
3. **Nested publish isolation**: Each `Publish<T>` gets its own snapshot and on-demand `EventContext<T>`, so nested publishes never overwrite an outer publish's `IsHandled` flag.
4. **Direct exception propagation**: If any listener throws, delivery stops immediately and the exception propagates to the publisher so bugs surface right away.
5. **Opt-in instance statistics**: Create `new EventBus(enableStatistics: true)` to inspect `EventBus.Statistics` (`IEventStatistics`)—including `TotalPublished`, `TotalHandled`, `TotalFailed`, `ActiveEventTypes`, `ActiveListeners`, and `GenerateReport()`—when diagnosing event storms or leaked listeners.

| Mode (`EventPropagation`) | Delivery Behavior | Typical Game Use Case |
| --- | --- | --- |
| `EventPropagation.All` (default) | Invokes every listener in the snapshot from highest to lowest priority | Combat log, HUD refresh, audio cues, achievement counters |
| `EventPropagation.UntilHandled` | Stops immediately once any `SubscribeWithContext` handler calls `context.MarkAsHandled()` | Modal dialogs consuming input, shield/invulnerability blocking damage, hotkey overrides |
| `EventPropagation.Highest` | Invokes only listeners sharing the snapshot's highest `priority` | High-priority overlay exclusively overriding default behavior |

```mermaid
sequenceDiagram
    participant Combat as "Combat Resolver (Publisher)"
    participant Bus as "EventBus (Channel<DamageEvent>)"
    participant Shield as "Shield Handler (priority: 100)"
    participant Hud as "Hit Feedback (priority: 0)"

    Combat->>Bus: "Publish(damage, EventPropagation.UntilHandled)"
    Bus->>Bus: "Lock-free read of immutable ordered snapshot"
    Bus->>Shield: "Invoke(EventContext<DamageEvent>)"
    Shield->>Shield: "Damage absorbed -> context.MarkAsHandled()"
    Shield-->>Bus: "Return (IsHandled = true)"
    Note over Bus,Hud: "Propagation halted; Hud skipped"
    Bus-->>Combat: "Return synchronously"
```

## Lightweight Local Event Family and `EasyEvents` {#event-variants}

When an event belongs to a single object instance—or when you need filtering or weak target references—reach for these specialized types in `GFramework.Core.Events`:

| Type | Capabilities | Best Fit |
| --- | --- | --- |
| `Event<T>` / `Event<T, TK>` | Minimal strongly typed 1- or 2-argument local event; `Register` returns `IDisposable`, plus `Trigger` and `GetListenerCount` | Local signals owned by one entity or component (weapon fired, cooldown ready) |
| `PriorityEvent<T>` | Same priority ordering, lock-free snapshots, and `EventPropagation` rules as `EventBus` | Interception chains scoped to one object (a single UI panel's input pipeline) |
| `FilterableEvent<T>` | Supports `AddFilter(IEventFilter<T>)` and optional `EventStatistics` (built-in `PredicateEventFilter<T>` and `SamplingEventFilter<T>`) | High-frequency VFX or telemetry signals that need conditional dropping or rate sampling |
| `WeakEvent<T>` | Holds instance targets via `WeakReference` and prunes dead targets automatically (static handlers stay strongly rooted until detached); caches open invokers under JIT and falls back cleanly to `CreateDelegate` on NativeAOT | Diagnostic or cache notifications where short-lived observers cannot always unsubscribe explicitly (still prefer explicit `Dispose` whenever possible) |
| `EasyEvents` | Thread-safe **instance-only** container for strongly typed `IEvent` instances (`AddEvent<T>()`, `GetEvent<T>()`, `GetOrAddEvent<T>()`) | Grouping a set of custom `IEvent` channels on an explicitly owned context object |

```csharp
using System;
using GFramework.Core.Events;
using GFramework.Core.Events.Filters;

// 1. Filter or sample noisy VFX signals
var sparkEvent = new FilterableEvent<int>();
sparkEvent.AddFilter(new PredicateEventFilter<int>(damage => damage < 10)); // Drop chip damage below 10
using var sparkSub = sparkEvent.Register(damage => Console.WriteLine($"Spawn heavy spark ({damage})"));
sparkEvent.Trigger(5);   // Filtered out
sparkEvent.Trigger(42);  // Output: Spawn heavy spark (42)

// 2. Instance-only EasyEvents container (no hidden global static singleton)
var roomEvents = new EasyEvents();
var onWaveStarted = roomEvents.GetOrAddEvent<WaveStartedEvent>();
using var waveSub = onWaveStarted.Register(wave => Console.WriteLine($"Wave {wave} started"));
onWaveStarted.Trigger(1);

public sealed class WaveStartedEvent : Event<int>;
```

::: warning v4.0 Breaking Change: Static `MGlobalEvents` Removed
v4.0 removed the hidden static `EasyEvents` singleton (`MGlobalEvents`) so run restarts and parallel unit tests can never leak state into each other. Inject an instance-scoped `IEventBus` via DI, or hold an explicit `new EasyEvents()` on your session object.
:::

## Bridging Centralized `Store<TState>` to `IEventBus` {#store-bridge}

If legacy modules subscribe to `IEventBus` while newer modules have migrated to centralized state in `Store<TState>` (see [State Management](./state-management.md)), use `GFramework.Core.Extensions.StoreEventBusExtensions` to bridge them incrementally:

```csharp
using System;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;
using GFramework.Core.Extensions;
using GFramework.Core.StateManagement;

static IDisposable AttachStoreBridge(Store<int> scoreStore, IEventBus eventBus)
{
    // Returns an IDisposable bridge handle; events publish strictly after Store commits and releases its lock.
    return scoreStore.BridgeToEventBus(
        eventBus,
        publishDispatches: true,
        publishStateChanges: true);
}
```

- `BridgeDispatchesToEventBus` publishes `StoreDispatchedEvent<TState>` after every committed `Dispatch` (even if the state value did not change; aborted dispatches that threw are never published).
- `BridgeStateChangesToEventBus` reuses `Store`'s own coalescing semantics and publishes `StoreStateChangedEvent<TState>` only when state actually changes (emitting only the final state for batched updates).
- Both bridges publish strictly **after** `Store` releases its internal lock, so event listeners can safely read committed state or dispatch follow-up actions without deadlocking.

## Disposal, Threading, and Leak Prevention {#ownership}

### Group Subscriptions with `SubscriptionScope`

Every `IDisposable` token returned by `Subscribe<T>` and `SubscribeWithContext<T>` uses `Interlocked.Exchange` internally so disposal is **idempotent** (calling `Dispose()` twice is safe), and unsubscribes by registration identity (registering the same delegate twice still detaches each subscription independently).

Collect all tokens owned by a view or component into one `SubscriptionScope`:

- `SubscriptionScope.Dispose()` releases tokens outside its lock in **reverse registration order**; if one token throws, remaining tokens are still disposed and failures are aggregated into an `AggregateException`.
- Calling `Add(token)` on an already-disposed scope disposes `token` immediately, preventing late async callbacks from leaking new subscriptions.
- In unit tests or temporary probes, use `EventListenerScope<TEvent>` to assert `IsTriggered` and `EventData` with automatic cleanup at the end of a `using` block.

### Catch Missing Unsubscribes at Compile Time (`GF_Life_002`)

With `GeWuYou.GFramework.Analyzers` installed, `SubscriptionAndPauseAnalyzer` reports **`GF_Life_002`** whenever you silently drop the `IDisposable` returned by `IEventBus.Subscribe` or `SubscribeWithContext`:

```csharp
// GF_Life_002 warning: subscription token discarded—this will leak when the owner exits!
events.Subscribe<int>(score => Console.WriteLine(score));

// Recommended: hand it to a view/component SubscriptionScope disposed in Destroy() / _ExitTree().
subscriptions.Add(events.Subscribe<int>(score => Console.WriteLine(score)));

// Only use an explicit discard if the subscription truly lives as long as the EventBus itself:
_ = events.Subscribe<int>(score => Console.WriteLine(score));
```

### Threading Contract

Channel locks protect only subscription list mutations. `EventBus` does **not** serialize listener callbacks and does **not** marshal execution onto a UI or engine thread—callbacks always execute synchronously on the thread calling `Publish<T>`. If a background or networking thread publishes an event, marshal back to the Godot main thread before touching any scene-tree node.

## Choosing Between `EventBus`, `CQRS`, and `BindableProperty` {#comparison}

| Mechanism | Execution | Return Value | Retains Current Value | Pipeline / Priority | Best Fit |
| --- | --- | --- | --- | --- | --- |
| **`IEventBus`** | Synchronous on publisher thread | None (`void`) | No (transient fact) | Priority + `EventPropagation` | Cross-subsystem fact broadcasts, input interception, shield/damage hooks |
| **`ICqrsRuntime.SendAsync`** | Async (`ValueTask<TResponse>`) | Single `TResponse` / `Unit` | No | `IPipelineBehavior<TRequest, TResponse>` | Commands and queries needing return values, DI scopes, or cross-cutting middleware |
| **`ICqrsRuntime.PublishAsync`** | Async (`ValueTask`) | None (awaitable completion) | No | `Sequential` / `ContinueOnException` / `TaskWhenAll` | Multicast notifications whose handlers perform async I/O |
| **`IBindableProperty<T>`** | Synchronous on setter thread | None | **Yes** (`Value`) | Optional immediate push on subscribe | Scalar state observed continuously by HUDs (HP, gold, settings) |

## Key API and Contracts {#api-reference}

| API | Namespace | Responsibility | Threading & Ownership Contract |
| --- | --- | --- | --- |
| `IEventBus.Publish<T>(value, propagation)` | `GFramework.Core.Abstractions.Events` | Publishes synchronously to the current snapshot for exact type `T` | Lock-free snapshot read; synchronous on publisher thread; listener exceptions propagate |
| `IEventBus.Subscribe<T>` / `SubscribeWithContext<T>` | `GFramework.Core.Abstractions.Events` | Registers `Action<T>` or `Action<EventContext<T>>` with `MarkAsHandled()` | Returns an idempotent `IDisposable` token checked by `GF_Life_002` |
| `SubscriptionScope` / `EventListenerScope<TEvent>` | `GFramework.Core.Events` | Reverse-order batch unsubscription and single-event test probe | `SubscriptionScope` is thread-safe; late `Add` after `Dispose` immediately disposes the token |
| `Event<T>` / `PriorityEvent<T>` / `FilterableEvent<T>` / `WeakEvent<T>` | `GFramework.Core.Events` | Local strongly typed, prioritized, filterable, and weak-reference events | All return `IDisposable` tokens; `PriorityEvent`, `FilterableEvent`, and `WeakEvent` are thread-safe |
| `EasyEvents` | `GFramework.Core.Events` | Instance-scoped strongly typed `IEvent` container | Thread-safe; v4.0 removed static `MGlobalEvents` |
| `StoreEventBusExtensions` | `GFramework.Core.Extensions` | `BridgeToEventBus`, `BridgeDispatchesToEventBus`, `BridgeStateChangesToEventBus` | Returns `IDisposable` bridge handle; publishes strictly after Store unlocks |

## Common Pitfalls {#pitfalls}

::: warning Dropping subscription tokens causes memory leaks and "ghost callbacks"
A lambda passed to a singleton `IEventBus` strongly captures its enclosing UI view or Godot node. If you forget to dispose the `IDisposable` token on scene teardown, the dead view stays rooted in memory and keeps firing callbacks against freed nodes. Collect tokens in a `SubscriptionScope`, dispose it in `Destroy()` / `Dispose()` / `_ExitTree()`, and keep `GF_Life_002` enabled.
:::

::: warning Channels match exact `typeof(T)`—there is no automatic base-class dispatch
`EventBus` keys channels by `typeof(T)`. Calling `Publish(new CritDamageEvent())` will **not** notify `Subscribe<DamageEvent>` listeners unless you explicitly call `Publish<DamageEvent>(evt)`.
:::

::: warning Never pass `async void` delegates to `IEventBus.Subscribe`
`EventBus` invokes `Action<T>` synchronously; it cannot await `async void` completion or catch its exceptions (which can crash the process). Whenever handlers must `await` async work, use [CQRS notifications](./cqrs.md) instead.
:::

::: warning Do not use `WeakEvent<T>` as a substitute for deterministic teardown
`WeakEvent<T>` only clears dead targets after GC runs, and closures capturing outer state or static methods have subtle lifetime rules. For views and components with clear open/close boundaries, explicit `IEventBus` + `SubscriptionScope` is always more predictable.
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS Requests, Notifications, and Streams","description":"Use ICqrsRuntime when handlers require async execution, return values, or middleware pipelines.","href":"/core/cqrs.html","badge":"Messaging"},
  {"title":"Bindable Properties","description":"Observe persistent scalar state with BindableProperty<T> instead of one-shot events.","href":"/core/property.html","badge":"State"},
  {"title":"State Management","description":"Explore immutable Store<TState> and incremental bridging to EventBus.","href":"/core/state-management.html","badge":"State"},
  {"title":"Roslyn Analyzers","description":"Enable GF_Life_002 to catch leaked event subscriptions at compile time.","href":"/analyzers/index.html","badge":"Diagnostics"}
]' />
