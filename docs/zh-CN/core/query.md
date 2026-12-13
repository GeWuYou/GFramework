---
title: "读取请求（Query）"
description: "通过直接读取方法或 CQRS 处理器返回无副作用的只读快照、投影与异步结果流。"
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions"]
host: "any-dotnet"
key_apis: ["IRequest<TResponse>", "IRequestHandler<TRequest, TResponse>", "IStreamRequest<TResponse>", "IStreamRequestHandler<TRequest, TResponse>", "AbstractStreamRequestHandler<TRequest, TResponse>", "ICqrsRuntime.SendAsync", "ICqrsRuntime.CreateStream"]
difficulty: "beginner"
---

# 读取请求（Query） {#overview}

在 GFramework 中，**Query（读取请求）** 是无副作用的数据读取操作，用于向调用方返回不可变或脱离运行时引用的投影与快照。读取与写入可以共享同一领域模型与存储端口，不要求维护双库，也不要求继承 `IQuery` 基类。

不需要横切管道时，直接在服务上编写读取方法即可；当读取需要统一的日志、缓存、耗时监控、权限校验或作用域依赖管理时，使用 CQRS 的 `IRequest<TResponse>`（单次快照）或 `IStreamRequest<TResponse>`（增量异步流）。

## 选择合适的读取机制 {#when-to-use}

| 机制 | 返回形态 | 管道支持 | 适用场景 |
| --- | --- | --- | --- |
| **直接读取方法** | `T` / `Task<T>` | 无（显式编写） | 局部界面读取、简单查找、同步模型查询 |
| **CQRS 单值查询（`IRequest<TResponse>`）** | `ValueTask<TResponse>` | `IPipelineBehavior<TRequest, TResponse>` | 需要共享监控、缓存或作用域上下文的单次快照/DTO 读取 |
| **CQRS 流式查询（`IStreamRequest<TResponse>`）** | `IAsyncEnumerable<TResponse>` | `IStreamPipelineBehavior<TRequest, TResponse>` | 大结果集、增量搜索、存档槽位扫描、分块加载 |
| **可绑定属性（`IReadonlyBindableProperty<T>`）** | 变更时主动推送 | 无 | 需要持续驱动 HUD 刷新（血量、分数、计时）的标量状态 |

## 单次查询示例 {#single-query}

用不可变 `record` 定义实现 `IRequest<TResponse>` 的查询消息，在 `IRequestHandler<TRequest, TResponse>` 中只注入读取依赖，并返回脱离内部引用的快照记录：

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

通过 `ICqrsRuntime.SendAsync` 执行查询：

```csharp
var status = await runtime.SendAsync(new GetSessionStatus(), cancellationToken).ConfigureAwait(false);
```

## 流式查询示例 {#stream-query}

当需要逐条产出结果（如扫描存档槽位、读取模组清单或分页列表）时，实现 `IStreamRequest<TResponse>` 与 `IStreamRequestHandler<TRequest, TResponse>`（或可选基类 `AbstractStreamRequestHandler<TRequest, TResponse>`）：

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

在调用方作用域内完成枚举，并保持作用域在整个枚举期间存活：

```csharp
await using var scope = scopeFactory.CreateAsyncScope();
var runtime = scope.ServiceProvider.GetRequiredService<ICqrsRuntime>();

await foreach (var slotId in runtime.CreateStream(new ListSaveSlotIds(20), cancellationToken)
                   .ConfigureAwait(false))
{
    Console.WriteLine(slotId);
}
```

## 快照隔离原则 {#snapshot-isolation}

查询结果应返回只读投影、`record` 值、`IReadOnlyList<T>` 或防御性副本（如 `DodgePreferences.Copy()`），避免直接暴露领域对象内部的可变 `List<T>` 或实体引用，防止视图无意中绕过领域不变量修改状态。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 契约与生命周期 |
| --- | --- | --- | --- |
| `IRequest<out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 单结果查询消息 | 保持不可变且无副作用 |
| `IRequestHandler<in TRequest, TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 生成单个 `ValueTask<TResponse>` | 经由 `IPipelineBehavior<TRequest, TResponse>` 链路执行 |
| `IStreamRequest<out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 流式查询消息 | 通过 `IAsyncEnumerable<TResponse>` 惰性产出元素 |
| `IStreamRequestHandler<in TRequest, out TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 生成 `IAsyncEnumerable<TResponse>` | 为 `cancellationToken` 标注 `[EnumeratorCancellation]` |
| `ICqrsRuntime.CreateStream<TResponse>` | `GFramework.Cqrs.Abstractions.Cqrs` | 经 `IStreamPipelineBehavior<TRequest, TResponse>` 创建结果流 | 调用方 DI 作用域必须覆盖完整 `await foreach`；无处理器时抛出 `InvalidOperationException` |

## 常见陷阱 {#pitfalls}

::: warning 切勿在查询处理器中修改领域状态
查询应当可以随时重试、缓存或在界面刷新时重复调用。状态变更必须留在[写入请求](./command.md)或[应用服务](./system.md)中。
:::

::: danger 不要在异步流枚举完成前释放 DI 作用域
`CreateStream` 返回的是惰性 `IAsyncEnumerable<TResponse>`。如果在 `using var scope = ...` 块内解析作用域 `ICqrsRuntime` 却把 `IAsyncEnumerable<TResponse>` 返回到块外消费，第一条元素还没拉取时作用域依赖就已被释放。请始终在作用域存活期内完成 `await foreach`。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS 请求、通知与流","description":"配置 AddCqrsRuntime、AddScopedCqrsRuntime、管道行为与源码生成注册表。","href":"/core/cqrs","badge":"消息通信"},
  {"title":"写入请求（Command）","description":"将无副作用读取与安全的写入处理器配对使用。","href":"/core/command","badge":"消息通信"},
  {"title":"领域状态（Model）","description":"设计只读属性与脱离引用的领域快照。","href":"/core/model","badge":"领域建模"},
  {"title":"可绑定属性","description":"当 HUD 控件需要持续响应标量变更时使用可绑定属性。","href":"/core/property","badge":"状态"}
]' />
