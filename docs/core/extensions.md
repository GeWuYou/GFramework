---
title: "General Extensions"
description: "Reference for GFramework.Core.Extensions: collection, 2D array, ArrayPool, Span, numeric formatting, async timeout/fallback, Store selector, and guard helpers."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["CollectionExtensions", "ArrayExtensions", "ArrayPoolExtensions", "SpanExtensions", "NumericDisplayExtensions", "NumericExtensions", "AsyncExtensions", "StoreExtensions", "StoreEventBusExtensions", "GuardExtensions", "StringExtensions", "ObjectExtensions"]
difficulty: "reference"
---

# General Extensions {#overview}

`GFramework.Core.Extensions` groups focused helper methods for collections, 2D grids, pooled buffers, zero-allocation spans, numeric display formatting, math interpolation, asynchronous timeouts/fallbacks, Store selectors, and parameter guards. Always review buffer ownership and allocation characteristics before using an extension in a hot loop.

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`) and import `GFramework.Core.Extensions`:

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Extension Categories

| Static Class | Key Members | Notes on Allocation & Ownership |
| --- | --- | --- |
| `NumericDisplayExtensions` | `ToDisplayString(NumericFormatOptions?)`, `ToCompactString(maxDecimalPlaces, formatProvider)` | Delegates to `NumericDisplay` (`NumericDisplayFormatter`); supports any `INumber<T>` (`int`, `long`, `double`, `decimal`, `BigInteger`). |
| `NumericExtensions` | `Between(min, max, inclusive)`, `Lerp(to, t)`, `InverseLerp(from, to)` | Allocation-free value calculations; `InverseLerp` throws `DivideByZeroException` when `from` equals `to`. |
| `ArrayPoolExtensions` | `RentArray`, `ReturnArray`, `GetScoped(minimumLength, clearOnReturn)` (`ref struct ScopedArray<T>`) | Stack-only `ScopedArray<T>` returns the rented array automatically on `Dispose()`; exposes `Array`, `Length`, `AsSpan(...)`, and `this[int]`. |
| `SpanExtensions` | `TryParseValue<T>(out result)` (`ISpanParsable<T>`), `CountOccurrences<T>(value)` | Zero-allocation operations over `ReadOnlySpan<char>` / `ReadOnlySpan<T>`. |
| `CollectionExtensions` | `ForEach`, `IsNullOrEmpty`, `WhereNotNull`, `ToDictionarySafe` (last key wins) | `ToDictionarySafe` allocates a new `Dictionary<TKey, TValue>` and overwrites duplicate keys. |
| `ArrayExtensions` | `IsInBounds`, `GetOrDefault`, `GetOr`, `TryGet`, `GetNeighbors4`, `GetNeighbors8`, `Enumerate`, `Width`, `Height` | Helpers for rectangular `T[,]` arrays; `GetNeighbors4`/`GetNeighbors8`/`Enumerate` return lazy `IEnumerable<T>` iterators. |
| `AsyncExtensions` | `AsyncExtensions.WithTimeoutAsync(ct => task, timeout, ct)`, `task.WithFallbackAsync(ex => fallback)` | `WithTimeoutAsync` links a timeout `CancellationTokenSource` and throws `TimeoutException` on timeout while preserving external `OperationCanceledException`. |
| `StoreExtensions` | `Select(selector, comparer?)`, `ToBindableProperty(selector, comparer?)` | Projects `IReadonlyStore<TState>` into a lazily attached `StoreSelection<TState, TSelected>` (`IReadonlyBindableProperty<TSelected>`). |
| `StoreEventBusExtensions` | `BridgeToEventBus`, `BridgeDispatchesToEventBus`, `BridgeStateChangesToEventBus` | Bridges `Store<TState>` dispatches and state changes onto `IEventBus`; returns an `IDisposable` teardown handle. |
| `GuardExtensions` | `ThrowIfNull`, `ThrowIfNullOrEmpty`, `ThrowIfNullOrWhiteSpace`, `ThrowIfEmpty` | Uses `[CallerArgumentExpression]` for automatic parameter names. |
| `StringExtensions` | `NullIfEmpty`, `Truncate(maxLength, suffix)`, `Join(separator)` | `Truncate` slices with `AsSpan` before concatenating the suffix. |
| `ObjectExtensions` / `OrEventExtensions` | `IfType<T>`, `As<T>`, `SwitchType`; `IEvent.Or(IEvent)` | Runtime type dispatch and logical-OR event composition (`OrEvent`). |

## Minimal Working Example

```csharp
using System;
using System.Buffers;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Extensions;

