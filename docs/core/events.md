---
title: "Synchronous event bus"
description: "Publish instance-local, priority-ordered synchronous events with lock-free snapshot iteration and leak-safe IDisposable subscriptions."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Analyzers"]
host: "any-dotnet"
key_apis: ["IEventBus", "EventBus", "EventPropagation", "EventContext<T>", "SubscriptionScope", "Subscription", "EventListenerScope<TEvent>", "IEventStatistics", "GF_Life_002"]
difficulty: "beginner"
---

# Synchronous event bus {#overview}

`IEventBus` (`GFramework.Core.Abstractions.Events.IEventBus`) and its default implementation `EventBus` (`GFramework.Core.Events.EventBus`) provide instance-local, strongly typed synchronous pub/sub channels.

`Architecture` automatically registers `TryAddSingleton<IEventBus, EventBus>()` unless you supply a custom `IEventBus`, and you can also instantiate `new EventBus()` directly in standalone hosts or unit tests without `Architecture`.

## Minimal working example {#example}

```csharp
using System;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Events;

public readonly record struct DamageEvent(int Amount);

var events = new EventBus();
using var subscriptions = new SubscriptionScope();

// Higher priority runs first; SubscribeWithContext can stop delivery in UntilHandled mode.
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
    damage => Console.WriteLine($"Applied damage: {damage.Amount}"),
    priority: 0));

events.Publish(new DamageEvent(0), EventPropagation.UntilHandled);   // Intercepted by priority 100
events.Publish(new DamageEvent(25), EventPropagation.UntilHandled);  // Prints: Applied damage: 25
```

## Delivery {#delivery}

`EventBus` maintains one priority-ordered channel per event type `T` (`ConcurrentDictionary<Type, object>`):

1. **Priority ordering**: Larger `priority` values execute earlier; subscribers with equal priority preserve their registration order.
2. **Lock-free snapshot iteration**: Adding or removing a subscription locks only that event type's channel to build a new immutable sorted array (`_snapshot`). Calling `Publish<T>` reads the current snapshot lock-free without allocating an array, so subscribing or unsubscribing inside a callback never corrupts the in-flight iteration (changes apply to subsequent publications).
3. **Isolated nested publications**: Every `Publish<T>` call owns its own snapshot and its own `EventContext<T>` (allocated lazily only when a context-aware subscriber runs), so nested publications do not overwrite outer `IsHandled` state.
4. **Exception propagation**: If a subscriber throws an exception, delivery stops immediately and the exception propagates directly to the publisher.
5. **Optional per-instance diagnostics**: Pass `new EventBus(enableStatistics: true)` to populate `EventBus.Statistics` (`IEventStatistics`), exposing `TotalPublished`, `TotalHandled`, `TotalFailed`, `ActiveEventTypes`, `ActiveListeners`, `GetPublishCount(string)`, `GetListenerCount(string)`, `Reset()`, and `GenerateReport()`.

### Propagation modes

| Mode (`EventPropagation`) | Behavior | Typical usage |
| --- | --- | --- |
| `EventPropagation.All` (default) | Invokes every subscriber in the snapshot in descending priority order | Telemetry, HUD updates, audio triggers, achievement observers |
| `EventPropagation.UntilHandled` | Stops invoking lower-priority subscribers as soon as a `SubscribeWithContext` handler calls `context.MarkAsHandled()` | Input interception, modal overlays, damage shields/negation |
| `EventPropagation.Highest` | Invokes only subscribers whose `priority` equals the highest priority present in the snapshot | Exclusive override handlers where higher-priority layers shadow defaults |

```mermaid
sequenceDiagram
    participant Pub as "Publisher"
    participant Bus as "EventBus (Channel<T>)"
    participant High as "Subscriber (priority: 100)"
    participant Low as "Subscriber (priority: 0)"

    Pub->>Bus: "Publish(value, EventPropagation.UntilHandled)"
    Bus->>Bus: "Read immutable sorted snapshot (lock-free)"
    Bus->>High: "Invoke(EventContext<T>)"
    High->>High: "context.MarkAsHandled()"
    High-->>Bus: "Return (IsHandled = true)"
    Note over Bus,Low: "Delivery stops early; Low is skipped"
    Bus-->>Pub: "Return synchronously"
```

## Disposal and threading {#ownership}

### Independent `IDisposable` subscriptions and `SubscriptionScope`

Every `Subscribe<T>` and `SubscribeWithContext<T>` call returns an independent, idempotent `IDisposable` token (`Subscription` uses `Interlocked.Exchange` to guarantee at-most-once detachment, and channel removal matches by registration reference identity so registering the same delegate twice still detaches each subscription independently).

Group multiple subscriptions inside a `SubscriptionScope`:

- `SubscriptionScope.Dispose()` detaches all tokens in **reverse registration order**, outside the internal lock, attempting every disposal even if one fails and aggregating errors into `AggregateException`.
- Calling `SubscriptionScope.Add(token)` after the scope has already been disposed immediately disposes `token` so late subscriptions never leak.
- For tests or one-off synchronous assertions, `EventListenerScope<TEvent>` subscribes to `IEventBus`, records `IsTriggered` and `EventData`, and unsubscribes on `Dispose()`.

### Compile-time leak prevention (`GF_Life_002`)

`GeWuYou.GFramework.Analyzers` runs `SubscriptionAndPauseAnalyzer` (`GF_Life_002`), warning whenever the `IDisposable` returned by `IEventBus.Subscribe` or `IEventBus.SubscribeWithContext` is silently ignored as a bare expression statement:

