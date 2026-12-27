# GeWuYou.GFramework.Core.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

为纯领域与共享类库提供面向 `netstandard2.1` 的核心契约，让业务模块无需耦合具体运行时即可声明生命周期、事件、层级状态机、资源与本地化依赖。

- **生命周期与事件**：`IArchitecture`、`IEventBus`、`IReadonlyBindableProperty<T>`、`IPauseStackManager`、`IResourceManager`。
- **层级与载荷状态机**：`IStateMachine`、`IHierarchicalState`、`IPayloadState<TPayload>`、`IAsyncPayloadState<TPayload>`。
- **本地化契约**：`ILocalizationService`、`ITableLocalizationService`、`ILocalizationTableSource`、`IPluralRuleResolver`、`LocalizationPluralCategory`、`LocalizedMessage`。

共享库直接引用本包；应用宿主安装 `GeWuYou.GFramework.Core` 获取默认实现与装配入口。

[Core 抽象契约参考](https://gewuyou.github.io/GFramework/zh-CN/abstractions/core-abstractions.html)

## English

Engine-agnostic `netstandard2.1` core contracts for shared and domain libraries to declare lifecycle, event, state-machine, resource, and localization dependencies without coupling to runtime implementations.

- **Lifecycle & events**: `IArchitecture`, `IEventBus`, `IReadonlyBindableProperty<T>`, `IPauseStackManager`, `IResourceManager`.
- **Hierarchical & payload state machines**: `IStateMachine`, `IHierarchicalState`, `IPayloadState<TPayload>`, `IAsyncPayloadState<TPayload>`.
- **Localization contracts**: `ILocalizationService`, `ITableLocalizationService`, `ILocalizationTableSource`, `IPluralRuleResolver`, `LocalizationPluralCategory`, `LocalizedMessage`.

Reference this package in shared libraries; install `GeWuYou.GFramework.Core` in the application host for default implementations.

[Core Abstractions Reference](https://gewuyou.github.io/GFramework/abstractions/core-abstractions.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Core.Abstractions
```

## 最小示例 · Minimal Example

```csharp
using System;
using GFramework.Core.Abstractions.Events;

public sealed class CombatNotifier(IEventBus bus)
{
    public IDisposable OnDamage(Action<int> handler) => bus.Subscribe(handler, priority: 10);
    public void ReportDamage(int amount) => bus.Publish(amount);
}
```