public static class ExtensionsDemo
{
    public static async Task RunAsync(CancellationToken ct)
    {
        // 1) Compact and custom numeric display formatting (for UI presentation only).
        string compact = 12345.ToCompactString();          // e.g., "12.3K"
        string display = 0.00123.ToDisplayString();
        float lerped = 0f.Lerp(100f, 0.25f);               // 25f
        Console.WriteLine($"{compact} | {display} | {lerped}");

        // 2) Scoped ArrayPool rental (returned automatically at end of scope).
        using var buffer = ArrayPool<int>.Shared.GetScoped(minimumLength: 16, clearOnReturn: false);
        Span<int> slice = buffer.AsSpan(0, 4);
        slice[0] = 7;
        slice[1] = 2;
        slice[2] = 7;
        slice[3] = 5;
        int sevens = ((ReadOnlySpan<int>)slice).CountOccurrences(7); // 2

        // 3) Zero-allocation span parsing.
        ReadOnlySpan<char> rawPort = "8080";
        if (rawPort.TryParseValue<int>(out var port))
        {
            Console.WriteLine($"Parsed port {port}, sevens={sevens}");
        }

        // 4) Cooperative timeout wrapper (static method on AsyncExtensions).
        int result = await AsyncExtensions.WithTimeoutAsync(
            async linkedCt =>
            {
                await Task.Delay(20, linkedCt);
                return 42;
            },
            timeout: TimeSpan.FromSeconds(1),
            cancellationToken: ct);

        Console.WriteLine($"Async result: {result}");
    }
}
```

## Pitfalls & Best Practices

::: warning End All Access Before Returning Pooled Arrays
`ArrayPool<T>.Shared.Rent` / `GetScoped` may return an array longer than `minimumLength` and containing stale elements from a prior borrower. Slice to your logical length (`buffer.AsSpan(0, count)`), pass `clearOnReturn: true` when storing object references, and never retain references to `buffer.Array` after `Dispose()`.
:::

::: warning Keep Exact Values in Domain Models and Saves
`ToCompactString()` and `ToDisplayString()` round and abbreviate numbers for human display. Always store exact numeric values in models, simulation logic, and save files, formatting only at the UI boundary.
:::

::: warning `WithFallbackAsync` Catches All Exceptions
`Task<T>.WithFallbackAsync(Func<Exception, T>)` catches any `Exception`, including `OperationCanceledException`. If you need cancellation to propagate, rethrow when `ex is OperationCanceledException` inside the fallback or handle cancellation before calling `WithFallbackAsync`.
:::

::: tip Zero-Allocation Grid Neighbors
`ArrayExtensions.GetNeighbors4` and `GetNeighbors8` are convenient for `T[,]` tables, but allocate an enumerator (and `GetNeighbors4` allocates a small direction array). For allocation-free hot loops on integer grids, prefer `GridPoint.WriteNeighbors(Span<GridPoint>)` in `GeWuYou.GFramework.Gameplay.Grid` (see [Utilities](./utility.md)).
:::

## Related Topics

- [Utilities](./utility.md) — `NumericDisplayFormatter`, `FixedTimestepClock`, `GridPoint`, and deterministic gameplay helpers.
- [Shared State](./state-management.md) — Using `Select`, `ToBindableProperty`, and `BridgeToEventBus` with `Store<TState>`.
- [Object Pools](./pool.md) — Keyed object pooling and `StringBuilderPool`.
