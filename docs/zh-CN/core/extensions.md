---
title: "通用扩展方法"
description: "GFramework.Core.Extensions 速查：集合、二维数组、ArrayPool、Span、数值显示格式化、异步超时/回退、Store 选择器与参数守卫扩展。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["CollectionExtensions", "ArrayExtensions", "ArrayPoolExtensions", "SpanExtensions", "NumericDisplayExtensions", "NumericExtensions", "AsyncExtensions", "StoreExtensions", "StoreEventBusExtensions", "GuardExtensions", "StringExtensions", "ObjectExtensions"]
difficulty: "reference"
---

# 通用扩展方法 {#overview}

`GFramework.Core.Extensions` 汇总了面向集合、二维数组、池化数组、零分配 `Span`、数值显示格式化、数学插值、异步超时/回退、Store 选择器与参数守卫的辅助方法。在热路径调用前，请先确认对应的缓冲区所有权与内存分配成本。

## 安装

安装 `GeWuYou.GFramework.Core`（支持 `net8.0`、`net9.0` 与 `net10.0`），并引入 `GFramework.Core.Extensions`：

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 扩展分类速查

| 静态类 | 核心成员 | 分配与所有权说明 |
| --- | --- | --- |
| `NumericDisplayExtensions` | `ToDisplayString(NumericFormatOptions?)`、`ToCompactString(maxDecimalPlaces, formatProvider)` | 委托给 `NumericDisplay`（`NumericDisplayFormatter`）；支持任意 `INumber<T>`（`int`、`long`、`double`、`decimal`、`BigInteger`）。 |
| `NumericExtensions` | `Between(min, max, inclusive)`、`Lerp(to, t)`、`InverseLerp(from, to)` | 零分配数值运算；`InverseLerp` 在 `from` 等于 `to` 时抛出 `DivideByZeroException`。 |
| `ArrayPoolExtensions` | `RentArray`、`ReturnArray`、`GetScoped(minimumLength, clearOnReturn)`（`ref struct ScopedArray<T>`） | 仅位于栈上的 `ScopedArray<T>` 在 `Dispose()` 时自动归还数组；提供 `Array`、`Length`、`AsSpan(...)` 与索引器 `this[int]`。 |
| `SpanExtensions` | `TryParseValue<T>(out result)`（`ISpanParsable<T>`）、`CountOccurrences<T>(value)` | 针对 `ReadOnlySpan<char>` / `ReadOnlySpan<T>` 的零分配辅助。 |
| `CollectionExtensions` | `ForEach`、`IsNullOrEmpty`、`WhereNotNull`、`ToDictionarySafe`（重复键后值覆盖） | `ToDictionarySafe` 分配新 `Dictionary<TKey, TValue>` 并覆盖重复键。 |
| `ArrayExtensions` | `IsInBounds`、`GetOrDefault`、`GetOr`、`TryGet`、`GetNeighbors4`、`GetNeighbors8`、`Enumerate`、`Width`、`Height` | 二维数组 `T[,]` 辅助；`GetNeighbors4`、`GetNeighbors8` 与 `Enumerate` 返回延迟 `IEnumerable<T>` 迭代器。 |
| `AsyncExtensions` | `AsyncExtensions.WithTimeoutAsync(ct => task, timeout, ct)`、`task.WithFallbackAsync(ex => fallback)` | `WithTimeoutAsync` 创建关联超时令牌，超时抛出 `TimeoutException`，外部取消仍保留 `OperationCanceledException`。 |
| `StoreExtensions` | `Select(selector, comparer?)`、`ToBindableProperty(selector, comparer?)` | 将 `IReadonlyStore<TState>` 投影为延迟附着的 `StoreSelection<TState, TSelected>`（`IReadonlyBindableProperty<TSelected>`）。 |
| `StoreEventBusExtensions` | `BridgeToEventBus`、`BridgeDispatchesToEventBus`、`BridgeStateChangesToEventBus` | 将 `Store<TState>` 的分发与状态变更桥接到 `IEventBus`，返回用于拆除桥接的 `IDisposable`。 |
| `GuardExtensions` | `ThrowIfNull`、`ThrowIfNullOrEmpty`、`ThrowIfNullOrWhiteSpace`、`ThrowIfEmpty` | 基于 `[CallerArgumentExpression]` 自动捕获参数名。 |
| `StringExtensions` | `NullIfEmpty`、`Truncate(maxLength, suffix)`、`Join(separator)` | `Truncate` 使用 `AsSpan` 切片再拼接后缀。 |
| `ObjectExtensions` / `OrEventExtensions` | `IfType<T>`、`As<T>`、`SwitchType`；`IEvent.Or(IEvent)` | 运行时类型分派与事件逻辑或组合（`OrEvent`）。 |

