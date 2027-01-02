---
title: "GFramework.Gameplay.Grid API 参考"
description: "GeWuYou.GFramework.Gameplay.Grid 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Gameplay.Grid"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Grid API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Gameplay.Grid` |
| 程序集 | `GFramework.Gameplay.Grid` |
| 目标框架 | `net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 21 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Grid`](#ns-gframework-gameplay-grid) | 21 |

## `GFramework.Gameplay.Grid` {#ns-gframework-gameplay-grid}

### `BoundedSpatialGrid<TItem>` {#type-gframework-gameplay-grid-boundedspatialgrid-1}

`public sealed class BoundedSpatialGrid<TItem>`

固定边界 `[0..Width) × [0..Height)` 的零哈希碰撞二维扁平侵入式空间网格： 使用按格直址的桶头/桶尾/代际数组与扁平侵入式链表数组（`_bucketHead[]` / `_next[]` / `_items[]`）， 提供 `O(1)` 清空、单格确定性 FIFO 顺序、无装箱值类型单元格枚举器，以及零闭包矩形/圆盘范围查询。

> 本类型不是线程安全的；完成容量预热后，每帧 `BoundedSpatialGrid<T>.Clear()`、`BoundedSpatialGrid<T>.Insert(int, int, T)`、 `BoundedSpatialGrid<T>.QueryCell(int, int)`、`BoundedSpatialGrid<T>.QueryRect<T>(int, int, int, int, Action<T, TMethod>, TMethod)` 与 `BoundedSpatialGrid<T>.QueryRadius<T>(int, int, int, Action<T, TMethod>, TMethod)` 均严格保持 0 字节托管堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `BoundedSpatialGrid(int width, int height, int initialCapacity)` | 为固定尺寸二维网格初始化零哈希碰撞空间索引。 |
| 属性 | `int Count { get; }` | 获取当前帧已插入的条目总数。 |
| 属性 | `int Height { get; }` | 获取网格高度。 |
| 属性 | `int Width { get; }` | 获取网格宽度。 |
| 方法 | `bool Insert(GridPoint cell, TItem item)` | 将 `item` 按确定性 FIFO 顺序插入指定单元格；越界时返回 `false`。 返回：位于有效网格范围内并成功插入返回 `true`。 |
| 方法 | `bool Insert(int cellX, int cellY, TItem item)` | 将 `item` 按确定性 FIFO 顺序插入单元格 `(cellX, cellY)`； 坐标越界时安全忽略并返回 `false`。 返回：位于有效网格范围内并成功插入返回 `true`；越界返回 `false`。 |
| 方法 | `BoundedSpatialGrid<TItem>.CellEnumerable QueryCell(GridPoint cell)` | 返回用于零分配 `foreach` 遍历指定单元格内全部条目的值类型枚举包装器。 返回：可零分配遍历的值类型 `CellEnumerable`。 |
| 方法 | `BoundedSpatialGrid<TItem>.CellEnumerable QueryCell(int x, int y)` | 返回用于零分配 `foreach` 遍历指定单元格内全部条目的值类型枚举包装器； 越界或空单元格返回空枚举器。 返回：可零分配遍历的值类型 `CellEnumerable`。 |
| 方法 | `int QueryRadius<TState>(GridPoint center, int radius, Action<TItem, TState> visitor, TState state)` | 零闭包、零堆分配地遍历以 `center` 为圆心、欧氏格距不超过 `radius` 的全部条目。 返回：本次查询访问的条目总数。 |
| 方法 | `int QueryRadius<TState>(int centerX, int centerY, int radius, Action<TItem, TState> visitor, TState state)` | 零闭包、零堆分配地遍历以 `(centerX, centerY)` 为圆心、欧氏格距不超过 `radius` （满足 `dx*dx + dy*dy <= radius*radius`）的全部单元格条目并回调 `visitor`。 返回：本次查询访问的条目总数。 |
| 方法 | `int QueryRect<TState>(GridRect rect, Action<TItem, TState> visitor, TState state)` | 零闭包、零堆分配地遍历左闭右开矩形 `rect` 内的全部单元格条目并回调 `visitor`。 返回：本次查询访问的条目总数。 |
| 方法 | `int QueryRect<TState>(int minX, int minY, int maxX, int maxY, Action<TItem, TState> visitor, TState state)` | 零闭包、零堆分配地遍历闭区间矩形 `[minX, maxX] × [minY, maxY]` 内的全部单元格条目 （按行优先与单格 FIFO 顺序）并回调 `visitor`。 返回：本次查询访问的条目总数。 |
| 方法 | `void Clear()` | 以 `O(1)` 代际递增清空当前帧索引（若 `TItem` 包含引用则清理已用区段避免滞留引用）。 |

### `BoundedSpatialGrid<TItem>.CellEnumerable` {#type-gframework-gameplay-grid-boundedspatialgrid-1-cellenumerable}

`public readonly struct BoundedSpatialGrid<TItem>.CellEnumerable`

用于支持无装箱 `foreach` 遍历单个空间格条目的轻量值类型包装器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsEmpty { get; }` | 获取该单元格当前是否不含任何条目。 |
| 方法 | `BoundedSpatialGrid<TItem>.CellEnumerator GetEnumerator()` | 获取用于 `foreach` 迭代的值类型枚举器。 返回：指向该单元格首条目的值类型枚举器。 |

### `BoundedSpatialGrid<TItem>.CellEnumerator` {#type-gframework-gameplay-grid-boundedspatialgrid-1-cellenumerator}

`public struct BoundedSpatialGrid<TItem>.CellEnumerator`

遍历单个空间格侵入式链表的值类型枚举器（无装箱、零堆分配、带并发修改守卫）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `TItem Current { get; }` | 获取当前迭代位置的条目。 |
| 方法 | `bool MoveNext()` | 推进至该单元格的下一个条目。 返回：存在下一条目返回 `true`；否则返回 `false`。 |

### `CircleRowSpan` {#type-gframework-gameplay-grid-circlerowspan}

`public readonly struct CircleRowSpan`

表示整数欧氏圆盘在某一相对行偏移 `Dy` 上的对称横向扫描区间 `[MinDx, MaxDx]`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CircleRowSpan(int Dy, int MinDx, int MaxDx)` | 表示整数欧氏圆盘在某一相对行偏移 `Dy` 上的对称横向扫描区间 `[MinDx, MaxDx]`。 |
| 属性 | `int Dy { get; init; }` | 相对圆心的纵坐标偏移。 |
| 属性 | `int MaxDx { get; init; }` | 该行相对圆心的最大横坐标偏移。 |
| 属性 | `int MinDx { get; init; }` | 该行相对圆心的最小横坐标偏移。 |

### `CircleSpanCache` {#type-gframework-gameplay-grid-circlespancache}

`public static class CircleSpanCache`

欧氏圆盘水平行跨度预计算缓存：按整数半径缓存对称的 `CircleRowSpan` 序列， 使范围伤害、光环、建筑覆盖与视野填充无需每帧重复执行圆方程判定或堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IEnumerable<GridPoint> EnumerateCells(GridPoint center, int radius)` | 枚举以 `center` 为圆心的全部欧氏圆盘单元格坐标。 返回：按行优先顺序排列的单元格坐标序列。 |
| 方法 | `ReadOnlySpan<CircleRowSpan> GetRowSpans(int radius)` | 获取指定整数半径（满足 `dx*dx + dy*dy <= radius*radius`）的对称水平行跨度只读切片。 返回：按 `CircleRowSpan.Dy` 升序排列的水平行跨度切片。 |
| 方法 | `void ForEachCell(GridPoint center, int radius, GridRect bounds, Action<int, int> visitor)` | 无堆分配地遍历以 `center` 为圆心、位于 `bounds` 内的全部欧氏圆盘单元格。 |

