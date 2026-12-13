---
title: "Write requests (Command)"
description: "Execute state-changing operations via direct application service methods or CQRS IRequest handlers when you need shared pipelines."
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions"]
host: "any-dotnet"
key_apis: ["IRequest<TResponse>", "IRequestHandler<TRequest, TResponse>", "AbstractRequestHandler<TRequest>", "AbstractRequestHandler<TRequest, TResponse>", "RequestBase<TInput, TResponse>", "Unit", "ICqrsRuntime.SendAsync"]
difficulty: "beginner"
---

# Write requests (Command) {#overview}

In GFramework, a **Command** represents a write-intent operation that validates inputs, mutates domain state, executes persistence or port effects, and optionally returns a result. There is no mandatory `ICommand` base class.

Start with a direct method on an [application service](./system.md) (such as `RunUseCases.SaveAsync`) for routine local operations. Promote a write operation to a CQRS request (`IRequest<TResponse>` or `IRequest<Unit>`) dispatched through `ICqrsRuntime.SendAsync` when multiple write operations share cross-cutting pipeline behaviors—such as structured logging, latency monitoring, validation, scoped transactions, or authorization.

## Direct service method vs CQRS write request {#when-to-use}

| Criteria | Direct service method | CQRS `IRequest<TResponse>` via `ICqrsRuntime` |
| --- | --- | --- |
| Boilerplate | Minimal (one method on a service class) | One request record + one `IRequestHandler<TRequest, TResponse>` |
| Cross-cutting pipelines | Hand-written per method | Composed centrally via `IPipelineBehavior<TRequest, TResponse>` |
| Caller coupling | Caller depends on the concrete service interface | Caller depends only on `ICqrsRuntime` and the request DTO |
| Return value | `Task` / `Task<T>` / `ValueTask<T>` | `ValueTask<TResponse>` (use `Unit` when there is no payload) |
| Best fit | Cohesive gameplay actions with local orchestration | Large applications needing uniform logging, scoping, metrics, or decoupled dispatch |

## Defining and handling a write request {#example}

Define the write message as an immutable `record` implementing `IRequest<Unit>` (for void-like writes) or `IRequest<TResponse>` (when returning an ID, version, or `Result<T>`). Implement `IRequestHandler<TRequest, TResponse>` with constructor-injected dependencies and forward `CancellationToken` to every async port:

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Events;
using GFramework.Cqrs.Abstractions.Cqrs;

public sealed record ScoreAwarded(int NewTotal);

public sealed record AwardPoints(int Delta) : IRequest<int>;

public sealed class AwardPointsHandler(
    IScoreRepository repository,
    IEventBus events) : IRequestHandler<AwardPoints, int>
{
    public async ValueTask<int> Handle(AwardPoints request, CancellationToken cancellationToken)
    {
        if (request.Delta <= 0)
            throw new ArgumentOutOfRangeException(nameof(request), "Point delta must be positive.");

        // 1. Persist or apply effect with cancellation support
        var updatedTotal = await repository.AddPointsAsync(request.Delta, cancellationToken).ConfigureAwait(false);

        // 2. Notify decoupled observers only after the write commits
        events.Publish(new ScoreAwarded(updatedTotal));

        // 3. Return the committed result to the caller
        return updatedTotal;
    }
}
```

Dispatching through `ICqrsRuntime`:

```csharp
var total = await runtime.SendAsync(new AwardPoints(100), cancellationToken).ConfigureAwait(false);
```

For commands that return no value, implement `IRequest<Unit>` and return `Unit.Value` (`GFramework.Cqrs.Abstractions.Cqrs.Unit`):

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

public sealed record ResetSession : IRequest<Unit>;

public sealed class ResetSessionHandler(GameSession session) : IRequestHandler<ResetSession, Unit>
{
    public ValueTask<Unit> Handle(ResetSession request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        session.MarkClean();
        return ValueTask.FromResult(Unit.Value);
    }
}
```

### Optional convenience base classes

Implementing `IRequest<TResponse>` and `IRequestHandler<TRequest, TResponse>` directly is recommended. If your codebase prefers explicit base types, `GeWuYou.GFramework.Cqrs` also provides:

- `AbstractRequestHandler<TRequest>` (for `IRequest<Unit>`) and `AbstractRequestHandler<TRequest, TResponse>` in `GFramework.Cqrs.Cqrs.Request`
- `RequestBase<TInput, TResponse>` in `GFramework.Cqrs.Request` (wraps an `IRequestInput` payload via `Input`)

## Write execution order {#execution-order}

Follow a consistent four-step order inside write handlers to keep state coherent under failure or cancellation:

1. **Check cancellation and validate inputs** using pure [domain rules](./rule.md) before performing I/O.
2. **Await persistence or port effects**, forwarding `cancellationToken`.
3. **Commit in-memory domain state** once effects succeed.
4. **Return the result and publish notifications** (`IEventBus.Publish` or `ICqrsRuntime.PublishAsync`) only after the write has succeeded.

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Contract |
| --- | --- | --- | --- |
| `IRequest<out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Marker contract for a request returning `TResponse` | Use immutable records; no framework base class required |
| `Unit` | `GFramework.Cqrs.Abstractions.Cqrs` | Empty value type (`Unit.Value`) for void-like write requests | Avoids external library `Unit` dependencies |
| `IRequestHandler<in TRequest, TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Handles one request type via `ValueTask<TResponse> Handle(...)` | Receives dependencies via constructor; registered as `Transient` by default |
| `ICqrsRuntime.SendAsync<TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | Dispatches a request through registered `IPipelineBehavior<TRequest, TResponse>` chain | Throws `InvalidOperationException` if no handler is registered |

## Common pitfalls {#pitfalls}

::: warning Do not wrap every trivial method in a CQRS command
If an action is local to one module and needs no shared pipeline, calling an application service method directly is simpler, faster to read, and easier to trace in the IDE.
:::

::: warning Never publish observer events before persistence succeeds
Publishing `ScoreAwarded` or `RunSaved` before `await repository.SaveAsync(...)` finishes causes views or listeners to react to state that may roll back on an I/O exception.
:::

::: warning Do not use `IEventBus.Publish` for write commands that require a result
`IEventBus` is synchronous, fire-and-forget notification delivery. When the caller needs a return value, async completion, or error handling for a write, use an application service method or `ICqrsRuntime.SendAsync`.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Read requests (Query)","description":"Return immutable snapshots and async streams without mutating domain state.","href":"/core/query","badge":"Messaging"},
  {"title":"CQRS runtime","description":"Register handlers with generated registries, compose pipeline behaviors, and configure scopes.","href":"/core/cqrs","badge":"Messaging"},
  {"title":"Application services (System)","description":"See when direct constructor-injected services are the cleaner choice.","href":"/core/system","badge":"Modeling"},
  {"title":"CQRS handler registry generator","description":"Generate compile-time handler registration with zero startup reflection.","href":"/source-generators/cqrs-handler-registry-generator","badge":"Source Generator"}
]' />
