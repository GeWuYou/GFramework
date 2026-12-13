---
title: "Option 与 Result"
description: "通过不可变值类型 Option<T>、Result<T> 与 Result 显式表达缺席与预期失败，并保持清晰的异常与取消传播语义。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["Option<T>", "Result<T>", "Result", "ResultExtensions", "AsyncFunctionalExtensions"]
difficulty: "intermediate"
---

# Option 与 Result {#overview}

`GFramework.Core.Functional` 提供不可变值类型 `Option<T>`、`Result<T>` 与 `Result`，让值的缺席与可预期的业务失败显式体现在方法签名中。调用方不必依赖隐式 `null` 或控制流异常，而是通过 `Map`、`Bind`、`Ensure` 与 `Match` 组合成功路径并统一处理分支。

## 适用场景

| 场景 | 推荐类型 | 原因 |
| --- | --- | --- |
| 查询结果或可选配置可能合法地不存在 | `Option<T>` | 明确区分 `Some(value)` 与 `None`，消除 `null` 语义歧义 |
| 带返回值的操作可能出现预期失败 | `Result<T>` | 保留原始 `Exception` 失败原因并支持链式组合 |
| 无返回值操作可能成功或失败 | `Result` | 显式表达成败，无需构造无意义的占位返回值 |
| 程序缺陷、不变量破坏或协作式取消 | 抛出异常（`ArgumentException`、`OperationCanceledException`） | 绝不把代码缺陷或取消信号吞进常规失败分支 |

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 最小可运行示例

使用 `Map`、`Bind`、`Ensure`、`Match` 以及显式 `Try` / `TryAsync` 边界组合 `Option<T>` 与 `Result<T>`：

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
        // Option<T>：显式消费存在与缺席两个分支。
        string label = FindNickname(hasProfile: false)
            .Map(name => name.Trim())
            .Filter(name => name.Length > 0)
            .Match(some: name => name, none: () => "Guest");

        // Result<T>：串联解析、校验与异步步骤。
        Result<string> endpoint = await ParsePositivePort("7777")
            .BindAsync(async port =>
            {
                await Task.Delay(10, ct);
                return Result<string>.Success($"127.0.0.1:{port}");
            });

        endpoint.Match(
            succ: addr => Console.WriteLine($"{label} connecting to {addr}"),
            fail: err => Console.WriteLine($"Connection skipped: {err.Message}"));

        // Combine 按序聚合多个 Result，遇到首个失败即短路返回。
        Result<System.Collections.Generic.List<int>> ports = new[]
        {
            ParsePositivePort("7777"),
            ParsePositivePort("8080"),
        }.Combine();

        Console.WriteLine($"Combined ports count: {ports.IfFail([]).Count}");
    }
}
```

## 异常与取消传播契约

`Result` 与 `Result<T>` 遵循严格且可预测的异常语义：

- **`Map`、`Bind`、`MapAsync`、`BindAsync`、`Ensure` 与 `Match` 不会吞掉委托异常**：业务委托内部抛出的异常会直接传播给调用方，避免掩盖真实缺陷。
- **仅 `Try` 与 `TryAsync` 捕获普通异常**：`Result.Try`、`Result.TryAsync`、`Result<T>.Try`、`Result<T>.TryAsync` 以及 `Func<Task<T>>.TryAsync()` 只捕获非 `OperationCanceledException` 的普通异常。
- **取消永远原样传播**：`OperationCanceledException` 绝不会被包装为 `Result.Failure(...)`，也不会被 `AsyncFunctionalExtensions.WithRetryAsync` 重试。
- **未初始化默认值安全**：`default(Result)` 与 `default(Result<T>)` 始终等价于失败态（`IsFailure == true`），指向共享的未初始化错误（`InvalidOperationException`），不会产生未定义的第三态。

## 核心 API 与契约

| API | 命名空间 | 职责 | 所有权与契约 |
| --- | --- | --- | --- |
| `Option<T>` | `GFramework.Core.Functional` | 不可变 `readonly struct`，提供 `Some(T)`、`None`、`IsSome`、`IsNone`、`Map`、`Bind`、`Filter`、`GetOrElse`、`Match`、`ToResult`、`ToEnumerable`。 | `Some(null)` 会抛出 `ArgumentNullException`；隐式转换将 `null` 规范为 `None`。 |
| `Result<T>` | `GFramework.Core.Functional` | 不可变 `readonly struct`，携带成功值 `T` 或失败原因 `Exception`（`Error`）。 | 提供 `Success(T)`、`Failure(Exception)`、`Failure(string)`、`Map`、`Bind`、`MapAsync`、`BindAsync`、`IfFail`、`IfSucc`、`Match`、`Try`、`TryAsync`。对成功结果访问 `Error` 抛出 `InvalidOperationException`。 |
| `Result` | `GFramework.Core.Functional` | 无返回值操作的不可变 `readonly struct`（`Success()`、`Failure(...)`、`Map`、`Bind`、`ToResult<T>`、`Match`、`Try`、`TryAsync`）。 | 失败值按异常类型与序数消息判断相等性。 |
| `ResultExtensions` | `GFramework.Core.Functional` | 提供 `Combine`、`OnSuccess`、`OnFailure`、`Ensure`、`ToNullable`，以及可空引用/值类型到 `Result<T>` 的 `ToResult` 转换。 | 委托异常原样传播，不隐式吞错。 |
| `AsyncFunctionalExtensions` | `GFramework.Core.Functional.Async` | 提供 `WithRetryAsync(maxRetries, delay, shouldRetry, throwOriginal)` 与 `TryAsync()`。 | 永不捕获或重试 `OperationCanceledException`。 |

## 常见陷阱与最佳实践

::: warning `Option<T>` 中可能返回空值的转换应使用 `Bind`
由于 `Option<TResult>.Some(value)` 拒绝 `null` 并抛出 `ArgumentNullException`，若 `Map` 回调可能返回 `null` 将触发异常。对于可能产不出结果的转换，请使用 `Bind` 并显式返回 `Option<TResult>.Some(x)` 或 `Option<TResult>.None`。
:::

::: warning 切勿将取消异常吞入 Result
在 I/O 边界手动编写返回 `Result<T>.Failure(ex)` 的 `try`/`catch` 时，务必加上 `when (ex is not OperationCanceledException)`，或直接使用 `Result<T>.TryAsync`，确保协作式取消能够正常向上传播。
:::

::: tip 在模块边界保留原始异常类型
当调用方需要区分具体错误类别而不仅仅是展示文本时，优先使用 `Result<T>.Failure(exception)` 而非 `Result<T>.Failure(message)`。
:::

## 相关主题

- [函数式编程教程](../tutorials/functional-programming.md) — 更深入的组合模式与业务管线实践。
- [错误处理最佳实践](../best-practices/error-handling.md) — `Result`、`Option` 与异常的边界取舍指南。
- [通用扩展方法](./extensions.md) — 异步超时与回退辅助方法。
