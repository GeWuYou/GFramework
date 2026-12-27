# GeWuYou.GFramework.Cqrs.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

在共享领域类库中声明 CQRS 命令、查询、通知、流、管道行为与观测（`ICqrsObserver`、`CqrsExecutionContext`）契约，面向 `netstandard2.1` 且零外部依赖。

消息契约工程仅引用本包；应用宿主安装 `GeWuYou.GFramework.Cqrs` 执行分发，声明处理器的工程再配合 `GeWuYou.GFramework.Cqrs.SourceGenerators` 生成编译期注册表。

[CQRS 使用手册](https://gewuyou.github.io/GFramework/zh-CN/core/cqrs.html)

## English

Zero-dependency `netstandard2.1` contracts for CQRS commands, queries, notifications, streams, pipeline behaviors, and observability (`ICqrsObserver`, `CqrsExecutionContext`) in shared domain libraries.

Reference this package in shared message projects. Install `GeWuYou.GFramework.Cqrs` in the host to dispatch messages, and pair with `GeWuYou.GFramework.Cqrs.SourceGenerators` in handler assemblies for compile-time registration.

[CQRS Manual](https://gewuyou.github.io/GFramework/core/cqrs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Cqrs.Abstractions
```

## 最小示例 · Minimal Example

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Cqrs.Abstractions.Cqrs;

public sealed record GrantGoldCommand(int Amount) : IRequest<int>;

public sealed class GrantGoldHandler : IRequestHandler<GrantGoldCommand, int>
{
    public ValueTask<int> Handle(GrantGoldCommand request, CancellationToken cancellationToken)
        => ValueTask.FromResult(request.Amount);
}
```
