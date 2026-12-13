---
title: "Option and Result"
description: "Compose explicit presence/absence (Option<T>) and success/failure (Result<T>, Result) pipelines with clear exception and cancellation semantics."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["Option<T>", "Result<T>", "Result", "ResultExtensions", "AsyncFunctionalExtensions"]
difficulty: "intermediate"
---

# Option and Result {#overview}

`GFramework.Core.Functional` provides immutable value types—`Option<T>`, `Result<T>`, and `Result`—for making missing values and expected operation failures explicit in method signatures. Instead of hiding expected failures behind thrown exceptions or ambiguous `null` returns, callers compose the success path with `Map`, `Bind`, `Ensure`, and `Match`.

## When to Use

| Situation | Recommended Type | Why |
| --- | --- | --- |
| A lookup or optional setting may legitimately have no value | `Option<T>` | Distinguishes `Some(value)` from explicit `None` without `null` ambiguity |
| An operation may fail with an expected error and returns a value | `Result<T>` | Preserves the `Exception` cause and composes cleanly across steps |
| A void operation may succeed or fail | `Result` | Carries success/failure explicitly without allocating a dummy return value |
| Programming bugs, invariant violations, or cancellation | Exceptions (`ArgumentException`, `OperationCanceledException`) | Never swallow bugs or cancellation tokens into ordinary failure branches |

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Minimal Working Example

Compose `Option<T>` and `Result<T>` pipelines with `Map`, `Bind`, `Ensure`, `Match`, and explicit `Try` / `TryAsync` boundaries:

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Functional;
using GFramework.Core.Functional.Async;

public static class FunctionalDemo
{
    public static Option<string> FindNickname(bool hasProfile)
        => hasProfile ? Option<string>.Some("Ari") : Option<string>.None;

    public static Result<int> ParsePositivePort(string raw)
    {
        return Result<int>.Try(() => int.Parse(raw))
            .Ensure(port => port is > 0 and <= 65535, "Port must be between 1 and 65535.")
            .OnFailure(error => Console.WriteLine($"Invalid port: {error.Message}"));
    }

    public static async Task RunAsync(CancellationToken ct)
    {
        // Option<T>: handle presence and absence explicitly.
        string label = FindNickname(hasProfile: false)
            .Map(name => name.Trim())
            .Filter(name => name.Length > 0)
            .Match(some: name => name, none: () => "Guest");

        // Result<T>: chain parsing, validation, and async work.
        Result<string> endpoint = await ParsePositivePort("7777")
            .BindAsync(async port =>
            {
                await Task.Delay(10, ct);
                return Result<string>.Success($"127.0.0.1:{port}");
            });

        endpoint.Match(
            succ: addr => Console.WriteLine($"{label} connecting to {addr}"),
            fail: err => Console.WriteLine($"Connection skipped: {err.Message}"));

        // Combine aggregates multiple results and stops at the first failure.
        Result<System.Collections.Generic.List<int>> ports = new[]
        {
            ParsePositivePort("7777"),
            ParsePositivePort("8080"),
        }.Combine();

        Console.WriteLine($"Combined ports count: {ports.IfFail([]).Count}");
    }
}
```

## Exception and Cancellation Semantics

`Result` and `Result<T>` follow strict, predictable exception rules:

- **`Map`, `Bind`, `MapAsync`, `BindAsync`, `Ensure`, and `Match` do NOT swallow exceptions**: If a user delegate throws, the exception propagates to the caller so bugs are never silently hidden.
- **Only `Try` and `TryAsync` capture ordinary exceptions**: `Result.Try`, `Result.TryAsync`, `Result<T>.Try`, `Result<T>.TryAsync`, and `Func<Task<T>>.TryAsync()` catch `Exception` **except** `OperationCanceledException`.
- **Cancellation always propagates**: `OperationCanceledException` is never converted into `Result.Failure(...)` and is never retried by `AsyncFunctionalExtensions.WithRetryAsync`.
- **Uninitialized `default` safety**: `default(Result)` and `default(Result<T>)` are always treated as failures (`IsFailure == true`) backed by a shared uninitialized error (`InvalidOperationException`), never as a third ambiguous state.

## Key API & Contract

| API | Namespace | Responsibility | Ownership & Contracts |
| --- | --- | --- | --- |
| `Option<T>` | `GFramework.Core.Functional` | Immutable `readonly struct` with `Some(T)`, `None`, `IsSome`, `IsNone`, `Map`, `Bind`, `Filter`, `GetOrElse`, `Match`, `ToResult`, `ToEnumerable`. | `Some(null)` throws `ArgumentNullException`; implicit conversion maps `null` to `None`. |
| `Result<T>` | `GFramework.Core.Functional` | Immutable `readonly struct` carrying a value of type `T` or an `Exception` (`Error`). | `Success(T)`, `Failure(Exception)`, `Failure(string)`, `Map`, `Bind`, `MapAsync`, `BindAsync`, `IfFail`, `IfSucc`, `Match`, `Try`, `TryAsync`. Accessing `Error` on a success throws `InvalidOperationException`. |
| `Result` | `GFramework.Core.Functional` | Non-generic `readonly struct` for void operations (`Success()`, `Failure(...)`, `Map`, `Bind`, `ToResult<T>`, `Match`, `Try`, `TryAsync`). | Failures compare equal by exception type and ordinal message. |
| `ResultExtensions` | `GFramework.Core.Functional` | `Combine`, `OnSuccess`, `OnFailure`, `Ensure`, `ToNullable`, and `ToResult` conversions from nullable references/structs. | All delegates propagate thrown exceptions without swallowing. |
| `AsyncFunctionalExtensions` | `GFramework.Core.Functional.Async` | `WithRetryAsync(maxRetries, delay, shouldRetry, throwOriginal)` and `TryAsync()`. | Never catches or retries `OperationCanceledException`. |

## Pitfalls & Best Practices

::: warning Handle Nullable Transformations Explicitly on `Option<T>`
Because `Option<TResult>.Some(value)` rejects `null` with `ArgumentNullException`, a `Map` lambda that can return `null` will throw. When a transformation may yield no value, use `Bind` and explicitly return `Option<TResult>.Some(x)` or `Option<TResult>.None`.
:::

::: warning Never Catch Cancellation into a Result
When writing custom `try`/`catch` blocks that return `Result<T>.Failure(ex)` at I/O boundaries, always add `when (ex is not OperationCanceledException)`—or use `Result<T>.TryAsync` directly—so cooperative cancellation propagates cleanly.
:::

::: tip Preserve Original Error Types
Prefer `Result<T>.Failure(exception)` over `Result<T>.Failure(message)` at subsystem boundaries whenever callers need to inspect the concrete failure type rather than only a message string.
:::

## Related Topics

- [Functional Programming Tutorial](../tutorials/functional-programming.md) — Extended composition patterns and domain pipelines.
- [Error Handling Best Practices](../best-practices/error-handling.md) — Guidelines for choosing between `Result`, `Option`, and exceptions.
- [General Extensions](./extensions.md) — Async timeout and fallback helpers.