### `CopyOnWriteColumnGrid<T>` {#type-gframework-gameplay-grid-copyonwritecolumngrid-1}

`public sealed class CopyOnWriteColumnGrid<T>`

按列分片的写时复制（Copy-on-Write）二维网格容器： 克隆快照仅复制列引用数组（`O(Width)`），写入单格仅在目标列被共享时复制单列（`O(Height)`）， 适合高频快照/回滚或渲染线程只读视图场景。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CopyOnWriteColumnGrid(int width, int height, T defaultValue)` | 创建指定尺寸的按列写时复制二维网格。 |
| 属性 | `GridRect Bounds { get; }` | 获取当前网格的矩形边界 `[0, Width) × [0, Height)`。 |
| 属性 | `int Height { get; }` | 获取网格高度（行数）。 |
| 属性 | `int Width { get; }` | 获取网格宽度（列数）。 |
| 属性 | `T this[GridPoint point] { get; set; }` | 按 `GridPoint` 读取或写入单元格值。 返回：单元格值。 |
| 属性 | `T this[int x, int y] { get; set; }` | 按行列索引读取或写入单元格值；写入共享列时自动执行列级写时复制。 返回：单元格值。 |
| 方法 | `bool InBounds(GridPoint point)` | 判断坐标是否位于网格边界内。 返回：在边界内返回 `true`。 |
| 方法 | `bool InBounds(int x, int y)` | 判断坐标是否位于网格边界内。 返回：在边界内返回 `true`。 |
| 方法 | `bool SharesColumnWith(CopyOnWriteColumnGrid<T> other, int x)` | 判断当前网格第 `x` 列是否与 `other` 共享同一底层列数组实例（`O(1)` 引用比较）， 便于双快照差分扫描跳过未修改列。 返回：底层列数组为同一引用返回 `true`。 |
| 方法 | `CopyOnWriteColumnGrid<T> Clone()` | 以写时复制语义创建独立逻辑副本（共享全部底层列数组直至任意一侧写入）。 返回：逻辑独立的网格快照。 |
| 方法 | `ReadOnlySpan<T> GetColumnSpan(int x)` | 将指定列的只读切片返回给调用方（用于批量扫描或行/列编码）。 返回：该列的只读元素切片。 |
| 方法 | `void Fill(T value)` | 将所有单元格按给定值重新填充（解除共享并复用自有列缓冲）。 |

### `FlatAStarWorkspace` {#type-gframework-gameplay-grid-flatastarworkspace}

`public sealed class FlatAStarWorkspace`

零稳态分配的扁平数组 A* 网格寻路工作区：使用一维数组、代际时间戳重置以及 64 位打包最小二叉堆， 支持 4/8 方向移动、防穿角检测、自定义整数步进代价、节点评估预算与活动矩形裁剪。

> 本类型仅依赖纯 C# 且无反射或动态代码生成，适用于 AOT 运行时。 实例不是线程安全的；并发寻路请为每个线程或工作单元保留独立工作区。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FlatAStarWorkspace(int width, int height)` | 为给定尺寸的二维网格分配扁平 A* 寻路工作区。 |
| 属性 | `int Height { get; }` | 获取网格高度。 |
| 属性 | `int LastEvaluatedNodeCount { get; }` | 获取最近一次寻路实际弹出并评估的未闭合节点数量。 |
| 属性 | `int Width { get; }` | 获取网格宽度。 |
| 方法 | `bool TryFindPath(GridPoint start, GridPoint goal, Func<int, int, bool> isPassable, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 查找从 `start` 到 `goal` 的最短路径并写入调用方列表。 当 `path` 容量充足且委托为非捕获委托时，稳态查询不产生托管堆分配。 返回：若找到合法路径则返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryFindPath(GridPoint start, GridPoint goal, Func<int, int, bool> isPassable, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 查找从 `start` 到 `goal` 的最短路径并写入调用方 `Span<T>` 缓冲区。 若路径长度超出 `buffer` 容量，返回 `false` 并将 `pathLength` 置为 0。 返回：若找到合法路径且缓冲区足以容纳则返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryFindPath<TState>(GridPoint start, GridPoint goal, Func<int, int, TState, bool> isPassable, TState state, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 使用显式状态上下文查找最短路径并写入调用方列表，避免闭包分配。 返回：若找到合法路径则返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryFindPath<TState>(GridPoint start, GridPoint goal, Func<int, int, TState, bool> isPassable, TState state, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 使用显式状态上下文查找最短路径并写入调用方 `Span<T>` 缓冲区，避免闭包分配。 返回：若找到合法路径且缓冲区足以容纳则返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryFindPathToAny(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 多目标 A* 寻路：查找从 `start` 到 `goals` 中任一可通行目标的最短路径并写入列表。 返回：找到抵达任一目标的最短路径返回 `true`。 |
| 方法 | `bool TryFindPathToAny(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 多目标 A* 寻路并将结果写入调用方 `Span<T>` 缓冲区。 当目标不可达或输出缓冲区容量不足以容纳整条路径时返回 `false` 并将 `pathLength` 置为 `0`。 返回：找到最短路径且完整写入 `buffer` 时返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryFindPathToAny<TState>(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 使用显式状态上下文执行多目标 A* 寻路并写入列表，避免闭包分配。 返回：成功找到抵达任一有效目标的最短路径时返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryFindPathToAny<TState>(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | 使用显式状态上下文执行多目标 A* 寻路并写入 `Span<T>` 缓冲区，避免闭包分配。 当目标不可达或输出缓冲区容量不足以容纳整条路径时返回 `false` 并将 `pathLength` 置为 `0`。 返回：找到最短路径且完整写入 `buffer` 时返回 `true`；否则返回 `false`。 |
| 字段 | `const int DiagonalCost` | 对角单步的基础代价缩放值。 |
| 字段 | `const int StraightCost` | 正交单步的基础代价缩放值。 |

### `FlowFieldWorkspace` {#type-gframework-gameplay-grid-flowfieldworkspace}

`public sealed class FlowFieldWorkspace`

可复用的正交网格流场工作区：支持多源 BFS 与带权 Dial 积分距离场计算、活动矩形裁剪、 双线性平滑方向采样、可选向量场烘焙缓存，以及障碍物移除后对开放区域的增量距离传播 （`FlowFieldWorkspace.OpenRegion(GridRect, Func<int, int, bool>)` / `FlowFieldWorkspace.OpenRegions(ReadOnlySpan<GridRect>, Func<int, int, bool>)`），避免每次寻路重复分配数组。

> 本类型不是线程安全的；并发场景下请为每个线程或工作单元分配独立实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FlowFieldWorkspace(int width, int height)` | 为给定尺寸的二维网格分配默认 4 向正交邻域流场工作区。 |
| 构造函数 | `FlowFieldWorkspace(int width, int height, bool allowDiagonal, bool preventCornerCutting)` | 为给定尺寸的二维网格分配流场工作区，并指定默认邻域模式（4 向正交或 8 向含对角）与防穿角策略。 |
| 属性 | `bool AllowDiagonal { get; }` | 获取本工作区默认是否启用 8 向对角邻域传播。 |
| 属性 | `bool HasBakedDirections { get; }` | 获取当前是否持有与距离场同步的烘焙方向向量场。 |
| 属性 | `bool IsEightWay { get; }` | 获取最近一次已计算的距离场是否采用 8 向对角邻域模式。 |
| 属性 | `bool PreventCornerCutting { get; }` | 获取本工作区在 8 向模式下默认是否启用防穿角检查。 |
| 属性 | `int Height { get; }` | 获取网格高度。 |
| 属性 | `int Width { get; }` | 获取网格宽度。 |
| 属性 | `ReadOnlySpan<int> Distances { get; }` | 获取按行优先排列（索引 `y * Width + x`）的只读距离场视图（不可达单元为 `FlowFieldWorkspace.UnreachableDistance`）。 |
| 方法 | `bool TryGetBakedDirection(int x, int y, out float dirX, out float dirY)` | 尝试读取指定单元格的已烘焙离散方向向量。 返回：若存在有效缓存且坐标在网格范围内则返回 `true`。 |
| 方法 | `int GetDistance(GridPoint point)` | 获取指定单元格到最近目标源的距离。 返回：距离值或 `FlowFieldWorkspace.UnreachableDistance`。 |
| 方法 | `int GetDistance(int x, int y)` | 获取指定单元格到最近目标源的距离；越界或不可达返回 `FlowFieldWorkspace.UnreachableDistance`。 返回：距离值或 `FlowFieldWorkspace.UnreachableDistance`。 |
| 方法 | `int OpenRegion(GridRect openedRegion, Func<int, int, bool> isPassable)` | 当某个矩形区域内的障碍被移除、通行性单调放宽时，从该区域外围已有可达边界向内增量松弛距离场， 无需全图重算。仅适用于通过 `FlowFieldWorkspace.Compute(ReadOnlySpan<GridPoint>, Func<int, int, bool>)` 等无权接口生成的距离场，并严格遵守最近一次计算的活动边界。 预热后稳态调用（配合非捕获委托）不产生托管堆分配。 返回：本次增量传播中被改善距离的单元格数量。 |
| 方法 | `int OpenRegion<TState>(GridRect openedRegion, Func<int, int, TState, bool> isPassable, TState state)` | 使用显式状态上下文对单个新开放矩形区域执行增量距离松弛，避免闭包分配。 返回：本次增量传播中被改善距离的单元格数量。 |
| 方法 | `int OpenRegions(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable)` | 批量处理多个新开放的矩形区域，通过代际去重合并重叠边界种子后一次性执行增量松弛。 仅适用于无权距离场，且严格遵守最近一次计算的活动边界。预热后稳态调用（配合非捕获委托）不产生托管堆分配。 返回：本次增量传播中被改善距离的单元格数量。 |
| 方法 | `int OpenRegions<TState>(ReadOnlySpan<GridRect> openedRegions, Func<int, int, TState, bool> isPassable, TState state)` | 使用显式状态上下文批量处理多个新开放矩形区域的增量松弛，避免闭包分配。 返回：本次增量传播中被改善距离的单元格数量。 |
| 方法 | `int OpenRegionsWeighted(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost)` | 对加权流场批量执行多个新开放区域的增量距离松弛，按边界可达种子通过最小堆精确松弛距离场。 返回：本次增量传播中被改善距离的单元格数量。 |
| 方法 | `int OpenRegionsWeighted<TState>(ReadOnlySpan<GridRect> openedRegions, Func<int, int, TState, bool> isPassable, Func<int, int, TState, int> getStepCost, TState state, int maxStepCost)` | 使用显式状态上下文对加权流场批量执行新开放区域的增量距离松弛，避免闭包分配。 返回：本次增量传播中被改善距离的单元格数量。 |
| 方法 | `int OpenRegionWeighted(GridRect openedRegion, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost)` | 对加权流场执行单个新开放区域的增量距离松弛（当障碍物移除或局部通行代价单调降低时无需全图重算）。 返回：本次增量传播中被改善距离的单元格数量。 |
| 方法 | `ValueTuple<float, float> GetCellDirection(int x, int y)` | 获取指定单元格指向最低距离邻居的离散单位方向向量；若不可达或已处于目标格返回 `(0, 0)`。 当存在有效烘焙缓存时直接查表返回。 返回：归一化方向分量 `(DirX, DirY)`。 |
| 方法 | `ValueTuple<float, float> SampleSmoothDirection(float gridX, float gridY)` | 在连续网格坐标处通过四邻格双线性插值采样平滑单位流向向量，消除生硬的 90° 拐角折线。 返回：归一化后的平滑流向 `(DirX, DirY)`；无有效流向时返回 `(0, 0)`。 |
| 方法 | `void BakeDirections()` | 为整张网格预计算并缓存离散单位方向向量，供后续 O(1) 查表访问。 向量缓存会在下次距离场重算或发生有效增量更新时自动失效。 |
| 方法 | `void BakeDirections(bool useCenteredDifference)` | 为整张网格预计算并缓存单位方向向量；支持选择四邻最优离散方向或中心差分平滑梯度方向。 |
| 方法 | `void BakeDirections(GridRect region, bool useCenteredDifference)` | 仅对指定矩形区域执行局部方向场烘焙更新，避免小范围地形变更后重算整张网格的方向缓存； 若尚未存在完整方向缓存，则先烘焙整张网格。 |
| 方法 | `void Compute(IEnumerable<GridPoint> goals, Func<int, int, bool> isPassable)` | 从目标源枚举全量重算多源距离场（遵守工作区默认 4/8 向邻域设置）。 |
| 方法 | `void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable)` | 从一组目标源单元格全量重算多源正交 BFS 距离场。 |
| 方法 | `void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, bool allowDiagonal, bool preventCornerCutting)` | 按指定邻域模式（4 向或 8 向）全量重算多源无权距离场。 |
| 方法 | `void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, GridRect activeBounds)` | 在指定活动矩形边界内重算多源正交 BFS 距离场；边界外的单元格保持 `FlowFieldWorkspace.UnreachableDistance`。 |
| 方法 | `void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, GridRect activeBounds, bool allowDiagonal, bool preventCornerCutting)` | 在指定活动矩形边界内按指定邻域模式（4 向或 8 向）重算多源无权距离场。 |
| 方法 | `void Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state)` | 使用显式状态上下文从一组目标源单元格全量重算多源正交 BFS 距离场，避免闭包分配。 |
| 方法 | `void Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, bool allowDiagonal, bool preventCornerCutting)` | 使用显式状态上下文按指定邻域模式（4 向或 8 向）重算多源无权距离场，避免闭包分配。 |
| 方法 | `void Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, GridRect activeBounds)` | 使用显式状态上下文在指定活动矩形边界内重算多源正交 BFS 距离场，避免闭包分配。 |
| 方法 | `void Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, GridRect activeBounds, bool allowDiagonal, bool preventCornerCutting)` | 使用显式状态上下文在指定活动矩形边界内按指定邻域模式（4 向或 8 向）重算多源无权距离场。 |
| 方法 | `void ComputeWeighted(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, bool allowDiagonal, bool preventCornerCutting, int maxStepCost, GridRect? activeBounds)` | 按指定邻域模式（4 向或 8 向）计算带正整数步进代价的多源最小剩余代价距离场。 在 8 向模式下，进入正交格代价为 `cost * 10`，进入对角格代价为 `cost * 14`。 |
| 方法 | `void ComputeWeighted(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost, GridRect? activeBounds)` | 使用 Dial 环形桶或二叉堆 Dijkstra 计算带正整数步进代价的多源正交最小剩余代价距离场（向目标反向传播）。 对于非目标格 `u`，经过邻居 `v` 朝目标移动需支付目标邻格的进入代价 `getStepCost(v)`， 因此目标格距离恒为 `0`，且 `FlowFieldWorkspace.GetDistance(int, int)` 返回从该格抵达最近目标的最小剩余代价。 预热后稳态调用（配合非捕获委托）不产生托管堆分配。 |
| 方法 | `void ComputeWeighted<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, Func<int, int, TState, int> getStepCost, TState state, bool allowDiagonal, bool preventCornerCutting, int maxStepCost, GridRect? activeBounds)` | 使用显式状态上下文按指定邻域模式（4 向或 8 向）计算带正整数步进代价的多源最小剩余代价距离场。 |
| 方法 | `void ComputeWeighted<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, Func<int, int, TState, int> getStepCost, TState state, int maxStepCost, GridRect? activeBounds)` | 使用显式状态上下文计算带正整数步进代价的多源正交最小剩余代价距离场，避免闭包分配。 |
| 字段 | `const int DiagonalStepCost` | 8 向邻域模式下的对角单步基础代价缩放值（与 `FlatAStarWorkspace.DiagonalCost` 对齐）。 |
| 字段 | `const int StraightStepCost` | 8 向邻域模式下的正交单步基础代价缩放值（与 `FlatAStarWorkspace.StraightCost` 对齐）。 |
| 字段 | `const int UnreachableDistance` | 表示不可达单元格的哨兵距离值。 |

### `GridFootprint` {#type-gframework-gameplay-grid-gridfootprint}

`public readonly struct GridFootprint`

描述矩形实体在正交网格上的占地尺寸（宽 × 高），并提供占地边界、中心偏移、 外圈邻格枚举以及到点/占地的多种网格距离计算。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GridFootprint(int Width, int Height)` | 描述矩形实体在正交网格上的占地尺寸（宽 × 高），并提供占地边界、中心偏移、 外圈邻格枚举以及到点/占地的多种网格距离计算。 |
| 属性 | `bool IsMultiTile { get; }` | 获取当前占地是否为合法的多格占地（宽或高大于 1）。 |
| 属性 | `bool IsValid { get; }` | 获取当前占地尺寸是否合法（宽、高均大于等于 1）。 |
| 属性 | `GridFootprint Unit { get; }` | 获取 1×1 单格占地。 |
| 属性 | `int CellCount { get; }` | 获取占用的单元格数量。 |
| 属性 | `int Height { get; init; }` | 占地高度（至少为 1）。 |
| 属性 | `int Width { get; init; }` | 占地宽度（至少为 1）。 |
| 方法 | `bool ContainsContinuous(GridPoint origin, float x, float y)` | 判断连续网格坐标 `(x, y)` 是否落在占地矩形 `[origin.X, origin.X + Width] × [origin.Y, origin.Y + Height]` 内。 返回：落在矩形内（含边界）返回 `true`。 |
| 方法 | `bool TryResolveOverlapSeparation(GridPoint origin, float x, float y, float radius, out float pushX, out float pushY)` | 检测圆心位于 `(x, y)`、半径为 `radius` 的圆形实体是否与该占地矩形重叠； 若重叠则输出将圆推出矩形所需的最小分离位移向量 `(pushX, pushY)`。 返回：存在重叠并计算出分离向量返回 `true`。 |
| 方法 | `double EuclideanDistanceTo(GridPoint origin, GridPoint target)` | 计算从该占地到目标坐标的最短欧氏距离（单元格坐标语义，落在占地内为 0）。 返回：最短欧氏距离。 |
| 方法 | `float DistanceBetween(GridPoint originA, GridFootprint footprintA, GridPoint originB, GridFootprint footprintB)` | 计算两个矩形占地之间的最短欧氏距离（单元格坐标语义：重叠时为 `0`，正交相邻为 `1`， 对角相邻为 `√2`，与 `GridFootprint.ManhattanDistanceBetween(GridPoint, GridFootprint, GridPoint, GridFootprint)`、`GridFootprint.ChebyshevDistanceBetween(GridPoint, GridFootprint, GridPoint, GridFootprint)` 及 `GridFootprint.EuclideanDistanceTo(GridPoint, GridPoint)` 保持一致）。 返回：最短单精度欧氏距离。 |
| 方法 | `float EuclideanDistanceToContinuous(GridPoint origin, float x, float y)` | 计算连续坐标点 `(x, y)` 到该占地矩形边界的最短欧氏距离（落在矩形内返回 `0`）。 返回：最短欧氏距离。 |
| 方法 | `GridPoint GetOrigin(GridPoint anchor, bool centeredAnchor)` | 根据锚点坐标与对齐方式解析占地左上角原点坐标。 当 `centeredAnchor` 为 `false` 时直接返回 `anchor`； 为 `true` 时按 `(anchor.X - Width / 2, anchor.Y - Height / 2)` 计算左上角原点。 返回：对应的左上角原点坐标。 |
| 方法 | `GridRect ToRect(GridPoint origin)` | 获取以给定锚点（左上角）放置时的占用矩形。 返回：对应的 `GridRect`。 |
| 方法 | `IEnumerable<GridPoint> EnumerateCells(GridPoint origin)` | 按行优先顺序枚举以 `origin` 为左上角的所有占用格。 返回：占用单元格坐标序列。 |
| 方法 | `IEnumerable<GridPoint> EnumerateOrthogonalPerimeter(GridPoint origin)` | 枚举与占用矩形正交相邻的外部边缘单元格（不重复）。 返回：正交外圈单元格坐标序列。 |
| 方法 | `int ChebyshevDistanceBetween(GridPoint originA, GridFootprint footprintA, GridPoint originB, GridFootprint footprintB)` | 计算两个矩形占地之间的最短切比雪夫距离（重叠时为 0，八向相邻时为 1）。 返回：最短切比雪夫距离。 |
| 方法 | `int ManhattanDistanceBetween(GridPoint originA, GridFootprint footprintA, GridPoint originB, GridFootprint footprintB)` | 计算两个矩形占地之间的最短曼哈顿距离（重叠时为 0，正交相邻时为 1）。 返回：最短曼哈顿距离。 |
| 方法 | `ValueTuple<float, float> ClosestEdgePoint(GridPoint origin, float px, float py)` | 计算连续坐标点 `(px, py)` 在该占地矩形 `[origin.X, origin.X + Width] × [origin.Y, origin.Y + Height]` 上的最近点（外部点投影到最近边界或顶点，内部点保持原位）。 返回：占地矩形上与 `(px, py)` 最近的连续坐标 `(X, Y)`。 |
| 方法 | `ValueTuple<float, float> GetContinuousCenter(GridPoint origin)` | 计算占地几何中心在连续网格坐标系中的位置（单位：格，格心偏移 +0.5）。 返回：连续中心坐标 `(CenterX, CenterY)`。 |

