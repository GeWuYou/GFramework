# MinimalGameLoop

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向游戏开发者的最小可运行波次防御循环样例，在纯 .NET 控制台环境中演示 `Architecture` 组合根、`BindableProperty<int>` 响应式状态、`IEventBus` 领域事件、`InputBuffer` 闪避输入缓冲、`StateMachine` 阶段流转与 `DestroyAsync()` 逆序清理。

[查看快速开始](https://gewuyou.github.io/GFramework/zh-CN/getting-started/quick-start.html)

## English

A minimal runnable wave-defense game loop for game developers. Demonstrates `Architecture` composition, reactive `BindableProperty<int>` state, `IEventBus` events with `IDisposable` handles, `InputBuffer` dodge timing, `StateMachine` transitions, and clean `DestroyAsync()` teardown in pure .NET.

[Read the quick start](https://gewuyou.github.io/GFramework/getting-started/quick-start.html)

## 运行 · Run

```bash
dotnet run --project Samples/MinimalGameLoop -c Release
```
