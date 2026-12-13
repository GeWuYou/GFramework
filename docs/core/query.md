---
title: "Read requests (Query)"
description: "Return side-effect-free snapshots, projections, and asynchronous streams via direct read methods or CQRS handlers."
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions"]
host: "any-dotnet"
key_apis: ["IRequest<TResponse>", "IRequestHandler<TRequest, TResponse>", "IStreamRequest<TResponse>", "IStreamRequestHandler<TRequest, TResponse>", "AbstractStreamRequestHandler<TRequest, TResponse>", "ICqrsRuntime.SendAsync", "ICqrsRuntime.CreateStream"]
difficulty: "beginner"
---

# Read requests (Query) {#overview}

In GFramework, a **Query** is a side-effect-free read operation that returns an immutable or detached projection tailored to the caller. Reads and writes can share the same domain model and storage ports—there is no requirement to maintain separate read/write databases or inherit from an `IQuery` base class.

Use a plain read method on a service when you do not need cross-cutting pipelines. When reads benefit from shared logging, caching, latency monitoring, authorization, or scoped dependencies, express them as CQRS `IRequest<TResponse>` (single snapshot) or `IStreamRequest<TResponse>` (incremental async sequence).

## Choosing a read mechanism {#when-to-use}

| Mechanism | Return shape | Pipeline support | Best fit |
| --- | --- | --- | --- |
| **Direct read method** | `T` / `Task<T>` | None (explicit code) | Local UI reads, simple lookups, synchronous model queries |
| **CQRS request (`IRequest<TResponse>`)** | `ValueTask<TResponse>` | `IPipelineBehavior<TRequest, TResponse>` | Single snapshot or DTO needing shared telemetry, caching, or scoped DB access |
| **CQRS stream (`IStreamRequest<TResponse>`)** | `IAsyncEnumerable<TResponse>` | `IStreamPipelineBehavior<TRequest, TResponse>` | Large result sets, incremental search, save-slot scanning, chunked loading |
| **Bindable property (`IReadonlyBindableProperty<T>`)** | Push notifications on change | None | Live scalar HUD values (HP, score, timer) observed continuously by views |

## Single-result query example {#single-query}

Define a read request as an immutable `record` implementing `IRequest<TResponse>`, inject only the read dependencies into `IRequestHandler<TRequest, TResponse>`, and return a detached snapshot record:

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

public sealed record SessionStatusSnapshot(long Generation, bool IsRetired, bool HasChanges);

public sealed record GetSessionStatus : IRequest<SessionStatusSnapshot>;

public sealed class GetSessionStatusHandler(GameSession session)
    : IRequestHandler<GetSessionStatus, SessionStatusSnapshot>
{
    public ValueTask<SessionStatusSnapshot> Handle(
        GetSessionStatus request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = new SessionStatusSnapshot(
            session.Generation,
            session.IsRetired,
            session.HasChanges);
        return ValueTask.FromResult(snapshot);
    }
}
```

Consume the query through `ICqrsRuntime.SendAsync`:

```csharp
var status = await runtime.SendAsync(new GetSessionStatus(), cancellationToken).ConfigureAwait(false);
```

## Streaming query example {#stream-query}

When reading many items incrementally (such as save slots, mod manifests, or paginated leaderboard entries), implement `IStreamRequest<TResponse>` and `IStreamRequestHandler<TRequest, TResponse>` (or optional `AbstractStreamRequestHandler<TRequest, TResponse>`):

```csharp
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using GFramework.Cqrs.Abstractions.Cqrs;

public sealed record ListSaveSlotIds(int Limit) : IStreamRequest<string>;

public sealed class ListSaveSlotIdsHandler(ISaveCatalog catalog)
    : IStreamRequestHandler<ListSaveSlotIds, string>
{
    public async IAsyncEnumerable<string> Handle(
        ListSaveSlotIds request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var yielded = 0;
        await foreach (var slotId in catalog.EnumerateIdsAsync(cancellationToken).ConfigureAwait(false))
        {
            if (yielded >= request.Limit)
                yield break;

            yield return slotId;
            yielded++;
        }
    }
}
```

Enumerate the stream inside the caller's scope and keep that scope alive until enumeration completes:

```csharp
await using var scope = scopeFactory.CreateAsyncScope();
var runtime = scope.ServiceProvider.GetRequiredService<ICqrsRuntime>();

await foreach (var slotId in runtime.CreateStream(new ListSaveSlotIds(20), cancellationToken)
                   .ConfigureAwait(false))
{
    Console.WriteLine(slotId);
}
```

## Snapshot isolation discipline {#snapshot-isolation}

Queries should return read-only projections, `record` values, `IReadOnlyList<T>`, or defensive copies (such as `DodgePreferences.Copy()`) rather than live mutable domain collections. Returning live `List<T>` or mutable entity references lets views accidentally bypass domain invariants.

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Contract / Lifetime |
| --- | --- | --- | --- |
| `IRequest<out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Single-result query message | Keep immutable and side-effect-free |
| `IRequestHandler<in TRequest, TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Produces one `ValueTask<TResponse>` | Invoked through `IPipelineBehavior<TRequest, TResponse>` |
| `IStreamRequest<out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Streaming query message | Returns elements lazily via `IAsyncEnumerable<TResponse>` |
| `IStreamRequestHandler<in TRequest, out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Produces `IAsyncEnumerable<TResponse>` | Mark `cancellationToken` with `[EnumeratorCancellation]` |
| `ICqrsRuntime.CreateStream<TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Dispatches stream through `IStreamPipelineBehavior<TRequest, TResponse>` | Caller DI scope must stay open for the entire `await foreach`; throws `InvalidOperationException` if no handler is registered |

## Common pitfalls {#pitfalls}

::: warning Never mutate domain state inside a query handler
A query should be safe to retry, cache, or call on demand from UI refresh loops. Keep state mutations strictly inside [write requests](./command.md) or [application services](./system.md).
:::

::: danger Do not dispose a DI scope before stream enumeration finishes
`CreateStream` returns a lazy `IAsyncEnumerable<TResponse>`. If you resolve a scoped `ICqrsRuntime` inside a `using var scope = ...` block and return the `IAsyncEnumerable<TResponse>` to a caller outside that block, scoped dependencies will already be disposed before the first element is pulled. Always `await foreach` inside the scope's lifetime.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS requests, notifications, and streams","description":"Configure AddCqrsRuntime, AddScopedCqrsRuntime, pipelines, and generated handler registries.","href":"/core/cqrs","badge":"Messaging"},
  {"title":"Write requests (Command)","description":"Pair side-effect-free reads with safe write handlers.","href":"/core/command","badge":"Messaging"},
  {"title":"Domain state (Model)","description":"Design models that expose clean read-only properties and snapshots.","href":"/core/model","badge":"Modeling"},
  {"title":"Bindable properties","description":"Use reactive properties when HUD widgets need continuous push updates.","href":"/core/property","badge":"State"}
]' />
