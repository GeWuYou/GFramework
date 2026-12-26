---
title: "对象池"
description: "按键借用与归还可重置引用对象，提供严格的借用身份校验、容量上限控制与 StringBuilder 池化。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ObjectPool<T>", "PooledObject<T>", "AbstractObjectPoolSystem<TKey, TObject>", "IObjectPoolSystem<TKey, TObject>", "IPoolableObject", "PoolStatistics", "StringBuilderPool"]
difficulty: "beginner"
---

# 对象池 {#overview}

`AbstractObjectPoolSystem<TKey, TObject>` 为实现 `IPoolableObject` 的引用对象提供按键分组的复用池。每个借出对象都通过引用身份（`ReferenceEqualityComparer.Instance`）与其原始键进行登记，防止重复归还、错键归还或外来对象污染空闲栈。

## 适用场景

当性能分析表明高频创建与回收对象（如弹幕、伤害飘字、短暂特效）带来明显 GC 压力或构造开销时，使用按键对象池。对于临时字符串拼接，请使用 `StringBuilderPool`；对于临时数组缓冲，请使用[通用扩展方法](./extensions.md)中的 `ArrayPool<T>.Shared.GetScoped(...)`；对于多组件共享的只读资源，请使用[资源租约](./resource.md)。

| 工具 | 适用场景 | 线程模型 |
| --- | --- | --- |
| `ObjectPool<T>` 与 `PooledObject<T>` | 无需实现 `IPoolableObject` 的通用泛型引用对象池，支持容量上限、生命周期回调与零分配 `using` 作用域 | 可配置：线程安全（默认 `threadSafe: true`）或无锁单线程（`threadSafe: false`） |
| `AbstractObjectPoolSystem<TKey, TObject>` | 实现 `IPoolableObject` 的按键业务对象 | 单拥有者线程（或由宿主显式同步） |
| `StringBuilderPool` | 避免重复分配缓冲区的短生命周期字符串拼接 | 线程安全（`ConcurrentBag<StringBuilder>`，最大保留容量 `4096`，最多保留 `64` 个实例） |
| `ArrayPoolExtensions.GetScoped` | 临时类型化数组缓冲区（`ref struct ScopedArray<T>`） | 基于 `ArrayPool<T>.Shared`，线程安全 |

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 最小可运行示例

实现 `IPoolableObject`，在 `OnAcquire` 初始化借出状态、在 `OnRelease` 重置可变字段、在 `OnPoolDestroy` 释放最终资源；继承 `AbstractObjectPoolSystem<TKey, TObject>` 并重写 `Create(TKey)`：

```csharp
using System;
using GFramework.Core.Abstractions.Pool;
using GFramework.Core.Pool;

public sealed class Projectile(string kind) : IPoolableObject
{
    public string Kind { get; } = kind;
    public int Speed { get; set; }
    public bool IsActive { get; private set; }

    public void OnAcquire()
    {
        IsActive = true;
    }

    public void OnRelease()
    {
        IsActive = false;
        Speed = 0;
    }

    public void OnPoolDestroy()
    {
        IsActive = false;
    }
}

public sealed class ProjectilePool : AbstractObjectPoolSystem<string, Projectile>
{
    protected override Projectile Create(string key) => new(key);
}

public static class PoolDemo
{
    public static void Run()
    {
        var pool = new ProjectilePool();
        pool.Initialize();
        pool.SetMaxCapacity("arrow", maxCapacity: 32);
        pool.Prewarm("arrow", count: 8);

        Projectile arrow = pool.Acquire("arrow");
        arrow.Speed = 120;

        // 仅归还一次，且必须使用借出时的原始键。
        pool.Release("arrow", arrow);

        PoolStatistics stats = pool.GetStatistics("arrow");
        Console.WriteLine($"Available: {stats.AvailableCount}, Active: {stats.ActiveCount}, Created: {stats.TotalCreated}");

        // 热路径零分配值类型作用域（请勿复制 RentScope 或对副本重复调用 Dispose）。
        using var hotSb = StringBuilderPool.RentScoped();
        hotSb.Value.Append("Shot ").Append(arrow.Kind);
        Console.WriteLine(hotSb.Value.ToString());

        // 需要跨作用域安全持有并防重复归还时，使用引用类型作用域。
        using var sb = StringBuilderPool.GetScoped();
        sb.Value.Append("Done ").Append(arrow.Kind);
        Console.WriteLine(sb.Value.ToString());

        pool.Destroy();
    }
}
```

### 通用泛型对象池 `ObjectPool<T>` 与 `PooledObject<T>`

如果需要直接池化任意引用类型（如 `List<T>`、临时缓冲区或普通状态对象）而无需继承 `AbstractObjectPoolSystem` 或实现 `IPoolableObject`，可使用 `ObjectPool<T>` 搭配值类型 `PooledObject<T>` 借用作用域：

```csharp
using System.Collections.Generic;
using GFramework.Core.Pool;

using var listPool = new ObjectPool<List<int>>(
    createFunc: () => new List<int>(capacity: 16),
    onRelease: static list => list.Clear(),
    maxCapacity: 32,
    threadSafe: true);

using (var scope = listPool.Get(out var scratch))
{
    scratch.Add(10);
    scratch.Add(20);
} // 离开作用域时自动归还并触发 onRelease 清理。
```

