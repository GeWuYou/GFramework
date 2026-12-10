# Core.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

向共享库提供生命周期、事件、状态、资源和结构化本地化契约。

共享项目可直接引用 `GFramework.Core.Abstractions`，通过 `IInitializable`、`IEventBus`、`IResourceLoader<T>` 或不可变延迟翻译消息 `LocalizedMessage` / `LocalizedMessageArg` 声明依赖。应用宿主安装 `GFramework.Core` 取得这些接口的默认实现或装配入口。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/abstractions/core-abstractions.html)

## English

Lifecycle, event, state, resource, and structured localization contracts for shared libraries.

Reference `GFramework.Core.Abstractions` from a shared project to declare dependencies such as `IInitializable`, `IEventBus`, `IResourceLoader<T>`, or immutable deferred localization messages via `LocalizedMessage` and `LocalizedMessageArg`. Install `GFramework.Core` in the application host for default implementations and composition.

[Read the guide](https://gewuyou.github.io/GFramework/abstractions/core-abstractions.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Core.Abstractions
```
