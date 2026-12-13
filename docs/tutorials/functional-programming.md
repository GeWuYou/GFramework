---
title: "Compose Fallible Computations"
description: "Model absent values with Option<T> and expected failures with Result / Result<T> to build readable, explicit application pipelines."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8 / 9 / 10 (Host-agnostic)"
key_apis: ["Option<T>", "Result", "Result<T>", "Result.Try", "Result.TryAsync"]
difficulty: "beginner"
---

# Compose Fallible Computations {#overview}

Returning `null` for "not found" or throwing exceptions for routine validation and I/O failures hides error paths from method signatures. `GFramework.Core.Functional` provides lightweight readonly structs — `Option<T>`, `Result`, and `Result<T>` — so callers see absence and failure directly in the type system and compose multi-step workflows with `Map`, `Bind`, and `Match`.

## Choosing Between `Option<T>`, `Result<T>`, and Exceptions

| Pattern | Use When | Example |
| --- | --- | --- |
| `Option<T>` | A value may legitimately be absent and no failure reason is needed | Optional player nickname, active equipped weapon, cached lookup |
| `Result` / `Result<T>` | An operation can fail in an expected way and the caller needs the reason | Validating input, parsing a save file, committing a rename |
| Exceptions | Truly unexpected bugs, violated preconditions, or cooperative cancellation (`OperationCanceledException`) | Null arguments (`ArgumentNullException`), disposed resources, `CancellationToken` |

## Prerequisites & Goal

- **Prerequisites**: .NET 8 / 9 / 10 SDK and `GeWuYou.GFramework.Core`.
- **Goal**: Display an optional nickname safely with `Option<string>`, chain a fallible validation + persistence flow with `Result<T>.Bind`, and handle outcomes explicitly at the service boundary.

## Step 1: Represent Optional Values with `Option<T>`

`Option<T>.Some(value)` rejects `null`, guaranteeing `IsSome` always carries a real value. Combine `Filter`, `Map`, and `Match` (or `GetOrElse`) at display time:

```csharp
using GFramework.Core.Functional;

static Option<string> ParseNickname(string? raw)
{
    return string.IsNullOrWhiteSpace(raw)
        ? Option<string>.None
        : Option<string>.Some(raw.Trim());
}

var displayName = ParseNickname(rawNickname)
    .Filter(static name => name.Length <= 24)
    .Match(
        some: static name => name,
        none: static () => "Guest");
```

## Step 2: Chain Fallible Steps with `Result` and `Result<T>`

Use `ToResult(...)` to promote a missing `Option<T>` into a failure with a clear reason, chain subsequent steps with `Bind`, wrap throwing boundaries with `Result.Try` / `Result.TryAsync`, and resolve both branches at the service boundary with `Match`:

```csharp
using System;
using GFramework.Core.Functional;

static Result<string> ValidateNickname(string? raw)
{
    return ParseNickname(raw)
        .ToResult("Nickname cannot be empty.")
        .Bind(static name => name.Length is >= 2 and <= 24
            ? Result<string>.Success(name)
            : Result<string>.Failure("Nickname must be 2-24 characters."));
}

static Result PersistNickname(string validNickname, Action<string> writeToStore)
{
    // Result.Try captures ordinary exceptions while letting OperationCanceledException propagate
    return Result.Try(() => writeToStore(validNickname));
}

string statusMessage = ValidateNickname(userInput)
    .Bind(name => PersistNickname(name, SaveToProfile).ToResult(name))
    .Match(
        onSuccess: static savedName => $"Saved profile: {savedName}",
        onFailure: static error => $"Save failed: {error.Message}");
```

::: warning Important Contracts for `Result` and `Result<T>`
- **Default value is failure**: An uninitialized `default(Result<T>)` has `IsFailure == true` (carrying `ResultError.Uninitialized`) — never an ambiguous third state.
- **`Map` / `Bind` do not swallow delegate exceptions**: Only explicit `Result.Try(...)` / `Result.TryAsync(...)` catch ordinary exceptions, and **cancellation (`OperationCanceledException`) always propagates** instead of being converted into a failure.
:::

## Verification

Run Core functional tests from the repository root to explore full `Option<T>`, `Result`, and async composition scenarios:

```bash
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~Functional"
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Core Option & Result Reference", "description": "Full API reference for Option, Result, Pipe, and async functional extensions.", "href": "/core/functional", "badge": "Reference" },
  { "title": "Test Game Rules and Use Cases", "description": "Write fast pure-C# unit tests verifying both success and failure Result paths.", "href": "/tutorials/unit-testing", "badge": "Testing" }
]' />
