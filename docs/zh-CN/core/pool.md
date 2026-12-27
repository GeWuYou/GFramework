---
title: "对象池"
description: "用 v4.0 泛型 ObjectPool<T> 与零分配 PooledObject<T> 作用域复用高频对象，掌握线程安全与单线程模式、重复归还防护、StringBuilderPool.RentScoped 与按键对象池，同时避开过度池化陷阱。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["ObjectPool<T>", "PooledObject<T>", "StringBuilderPool", "AbstractObjectPoolSystem<TKey, TObject>", "IObjectPoolSystem<TKey, TObject>", "IPoolableObject", "PoolStatistics"]
difficulty: "beginner"
---

# 对象池 {#overview}

在弹幕射击、ARPG 伤害飘字或粒子密集的战斗中，一秒钟创建并丢弃几千个带内部缓冲区或复杂状态的引用对象，很快就会把 Gen0/Gen1 GC 推到每几秒卡顿一帧的边缘。但反过来，如果因为听说“池化快”就把游戏里所有小对象都塞进对象池，往往不仅没有变快，反而引出更难查的“借出后状态没清空”“同一个对象归还两次被同时借给两个敌人”这类诡异 Bug。

GFramework 在 `GFramework.Core.Pool` 里提供了三层刚好够用的复用工具：面向任意引用类型的通用泛型 **`ObjectPool<T>`**（搭配零堆分配 **`PooledObject<T>`** 作用域）、面向高频字符串拼接的 **`StringBuilderPool`**，以及面向按种类分组复用的 **`AbstractObjectPoolSystem<TKey, TObject>`**。它们全部内置严格的借用追踪，在开发期第一时间拦截重复归还和外来对象污染。

## 何时使用与何时不用 {#when-to-use}

先做性能分析，再决定要不要上对象池：

- **适合池化的对象**：
  - **高构造开销或自带内部数组/集合缓冲区**的对象：`List<T>`、`Dictionary<TKey, TValue>`、`StringBuilder`、寻路工作区、网络数据包缓冲、包含多个子集合的弹幕/特效上下文。
  - **每秒创建销毁上百到上千次**，且 Profiler（如 `dotnet-trace` 或 GC 分配统计）明确显示该类型占据显著分配热点。
- **不要池化的对象（反模式！）**：
  - **极小的短生命周期对象**（例如只有两三个字段的普通小 DTO、菜单点击事件、低频消息对象）：.NET 的 Gen0 指针碰撞分配只需要几条 CPU 指令，几乎免费；给它套一层对象池反而要付出锁/字典查表、活跃集合追踪、字段重置以及对象晋升到 Gen2 增加老年代扫描成本的代价。
  - **纯值类型（`struct` / `readonly record struct`）**：本来就在栈上或内联存储，不需要也不应该进引用对象池。
  - **多组件同时只读共享的重资产**（纹理、音效库、配置表）：这类资产需要引用计数而不是独占借还，请改用 [资源租约](./resource.md)。

| 工具 | 适用场景 | 线程模型 |
| --- | --- | --- |
| `ObjectPool<T>` + `PooledObject<T>` | 池化任意引用类型（无需实现 `IPoolableObject`），支持容量上限、`onGet`/`onRelease`/`onDestroy` 回调与 `using` 自动归还 | 可选：线程安全（默认 `threadSafe: true`，回调在锁外执行）或无锁单线程（`threadSafe: false`） |
| `StringBuilderPool` | 高频日志、战报、HUD 文本拼接 | 线程安全（最多保留 `64` 个实例，丢弃容量超过 `4096` 的大缓冲） |
| `AbstractObjectPoolSystem<TKey, TObject>` | 实现 `IPoolableObject`、需按类型键分桶管理的业务对象 | 单拥有者线程（或由宿主显式同步） |
| `ArrayPool<T>.Shared.GetScoped(...)` | 临时类型化数组缓冲（见 [通用扩展方法](./extensions.md)） | 线程安全 |

## 安装 {#install}

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0`、`net10.0`）：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 通用泛型对象池：`ObjectPool<T>` 与 `PooledObject<T>` {#generic-pool}

v4.0 新增的 `ObjectPool<T>` 让你可以直接池化任意引用类型（例如 `List<int>`、`HashSet<Entity>` 或自定义暂存缓冲区），无需继承任何基类，也无需改动目标类去实现接口。

搭配只读值类型作用域 `PooledObject<T>`（通过 `GetScoped()` 或 `Get(out var value)` 获取），整个租借—归还过程**零额外托管堆分配**，并在离开 `using` 块时自动触发 `onRelease` 清理并归还：

```csharp
using System;
using System.Collections.Generic;
using GFramework.Core.Pool;

using var hitListPool = new ObjectPool<List<int>>(
    createFunc: () => new List<int>(capacity: 32),
    onRelease: static list => list.Clear(),
    maxCapacity: 16,
    threadSafe: false); // 仅在游戏模拟主线程使用时关闭锁以消除同步开销