## 借用规则 {#ownership}

- **严格引用与键校验**：`Release(key, obj)` 按引用相等检查 `_borrowed`，并验证 `key` 与借出时一致。归还未从此池借出的对象、重复归还或使用错误键归还都会抛出 `InvalidOperationException`，且不会修改池状态或调用 `OnRelease`。
- **单拥有者线程**：`AbstractObjectPoolSystem<TKey, TObject>` 不含内部锁。请将 `Acquire`、`Release`、`Prewarm`、`Clear` 与 `Destroy` 集中在同一拥有者线程（如引擎主线程），或由宿主显式加锁。
- **`OnAcquire` 异常安全**：若 `OnAcquire()` 抛出异常，池会回退 `ActiveCount` 并调用 `OnPoolDestroy()` 销毁异常实例（若销毁也失败则汇总为 `AggregateException`），不会留下幽灵借出记录。
- **`OnRelease` 异常安全**：若 `OnRelease()` 抛出异常，对象**不会**入栈，而是继续保留在借出登记表中，允许持有者在修复状态后重试归还。
- **`Clear()` 与 `Destroy()` 范围**：`Clear()`（`Destroy()` 内部直接调用）会对当前所有**空闲**对象执行 `OnPoolDestroy()` 并清空空闲栈，同时保留尚未归还的活跃借出追踪，使后续延迟归还仍能按原键校验。
- **容量限制**：`SetMaxCapacity(key, maxCapacity)` 限制空闲栈保留上限（`0` 表示不限制）。归还时若空闲栈已达上限，对象会直接调用 `OnPoolDestroy()` 销毁而不再入栈。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `ObjectPool<T>` / `PooledObject<T>` | `GFramework.Core.Pool` | 通用泛型对象池，提供 `Get()`、`Get(out T)`、`GetScoped()`、`Release(T)`、`Prewarm(int)`、`Clear()`、`GetStatistics()`、`Dispose()`、可选 `onGet`/`onRelease`/`onDestroy` 与 `maxCapacity`。 | 支持 `threadSafe` 配置（默认 `true`，回调在锁外执行避免重入死锁）；重复归还同一实例抛出 `InvalidOperationException`。 |
| `IPoolableObject` | `GFramework.Core.Abstractions.Pool` | 池生命周期钩子：`OnAcquire()`、`OnRelease()`、`OnPoolDestroy()`。 | `OnRelease()` 后对象必须恢复到可安全复用的干净状态。 |
| `AbstractObjectPoolSystem<TKey, TObject>` | `GFramework.Core.Pool` | 实现 `IObjectPoolSystem<TKey, TObject>` 与 `ILifecycle` 的基类。 | 非线程安全，需单拥有者线程；`Create(TKey)` 必须返回尚未被借用的新实例。 |
| `Acquire(key)` / `Release(key, obj)` | `GFramework.Core.Abstractions.Pool` | 按键借出或归还对象实例。 | 每次借出严格配对一次同键归还。 |
| `Prewarm(key, count)` / `SetMaxCapacity(key, maxCapacity)` | `GFramework.Core.Abstractions.Pool` | 预创建空闲对象（`Create` → `OnRelease` → 入栈）或设置最大空闲容量。 | 请基于实测构造开销决定预热数量与容量。 |
| `GetStatistics(key)` / `GetPoolSize(key)` / `GetActiveCount(key)` | `GFramework.Core.Abstractions.Pool` | 返回 `AvailableCount`、`ActiveCount`、`MaxCapacity`、`TotalCreated`、`TotalAcquired`、`TotalReleased`、`TotalDestroyed`。 | 在拥有者线程读取。 |
| `StringBuilderPool` | `GFramework.Core.Pool` | `Rent(capacity)`、`Return(builder)`、零分配值类型 `RentScoped(capacity)`（`readonly struct RentScope`）与 `GetScoped(capacity)`（`ScopedStringBuilder`）。 | 池操作线程安全；最多保留 `64` 个实例并丢弃容量超过 `4096` 的缓冲区；严禁复制 `RentScope` 结构体并重复释放，跨作用域传递请改用 `GetScoped`。 |

## 常见陷阱与最佳实践

::: warning 归还后严禁继续访问对象
一旦 `Release(key, obj)` 返回成功，后续 `Acquire(key)` 可能立刻把同一引用分配给其他实体。归还后应立即清空本地引用，防止跨实体状态串扰。
:::

::: warning `Create(TKey)` 不得返回已借出实例
`Create(TKey)` 必须构造全新的独立实例；返回已在 `_borrowed` 中的引用会触发 `InvalidOperationException`。
:::

::: tip Godot 节点池
涉及场景树挂载与卸载的 Godot 原生节点对象，请参见[节点池](../godot/pool.md)。
:::

## 相关主题

- [Godot 节点池](../godot/pool.md) — 面向 Godot 节点与打包场景的引擎层对象池。
- [资源租约](./resource.md) — 面向共享只读资源的引用计数管理。
- [通用扩展方法](./extensions.md) — 使用 `ArrayPool<T>.Shared.GetScoped` 复用临时数组。