### `GridLineOfSight` {#type-gframework-gameplay-grid-gridlineofsight}

`public static class GridLineOfSight`

纯 C# 网格视线检测（Bresenham / 保守型 Supercover DDA）与八象限对称递归阴影投射视野（FOV）算法集。

> `GridLineOfSight.HasLineOfSight(GridPoint, GridPoint, Func<int, int, bool>, bool)` 仅检测起点与终点之间的中间格，起点 `from` 与终点 `to` 本身不参与遮挡判定； 当 `from == to` 时直接返回 `true` 且不调用 `isOpaque`。; `GridLineOfSight.TraceLine(GridPoint, GridPoint, Span<GridPoint>, ref int)` 始终使用标准 8 邻接 Bresenham 算法输出包含起点与终点两端在内的格序列，不执行超覆盖格角展开。; `GridLineOfSight.ComputeFieldOfView(GridPoint, int, GridRect, Func<int, int, bool>, Action<int, int>)` 始终标记观察者所在格与可见墙体表面为可见，并在越界处按不透明遮挡处理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool HasLineOfSight(GridPoint from, GridPoint to, Func<int, int, bool> isOpaque, bool supercover)` | 检测从 `from` 中心到 `to` 中心是否存在未被遮挡的直线视线。 起点与终点自身均不调用 `isOpaque`（允许站在遮挡格内或看到目标/墙体表面）； 当 `from` 等于 `to` 时立即返回 `true`。 返回：中间路径无阻挡返回 `true`，否则返回 `false`。 |
| 方法 | `bool TraceLine(GridPoint from, GridPoint to, Span<GridPoint> buffer, out int count)` | 使用标准 8 邻接 Bresenham 算法将从 `from` 到 `to` （包含起点与终点两端）的直线单元格依次写入 `buffer`。 返回：缓冲区足够容纳整条线段返回 `true`，否则返回 `false`。 |
| 方法 | `void ComputeFieldOfView(GridPoint origin, float radius, GridRect bounds, Func<int, int, bool> isOpaque, Action<int, int> markVisible)` | 使用八象限递归阴影投射计算以 `origin` 为中心、精确浮点欧氏半径不超过 `radius` 的视野范围。 |
| 方法 | `void ComputeFieldOfView(GridPoint origin, int radius, GridRect bounds, Func<int, int, bool> isOpaque, Action<int, int> markVisible)` | 使用八象限递归阴影投射计算以 `origin` 为中心、欧氏半径不超过 `radius` 的视野范围。 |

### `GridPoint` {#type-gframework-gameplay-grid-gridpoint}

`public readonly struct GridPoint`

正交网格中的整数坐标。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GridPoint(int X, int Y)` | 正交网格中的整数坐标。 |
| 属性 | `bool IsDiagonal { get; }` | 获取当前坐标或方向向量是否同时具有非零横纵分量（对角方向）。 |
| 属性 | `GridPoint Zero { get; }` | 获取坐标原点 `(0, 0)`。 |
| 属性 | `int X { get; init; }` | 横坐标。 |
| 属性 | `int Y { get; init; }` | 纵坐标。 |
| 属性 | `ReadOnlySpan<GridPoint> AllDirections { get; }` | 获取八个相邻单位方向（前四项为正交方向，后四项为对角方向）的只读零分配视图。 |
| 属性 | `ReadOnlySpan<GridPoint> CardinalDirections { get; }` | 获取四个正交单位方向（右、左、下、上）的只读零分配视图。 |
| 属性 | `ValueTuple<float, float> Center { get; }` | 获取当前单元格的连续几何中心坐标 `(X + 0.5f, Y + 0.5f)`。 |
| 方法 | `float EuclideanTo(GridPoint other)` | 计算到目标坐标的欧氏直线距离。 返回：单精度欧氏距离。 |
| 方法 | `GridPoint NormalizeCardinal(int dx, int dy)` | 将任意整数偏移量 `(dx, dy)` 量化为最接近的四个正交单位方向之一； 零向量返回 `GridPoint.Zero`，横纵绝对值相等时确定性优先水平轴。 返回：单位正交方向或 `GridPoint.Zero`。 |
| 方法 | `GridPoint NormalizeOctant(int dx, int dy)` | 将任意整数偏移量 `(dx, dy)` 按 8 个 45° 方位扇区（各占 ±22.5°）量化为最接近的八向单位方向； 零向量返回 `GridPoint.Zero`。 返回：八向单位方向（每分量位于 `[-1, 1]`）或 `GridPoint.Zero`。 |
| 方法 | `GridPoint Offset(GridPoint delta)` | 按位移坐标平移当前坐标。 返回：平移后的坐标。 |
| 方法 | `GridPoint Offset(int dx, int dy)` | 平移坐标。 返回：平移后的坐标。 |
| 方法 | `GridPoint operator +(GridPoint left, GridPoint right)` | 计算两个坐标分量之和（受溢出检查保护）。 返回：相加后的坐标。 |
| 方法 | `GridPoint operator -(GridPoint left, GridPoint right)` | 计算两个坐标分量之差（受溢出检查保护）。 返回：相减后的位移坐标。 |
| 方法 | `GridPoint operator -(GridPoint point)` | 计算坐标的逐分量取反结果（受溢出检查保护）。 返回：取反后的坐标。 |
| 方法 | `int ChebyshevTo(GridPoint other)` | 计算切比雪夫距离。 返回：切比雪夫距离。 |
| 方法 | `int DistanceSquaredTo(GridPoint other)` | 计算欧氏距离平方。 返回：欧氏距离平方。 |
| 方法 | `int ManhattanTo(GridPoint other)` | 计算曼哈顿距离。 返回：曼哈顿距离。 |
| 方法 | `void WriteNeighbors(Span<GridPoint> output)` | 按右、左、下、上依次写入四个正交邻居。 |