hitListPool.Prewarm(4);

// 写法 1：GetScoped() —— 用 lease.Value 访问借出的实例
using (var lease = hitListPool.GetScoped())
{
    lease.Value.Add(101);
    lease.Value.Add(202);
    Console.WriteLine($"Hits collected: {lease.Value.Count}");
} // 自动调用 onRelease 清空并归还

// 写法 2：Get(out var scratch) —— 直接拿到解包变量
using (hitListPool.Get(out var scratch))
{
    scratch.Add(303);
    Console.WriteLine($"Second pass: {scratch.Count}");
}
```

### 线程安全模式 vs 单线程模式

- **`threadSafe: true`（默认）**：适合后台任务、网络收发线程或多线程共享缓冲池。池内部只对极短的入栈/出栈和借用集合登记加锁，**`createFunc`、`onGet`、`onRelease`、`onDestroy` 全部在锁外执行**，因此即使回调内部重入其他池或服务也不会产生死锁。
- **`threadSafe: false`**：跳过内部锁，适合完全运行在单一游戏主线程或单一模拟会话里的热路径（如每帧碰撞候选列表）。调用方必须保证不从多个线程并发访问该池。

### 重复归还与外来对象防护

`ObjectPool<T>` 内部按对象引用身份（`ReferenceEqualityComparer.Instance`）同时维护活跃借出集与空闲集：

- 对同一个实例连续调用两次 `Release(item)`、归还从未由此池借出的实例，或归还一个早已因超容/池销毁而被淘汰的实例，都会立刻抛出 **`InvalidOperationException`**，而不会静默把同一引用压入栈两次。
- 若 `onRelease` 抛出异常，对象会恢复活跃借出归属而不会污染空闲栈；若 `onGet` 抛出异常，对象会被安全淘汰并调用 `onDestroy`，绝不残留幽灵计数。

## 高频字符串拼接：`StringBuilderPool` {#string-builder-pool}

每帧拼装伤害数字、调试 HUD 或日志文本时，用 `StringBuilderPool` 可以避免反复分配字符数组：

```csharp
using System;
using GFramework.Core.Pool;

// 1. 热路径首选：RentScoped() 返回只读值类型 RentScope，零托管堆分配
using (var hotSb = StringBuilderPool.RentScoped(capacity: 128))
{
    hotSb.Value.Append("Wave ").Append(3).Append(" cleared!");
    Console.WriteLine(hotSb.Value.ToString());
}

// 2. 需要跨方法传递或防多处引用重复归还时：GetScoped() 返回幂等引用包装 ScopedStringBuilder
using (var safeSb = StringBuilderPool.GetScoped())
{
    safeSb.Value.Append("Combat log entry");
    Console.WriteLine(safeSb.Value.ToString());
}
```

归还时如果 `StringBuilder.Capacity > 4096`，或池中保留实例数已达到上限 `64`，`StringBuilderPool.Return` 会主动放弃缓存、交给 GC 回收，防止偶发一次超大日志把几兆内存永久滞留在池里。

::: warning 切勿复制值类型作用域结构体
`PooledObject<T>` 与 `StringBuilderPool.RentScope` 都是只读 `struct`，专为局部 `using var lease = ...;` 设计。**不要**把它们赋值给另一个变量或传给其他方法导致结构体按值拷贝后被 `Dispose()` 两次。需要跨作用域传递或防重复释放时，对 `StringBuilderPool` 请改用引用包装 `GetScoped()`，对 `ObjectPool<T>` 请显式管理单次 `Get()` / `Release(item)`。
:::

## 按键对象池：`AbstractObjectPoolSystem<TKey, TObject>` {#keyed-pool}

当你的游戏需要按种类键（例如 `"arrow"`、`"fireball"`、`"ice_shard"`）分别维护空闲栈，并且对象本身希望通过接口钩子管理生命周期时，实现 `IPoolableObject` 并继承 `AbstractObjectPoolSystem<TKey, TObject>`：

```csharp
using System;
using GFramework.Core.Abstractions.Pool;
using GFramework.Core.Pool;

public sealed class Projectile(string kind) : IPoolableObject
{
    public string Kind { get; } = kind;
    public int Speed { get; set; }
    public bool IsActive { get; private set; }

    public void OnAcquire() => IsActive = true;

    public void OnRelease()
    {
        IsActive = false;
        Speed = 0;
    }

    public void OnPoolDestroy() => IsActive = false;
}

public sealed class ProjectilePool : AbstractObjectPoolSystem<string, Projectile>
{
    protected override Projectile Create(string key) => new(key);
}

