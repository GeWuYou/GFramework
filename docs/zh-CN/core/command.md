---
title: "写入请求（Command）"
description: "通过应用服务方法直接执行写入用例，或在需要共享横切管道时使用 CQRS IRequest 处理器统一分发。"
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions"]
host: "any-dotnet"
key_apis: ["IRequest<TResponse>", "IRequestHandler<TRequest, TResponse>", "AbstractRequestHandler<TRequest>", "AbstractRequestHandler<TRequest, TResponse>", "RequestBase<TInput, TResponse>", "Unit", "ICqrsRuntime.SendAsync"]
difficulty: "beginner"
---

# 写入请求（Command） {#overview}

在 GFramework 中，**Command（写入请求）** 表示会改变状态的写操作：校验输入、执行持久化或外部端口副作用、提交领域状态变更，并按需返回操作结果。框架不强制要求继承任何 `ICommand` 基类。

对于常规局部操作，直接调用[应用服务](./system.md)方法（例如 `RunUseCases.SaveAsync`）是最简洁的方案；当多个写入用例需要共享日志、耗时告警、参数校验、作用域事务或权限检查等横切管道时，再把写入建模为 CQRS 请求（`IRequest<TResponse>` 或 `IRequest<Unit>`），通过 `ICqrsRuntime.SendAsync` 统一分发。

## 直接服务方法 vs CQRS 写入请求 {#when-to-use}

| 维度 | 直接调用应用服务方法 | 通过 `ICqrsRuntime` 发送 `IRequest<TResponse>` |
| --- | --- | --- |
| 样板代码 | 极少（服务类上的一个方法） | 一个请求 `record` + 一个 `IRequestHandler<TRequest, TResponse>` |
| 横切管道 | 在各方法内部显式编写 | 通过 `IPipelineBehavior<TRequest, TResponse>` 统一组合 |
| 调用方耦合 | 调用方依赖具体服务接口 | 调用方仅依赖 `ICqrsRuntime` 与请求 DTO |
| 返回值 | `Task` / `Task<T>` / `ValueTask<T>` | `ValueTask<TResponse>`（无返回值时使用 `Unit`） |
| 适用场景 | 局部高内聚的玩法操作 | 需要统一日志、作用域、指标或解耦分发的大型应用 |

## 定义并处理写入请求 {#example}

用不可变 `record` 定义请求消息，实现 `IRequest<Unit>`（无业务返回值）或 `IRequest<TResponse>`（返回新 ID、版本号或 `Result<T>`）。在 `IRequestHandler<TRequest, TResponse>` 中通过构造函数接收依赖，并将 `CancellationToken` 透传给所有异步端口：

```csharp
using System;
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

        // 1. 透传取消令牌并执行持久化或外部端口副作用
        var updatedTotal = await repository.AddPointsAsync(request.Delta, cancellationToken).ConfigureAwait(false);

        // 2. 写入提交成功后再通知解耦观察者
        events.Publish(new ScoreAwarded(updatedTotal));

        // 3. 向调用方返回已提交的结果
        return updatedTotal;
    }
}
```

通过 `ICqrsRuntime` 分发请求：

```csharp
var total = await runtime.SendAsync(new AwardPoints(100), cancellationToken).ConfigureAwait(false);
```

对于不需要返回业务值的写入命令，实现 `IRequest<Unit>` 并返回 `Unit.Value`（`GFramework.Cqrs.Abstractions.Cqrs.Unit`）：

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

### 可选基类

推荐直接实现 `IRequest<TResponse>` 与 `IRequestHandler<TRequest, TResponse>`。若团队习惯使用抽象基类，`GeWuYou.GFramework.Cqrs` 也提供：

- `AbstractRequestHandler<TRequest>`（面向 `IRequest<Unit>`）与 `AbstractRequestHandler<TRequest, TResponse>`（命名空间 `GFramework.Cqrs.Cqrs.Request`）
- `RequestBase<TInput, TResponse>`（命名空间 `GFramework.Cqrs.Request`，通过 `Input` 属性包装 `IRequestInput`）

## 写入执行顺序 {#execution-order}

在写入处理器内部保持一致的四步顺序，可确保发生异常或取消时状态不撕裂：

1. **检查取消并校验输入**：在任何 I/O 前调用纯[业务规则](./rule.md)。
2. **等待持久化或外部端口效果**：全程透传 `cancellationToken`。
3. **提交内存领域状态**：仅在副作用确认完成后更新模型。
4. **返回结果并发布通知**：写入成功后再调用 `IEventBus.Publish` 或 `ICqrsRuntime.PublishAsync`。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 契约 |
| --- | --- | --- | --- |
| `IRequest<out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 声明返回 `TResponse` 的请求消息 | 推荐使用不可变 `record`，无需基类 |
| `Unit` | `GFramework.Cqrs.Abstractions.Cqrs` | 表示空响应的只读结构体（`Unit.Value`） | 统一无返回值命令的泛型签名 |
| `IRequestHandler<in TRequest, TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 通过 `ValueTask<TResponse> Handle(...)` 处理单类请求 | 通过构造函数接收依赖；默认按 `Transient` 注册 |
| `ICqrsRuntime.SendAsync<TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 经过已注册 `IPipelineBehavior<TRequest, TResponse>` 链路分发请求 | 若未注册对应处理器，抛出 `InvalidOperationException` |

## 常见陷阱 {#pitfalls}

::: warning 不要为每个简单的一行方法都强行包装 CQRS 命令
如果操作仅局限在单一模块内且不需要共享横切管道，直接调用应用服务方法更直观，IDE 跳转与排查也更高效。
:::

::: warning 切勿在持久化成功前发布观察者事件
如果在 `await repository.SaveAsync(...)` 完成之前就发布 `ScoreAwarded` 或 `RunSaved`，一旦后续 I/O 抛异常，界面和订阅者就会基于未落盘的假状态做出反应。
:::

::: warning 不要用 `IEventBus.Publish` 替代需要等待结果的写入命令
`IEventBus` 是同步、无返回值的广播通道。需要返回值、异步等待或调用方捕获写错误时，请使用应用服务方法或 `ICqrsRuntime.SendAsync`。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"读取请求（Query）","description":"在不修改领域状态的前提下返回只读快照或异步结果流。","href":"/core/query","badge":"消息通信"},
  {"title":"CQRS 请求、通知与流","description":"了解源码生成注册表、管道行为组装与作用域管理。","href":"/core/cqrs","badge":"消息通信"},
  {"title":"应用服务（System）","description":"判断何时直接调用构造注入的应用服务更简洁。","href":"/core/system","badge":"领域建模"},
  {"title":"CQRS 处理器注册表生成器","description":"在编译期生成零反射启动的处理器注册表。","href":"/source-generators/cqrs-handler-registry-generator","badge":"源码生成器"}
]' />