### `GridRect` {#type-gframework-gameplay-grid-gridrect}

`public readonly struct GridRect`

正交整数网格中的轴对齐矩形区域（左闭右开语义：`[X, X + Width) × [Y, Y + Height)`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GridRect(int X, int Y, int Width, int Height)` | 正交整数网格中的轴对齐矩形区域（左闭右开语义：`[X, X + Width) × [Y, Y + Height)`）。 |
| 属性 | `bool IsEmpty { get; }` | 获取矩形是否为空（宽度或高度小于等于 0）。 |
| 属性 | `GridPoint Origin { get; }` | 获取左上角原点坐标。 |
| 属性 | `GridRect Empty { get; }` | 获取空矩形（零面积）。 |
| 属性 | `int Area { get; }` | 获取矩形包含的单元格总数；宽度或高度小于等于 0 时为 0。 |
| 属性 | `int Bottom { get; }` | 获取底侧排他边界纵坐标（`Y + Height`）。 |
| 属性 | `int Height { get; init; }` | 高度（非负整数）。 |
| 属性 | `int Right { get; }` | 获取右侧排他边界横坐标（`X + Width`）。 |
| 属性 | `int Width { get; init; }` | 宽度（非负整数）。 |
| 属性 | `int X { get; init; }` | 左上角（最小）横坐标。 |
| 属性 | `int Y { get; init; }` | 左上角（最小）纵坐标。 |
| 方法 | `bool Contains(GridPoint point)` | 判断指定坐标是否落在矩形内部。 返回：坐标在矩形范围内返回 `true`。 |
| 方法 | `bool Contains(GridRect other)` | 判断当前矩形是否完全包含另一个非空矩形。 返回：完全包含返回 `true`。 |
| 方法 | `bool Contains(int x, int y)` | 判断指定坐标是否落在矩形内部。 返回：坐标在矩形范围内返回 `true`。 |
| 方法 | `bool Intersects(GridRect other)` | 判断两个矩形是否存在重叠单元格。 返回：存在重叠返回 `true`。 |
| 方法 | `GridPoint Clamp(GridPoint point)` | 将坐标夹取至当前非空矩形内部。 返回：夹取后的坐标。 |
| 方法 | `GridRect FromInclusive(GridPoint a, GridPoint b)` | 由两个对角端点（均包含）构造包围矩形。 返回：包含两个端点的最小矩形。 |
| 方法 | `GridRect Inflate(int margin)` | 按给定外边距向四边扩张（或传入负值收缩）矩形。 返回：调整后的矩形；若宽高缩减至非正则返回 `GridRect.Empty`。 |
| 方法 | `GridRect Intersect(GridRect other)` | 计算当前矩形与另一个矩形的交集；无交集时返回 `GridRect.Empty`。 返回：交集矩形。 |
| 方法 | `IEnumerable<GridPoint> EnumeratePoints()` | 按行优先顺序枚举矩形内的全部单元格坐标。 返回：单元格坐标序列。 |
| 方法 | `int ChebyshevDistanceTo(GridPoint point)` | 计算指定坐标到当前非空矩形边界的最小切比雪夫距离（在矩形内为 0）。 返回：最小切比雪夫距离。 |
| 方法 | `int ManhattanDistanceTo(GridPoint point)` | 计算指定坐标到当前非空矩形边界的最小曼哈顿距离（在矩形内为 0）。 返回：最小曼哈顿距离。 |

### `GridVisibilityMask` {#type-gframework-gameplay-grid-gridvisibilitymask}

`public sealed class GridVisibilityMask`

可复用的三态网格视野/迷雾遮罩（`VisibilityCellState.Unexplored` / `VisibilityCellState.Explored` / `VisibilityCellState.Visible`）， 使用单帧代际标记实现 `O(1)` 帧切换降级（无需每帧全图扫描将 Visible 降为 Explored）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GridVisibilityMask(int width, int height)` | 创建指定尺寸的三态视野遮罩。 |
| 属性 | `GridRect Bounds { get; }` | 获取遮罩矩形边界。 |
| 属性 | `int Height { get; }` | 获取遮罩高度。 |
| 属性 | `int Width { get; }` | 获取遮罩宽度。 |
| 方法 | `bool IsExplored(int x, int y)` | 判断指定坐标是否曾经探索过（含当前可见）。 返回：已探索或当前可见返回 `true`。 |
| 方法 | `bool IsVisible(int x, int y)` | 判断指定坐标在当前帧是否实时可见。 返回：当前可见返回 `true`。 |
| 方法 | `bool MarkExplored(int x, int y)` | 以 `O(1)` 零分配仅将单个坐标标记为已探索（不改变当前帧的实时可见状态）。 返回：若该坐标此前未探索且本次首次转为已探索返回 `true`；越界或已探索返回 `false`。 |
| 方法 | `bool TryMarkVisible(int x, int y, out bool newlyExplored)` | 尝试标记单个坐标在当前帧可见（并永久记录为已探索），同时输出该格是否首次由未探索转为已探索。 返回：坐标位于边界内并成功标记返回 `true`；越界返回 `false`。 |
| 方法 | `GridVisibilityMaskState CaptureState()` | 导出当前全部单元格的三态可见性快照以便序列化存档。 导出结果与内部代际计数器无关，后续修改遮罩不会影响已捕获的快照副本。 返回：包含尺寸与行主序单元格状态副本的可序列化快照。 |
| 方法 | `int RevealExploredCircle(float cx, float cy, float radius)` | 将指定浮点圆心与精确欧氏半径覆盖的圆盘区域标记为已探索（不赋予实时可见视野，零堆分配）。 返回：本次调用中新探索的格子总数。 |
| 方法 | `int RevealExploredCircle(GridPoint origin, int radius)` | 将指定整数圆心与半径覆盖的欧氏圆盘区域标记为已探索（不赋予实时可见视野，零堆分配）。 返回：本次调用中新探索的格子总数。 |
| 方法 | `int RevealExploredRect(GridRect rect)` | 将指定矩形区域与遮罩边界交集内的所有格标记为已探索（不赋予实时可见视野）。 返回：本次调用中新探索的格子总数。 |
| 方法 | `VisibilityCellState GetState(int x, int y)` | 获取指定坐标当前的三态可见性；越界返回 `VisibilityCellState.Unexplored`。 返回：三态可见性枚举。 |
| 方法 | `void BeginFrame()` | 开启新一帧视野计算：将上一帧所有 `VisibilityCellState.Visible` 格以 `O(1)` 语义降级为 `VisibilityCellState.Explored`。 |
| 方法 | `void MarkVisible(int x, int y)` | 标记单个坐标在当前帧可见（并永久记录为已探索）。 |
| 方法 | `void Reset()` | 重置全部单元格为未探索状态。 |
| 方法 | `void RestoreState(GridVisibilityMaskState state)` | 从先前导出的状态快照恢复全部单元格的可见与已探索状态。 在修改任何内部状态前会完整校验快照尺寸、数组长度与枚举值合法性。 |
| 方法 | `void RevealCircle(float cx, float cy, float radius)` | 直接揭示以连续浮点坐标 `(cx, cy)` 为圆心、精确浮点欧氏半径为 `radius` 的无遮挡圆盘区域。 |
| 方法 | `void RevealCircle(GridPoint origin, int radius)` | 直接揭示以 `origin` 为圆心的无遮挡欧氏圆盘区域。 |
| 方法 | `void RevealFieldOfView(GridPoint origin, float radius, Func<int, int, bool> isOpaque)` | 基于遮挡谓词以精确浮点欧氏半径投射阴影视野，将可见格标记为 `VisibilityCellState.Visible`。 |
| 方法 | `void RevealFieldOfView(GridPoint origin, int radius, Func<int, int, bool> isOpaque)` | 基于遮挡谓词投射阴影视野，将可见格标记为 `VisibilityCellState.Visible`。 |