public static class KeyedPoolDemo
{
    public static void Run()
    {
        var pool = new ProjectilePool();
        pool.Initialize();
        pool.SetMaxCapacity("arrow", maxCapacity: 32);
        pool.Prewarm("arrow", count: 8);

        Projectile arrow = pool.Acquire("arrow");
        arrow.Speed = 120;

        // 必须用借出时的同一个键归还，且只能归还一次。
        pool.Release("arrow", arrow);

        PoolStatistics stats = pool.GetStatistics("arrow");
        Console.WriteLine($"Available: {stats.AvailableCount}, Active: {stats.ActiveCount}, Created: {stats.TotalCreated}");

        pool.Destroy();
    }
}
```

## 借用规则与异常安全 {#ownership}

无论是 `ObjectPool<T>` 还是 `AbstractObjectPoolSystem<TKey, TObject>`，都遵守以下一致的所有权契约：

- **归还即放弃所有权**：一旦 `Release` 返回（或 `PooledObject<T>` 退出 `using`），下一次 `Get` / `Acquire` 可能在下一纳秒把同一个实例借给另一个系统。归还后严禁再读写旧引用。
- **错键与重复归还保护**：`AbstractObjectPoolSystem` 会同时核对引用身份与原始键，错键归还或重复归还直接抛出 `InvalidOperationException`。
- **容量上限与淘汰**：超出 `maxCapacity`（`0` 表示不限）归还的实例不会入栈，而是立即触发 `onDestroy` / `OnPoolDestroy()` 淘汰。
- **清空与销毁范围**：`Clear()` 与 `Dispose()` / `Destroy()` 会对所有**空闲**对象执行销毁回调并清空空闲栈；尚未归还的活跃借出仍受追踪，迟到归还时会被直接淘汰而不会重新入池。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 线程与所有权契约 |
| --- | --- | --- | --- |
| `ObjectPool<T>` / `PooledObject<T>` | `GFramework.Core.Pool` | 通用泛型对象池（`Get`、`Get(out T)`、`GetScoped`、`Release`、`Prewarm`、`Clear`、`GetStatistics`、`Dispose`） | `threadSafe` 默认 `true`（回调在锁外执行）；严格拦截重复归还与外来对象；`PooledObject<T>` 为零分配只读结构体 |
| `StringBuilderPool` | `GFramework.Core.Pool` | `Rent`、`Return`、零分配 `RentScoped`（`RentScope`）与引用包装 `GetScoped`（`ScopedStringBuilder`） | 线程安全；上限 `64` 个实例、单缓冲上限 `4096` 字符 |
| `AbstractObjectPoolSystem<TKey, TObject>` | `GFramework.Core.Pool` | 按键分组的 `IObjectPoolSystem<TKey, TObject>` + `ILifecycle` 基类 | 单拥有者线程；`Create(TKey)` 必须返回全新的独立实例 |
| `IPoolableObject` | `GFramework.Core.Abstractions.Pool` | `OnAcquire()`、`OnRelease()`、`OnPoolDestroy()` 生命周期钩子 | `OnRelease()` 后必须将对象恢复为可安全复用的干净状态 |
| `PoolStatistics` | `GFramework.Core.Abstractions.Pool` | 快照 `AvailableCount`、`ActiveCount`、`MaxCapacity`、`TotalCreated`、`TotalAcquired`、`TotalReleased`、`TotalDestroyed` | 反映当前时刻的借用与淘汰计数 |

## 常见踩坑 {#pitfalls}

::: warning 归还后继续修改对象导致跨实体“幽灵串扰”
把一颗子弹或临时 `List<int>` 归还后，如果某个地方还留着它的引用并继续修改字段，新借到它的另一颗子弹就会莫名其妙飞偏或带上一帧的伤害列表。归还后立刻把本地字段置空，或者尽量用 `using var lease = pool.GetScoped();` 把可见范围锁死在语句块里。
:::

::: warning 不要给 10 字节的小对象套对象池
如果你没有在 Profiler 里看到明显的 GC 分配尖峰，直接 `new` 小对象通常比对象池更快、更简单、Bug 更少。对象池留给带大缓冲区、构造昂贵或每秒数千次复用的热点对象。
:::

::: warning `createFunc` / `Create(TKey)` 必须返回全新实例
工厂方法每次调用都必须构造一个尚未被池追踪的新对象；返回已在池中或正在借出的实例会直接抛出 `InvalidOperationException`。
:::

::: tip 需要池化 Godot 场景与节点？
涉及场景树挂载、卸载和 `Node` 回收的对象池，请看专门的 [Godot 节点池](../godot/pool.md)。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Godot 节点池","description":"面向 Godot 节点与 PackedScene 的引擎层池化管理。","href":"/godot/pool.html","badge":"Godot"},
  {"title":"资源租约","description":"当多个组件共享只读资产需要引用计数卸载时使用 ResourceManager。","href":"/core/resource.html","badge":"资源"},
  {"title":"通用扩展方法","description":"使用 ArrayPool<T>.Shared.GetScoped 复用临时类型化数组缓冲。","href":"/core/extensions.html","badge":"性能"},
  {"title":"运行时性能与分配边界","description":"了解 GFramework 核心热路径的分配预算与基准验证方式。","href":"/core/runtime-performance.html","badge":"性能"}
]' />
