# Core.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

向共享库提供生命周期、事件、层级/载荷状态机（`IStateMachine`、`IHierarchicalState`、`IPayloadState<TPayload>`、`IAsyncPayloadState<TPayload>`）、资源以及本地化（`ILocalizationService`、`ITableLocalizationService`、`ILocalizationTableSource`、`IPluralRuleResolver`、`LocalizationPluralCategory`、`LocalizedMessage` / `LocalizedMessageArg`）契约。

共享项目可直接引用 `GFramework.Core.Abstractions`（面向 `netstandard2.1`），声明服务、状态机或本地化依赖。应用宿主安装 `GFramework.Core` 取得这些接口的默认实现或装配入口。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/abstractions/core-abstractions.html)

## English

Lifecycle, event, hierarchical/payload state-machine (`IStateMachine`, `IHierarchicalState`, `IPayloadState<TPayload>`, `IAsyncPayloadState<TPayload>`), resource, and localization (`ILocalizationService`, `ITableLocalizationService`, `ILocalizationTableSource`, `IPluralRuleResolver`, `LocalizationPluralCategory`, `LocalizedMessage` / `LocalizedMessageArg`) contracts for shared libraries.

Reference `GFramework.Core.Abstractions` (`netstandard2.1`) from a shared project to declare service, state-machine, or localization dependencies. Install `GFramework.Core` in the application host for default implementations and composition.

[Read the guide](https://gewuyou.github.io/GFramework/abstractions/core-abstractions.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Core.Abstractions
```