### `GridVisibilityMaskState` {#type-gframework-gameplay-grid-gridvisibilitymaskstate}

`public readonly struct GridVisibilityMaskState`

`GridVisibilityMask` 的可序列化确定性状态快照，按行主序保存每个网格单元的三态可见性。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GridVisibilityMaskState(int Width, int Height, byte[] Cells)` | `GridVisibilityMask` 的可序列化确定性状态快照，按行主序保存每个网格单元的三态可见性。 |
| 属性 | `byte[] Cells { get; init; }` | 按 `(y * Width) + x` 行主序存储的单元格可见性数组（字节值对应 `VisibilityCellState`）。 |
| 属性 | `int Height { get; init; }` | 遮罩网格高度。 |
| 属性 | `int Width { get; init; }` | 遮罩网格宽度。 |

### `HierarchicalGridPathfinder` {#type-gframework-gameplay-grid-hierarchicalgridpathfinder}

`public sealed class HierarchicalGridPathfinder`

基于 HPA*（分层 A*）算法的纯 C# 四方向加权网格寻路器。 通过将大地图切分为固定边长的簇、在共享边界提取最优入口并预计算簇内有向最短路， 将大规模点对点长距离寻路加速为紧凑 CSR 抽象图搜索与局部精细化拼接。

> 职责与选型建议：大量单位共享少数目标时优先使用 `FlowFieldWorkspace`； 中小规模地图或要求严格全局最优且可含 8 方向/对角移动时使用 `FlatAStarWorkspace`； 大尺寸四方向加权网格上的高频长距离点对点查询使用本类型。
> 线程安全与生命周期：每次 `HierarchicalGridPathfinder.Build()` 与 `HierarchicalGridPathfinder.RebuildDirtyClusters()` 均通过原子易失引用 发布新的不可变抽象图与代价快照。使用独立 `HierarchicalPathQueryWorkspace` 的并发只读查询 完全无锁且线程安全，稳态查询零托管堆分配。写操作（`HierarchicalGridPathfinder.SetCellCost(int, int, byte)`、`HierarchicalGridPathfinder.LoadCosts(ReadOnlySpan<byte>)`、 `HierarchicalGridPathfinder.LoadPassability(Func<int, int, bool>, Func<int, int, byte>)`、`HierarchicalGridPathfinder.Build()`、`HierarchicalGridPathfinder.RebuildDirtyClusters()`）之间需由调用方外部同步。
> 本类型无反射、无动态代码生成且零外部依赖，兼容 AOT 运行时。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HierarchicalGridPathfinder(int width, int height, int clusterSize, int maxEntranceWidth)` | 创建指定尺寸与簇参数的分层寻路器，默认将所有单元格初始化为可通行代价 `1`。 在调用任意查询方法前必须先执行 `HierarchicalGridPathfinder.Build()`。 |
| 属性 | `int AbstractNodeCount { get; }` | 获取当前已发布抽象图中的入口节点总数；尚未构建时为 0。 |
| 属性 | `int ClusterColumns { get; }` | 获取横向簇数量。 |
| 属性 | `int ClusterRows { get; }` | 获取纵向簇数量。 |
| 属性 | `int ClusterSize { get; }` | 获取簇边长。 |
| 属性 | `int DirtyClusterCount { get; }` | 获取当前尚未通过 `HierarchicalGridPathfinder.Build()` 或 `HierarchicalGridPathfinder.RebuildDirtyClusters()` 重建的脏簇数量。 |
| 属性 | `int Height { get; }` | 获取网格高度。 |
| 属性 | `int MaxEntranceWidth { get; }` | 获取连续共享边开口切分的最大宽度。 |
| 属性 | `int Width { get; }` | 获取网格宽度。 |
| 属性 | `long GraphVersion { get; }` | 获取已发布的抽象图快照版本号；尚未调用 `HierarchicalGridPathfinder.Build()` 时为 0。 |
| 方法 | `bool TryFindAbstractPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, List<GridPoint> portalDestination, int maxAbstractNodes)` | 仅执行抽象图 A* 搜索而不做逐格精细化，将包含起点、途经簇入口与终点的抽象航点序列 写入 `portalDestination`（去除相邻重复坐标）。 返回：若抽象图连通且未超出节点预算则返回 `true`。 |
| 方法 | `bool TryFindPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, List<GridPoint> destination, int maxAbstractNodes)` | 使用调用方独立工作区执行分层寻路，并将完整逐格四方向路径写入 `destination`。 失败时清空 `destination` 并返回 `false`。 返回：找到合法路径则返回 `true`；越界、阻挡、不可达或超出预算则返回 `false`。 |
| 方法 | `bool TryFindPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, Span<GridPoint> destination, out int writtenLength, int maxAbstractNodes)` | 使用调用方独立工作区执行分层寻路，并将完整逐格四方向路径写入 `destination`。 若路径长度超出 `destination` 容量，返回 `false` 并将 `writtenLength` 置为 `0`。 返回：找到合法路径且缓冲区容量充足时返回 `true`；否则返回 `false`。 |
| 方法 | `byte GetCellCost(int x, int y)` | 读取指定坐标的实时步进代价（`0` 表示阻挡，`1..255` 表示进入该格的步进代价）。 返回：步进代价字节值。 |
| 方法 | `HierarchicalPathQueryWorkspace CreateQueryWorkspace()` | 创建一个与本寻路器尺寸及簇参数匹配的独立查询工作区，用于无锁并发与零稳态分配查询。 返回：新的调用方独占查询工作区。 |
| 方法 | `int RebuildDirtyClusters()` | 增量重建当前脏簇关联的共享边界入口与受影响簇的簇内最短边， 发布新快照并递增 `HierarchicalGridPathfinder.GraphVersion`。 返回：实际重算簇内最短边的簇数量；若无脏簇则返回 `0` 且不递增版本号。 |
| 方法 | `void Build()` | 全量构建所有簇边界入口与簇内有向最短边，打包为不可变 CSR 抽象图并递增 `HierarchicalGridPathfinder.GraphVersion`。 |
| 方法 | `void LoadCosts(ReadOnlySpan<byte> costs)` | 使用行优先只读代价数据批量覆盖整张网格并标记所有簇为脏。 |
| 方法 | `void LoadPassability(Func<int, int, bool> isPassable, Func<int, int, byte>? getCost)` | 通过可通行谓词与可选代价回调批量填充整张网格并标记所有簇为脏。 |
| 方法 | `void SetCellCost(int x, int y, byte cost)` | 设置指定坐标的步进代价；若代价未改变则跳过脏标记， 否则标记所属簇，若单元格位于簇边界则同步标记对应相邻簇。 |

