---
title: "可绑定属性"
description: "通过线程安全的订阅与确定性的 IDisposable 清理机制观察单字段值变化。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["BindableProperty<T>", "IBindableProperty<T>", "IReadonlyBindableProperty<T>", "BindablePropertyUnRegister<T>"]
difficulty: "beginner"
---

# 可绑定属性 {#overview}

`BindableProperty<T>` 封装单个可变值，并在值通过相等性检查判定发生变化时通知订阅者。它面向领域模型与 UI 视图之间的轻量级字段观察，无需引入完整的 action/reducer 状态容器。

## 适用场景

当单个独立字段需要被直接修改并观察（如分数、生命值、当前选中标签）时，优先选择 `BindableProperty<T>`。当多个字段必须作为不可变快照原子更新，或需要撤销/重做历史与中间件时，请改用[集中状态](./state-management.md)（`Store<TState>`）。

| 对比维度 | `BindableProperty<T>` | `Store<TState>` |
| --- | --- | --- |
| 适用粒度 | 单个字段或标量值 | 多字段不可变状态树 |
| 变更方式 | 直接赋值（`Value = ...`） | 单向 `Dispatch(action)` + 纯函数 reducer |
| 多字段原子更新 | 不内置（各属性独立触发通知） | 单次快照提交 + `RunInBatch` 折叠通知 |
| 历史 / 撤销 / 重做 | 不内置 | 内置有界历史缓冲区（`Undo`、`Redo`、`TimeTravelTo`） |
| 只读视图暴露 | `IReadonlyBindableProperty<T>` | `IReadonlyStore<TState>` 或 `StoreSelection<TState, TSelected>` |

## 安装

安装 `GeWuYou.GFramework.Core`（会传递引用 `GeWuYou.GFramework.Core.Abstractions`，支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 最小可运行示例

在模型或服务内部持有可写的 `BindableProperty<T>`，向外仅暴露 `IReadonlyBindableProperty<T>`：

```csharp
using System;
using GFramework.Core.Abstractions.Property;
using GFramework.Core.Property;

public sealed class ScoreModel
{
    private readonly BindableProperty<int> _score = new(0);

    public IReadonlyBindableProperty<int> Score => _score;

    public void AddPoints(int points)
    {
        if (points <= 0)
        {
            return;
        }

        _score.Value += points;
    }

    public void ResetSilently()
    {
        // 直接更新内部值，不触发订阅通知。
        _score.SetValueWithoutEvent(0);
    }
}

public static class ScoreDemo
{
    public static void Run()
    {
        var model = new ScoreModel();

        // RegisterWithInitValue 会立即以当前值（0）回放一次回调，并订阅后续变更。
        using var subscription = model.Score.RegisterWithInitValue(
            value => Console.WriteLine($"Score: {value}"));

        model.AddPoints(10); // 输出 "Score: 10"
        model.AddPoints(0);  // 值未变化，不触发通知
    } // 释放 subscription 时自动注销回调
}
```

若仅需监听后续变化而不需要立即回放当前值，请使用 `Register(Action<T>)`。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `BindableProperty<T>(T defaultValue = default!, ILogger? observerLogger = null)` | `GFramework.Core.Property` | 实现 `IBindableProperty<T>` 的线程安全可观察属性容器。 | 内部锁保护值读写与委托链修改；通知在锁外于赋值线程执行。 |
| `Value` | `GFramework.Core.Property` | 读取或更新属性值；新旧值相等时跳过通知。 | 单个观察者抛出的异常会被隔离并记录到 `observerLogger`（若提供），不会阻断其他观察者。 |
| `SetValueWithoutEvent(T newValue)` | `GFramework.Core.Abstractions.Property` | 替换底层值且不触发事件通知。 | 线程安全；适合反序列化加载或静默重置。 |
| `Register(Action<T>)` / `RegisterWithInitValue(Action<T>)` | `GFramework.Core.Abstractions.Property` | 注册变更回调并返回 `IDisposable`（`BindablePropertyUnRegister<T>`）。 | 调用方拥有返回的 `IDisposable`，必须在订阅方退出生命周期时释放（或调用 `UnRegister`）。 |
| `IReadonlyBindableProperty<out T>` | `GFramework.Core.Abstractions.Property` | 协变只读视图，继承 `IEvent`，供 UI 与查询侧使用。 | 防止消费端直接修改状态。 |
| `WithComparer(...)` | `GFramework.Core.Property` | 为当前属性实例配置用于过滤重复通知的相等比较委托（默认为 `EqualityComparer<T>.Default`）。 | 按 `BindableProperty<T>` 实例独立存储，不影响同类型 `T` 的其他属性实例。 |
| `BindableProperty<T>.Comparer`（已弃用） | `GFramework.Core.Property` | 仅在实例未调用 `WithComparer(...)` 时生效的封闭泛型类型 `T` 静态默认回退比较器。 | 按封闭泛型类型 `T` 静态存储；已标记 `[Obsolete]`，新代码应统一改用实例级 `WithComparer(...)`。 |

## 常见陷阱与最佳实践

::: warning 必须释放每一个订阅句柄
忘记释放 `Register` 或 `RegisterWithInitValue` 返回的 `IDisposable`，会让属性长期强引用回调委托及其捕获的视图/节点对象，导致内存泄漏以及视图关闭后仍收到过期回调。请将订阅句柄绑定到视图生命周期并在退出时统一释放。
:::

::: warning 原生 UI 的线程亲和性
回调会在对 `Value` 赋值的同一线程上同步执行。若后台线程更新了驱动原生 UI（如 Godot `Node`）的 `BindableProperty<T>`，必须将界面刷新派发回引擎主线程，或约定仅在引擎线程写入该属性。
:::

::: warning 实例比较器与已弃用静态比较器回退
自定义相等比较请优先在单个实例上调用 `WithComparer(...)`，它仅作用于当前 `BindableProperty<T>` 实例，不会串扰同类型 `T` 的其他属性。历史静态属性 `BindableProperty<T>.Comparer` 已标记 `[Obsolete]`，仅作为未配置实例比较器时的兼容回退；避免在公共库中修改 `int`、`string` 等通用类型的静态比较器。
:::

::: tip 在边界优先暴露只读接口
在模型内部将 `BindableProperty<T>` 保持为 `private`，对外仅暴露 `IReadonlyBindableProperty<T>`，既明确写入所有权，又方便视图直接绑定。
:::

## 相关主题

- [集中状态](./state-management.md) — 用 action、reducer、批处理与选择器管理多字段不可变快照。
- [事件系统](./events.md) — 在模块间发布解耦的领域事件通知。
- [通用扩展方法](./extensions.md) — 通过 `ToBindableProperty` 将 `IReadonlyStore<TState>` 片段桥接为 `IReadonlyBindableProperty<T>`。