```csharp
// GF_Life_002 warning: subscription handle is discarded and can never be unsubscribed.
events.Subscribe<int>(score => Console.WriteLine(score));

// Correct: capture in a SubscriptionScope owned by the component or view.
subscriptions.Add(events.Subscribe<int>(score => Console.WriteLine(score)));

// Allowed only when intentionally permanent for the lifetime of the bus:
_ = events.Subscribe<int>(score => Console.WriteLine(score));
```

### Threading contract

Channel locks protect only subscription list mutations; `EventBus` does **not** serialize callbacks or marshal them to a UI or engine thread. Callbacks always execute synchronously on the thread that called `Publish<T>`. When publishing from a background task or network worker in Godot, marshal node updates onto the Godot main thread before touching scene nodes.

## Choosing between `EventBus`, `CQRS`, and `BindableProperty` {#comparison}

| Mechanism | Execution | Return value | Keeps current value? | Pipeline / Priority | Best fit |
| --- | --- | --- | --- | --- | --- |
| **`IEventBus`** | Synchronous on publisher thread | None (`void`) | No (ephemeral event) | Priority + `EventPropagation` | Decoupled in-process facts, input interception, gameplay triggers |
| **`ICqrsRuntime.SendAsync`** | Asynchronous (`ValueTask<TResponse>`) | Single `TResponse` / `Unit` | No | `IPipelineBehavior<TRequest, TResponse>` | Commands and queries needing awaited results, DI scopes, or cross-cutting pipelines |
| **`ICqrsRuntime.PublishAsync`** | Asynchronous (`ValueTask`) | None (awaited completion) | No | `Sequential` or `TaskWhenAll` publisher | Async multi-handler notifications that perform I/O or await tasks |
| **`IBindableProperty<T>`** | Synchronous on setter thread | None | **Yes** (`Value`) | Optional initial notify on register | Continuous scalar state observed by HUD widgets (HP, score, volume) |

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Threading / Ownership contract |
| --- | --- | --- | --- |
| `IEventBus.Publish<T>(value, propagation)` | `GFramework.Core.Abstractions.Events` | Publishes synchronously to current snapshot for exact type `T` | Lock-free snapshot read; runs callbacks on caller thread; propagates callback exceptions |
| `IEventBus.Subscribe<T>(handler, priority)` | `GFramework.Core.Abstractions.Events` | Subscribes direct `Action<T>` callback | Caller owns returned idempotent `IDisposable` (`GF_Life_002`) |
| `IEventBus.SubscribeWithContext<T>(handler, priority)` | `GFramework.Core.Abstractions.Events` | Subscribes `Action<EventContext<T>>` with `MarkAsHandled()` | `EventContext<T>` is scoped to one publication |
| `SubscriptionScope` | `GFramework.Core.Events` | Collects `IDisposable` tokens and disposes them in reverse order | Thread-safe `Add`/`Dispose`; immediately disposes tokens added post-disposal |
| `EventListenerScope<TEvent>` | `GFramework.Core.Events` | Lightweight single-type listener capturing `IsTriggered` / `EventData` | Dispose when done; useful in tests and short-lived probes |
| `EasyEvents` | `GFramework.Core.Events` | Instance-scoped container of typed `IEvent` objects (`AddEvent<T>()`, `GetEvent<T>()`, `GetOrAddEvent<T>()`) | Thread-safe per instance; v4.0 removed the hidden static global `MGlobalEvents` singleton—prefer DI-injected `IEventBus` or an explicit `EasyEvents` instance |
| `EventBus.Statistics` (`IEventStatistics`) | `GFramework.Core.Events` / `Abstractions` | Per-instance publish, handle, failure, and listener metrics | Non-null only when constructed with `enableStatistics: true` |

## Common pitfalls {#pitfalls}

::: warning Always dispose view and component subscriptions on exit
Holding a lambda subscribed to a singleton `IEventBus` keeps the capturing view, Godot node, or component alive in memory and invokes callbacks on disposed objects. Store tokens in a `SubscriptionScope` and dispose it in `Destroy()` / `Dispose()` / `_ExitTree()`.
:::

::: warning Do not expect polymorphic dispatch across base event types
Channels are keyed strictly by `typeof(T)` (`_channels.TryGetValue(typeof(T), ...)`). Publishing `DerivedEvent` will not automatically invoke a subscriber registered for `BaseEvent` unless published as `Publish<BaseEvent>(...)`.
:::

::: warning Do not await `async void` lambdas inside `IEventBus.Subscribe`
`EventBus` invokes `Action<T>` synchronously and cannot observe exceptions or completion from an `async void` callback. Use `ICqrsRuntime.PublishAsync` when notification handlers perform asynchronous work.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS requests, notifications, and streams","description":"Use ICqrsRuntime.PublishAsync or SendAsync when handlers are asynchronous or need pipelines.","href":"/core/cqrs","badge":"Messaging"},
  {"title":"Bindable properties","description":"Observe persistent scalar values with IBindableProperty instead of one-shot events.","href":"/core/property","badge":"State"},
  {"title":"Analyzers","description":"Enable GF_Life_002 to catch forgotten event subscriptions at compile time.","href":"/analyzers/index","badge":"Diagnostics"},
  {"title":"Lifecycle components","description":"Attach and detach component subscriptions cleanly across Initialize and Destroy.","href":"/core/lifecycle","badge":"Lifecycle"}
]' />
