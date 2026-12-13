---
title: "组合可失败的计算"
description: "用 Option<T> 表达可能缺失的值，用 Result / Result<T> 组合预期可失败的业务流水线。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8 / 9 / 10（宿主无关）"
key_apis: ["Option<T>", "Result", "Result<T>", "Result.Try", "Result.TryAsync"]
difficulty: "beginner"
---

# 组合可失败的计算 {#overview}

用 `null` 表示「未找到」或用异常承载常规校验与 IO 失败，会让调用方无法从方法签名看出失败分支。`GFramework.Core.Functional` 提供轻量的只读结构体 `Option<T>`、`Result` 与 `Result<T>`，让缺失与失败显式出现在类型签名中，并通过 `Map`、`Bind` 与 `Match` 串接出清晰的业务路径。

## 如何选择 `Option<T>`、`Result<T>` 与异常

| 模式 | 适用场景 | 示例 |
| --- | --- | --- |
| `Option<T>` | 值可能合法地不存在，且不需要解释失败原因 | 可选玩家昵称、当前装备武器、缓存查询 |
| `Result` / `Result<T>` | 操作存在可预期的失败分支，调用方需要展示或处理失败原因 | 表单校验、解析存档文件、提交改名 |
| 异常（Exception） | 真正的编程缺陷、违反前置条件或协作取消（`OperationCanceledException`） | 空参数（`ArgumentNullException`）、访问已释放对象、`CancellationToken` |

## 前置条件与目标

- **前置条件**：.NET 8 / 9 / 10 SDK 与 `GeWuYou.GFramework.Core`。
- **学习目标**：用 `Option<string>` 安全呈现可选昵称，用 `Result<T>.Bind` 串联校验与持久化步骤，并在服务边界显式收敛分支。

## 第一步：用 `Option<T>` 表达可选值

`Option<T>.Some(value)` 会拒绝 `null`，确保 `IsSome` 必然携带真实值。展示阶段结合 `Filter`、`Map` 与 `Match`（或 `GetOrElse`）决定最终文本：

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

## 第二步：用 `Result` 与 `Result<T>` 串联可失败步骤

通过 `ToResult(...)` 将缺失的 `Option<T>` 转为带原因的失败，用 `Bind` 顺序连接后续步骤，用 `Result.Try` / `Result.TryAsync` 封装可能抛错的外部边界，最后在服务边界通过 `Match` 统一处理结果：

```csharp
using System;
using GFramework.Core.Functional;

static Result<string> ValidateNickname(string? raw)
{
    return ParseNickname(raw)
        .ToResult("昵称不能为空。")
        .Bind(static name => name.Length is >= 2 and <= 24
            ? Result<string>.Success(name)
            : Result<string>.Failure("昵称长度需在 2 到 24 个字符之间。"));
}

static Result PersistNickname(string validNickname, Action<string> writeToStore)
{
    // Result.Try 捕获常规异常，但始终保留 OperationCanceledException 向上传播
    return Result.Try(() => writeToStore(validNickname));
}

string statusMessage = ValidateNickname(userInput)
    .Bind(name => PersistNickname(name, SaveToProfile).ToResult(name))
    .Match(
        onSuccess: static savedName => $"已保存资料：{savedName}",
        onFailure: static error => $"保存失败：{error.Message}");
```

::: warning `Result` 与 `Result<T>` 的关键契约
- **默认值即失败**：未初始化的 `default(Result<T>)` 处于 `IsFailure == true`（携带 `ResultError.Uninitialized`），不会出现语义不明的第三态。
- **`Map` / `Bind` 不会静默吞掉委托异常**：只有显式调用 `Result.Try(...)` / `Result.TryAsync(...)` 才会捕获常规异常，且**取消异常（`OperationCanceledException`）永远直接传播**而不会被包装为普通失败。
:::

## 验证

在仓库根目录运行 Core 函数式单元测试，查看 `Option<T>`、`Result` 与异步组合的完整用例：

```bash
dotnet test GFramework.Core.Tests -c Release --filter "FullyQualifiedName~Functional"
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Core Option 与 Result 参考", "description": "查阅 Option、Result、Pipe 与异步函数式扩展的完整 API。", "href": "/core/functional", "badge": "参考指南" },
  { "title": "测试游戏规则与用例", "description": "为成功与失败的 Result 路径编写快速纯 C# 单元测试。", "href": "/tutorials/unit-testing", "badge": "测试" }
]' />
