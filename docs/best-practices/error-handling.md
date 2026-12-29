---
title: "Handle failures and cancellation"
description: "Distinguish expected Result failures from unexpected exceptions, propagate CancellationToken, and keep saves and resources atomic."
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Game"
host: "any-dotnet-or-godot"
key_apis:
  - "Result"
  - "Result<T>"
  - "Option<T>"
  - "CancellationToken"
  - "VersionedDocumentStore<T>"
difficulty: "intermediate"
---

# Handle failures and cancellation {#overview}

Reliable games classify failures deliberately at every use-case boundary so players see actionable feedback instead of frozen dialogs, half-written saves, or unhandled exceptions crashing the main loop.

## Failure taxonomy {#taxonomy}

| Failure category | Recommended representation | Logging & UI behavior |
| --- | --- | --- |
| **Expected domain rejection** (insufficient gold, locked level, invalid form input) | `Result` / `Result<T>` or typed domain outcome record | Log at `Debug`/`Information` if needed; present a localized, actionable message to the player. |
| **Cooperative cancellation** (player closes dialog, scene unloads, app shuts down) | `OperationCanceledException` matching the caller's `CancellationToken` | Do **not** treat as an application error; clean up transient state and exit gracefully. |
| **Recoverable I/O or remote failure** (disk full, corrupt save, network timeout) | Structured result (`DocumentLoadResult<T>`, `Result<T>`, or `PeerDisconnectReason`) | Log full diagnostic context (`Warning`/`Error`) and offer retry, fallback slot, or offline action. |
| **Programming bug / broken invariant** (`ArgumentNullException`, impossible state) | Throw exception (fail fast in dev/tests) | Log at `Error`/`Critical` at the host boundary with operation ID; never swallow silently. |

## Returning `Result<T>` for expected domain outcomes {#result-pattern}

Use `GFramework.Core.Functional.Result<T>` to compose fallible domain operations without exception-driven control flow:

```csharp
using GFramework.Core.Functional;

public sealed class CraftItemUseCase(IInventoryModel inventory, IRecipeCatalog recipes)
{
    public Result<CraftedItem> TryCraft(string recipeId)
    {
        return recipes.Find(recipeId)
            .ToResult($"Recipe '{recipeId}' does not exist.")
            .Bind(recipe => inventory.HasMaterials(recipe)
                ? Result<Recipe>.Success(recipe)
                : Result<Recipe>.Failure("Insufficient crafting materials."))
            .Map(recipe =>
            {
                inventory.Consume(recipe.Ingredients);
                return inventory.AddItem(recipe.OutputItemId);
            });
    }
}
```

### Avoid: Swallowing exceptions or conflating cancellation with errors {#avoid-swallowing}

```csharp
// DON'T: Catches OperationCanceledException and hides the real cause
try
{
    await SaveSlotAsync(slot, ct);
}
catch (Exception)
{
    return false;
}
```

### Prefer: Preserving cancellation and logging structured failures {#prefer-cancellation}

```csharp
// DO: Re-throw cooperative cancellation; log unexpected faults with context
try
{
    await SaveSlotAsync(slot, ct);
    return Result.Success();
}
catch (OperationCanceledException) when (ct.IsCancellationRequested)
{
    throw;
}
catch (Exception ex)
{
    logger.LogError(ex, "Failed to save slot {SlotId}", slot.Id);
    return Result.Failure(ex);
}
```

## Propagating `CancellationToken` through async flows {#cancellation}

- Pass `CancellationToken` into every async CQRS handler (`IRequestHandler<TRequest, TResponse>`), save/load call, config reload, and network request.
- Link UI/scene-scoped tokens (`CancellationTokenSource.CreateLinkedTokenSource`) to the host shutdown token so unloading a scene immediately cancels in-flight asset or network work.
- Inside Godot nodes and UI lifecycle classes, avoid `ConfigureAwait(false)` on awaits that resume onto Godot APIs (enforced by `GF_Life_003`).

## Atomic preparation before commit {#atomic-commit}

When saving player progress, migrating save schemas, or hot-reloading configuration:

1. **Validate and stage first**: Serialize, migrate, and validate the complete payload before touching the live state or primary save file.
2. **Swap or commit atomically**: Replace active state/files only after staging succeeds; keep the prior valid save/snapshot intact on failure.
3. **Scope resource leases with `using`**: Acquire resources via `using var lease = await resources.AcquireAsync<T>(key, ct);` so exceptions or cancellations automatically decrement reference counts (enforced by `GF_Life_001`).

::: warning Never leave `async void` unguarded
In Godot C# signal handlers where `async void` is unavoidable, wrap the entire body in a `try / catch` block that handles `OperationCanceledException` separately and logs any unexpected exception through `ILogger`. Uncaught exceptions inside `async void` can terminate the host process or silently corrupt UI state.
:::

## Related pages {#related}

- [Option and Result](../core/functional.md)
- [Data and versioned saves](../game/data.md)
- [Resource leases](../core/resource.md)
- [Compose fallible computations](../tutorials/functional-programming.md)