### `HierarchicalPathQueryWorkspace` {#type-gframework-gameplay-grid-hierarchicalpathqueryworkspace}

`public sealed class HierarchicalPathQueryWorkspace`

调用方独立持有的分层寻路查询工作区，预分配抽象图 A* 缓冲、代际数组、 起终点临时邻接映射以及局部精细化 `FlatAStarWorkspace`。

> 本类型仅依赖纯 C#，适用于 AOT 运行时。 工作区实例不是线程安全的；并发查询请为每个线程或工作单元通过 `HierarchicalGridPathfinder.CreateQueryWorkspace()` 创建独立实例。 当抽象图版本未发生变化且输出缓冲区容量充足时，稳态查询不产生托管堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int ClusterSize { get; }` | 获取工作区绑定的簇边长。 |
| 属性 | `int GridHeight { get; }` | 获取工作区绑定的网格高度。 |
| 属性 | `int GridWidth { get; }` | 获取工作区绑定的网格宽度。 |
| 属性 | `int LastEvaluatedAbstractNodeCount { get; }` | 获取最近一次查询在抽象图上弹出并评估的节点数量。 |

### `QuantizedGridCullWindow` {#type-gframework-gameplay-grid-quantizedgridcullwindow}

`public struct QuantizedGridCullWindow`