## 最小可运行示例

```csharp
using System;
using System.Buffers;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Extensions;

public static class ExtensionsDemo
{
    public static async Task RunAsync(CancellationToken ct)
    {
        // 1) 紧凑与自定义数值显示格式化（仅用于 UI 展示）。
        string compact = 12345.ToCompactString();          // 例如 "12.3K"
        string display = 0.00123.ToDisplayString();
        float lerped = 0f.Lerp(100f, 0.25f);               // 25f
        Console.WriteLine($"{compact} | {display} | {lerped}");

        // 2) 作用域化的 ArrayPool 租用（离开作用域自动归还）。
        using var buffer = ArrayPool<int>.Shared.GetScoped(minimumLength: 16, clearOnReturn: false);
        Span<int> slice = buffer.AsSpan(0, 4);
        slice[0] = 7;
        slice[1] = 2;
        slice[2] = 7;
        slice[3] = 5;
        int sevens = ((ReadOnlySpan<int>)slice).CountOccurrences(7); // 2

        // 3) 零分配 Span 解析。
        ReadOnlySpan<char> rawPort = "8080";
        if (rawPort.TryParseValue<int>(out var port))
        {
            Console.WriteLine($"Parsed port {port}, sevens={sevens}");
        }

        // 4) 协作式超时包装（AsyncExtensions 上的静态方法）。
        int result = await AsyncExtensions.WithTimeoutAsync(
            async linkedCt =>
            {
                await Task.Delay(20, linkedCt);
                return 42;
            },
            timeout: TimeSpan.FromSeconds(1),
            cancellationToken: ct);

        Console.WriteLine($"Async result: {result}");
    }
}
```

## 常见陷阱与最佳实践

::: warning 归还池化数组后立即终止所有访问
`ArrayPool<T>.Shared.Rent` / `GetScoped` 返回的数组长度可能大于 `minimumLength`，且可能残留上次借用者的旧数据。请按实际逻辑长度切片（`buffer.AsSpan(0, count)`）；若数组存放引用类型，归还时传入 `clearOnReturn: true`；在 `Dispose()` 之后不得再持有或访问 `buffer.Array`。
:::

::: warning 领域模型与存档必须保留精确数值
`ToCompactString()` 与 `ToDisplayString()` 会对数值进行舍入和单位缩写，仅适用于界面展示。领域计算与持久化存档应始终保存原始精确数值。
:::

::: tip `WithFallbackAsync` 会保留取消传播
`Task<T>.WithFallbackAsync(Func<Exception, T>)` 会直接向上传播 `OperationCanceledException`，不会将其吞入回退函数。若还需要在等待期间响应外部取消令牌，请使用 `WithFallbackAsync(Func<Exception, T>, CancellationToken)` 重载。
:::

::: tip 零分配网格邻域查询
`ArrayExtensions.GetNeighbors4` 与 `GetNeighbors8` 适合常规二维数组遍历，但会分配迭代器（`GetNeighbors4` 还会分配小型方向数组）。在热循环中处理整数网格坐标时，优先使用 `GeWuYou.GFramework.Gameplay.Grid` 中的 `GridPoint.WriteNeighbors(Span<GridPoint>)`（见[通用工具](./utility.md)）。
:::

## 相关主题

- [通用工具](./utility.md) — `NumericDisplayFormatter`、`FixedTimestepClock`、`GridPoint` 与确定性玩法工具。
- [集中状态](./state-management.md) — 配合 `Store<TState>` 使用 `Select`、`ToBindableProperty` 与 `BridgeToEventBus`。
- [对象池](./pool.md) — 按键对象池与 `StringBuilderPool`。