分块对齐且带滞回余量的二维网格可视裁剪窗口： 将连续平滑平移/缩放下的世界视口矩形量化为 `ChunkSize × ChunkSize` 对齐的半开 `GridRect`， 消除逐像素视口变动造成的静态网格/投影/批量缓冲频繁重建，同时对极小探针视口保留精确格级裁剪。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `QuantizedGridCullWindow(int chunkSize, int hysteresisMarginChunks, int maxSlackChunks, int minQuantizeViewportCells)` | 使用自定义分块与滞回参数初始化量化网格裁剪窗口。 |
| 属性 | `bool HasCachedWindow { get; }` | 获取当前是否持有已缓存的分块裁剪窗口。 |
| 属性 | `GridRect CachedCells { get; }` | 获取当前缓存的半开网格裁剪矩形；未缓存时返回 `GridRect.Empty`。 |
| 属性 | `int ChunkSize { get; }` | 获取生效的分块边长（单元格数）。 |
| 属性 | `int HysteresisMarginChunks { get; }` | 获取生效的滞回扩张分块数。 |
| 属性 | `int MaxSlackChunks { get; }` | 获取生效的最大冗余分块数。 |
| 属性 | `int MinQuantizeViewportCells { get; }` | 获取启用分块量化的最小视口跨度（单元格数）。 |
| 方法 | `GridRect Resolve(int gridWidth, int gridHeight, float cellSize, float viewLeft, float viewTop, float viewWidth, float viewHeight)` | 将世界空间视口矩形解析为半开网格区间；真实视口自动对齐至分块网格并维持滞回窗口， 极小探针视口（宽或高小于 `QuantizedGridCullWindow.MinQuantizeViewportCells`）直接返回保守覆盖边界瓦片的格级区间 `[Floor(left / cellSize), Ceiling(right / cellSize)]` 且不污染缓存，完全离图或非法参数返回 `GridRect.Empty`。 返回：当前帧应参与绘制或更新的半开网格矩形。 |
| 方法 | `GridRect ResolveAll(int gridWidth, int gridHeight)` | 返回覆盖整张网格的半开矩形（无视口裁剪时使用）。 返回：完整网格矩形；尺寸非正时返回 `GridRect.Empty`。 |
| 方法 | `ValueTuple<float, float, float, float> ToWorldBounds(GridRect cells, float cellSize)` | 将半开网格区间转换回世界坐标边界四元组 `(X, Y, Width, Height)`，供对象级相交剔除复用。 返回：世界空间边界；输入为空或尺寸非法时返回全零。 |
| 方法 | `void Reset()` | 清空当前滞回缓存（切换地图或重置场景时调用）。 |
| 字段 | `const int DefaultChunkSize` | 默认分块边长（单元格数）。 |
| 字段 | `const int DefaultHysteresisMarginChunks` | 默认向四边预留的滞回缓冲分块数。 |
| 字段 | `const int DefaultMaxSlackChunks` | 默认允许缓存窗口超出当前视口的最大冗余分块数。 |
| 字段 | `const int DefaultMinQuantizeViewportCells` | 默认启用分块量化的最小视口跨度（单元格数）；小于该跨度时返回精确格级区间。 |

### `SparseGridIndex<T>` {#type-gframework-gameplay-grid-sparsegridindex-1}

`public sealed class SparseGridIndex<T>`

支持单格与多格矩形占地的稀疏网格空间索引，提供 `O(1)` 单元格反查与按矩形区域去重枚举。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SparseGridIndex(IEqualityComparer<T>? comparer)` | 支持单格与多格矩形占地的稀疏网格空间索引，提供 `O(1)` 单元格反查与按矩形区域去重枚举。 |
| 属性 | `int EntityCount { get; }` | 获取当前已注册的实体数量。 |
| 属性 | `int OccupiedCellCount { get; }` | 获取当前已被占用的单元格总数。 |
| 方法 | `bool IsAreaFree(GridRect rect)` | 检查给定非空矩形区域内的所有单元格是否均空闲。 返回：全部空闲返回 `true`。 |
| 方法 | `bool IsAreaFree(GridRect rect, T ignoreEntity)` | 检查给定非空矩形区域内的所有单元格是否均空闲（允许与指定已有实体重叠）。 返回：全部空闲（或仅被 `ignoreEntity` 占用）返回 `true`。 |
| 方法 | `bool IsOccupied(GridPoint cell)` | 检查指定坐标是否被任何实体占用。 返回：被占用返回 `true`。 |
| 方法 | `bool Remove(T entity)` | 移除已注册的实体及其全部占用格。 返回：实体存在并成功移除返回 `true`。 |
| 方法 | `bool TryAdd(T entity, GridPoint cell)` | 尝试将实体注册到指定单格坐标；若实体已存在或目标格已被占用则返回 `false`。 返回：注册成功返回 `true`。 |
| 方法 | `bool TryAdd(T entity, GridPoint origin, GridFootprint footprint)` | 尝试将实体按给定占地尺寸注册到锚点；若存在冲突则不修改索引并返回 `false`。 返回：注册成功返回 `true`。 |
| 方法 | `bool TryAdd(T entity, GridRect rect)` | 尝试将实体注册到给定非空矩形区域；若实体已存在或区域内任一格已被占用则不修改索引并返回 `false`。 返回：注册成功返回 `true`。 |
| 方法 | `bool TryGetAt(GridPoint cell, out T entity)` | 按单元格坐标反查占用实体。 返回：存在实体返回 `true`。 |
| 方法 | `bool TryGetRect(T entity, out GridRect rect)` | 查询已注册实体当前占用的矩形区域。 返回：实体已注册返回 `true`。 |
| 方法 | `void Clear()` | 清空所有实体与单元格占用记录。 |
| 方法 | `void QueryRegion(GridRect region, ISet<T> results)` | 将矩形区域内命中的所有不重复实体写入结果集合。 |

### `SparseRowGrid<T>` {#type-gframework-gameplay-grid-sparserowgrid-1}

`public sealed class SparseRowGrid<T>`

按行惰性分配的稀疏二维网格容器：未写入非默认值的行不分配内存，适用于大尺寸但稀疏分布的覆盖层、标记层或区域数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SparseRowGrid(int width, int height, T defaultValue)` | 创建指定尺寸的按行惰性分配二维网格。 |
| 属性 | `int AllocatedRowCount { get; }` | 获取当前已实际分配底层数组的行数。 |
| 属性 | `int Height { get; }` | 获取网格行数。 |
| 属性 | `int Width { get; }` | 获取网格列数。 |
| 属性 | `T this[int x, int y] { get; set; }` | 按行列索引读取或写入单元格；向未分配行写入默认值时不触发行数组分配。 返回：单元格值。 |
| 方法 | `bool InBounds(int x, int y)` | 判断坐标是否位于网格边界内。 返回：位于边界内返回 `true`。 |
| 方法 | `bool TryGet(int x, int y, out T value)` | 尝试安全读取指定坐标的值；越界时返回 `false`。 返回：坐标有效返回 `true`。 |
| 方法 | `bool TryGetRowSpan(int y, out ReadOnlySpan<T> row)` | 尝试获取已分配行的只读切片；若该行尚未分配则返回 `false` 以便快速跳过整行。 返回：该行已分配返回 `true`。 |
| 方法 | `void Clear()` | 释放全部已分配行并重置为空网格。 |
| 方法 | `void ClearRow(int y)` | 释放指定行并恢复为未分配默认状态。 |

### `UniformSpatialHashGrid<TItem>` {#type-gframework-gameplay-grid-uniformspatialhashgrid-1}

`public sealed class UniformSpatialHashGrid<TItem>`

零稳态分配的二维均匀空间哈希网格：使用代际清空的桶头/桶尾数组与扁平侵入式链表节点数组， 支持连续二维坐标下每帧高频重建、单格确定性 FIFO 顺序以及零分配半径/矩形邻近实体查询。

> 本类型不是线程安全的；预热容量后，每帧 `UniformSpatialHashGrid<T>.Clear()`、`UniformSpatialHashGrid<T>.Insert(T, float, float)` 与所有查询重载均不产生托管堆分配。 同一单元格内按确定性 FIFO 插入顺序返回命中项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UniformSpatialHashGrid(float cellSize, int bucketCount, int initialCapacity)` | 使用单元格尺寸、哈希桶数量与初始条目容量初始化均匀空间哈希网格。 |
| 属性 | `float CellSize { get; }` | 获取空间网格单元格边长。 |
| 属性 | `int Count { get; }` | 获取当前帧已插入的条目总数。 |
| 方法 | `int QueryRadius(float centerX, float centerY, float radius, Action<TItem> visitor)` | 零堆分配地查询与圆心 `(centerX, centerY)` 距离不超过 `radius` 的所有实体并按确定性 FIFO 顺序回调 `visitor`。 返回：本次查询命中的实体总数。 |
| 方法 | `int QueryRadius(float centerX, float centerY, float radius, ICollection<TItem> results)` | 查询与圆心 `(centerX, centerY)` 距离不超过 `radius` 的所有实体并写入 `results`。 返回：本次查询追加的命中实体数。 |
| 方法 | `int QueryRadius(float centerX, float centerY, float radius, Span<TItem> destination)` | 零堆分配地查询与圆心 `(centerX, centerY)` 距离不超过 `radius` 的实体，并按确定性 FIFO 顺序写入调用方 `destination` 切片（写满即停止）。 返回：实际写入 `destination` 的实体数（不超过 `destination.Length`）。 |
| 方法 | `int QueryRadius<TState>(float centerX, float centerY, float radius, Action<TItem, TState> visitor, TState state)` | 使用显式状态上下文零闭包、零堆分配地查询与圆心 `(centerX, centerY)` 距离不超过 `radius` 的所有实体并按确定性 FIFO 顺序回调 `visitor`。 返回：本次查询命中的实体总数。 |
| 方法 | `int QueryRect(float minX, float minY, float maxX, float maxY, ICollection<TItem> results)` | 查询落在轴对齐矩形 `[minX, maxX] × [minY, maxY]` 内的所有实体并写入 `results`。 返回：本次查询追加的命中实体数；矩形倒置（`maxX < minX` 或 `maxY < minY`）时返回 `0`。 |
| 方法 | `int QueryRect<TState>(float minX, float minY, float maxX, float maxY, Action<TItem, TState> visitor, TState state)` | 使用显式状态上下文零闭包、零堆分配地查询落在轴对齐矩形 `[minX, maxX] × [minY, maxY]` 内的所有实体并按确定性 FIFO 顺序回调 `visitor`。 返回：本次查询命中的实体总数；矩形倒置时返回 `0`。 |
| 方法 | `void Clear()` | 以 `O(1)` 代际递增清空当前帧索引（当条目为引用类型时清理引用避免内存滞留）。 |
| 方法 | `void Insert(TItem item, float x, float y)` | 将指定实体按确定性 FIFO 顺序追加至其世界坐标 `(x, y)` 对应的空间哈希桶。 |

### `VisibilityCellState` {#type-gframework-gameplay-grid-visibilitycellstate}

`public enum VisibilityCellState`

战争迷雾 / 视野遮罩的三态单元格可见性。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Explored` | 曾经观测过但当前不在实时视野内的已探索区域。 |
| 字段 | `Unexplored` | 从未被观测到的未探索区域。 |
| 字段 | `Visible` | 当前处于实时视野内的可见区域。 |
