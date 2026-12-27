---
title: "GFramework.Gameplay.Grid API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Gameplay.Grid."
packages:
  - "GeWuYou.GFramework.Gameplay.Grid"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Grid {#overview}

Grid coordinates, spatial indexing, FlowFieldWorkspace, FlatAStarWorkspace, and HierarchicalGridPathfinder (HPA*) pathfinding.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Gameplay.Grid` |
| Assembly | `GFramework.Gameplay.Grid` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 2 |
| Documented Types | 30 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Gameplay.Grid`](#ns-gframework-gameplay-grid) | 20 |
| [`GFramework.Gameplay.Grid.Hpa`](#ns-gframework-gameplay-grid-hpa) | 10 |

## `GFramework.Gameplay.Grid` {#ns-gframework-gameplay-grid}

### `CircleRowSpan` {#type-gframework-gameplay-grid-circlerowspan}

表示整数欧氏圆盘在某一相对行偏移 `Dy` 上的对称横向扫描区间 `[MinDx, MaxDx]`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CircleRowSpan(int Dy, int MinDx, int MaxDx)` | 表示整数欧氏圆盘在某一相对行偏移 `Dy` 上的对称横向扫描区间 `[MinDx, MaxDx]`。 |
| Property | `Dy` | 相对圆心的纵坐标偏移。 |
| Property | `MaxDx` | 该行相对圆心的最大横坐标偏移。 |
| Property | `MinDx` | 该行相对圆心的最小横坐标偏移。 |

### `CircleSpanCache` {#type-gframework-gameplay-grid-circlespancache}

欧氏圆盘水平行跨度预计算缓存：按整数半径缓存对称的 `CircleRowSpan` 序列， 使范围伤害、光环、建筑覆盖与视野填充无需每帧重复执行圆方程判定或堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `EnumerateCells(GridPoint center, int radius)` | 枚举以 `center` 为圆心的全部欧氏圆盘单元格坐标。 Returns: 按行优先顺序排列的单元格坐标序列。 |
| Method | `ForEachCell(GridPoint center, int radius, GridRect bounds, Action<int, int> visitor)` | 无堆分配地遍历以 `center` 为圆心、位于 `bounds` 内的全部欧氏圆盘单元格。 |
| Method | `GetRowSpans(int radius)` | 获取指定整数半径（满足 `dx*dx + dy*dy <= radius*radius`）的对称水平行跨度只读切片。 Returns: 按 `CircleRowSpan.Dy` 升序排列的水平行跨度切片。 |

### `CopyOnWriteColumnGrid<T>` {#type-gframework-gameplay-grid-copyonwritecolumngrid-1}

按列分片的写时复制（Copy-on-Write）二维网格容器： 克隆快照仅复制列引用数组（`O(Width)`），写入单格仅在目标列被共享时复制单列（`O(Height)`）， 适合高频快照/回滚或渲染线程只读视图场景。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CopyOnWriteColumnGrid(int width, int height, T defaultValue)` | 创建指定尺寸的按列写时复制二维网格。 |
| Property | `Bounds` | 获取当前网格的矩形边界 `[0, Width) × [0, Height)`。 |
| Property | `Height` | 获取网格高度（行数）。 |
| Property | `this[GridPoint point]` | 按 `GridPoint` 读取或写入单元格值。 Returns: 单元格值。 |
| Property | `this[int x, int y]` | 按行列索引读取或写入单元格值；写入共享列时自动执行列级写时复制。 Returns: 单元格值。 |
| Property | `Width` | 获取网格宽度（列数）。 |
| Method | `Clone()` | 以写时复制语义创建独立逻辑副本（共享全部底层列数组直至任意一侧写入）。 Returns: 逻辑独立的网格快照。 |
| Method | `Fill(T value)` | 将所有单元格按给定值重新填充（解除共享并复用自有列缓冲）。 |
| Method | `GetColumnSpan(int x)` | 将指定列的只读切片返回给调用方（用于批量扫描或行/列编码）。 Returns: 该列的只读元素切片。 |
| Method | `InBounds(GridPoint point)` | 判断坐标是否位于网格边界内。 Returns: 在边界内返回 `true`。 |
| Method | `InBounds(int x, int y)` | 判断坐标是否位于网格边界内。 Returns: 在边界内返回 `true`。 |
| Method | `SharesColumnWith(CopyOnWriteColumnGrid<T> other, int x)` | 判断当前网格第 `x` 列是否与 `other` 共享同一底层列数组实例（`O(1)` 引用比较）， 便于双快照差分扫描跳过未修改列。 Returns: 底层列数组为同一引用返回 `true`。 |

### `FlatAStarWorkspace` {#type-gframework-gameplay-grid-flatastarworkspace}

零稳态分配的扁平数组 A* 网格寻路工作区：使用一维数组、代际时间戳重置以及 64 位打包最小二叉堆， 支持 4/8 方向移动、防穿角检测、自定义整数步进代价、节点评估预算与活动矩形裁剪。

> 本类型仅依赖纯 C# 且无反射或动态代码生成，适用于 AOT 运行时。 实例不是线程安全的；并发寻路请为每个线程或工作单元保留独立工作区。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FlatAStarWorkspace(int width, int height)` | 为给定尺寸的二维网格分配扁平 A* 寻路工作区。 |
| Property | `Height` | 获取网格高度。 |
| Property | `LastEvaluatedNodeCount` | 获取最近一次寻路实际弹出并评估的未闭合节点数量。 |
| Property | `Width` | 获取网格宽度。 |
| Method | `TryFindPath(GridPoint start, GridPoint goal, Func<int, int, bool> isPassable, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int> getStepCost, int maxEvaluatedNodes, GridRect? acti...` | 查找从 `start` 到 `goal` 的最短路径并写入调用方列表。 当 `path` 容量充足且委托为非捕获委托时，稳态查询不产生托管堆分配。 Returns: 若找到合法路径则返回 `true`；否则返回 `false`。 |
| Method | `TryFindPath(GridPoint start, GridPoint goal, Func<int, int, bool> isPassable, Span<GridPoint> buffer, ref int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int> getStepCost, int maxEvaluate...` | 查找从 `start` 到 `goal` 的最短路径并写入调用方 `Span<T>` 缓冲区。 若路径长度超出 `buffer` 容量，返回 `false` 并将 `pathLength` 置为 0。 Returns: 若找到合法路径且缓冲区足以容纳则返回 `true`；否则返回 `false`。 |
| Method | `TryFindPath<TState>(GridPoint start, GridPoint goal, Func<int, int, TState, bool> isPassable, TState state, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int> getStepCost...` | 使用显式状态上下文查找最短路径并写入调用方列表，避免闭包分配。 Returns: 若找到合法路径则返回 `true`；否则返回 `false`。 |
| Method | `TryFindPath<TState>(GridPoint start, GridPoint goal, Func<int, int, TState, bool> isPassable, TState state, Span<GridPoint> buffer, ref int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TSt...` | 使用显式状态上下文查找最短路径并写入调用方 `Span<T>` 缓冲区，避免闭包分配。 Returns: 若找到合法路径且缓冲区足以容纳则返回 `true`；否则返回 `false`。 |
| Method | `TryFindPathToAny(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int> getStepCost, int maxEvaluatedN...` | 多目标 A* 寻路：查找从 `start` 到 `goals` 中任一可通行目标的最短路径并写入列表。 Returns: 找到抵达任一目标的最短路径返回 `true`。 |
| Method | `TryFindPathToAny(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, Span<GridPoint> buffer, ref int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int> getStepC...` | 多目标 A* 寻路并将结果写入调用方 `Span<T>` 缓冲区。 当目标不可达或输出缓冲区容量不足以容纳整条路径时返回 `false` 并将 `pathLength` 置为 `0`。 Returns: 找到最短路径且完整写入 `buffer` 时返回 `true`；否则返回 `false`。 |
| Method | `TryFindPathToAny<TState>(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TStat...` | 使用显式状态上下文执行多目标 A* 寻路并写入列表，避免闭包分配。 Returns: 成功找到抵达任一有效目标的最短路径时返回 `true`，否则返回 `false`。 |
| Method | `TryFindPathToAny<TState>(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, Span<GridPoint> buffer, ref int pathLength, bool allowDiagonal, bool preventCornerCutting...` | 使用显式状态上下文执行多目标 A* 寻路并写入 `Span<T>` 缓冲区，避免闭包分配。 当目标不可达或输出缓冲区容量不足以容纳整条路径时返回 `false` 并将 `pathLength` 置为 `0`。 Returns: 找到最短路径且完整写入 `buffer` 时返回 `true`；否则返回 `false`。 |
| Field | `DiagonalCost` | 对角单步的基础代价缩放值。 |
| Field | `StraightCost` | 正交单步的基础代价缩放值。 |

### `FlatAStarWorkspace.AStarDelegates` {#type-gframework-gameplay-grid-flatastarworkspace-astardelegates}

封装非泛型 `TryFindPath` 调用方委托的值类型状态适配器，避免闭包分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AStarDelegates(Func<int, int, bool>, Func<int, int, int>)` | 封装非泛型 `TryFindPath` 调用方委托的值类型状态适配器，避免闭包分配。 |

### `FlowFieldWorkspace` {#type-gframework-gameplay-grid-flowfieldworkspace}

可复用的正交网格流场工作区：支持多源 BFS 与带权 Dial 积分距离场计算、活动矩形裁剪、 双线性平滑方向采样、可选向量场烘焙缓存，以及障碍物移除后对开放区域的增量距离传播 （`FlowFieldWorkspace.OpenRegion(GridRect, Func<int, int, bool>)` / `FlowFieldWorkspace.OpenRegions(ReadOnlySpan<GridRect>, Func<int, int, bool>)`），避免每次寻路重复分配数组。

> 本类型不是线程安全的；并发场景下请为每个线程或工作单元分配独立实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FlowFieldWorkspace(int width, int height)` | 为给定尺寸的二维网格分配流场工作区。 |
| Property | `HasBakedDirections` | 获取当前是否持有与距离场同步的烘焙方向向量场。 |
| Property | `Height` | 获取网格高度。 |
| Property | `Width` | 获取网格宽度。 |
| Method | `BakeDirections()` | 为整张网格预计算并缓存离散单位方向向量，供后续 O(1) 查表访问。 向量缓存会在下次距离场重算或发生有效增量更新时自动失效。 |
| Method | `BakeDirections(bool useCenteredDifference)` | 为整张网格预计算并缓存单位方向向量；支持选择四邻最优离散方向或中心差分平滑梯度方向。 |
| Method | `BakeDirections(GridRect region, bool useCenteredDifference)` | 仅对指定矩形区域执行局部方向场烘焙更新，避免小范围地形变更后重算整张网格的方向缓存； 若尚未存在完整方向缓存，则先烘焙整张网格。 |
| Method | `Compute(IEnumerable<GridPoint> goals, Func<int, int, bool> isPassable)` | 从目标源枚举全量重算多源正交 BFS 距离场。 |
| Method | `Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable)` | 从一组目标源单元格全量重算多源正交 BFS 距离场。 |
| Method | `Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, GridRect activeBounds)` | 在指定活动矩形边界内重算多源正交 BFS 距离场；边界外的单元格保持 `FlowFieldWorkspace.UnreachableDistance`。 |
| Method | `Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state)` | 使用显式状态上下文从一组目标源单元格全量重算多源正交 BFS 距离场，避免闭包分配。 |
| Method | `Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, GridRect activeBounds)` | 使用显式状态上下文在指定活动矩形边界内重算多源正交 BFS 距离场，避免闭包分配。 |
| Method | `ComputeWeighted(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost, GridRect? activeBounds)` | 使用 Dial 环形桶或二叉堆 Dijkstra 计算带正整数步进代价的多源正交最小剩余代价距离场（向目标反向传播）。 对于非目标格 `u`，经过邻居 `v` 朝目标移动需支付目标邻格的进入代价 `getStepCost(v)`， 因此目标格距离恒为 `0`，且 `FlowFieldWorkspace.GetDistance(int, int)` 返回从该格抵达最近目标的最小剩余代价。 预热后稳态调用（配合非捕获委托）不产生托管堆分配。 |
| Method | `ComputeWeighted<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, Func<int, int, TState, int> getStepCost, TState state, int maxStepCost, GridRect? activeBounds)` | 使用显式状态上下文计算带正整数步进代价的多源正交最小剩余代价距离场，避免闭包分配。 |
| Method | `GetCellDirection(int x, int y)` | 获取指定单元格指向最低距离邻居的离散单位方向向量；若不可达或已处于目标格返回 `(0, 0)`。 当存在有效烘焙缓存时直接查表返回。 Returns: 归一化方向分量 `(DirX, DirY)`。 |
| Method | `GetDistance(GridPoint point)` | 获取指定单元格到最近目标源的距离。 Returns: 距离值或 `FlowFieldWorkspace.UnreachableDistance`。 |
| Method | `GetDistance(int x, int y)` | 获取指定单元格到最近目标源的距离；越界或不可达返回 `FlowFieldWorkspace.UnreachableDistance`。 Returns: 距离值或 `FlowFieldWorkspace.UnreachableDistance`。 |
| Method | `OpenRegion(GridRect openedRegion, Func<int, int, bool> isPassable)` | 当某个矩形区域内的障碍被移除、通行性单调放宽时，从该区域外围已有可达边界向内增量松弛距离场， 无需全图重算。仅适用于通过 `FlowFieldWorkspace.Compute(ReadOnlySpan<GridPoint>, Func<int, int, bool>)` 等无权接口生成的距离场，并严格遵守最近一次计算的活动边界。 预热后稳态调用（配合非捕获委托）不产生托管堆分配。 Returns: 本次增量传播中被改善距离的单元格数量。 |
| Method | `OpenRegion<TState>(GridRect openedRegion, Func<int, int, TState, bool> isPassable, TState state)` | 使用显式状态上下文对单个新开放矩形区域执行增量距离松弛，避免闭包分配。 Returns: 本次增量传播中被改善距离的单元格数量。 |
| Method | `OpenRegions(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable)` | 批量处理多个新开放的矩形区域，通过代际去重合并重叠边界种子后一次性执行增量松弛。 仅适用于无权距离场，且严格遵守最近一次计算的活动边界。预热后稳态调用（配合非捕获委托）不产生托管堆分配。 Returns: 本次增量传播中被改善距离的单元格数量。 |
| Method | `OpenRegions<TState>(ReadOnlySpan<GridRect> openedRegions, Func<int, int, TState, bool> isPassable, TState state)` | 使用显式状态上下文批量处理多个新开放矩形区域的增量松弛，避免闭包分配。 Returns: 本次增量传播中被改善距离的单元格数量。 |
| Method | `OpenRegionsWeighted(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost)` | 对加权流场批量执行多个新开放区域的增量距离松弛，按边界可达种子通过最小堆精确松弛距离场。 Returns: 本次增量传播中被改善距离的单元格数量。 |
| Method | `OpenRegionsWeighted<TState>(ReadOnlySpan<GridRect> openedRegions, Func<int, int, TState, bool> isPassable, Func<int, int, TState, int> getStepCost, TState state, int maxStepCost)` | 使用显式状态上下文对加权流场批量执行新开放区域的增量距离松弛，避免闭包分配。 Returns: 本次增量传播中被改善距离的单元格数量。 |
| Method | `OpenRegionWeighted(GridRect openedRegion, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost)` | 对加权流场执行单个新开放区域的增量距离松弛（当障碍物移除或局部通行代价单调降低时无需全图重算）。 Returns: 本次增量传播中被改善距离的单元格数量。 |
| Method | `SampleSmoothDirection(float gridX, float gridY)` | 在连续网格坐标处通过四邻格双线性插值采样平滑单位流向向量，消除生硬的 90° 拐角折线。 Returns: 归一化后的平滑流向 `(DirX, DirY)`；无有效流向时返回 `(0, 0)`。 |
| Method | `TryGetBakedDirection(int x, int y, ref float dirX, ref float dirY)` | 尝试读取指定单元格的已烘焙离散方向向量。 Returns: 若存在有效缓存且坐标在网格范围内则返回 `true`。 |
| Field | `DialMaxStepCostThreshold` | 超过该阈值时切换至二叉堆 Dijkstra，避免超大步进代价下 Dial 环形桶空扫退化。 |
| Field | `MaxSupportedStepCost` | Dial 环形桶支持的最大单步代价上限。 |
| Field | `UnreachableDistance` | 表示不可达单元格的哨兵距离值。 |

### `FlowFieldWorkspace.WeightedDelegates` {#type-gframework-gameplay-grid-flowfieldworkspace-weighteddelegates}

封装非泛型 `ComputeWeighted` 调用方委托的值类型状态适配器，避免闭包分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WeightedDelegates(Func<int, int, bool>, Func<int, int, int>)` | 封装非泛型 `ComputeWeighted` 调用方委托的值类型状态适配器，避免闭包分配。 |

### `GridFootprint` {#type-gframework-gameplay-grid-gridfootprint}

描述矩形实体在正交网格上的占地尺寸（宽 × 高），并提供占地边界、中心偏移、 外圈邻格枚举以及到点/占地的多种网格距离计算。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridFootprint(int Width, int Height)` | 描述矩形实体在正交网格上的占地尺寸（宽 × 高），并提供占地边界、中心偏移、 外圈邻格枚举以及到点/占地的多种网格距离计算。 |
| Property | `CellCount` | 获取占用的单元格数量。 |
| Property | `Height` | 占地高度（至少为 1）。 |
| Property | `IsValid` | 获取当前占地尺寸是否合法（宽、高均大于等于 1）。 |
| Property | `Unit` | 获取 1×1 单格占地。 |
| Property | `Width` | 占地宽度（至少为 1）。 |
| Method | `ChebyshevDistanceBetween(GridPoint originA, GridFootprint footprintA, GridPoint originB, GridFootprint footprintB)` | 计算两个矩形占地之间的最短切比雪夫距离（重叠时为 0，八向相邻时为 1）。 Returns: 最短切比雪夫距离。 |
| Method | `ContainsContinuous(GridPoint origin, float x, float y)` | 判断连续网格坐标 `(x, y)` 是否落在占地矩形 `[origin.X, origin.X + Width] × [origin.Y, origin.Y + Height]` 内。 Returns: 落在矩形内（含边界）返回 `true`。 |
| Method | `EnumerateCells(GridPoint origin)` | 按行优先顺序枚举以 `origin` 为左上角的所有占用格。 Returns: 占用单元格坐标序列。 |
| Method | `EnumerateOrthogonalPerimeter(GridPoint origin)` | 枚举与占用矩形正交相邻的外部边缘单元格（不重复）。 Returns: 正交外圈单元格坐标序列。 |
| Method | `EuclideanDistanceTo(GridPoint origin, GridPoint target)` | 计算从该占地到目标坐标的最短欧氏距离（单元格坐标语义，落在占地内为 0）。 Returns: 最短欧氏距离。 |
| Method | `EuclideanDistanceToContinuous(GridPoint origin, float x, float y)` | 计算连续坐标点 `(x, y)` 到该占地矩形边界的最短欧氏距离（落在矩形内返回 `0`）。 Returns: 最短欧氏距离。 |
| Method | `GetContinuousCenter(GridPoint origin)` | 计算占地几何中心在连续网格坐标系中的位置（单位：格，格心偏移 +0.5）。 Returns: 连续中心坐标 `(CenterX, CenterY)`。 |
| Method | `ManhattanDistanceBetween(GridPoint originA, GridFootprint footprintA, GridPoint originB, GridFootprint footprintB)` | 计算两个矩形占地之间的最短曼哈顿距离（重叠时为 0，正交相邻时为 1）。 Returns: 最短曼哈顿距离。 |
| Method | `ToRect(GridPoint origin)` | 获取以给定锚点（左上角）放置时的占用矩形。 Returns: 对应的 `GridRect`。 |
| Method | `TryResolveOverlapSeparation(GridPoint origin, float x, float y, float radius, ref float pushX, ref float pushY)` | 检测圆心位于 `(x, y)`、半径为 `radius` 的圆形实体是否与该占地矩形重叠； 若重叠则输出将圆推出矩形所需的最小分离位移向量 `(pushX, pushY)`。 Returns: 存在重叠并计算出分离向量返回 `true`。 |

### `GridLineOfSight` {#type-gframework-gameplay-grid-gridlineofsight}

纯 C# 网格视线检测（Bresenham / 保守型 Supercover DDA）与八象限对称递归阴影投射视野（FOV）算法集。

> `GridLineOfSight.HasLineOfSight(GridPoint, GridPoint, Func<int, int, bool>, bool)` 仅检测起点与终点之间的中间格，起点 `from` 与终点 `to` 本身不参与遮挡判定； 当 `from == to` 时直接返回 `true` 且不调用 `isOpaque`。; `GridLineOfSight.TraceLine(GridPoint, GridPoint, Span<GridPoint>, ref int)` 始终使用标准 8 邻接 Bresenham 算法输出包含起点与终点两端在内的格序列，不执行超覆盖格角展开。; `GridLineOfSight.ComputeFieldOfView(GridPoint, int, GridRect, Func<int, int, bool>, Action<int, int>)` 始终标记观察者所在格与可见墙体表面为可见，并在越界处按不透明遮挡处理。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ComputeFieldOfView(GridPoint origin, int radius, GridRect bounds, Func<int, int, bool> isOpaque, Action<int, int> markVisible)` | 使用八象限递归阴影投射计算以 `origin` 为中心、欧氏半径不超过 `radius` 的视野范围。 |
| Method | `HasLineOfSight(GridPoint from, GridPoint to, Func<int, int, bool> isOpaque, bool supercover)` | 检测从 `from` 中心到 `to` 中心是否存在未被遮挡的直线视线。 起点与终点自身均不调用 `isOpaque`（允许站在遮挡格内或看到目标/墙体表面）； 当 `from` 等于 `to` 时立即返回 `true`。 Returns: 中间路径无阻挡返回 `true`，否则返回 `false`。 |
| Method | `TraceLine(GridPoint from, GridPoint to, Span<GridPoint> buffer, ref int count)` | 使用标准 8 邻接 Bresenham 算法将从 `from` 到 `to` （包含起点与终点两端）的直线单元格依次写入 `buffer`。 Returns: 缓冲区足够容纳整条线段返回 `true`，否则返回 `false`。 |

### `GridPoint` {#type-gframework-gameplay-grid-gridpoint}

正交网格中的整数坐标。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridPoint(int X, int Y)` | 正交网格中的整数坐标。 |
| Property | `X` | 横坐标。 |
| Property | `Y` | 纵坐标。 |
| Method | `ChebyshevTo(GridPoint other)` | 计算切比雪夫距离。 Returns: 切比雪夫距离。 |
| Method | `DistanceSquaredTo(GridPoint other)` | 计算欧氏距离平方。 Returns: 欧氏距离平方。 |
| Method | `ManhattanTo(GridPoint other)` | 计算曼哈顿距离。 Returns: 曼哈顿距离。 |
| Method | `Offset(int dx, int dy)` | 平移坐标。 Returns: 平移后的坐标。 |
| Method | `WriteNeighbors(Span<GridPoint> output)` | 按右、左、下、上依次写入四个正交邻居。 |

### `GridRect` {#type-gframework-gameplay-grid-gridrect}

正交整数网格中的轴对齐矩形区域（左闭右开语义：`[X, X + Width) × [Y, Y + Height)`）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridRect(int X, int Y, int Width, int Height)` | 正交整数网格中的轴对齐矩形区域（左闭右开语义：`[X, X + Width) × [Y, Y + Height)`）。 |
| Property | `Area` | 获取矩形包含的单元格总数；宽度或高度小于等于 0 时为 0。 |
| Property | `Bottom` | 获取底侧排他边界纵坐标（`Y + Height`）。 |
| Property | `Empty` | 获取空矩形（零面积）。 |
| Property | `Height` | 高度（非负整数）。 |
| Property | `IsEmpty` | 获取矩形是否为空（宽度或高度小于等于 0）。 |
| Property | `Origin` | 获取左上角原点坐标。 |
| Property | `Right` | 获取右侧排他边界横坐标（`X + Width`）。 |
| Property | `Width` | 宽度（非负整数）。 |
| Property | `X` | 左上角（最小）横坐标。 |
| Property | `Y` | 左上角（最小）纵坐标。 |
| Method | `ChebyshevDistanceTo(GridPoint point)` | 计算指定坐标到当前非空矩形边界的最小切比雪夫距离（在矩形内为 0）。 Returns: 最小切比雪夫距离。 |
| Method | `Clamp(GridPoint point)` | 将坐标夹取至当前非空矩形内部。 Returns: 夹取后的坐标。 |
| Method | `Contains(GridPoint point)` | 判断指定坐标是否落在矩形内部。 Returns: 坐标在矩形范围内返回 `true`。 |
| Method | `Contains(GridRect other)` | 判断当前矩形是否完全包含另一个非空矩形。 Returns: 完全包含返回 `true`。 |
| Method | `Contains(int x, int y)` | 判断指定坐标是否落在矩形内部。 Returns: 坐标在矩形范围内返回 `true`。 |
| Method | `EnumeratePoints()` | 按行优先顺序枚举矩形内的全部单元格坐标。 Returns: 单元格坐标序列。 |
| Method | `FromInclusive(GridPoint a, GridPoint b)` | 由两个对角端点（均包含）构造包围矩形。 Returns: 包含两个端点的最小矩形。 |
| Method | `Inflate(int margin)` | 按给定外边距向四边扩张（或传入负值收缩）矩形。 Returns: 调整后的矩形；若宽高缩减至非正则返回 `GridRect.Empty`。 |
| Method | `Intersect(GridRect other)` | 计算当前矩形与另一个矩形的交集；无交集时返回 `GridRect.Empty`。 Returns: 交集矩形。 |
| Method | `Intersects(GridRect other)` | 判断两个矩形是否存在重叠单元格。 Returns: 存在重叠返回 `true`。 |
| Method | `ManhattanDistanceTo(GridPoint point)` | 计算指定坐标到当前非空矩形边界的最小曼哈顿距离（在矩形内为 0）。 Returns: 最小曼哈顿距离。 |

### `GridVisibilityMask` {#type-gframework-gameplay-grid-gridvisibilitymask}

可复用的三态网格视野/迷雾遮罩（`VisibilityCellState.Unexplored` / `VisibilityCellState.Explored` / `VisibilityCellState.Visible`）， 使用单帧代际标记实现 `O(1)` 帧切换降级（无需每帧全图扫描将 Visible 降为 Explored）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridVisibilityMask(int width, int height)` | 创建指定尺寸的三态视野遮罩。 |
| Property | `Bounds` | 获取遮罩矩形边界。 |
| Property | `Height` | 获取遮罩高度。 |
| Property | `Width` | 获取遮罩宽度。 |
| Method | `BeginFrame()` | 开启新一帧视野计算：将上一帧所有 `VisibilityCellState.Visible` 格以 `O(1)` 语义降级为 `VisibilityCellState.Explored`。 |
| Method | `CaptureState()` | 导出当前全部单元格的三态可见性快照以便序列化存档。 导出结果与内部代际计数器无关，后续修改遮罩不会影响已捕获的快照副本。 Returns: 包含尺寸与行主序单元格状态副本的可序列化快照。 |
| Method | `GetState(int x, int y)` | 获取指定坐标当前的三态可见性；越界返回 `VisibilityCellState.Unexplored`。 Returns: 三态可见性枚举。 |
| Method | `IsExplored(int x, int y)` | 判断指定坐标是否曾经探索过（含当前可见）。 Returns: 已探索或当前可见返回 `true`。 |
| Method | `IsVisible(int x, int y)` | 判断指定坐标在当前帧是否实时可见。 Returns: 当前可见返回 `true`。 |
| Method | `MarkVisible(int x, int y)` | 标记单个坐标在当前帧可见（并永久记录为已探索）。 |
| Method | `Reset()` | 重置全部单元格为未探索状态。 |
| Method | `RestoreState(GridVisibilityMaskState state)` | 从先前导出的状态快照恢复全部单元格的可见与已探索状态。 在修改任何内部状态前会完整校验快照尺寸、数组长度与枚举值合法性。 |
| Method | `RevealCircle(GridPoint origin, int radius)` | 直接揭示以 `origin` 为圆心的无遮挡欧氏圆盘区域。 |
| Method | `RevealFieldOfView(GridPoint origin, int radius, Func<int, int, bool> isOpaque)` | 基于遮挡谓词投射阴影视野，将可见格标记为 `VisibilityCellState.Visible`。 |

### `GridVisibilityMaskState` {#type-gframework-gameplay-grid-gridvisibilitymaskstate}

`GridVisibilityMask` 的可序列化确定性状态快照，按行主序保存每个网格单元的三态可见性。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridVisibilityMaskState(int Width, int Height, byte[] Cells)` | `GridVisibilityMask` 的可序列化确定性状态快照，按行主序保存每个网格单元的三态可见性。 |
| Property | `Cells` | 按 `(y * Width) + x` 行主序存储的单元格可见性数组（字节值对应 `VisibilityCellState`）。 |
| Property | `Height` | 遮罩网格高度。 |
| Property | `Width` | 遮罩网格宽度。 |

### `HierarchicalGridPathfinder` {#type-gframework-gameplay-grid-hierarchicalgridpathfinder}

基于 HPA*（分层 A*）算法的纯 C# 四方向加权网格寻路器。 通过将大地图切分为固定边长的簇、在共享边界提取最优入口并预计算簇内有向最短路， 将大规模点对点长距离寻路加速为紧凑 CSR 抽象图搜索与局部精细化拼接。

> 职责与选型建议：大量单位共享少数目标时优先使用 `FlowFieldWorkspace`； 中小规模地图或要求严格全局最优且可含 8 方向/对角移动时使用 `FlatAStarWorkspace`； 大尺寸四方向加权网格上的高频长距离点对点查询使用本类型。
> 线程安全与生命周期：每次 `HierarchicalGridPathfinder.Build()` 与 `HierarchicalGridPathfinder.RebuildDirtyClusters()` 均通过原子易失引用 发布新的不可变抽象图与代价快照。使用独立 `HierarchicalPathQueryWorkspace` 的并发只读查询 完全无锁且线程安全，稳态查询零托管堆分配。写操作（`HierarchicalGridPathfinder.SetCellCost(int, int, byte)`、`HierarchicalGridPathfinder.LoadCosts(ReadOnlySpan<byte>)`、 `HierarchicalGridPathfinder.LoadPassability(Func<int, int, bool>, Func<int, int, byte>)`、`HierarchicalGridPathfinder.Build()`、`HierarchicalGridPathfinder.RebuildDirtyClusters()`）之间需由调用方外部同步。
> 本类型无反射、无动态代码生成且零外部依赖，兼容 AOT 运行时。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HierarchicalGridPathfinder(int width, int height, int clusterSize, int maxEntranceWidth)` | 创建指定尺寸与簇参数的分层寻路器，默认将所有单元格初始化为可通行代价 `1`。 在调用任意查询方法前必须先执行 `HierarchicalGridPathfinder.Build()`。 |
| Property | `AbstractNodeCount` | 获取当前已发布抽象图中的入口节点总数；尚未构建时为 0。 |
| Property | `ClusterColumns` | 获取横向簇数量。 |
| Property | `ClusterRows` | 获取纵向簇数量。 |
| Property | `ClusterSize` | 获取簇边长。 |
| Property | `DirtyClusterCount` | 获取当前尚未通过 `HierarchicalGridPathfinder.Build()` 或 `HierarchicalGridPathfinder.RebuildDirtyClusters()` 重建的脏簇数量。 |
| Property | `GraphVersion` | 获取已发布的抽象图快照版本号；尚未调用 `HierarchicalGridPathfinder.Build()` 时为 0。 |
| Property | `Height` | 获取网格高度。 |
| Property | `MaxEntranceWidth` | 获取连续共享边开口切分的最大宽度。 |
| Property | `Width` | 获取网格宽度。 |
| Method | `Build()` | 全量构建所有簇边界入口与簇内有向最短边，打包为不可变 CSR 抽象图并递增 `HierarchicalGridPathfinder.GraphVersion`。 |
| Method | `CreateQueryWorkspace()` | 创建一个与本寻路器尺寸及簇参数匹配的独立查询工作区，用于无锁并发与零稳态分配查询。 Returns: 新的调用方独占查询工作区。 |
| Method | `GetCellCost(int x, int y)` | 读取指定坐标的实时步进代价（`0` 表示阻挡，`1..255` 表示进入该格的步进代价）。 Returns: 步进代价字节值。 |
| Method | `LoadCosts(ReadOnlySpan<byte> costs)` | 使用行优先只读代价数据批量覆盖整张网格并标记所有簇为脏。 |
| Method | `LoadPassability(Func<int, int, bool> isPassable, Func<int, int, byte> getCost)` | 通过可通行谓词与可选代价回调批量填充整张网格并标记所有簇为脏。 |
| Method | `RebuildDirtyClusters()` | 增量重建当前脏簇关联的共享边界入口与受影响簇的簇内最短边， 发布新快照并递增 `HierarchicalGridPathfinder.GraphVersion`。 Returns: 实际重算簇内最短边的簇数量；若无脏簇则返回 `0` 且不递增版本号。 |
| Method | `SetCellCost(int x, int y, byte cost)` | 设置指定坐标的步进代价；若代价未改变则跳过脏标记， 否则标记所属簇，若单元格位于簇边界则同步标记对应相邻簇。 |
| Method | `TryFindAbstractPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, List<GridPoint> portalDestination, int maxAbstractNodes)` | 仅执行抽象图 A* 搜索而不做逐格精细化，将包含起点、途经簇入口与终点的抽象航点序列 写入 `portalDestination`（去除相邻重复坐标）。 Returns: 若抽象图连通且未超出节点预算则返回 `true`。 |
| Method | `TryFindPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, List<GridPoint> destination, int maxAbstractNodes)` | 使用调用方独立工作区执行分层寻路，并将完整逐格四方向路径写入 `destination`。 失败时清空 `destination` 并返回 `false`。 Returns: 找到合法路径则返回 `true`；越界、阻挡、不可达或超出预算则返回 `false`。 |
| Method | `TryFindPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, Span<GridPoint> destination, ref int writtenLength, int maxAbstractNodes)` | 使用调用方独立工作区执行分层寻路，并将完整逐格四方向路径写入 `destination`。 若路径长度超出 `destination` 容量，返回 `false` 并将 `writtenLength` 置为 `0`。 Returns: 找到合法路径且缓冲区容量充足时返回 `true`；否则返回 `false`。 |

### `HierarchicalPathQueryWorkspace` {#type-gframework-gameplay-grid-hierarchicalpathqueryworkspace}

调用方独立持有的分层寻路查询工作区，预分配抽象图 A* 缓冲、代际数组、 起终点临时邻接映射以及局部精细化 `FlatAStarWorkspace`。

> 本类型仅依赖纯 C#，适用于 AOT 运行时。 工作区实例不是线程安全的；并发查询请为每个线程或工作单元通过 `HierarchicalGridPathfinder.CreateQueryWorkspace()` 创建独立实例。 当抽象图版本未发生变化且输出缓冲区容量充足时，稳态查询不产生托管堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HierarchicalPathQueryWorkspace(int gridWidth, int gridHeight, int clusterSize, int initialNodeCapacity)` | 构造与指定网格尺寸与簇边长匹配的查询工作区。 |
| Property | `ClusterSize` | 获取工作区绑定的簇边长。 |
| Property | `GridHeight` | 获取工作区绑定的网格高度。 |
| Property | `GridWidth` | 获取工作区绑定的网格宽度。 |
| Property | `LastEvaluatedAbstractNodeCount` | 获取最近一次查询在抽象图上弹出并评估的节点数量。 |
| Method | `EnsureCapacityFor(HpaAbstractGraph graph)` | 确保抽象图搜索缓冲足以容纳本次查询（含虚拟起点与虚拟终点两个节点）。 |
| Method | `RefineToList(HpaAbstractGraph graph, GridPoint start, GridPoint goal, int abstractPathLength, List<GridPoint> destination)` | 将最近一次抽象路径精细化为逐格四方向路径并写入 `destination`。 Returns: 所有同簇段均精细化成功时返回 `true`。 |
| Method | `RefineToSpan(HpaAbstractGraph graph, GridPoint start, GridPoint goal, int abstractPathLength, Span<GridPoint> destination, ref int writtenLength)` | 将最近一次抽象路径精细化为逐格四方向路径并写入 `destination`； 若缓冲区容量不足则返回 `false` 并将 `writtenLength` 置为 0。 Returns: 精细化成功且容量充足时返回 `true`。 |
| Method | `TrySearchAbstract(HpaAbstractGraph graph, GridPoint start, GridPoint goal, int maxAbstractNodes, ref int abstractPathLength)` | 执行从 `start` 到 `goal` 的抽象图 A* 搜索， 并将前向顺序的抽象节点序列写入内部 `HierarchicalPathQueryWorkspace._abstractPath` 缓冲。 Returns: 若找到抽象路径则返回 `true`。 |
| Method | `WriteAbstractWaypoints(HpaAbstractGraph graph, GridPoint start, GridPoint goal, int abstractPathLength, List<GridPoint> portalDestination)` | 将最近一次抽象路径写入调用方列表（依次包含起点、穿越的入口节点与终点，去除相邻重复点）。 |

### `SparseGridIndex<T>` {#type-gframework-gameplay-grid-sparsegridindex-1}

支持单格与多格矩形占地的稀疏网格空间索引，提供 `O(1)` 单元格反查与按矩形区域去重枚举。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SparseGridIndex(IEqualityComparer<T> comparer)` | 支持单格与多格矩形占地的稀疏网格空间索引，提供 `O(1)` 单元格反查与按矩形区域去重枚举。 |
| Property | `EntityCount` | 获取当前已注册的实体数量。 |
| Property | `OccupiedCellCount` | 获取当前已被占用的单元格总数。 |
| Method | `Clear()` | 清空所有实体与单元格占用记录。 |
| Method | `IsAreaFree(GridRect rect)` | 检查给定非空矩形区域内的所有单元格是否均空闲。 Returns: 全部空闲返回 `true`。 |
| Method | `IsAreaFree(GridRect rect, T ignoreEntity)` | 检查给定非空矩形区域内的所有单元格是否均空闲（允许与指定已有实体重叠）。 Returns: 全部空闲（或仅被 `ignoreEntity` 占用）返回 `true`。 |
| Method | `IsOccupied(GridPoint cell)` | 检查指定坐标是否被任何实体占用。 Returns: 被占用返回 `true`。 |
| Method | `QueryRegion(GridRect region, ISet<T> results)` | 将矩形区域内命中的所有不重复实体写入结果集合。 |
| Method | `Remove(T entity)` | 移除已注册的实体及其全部占用格。 Returns: 实体存在并成功移除返回 `true`。 |
| Method | `TryAdd(T entity, GridPoint cell)` | 尝试将实体注册到指定单格坐标；若实体已存在或目标格已被占用则返回 `false`。 Returns: 注册成功返回 `true`。 |
| Method | `TryAdd(T entity, GridPoint origin, GridFootprint footprint)` | 尝试将实体按给定占地尺寸注册到锚点；若存在冲突则不修改索引并返回 `false`。 Returns: 注册成功返回 `true`。 |
| Method | `TryAdd(T entity, GridRect rect)` | 尝试将实体注册到给定非空矩形区域；若实体已存在或区域内任一格已被占用则不修改索引并返回 `false`。 Returns: 注册成功返回 `true`。 |
| Method | `TryGetAt(GridPoint cell, ref T entity)` | 按单元格坐标反查占用实体。 Returns: 存在实体返回 `true`。 |
| Method | `TryGetRect(T entity, ref GridRect rect)` | 查询已注册实体当前占用的矩形区域。 Returns: 实体已注册返回 `true`。 |

### `SparseRowGrid<T>` {#type-gframework-gameplay-grid-sparserowgrid-1}

按行惰性分配的稀疏二维网格容器：未写入非默认值的行不分配内存，适用于大尺寸但稀疏分布的覆盖层、标记层或区域数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SparseRowGrid(int width, int height, T defaultValue)` | 创建指定尺寸的按行惰性分配二维网格。 |
| Property | `AllocatedRowCount` | 获取当前已实际分配底层数组的行数。 |
| Property | `Height` | 获取网格行数。 |
| Property | `this[int x, int y]` | 按行列索引读取或写入单元格；向未分配行写入默认值时不触发行数组分配。 Returns: 单元格值。 |
| Property | `Width` | 获取网格列数。 |
| Method | `Clear()` | 释放全部已分配行并重置为空网格。 |
| Method | `ClearRow(int y)` | 释放指定行并恢复为未分配默认状态。 |
| Method | `InBounds(int x, int y)` | 判断坐标是否位于网格边界内。 Returns: 位于边界内返回 `true`。 |
| Method | `TryGet(int x, int y, ref T value)` | 尝试安全读取指定坐标的值；越界时返回 `false`。 Returns: 坐标有效返回 `true`。 |
| Method | `TryGetRowSpan(int y, ref ReadOnlySpan<T> row)` | 尝试获取已分配行的只读切片；若该行尚未分配则返回 `false` 以便快速跳过整行。 Returns: 该行已分配返回 `true`。 |

### `UniformSpatialHashGrid<T>.CellBounds` {#type-gframework-gameplay-grid-uniformspatialhashgrid-1-cellbounds}

轴对齐单元格闭区间边界，用于在查询与占用包围盒裁剪之间传递范围。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CellBounds(int MinX, int MaxX, int MinY, int MaxY)` | 轴对齐单元格闭区间边界，用于在查询与占用包围盒裁剪之间传递范围。 |
| Property | `MaxX` | 最大单元格横坐标。 |
| Property | `MaxY` | 最大单元格纵坐标。 |
| Property | `MinX` | 最小单元格横坐标。 |
| Property | `MinY` | 最小单元格纵坐标。 |

### `UniformSpatialHashGrid<TItem>` {#type-gframework-gameplay-grid-uniformspatialhashgrid-1}

零稳态分配的二维均匀空间哈希网格：使用代际清空的桶头数组与扁平侵入式链表节点数组， 支持连续二维坐标下每帧高频重建与半径/矩形邻近实体查询。

> 本类型不是线程安全的；预热容量后，每帧 `UniformSpatialHashGrid<T>.Clear()`、`UniformSpatialHashGrid<T>.Insert(T, float, float)` 与查询均不产生托管堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UniformSpatialHashGrid(float cellSize, int bucketCount, int initialCapacity)` | 使用单元格尺寸、哈希桶数量与初始条目容量初始化均匀空间哈希网格。 |
| Property | `CellSize` | 获取空间网格单元格边长。 |
| Property | `Count` | 获取当前帧已插入的条目总数。 |
| Method | `Clear()` | 以 `O(1)` 代际递增清空当前帧索引（当条目为引用类型时清理引用避免内存滞留）。 |
| Method | `Insert(TItem item, float x, float y)` | 将指定实体插入其世界坐标 `(x, y)` 对应的空间哈希桶。 |
| Method | `QueryRadius(float centerX, float centerY, float radius, ICollection<TItem> results)` | 查询与圆心 `(centerX, centerY)` 距离不超过 `radius` 的所有实体并写入 `results`。 Returns: 本次查询追加的命中实体数。 |
| Method | `QueryRect(float minX, float minY, float maxX, float maxY, ICollection<TItem> results)` | 查询落在轴对齐矩形 `[minX, maxX] × [minY, maxY]` 内的所有实体并写入 `results`。 Returns: 本次查询追加的命中实体数；矩形倒置（`maxX < minX` 或 `maxY < minY`）时返回 `0`。 |

### `VisibilityCellState` {#type-gframework-gameplay-grid-visibilitycellstate}

战争迷雾 / 视野遮罩的三态单元格可见性。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Explored` | 曾经观测过但当前不在实时视野内的已探索区域。 |
| Field | `Unexplored` | 从未被观测到的未探索区域。 |
| Field | `Visible` | 当前处于实时视野内的可见区域。 |

## `GFramework.Gameplay.Grid.Hpa` {#ns-gframework-gameplay-grid-hpa}

### `HpaAbstractGraph` {#type-gframework-gameplay-grid-hpa-hpaabstractgraph}

不可变的分层寻路抽象图快照，使用紧凑 CSR（压缩稀疏行）邻接表保存跨簇与簇内有向边。

> 每次全量构建或增量重建都会发布新的快照实例并通过易失引用原子替换， 使多线程并发只读查询在无锁条件下始终观察到拓扑与代价一致的数据视图。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HpaAbstractGraph(long version, int width, int height, int clusterSize, int clusterColumns, int clusterRows, byte[] costs, int[] nodeX, int[] nodeY, int[] nodeCluster, int[] clusterNodeOffsets, int[] clusterNodes, int[...` | 不可变的分层寻路抽象图快照，使用紧凑 CSR（压缩稀疏行）邻接表保存跨簇与簇内有向边。 |
| Property | `ClusterColumns` | 获取横向簇数量。 |
| Property | `ClusterNodeOffsets` | 获取簇到抽象节点的 CSR 起始偏移数组。 |
| Property | `ClusterNodes` | 获取按簇连续排列的抽象节点索引数组。 |
| Property | `ClusterRows` | 获取纵向簇数量。 |
| Property | `ClusterSize` | 获取簇边长。 |
| Property | `Costs` | 获取与本抽象图拓扑一致的网格代价快照。 |
| Property | `EdgeOffsets` | 获取抽象节点邻接边的 CSR 起始偏移数组。 |
| Property | `EdgeTargets` | 获取有向边目标节点索引数组。 |
| Property | `EdgeWeights` | 获取有向边权数组。 |
| Property | `Height` | 获取网格高度。 |
| Property | `NodeCluster` | 获取各抽象节点所属簇索引数组。 |
| Property | `NodeCount` | 获取抽象节点总数。 |
| Property | `NodeX` | 获取各抽象节点的世界横坐标数组。 |
| Property | `NodeY` | 获取各抽象节点的世界纵坐标数组。 |
| Property | `Version` | 获取快照版本号。 |
| Property | `Width` | 获取网格宽度。 |
| Method | `GetClusterIndex(int x, int y)` | 计算指定世界坐标所在的簇索引。 Returns: 簇索引。 |
| Method | `GetClusterRect(int clusterIndex)` | 获取指定簇的世界矩形边界（已裁剪至网格范围）。 Returns: 簇的世界矩形。 |
| Method | `GetCost(int x, int y)` | 读取指定世界坐标的步进代价。 Returns: 代价字节值（0 表示阻挡）。 |

### `HpaBorderPortalExtractor` {#type-gframework-gameplay-grid-hpa-hpaborderportalextractor}

在相邻簇共享边界上扫描连续双侧可通行区段，并按最大入口宽度切分生成双向入口对。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ExtractHorizontalBorder(byte[] costs, int width, int clusterSize, int maxEntranceWidth, int clusterX, int topClusterY, List<HpaPortalPair> output, List<HpaPortalPair> previousScratch)` | 提取水平边界（上侧簇 `(cx, cy)` 与下侧簇 `(cx, cy + 1)`）上的入口对。 Returns: 若新入口对序列与调用前原有内容存在差异则返回 `true`。 |
| Method | `ExtractVerticalBorder(byte[] costs, int width, int height, int clusterSize, int maxEntranceWidth, int leftClusterX, int clusterY, List<HpaPortalPair> output, List<HpaPortalPair> previousScratch)` | 提取垂直边界（左侧簇 `(cx, cy)` 与右侧簇 `(cx + 1, cy)`）上的入口对。 Returns: 若新入口对序列与调用前原有内容存在差异则返回 `true`。 |

### `HpaClusterCache` {#type-gframework-gameplay-grid-hpa-hpaclustercache}

维护单个簇已提取并按格坐标去重的入口节点列表及其簇内有向最短边缓存。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IntraEdges` | 获取簇内入口间有向最短边列表。 |
| Property | `LocalByCell` | 获取由全局格索引到簇内局部节点索引的映射表。 |
| Property | `Nodes` | 获取簇内入口节点坐标列表。 |
| Method | `AddNode(int x, int y, int gridWidth)` | 按世界坐标向本簇添加一个入口节点；若该格已注册则忽略重复。 |
| Method | `Clear()` | 清空当前簇的全部缓存节点与边。 |

### `HpaClusterNodeRecord` {#type-gframework-gameplay-grid-hpa-hpaclusternoderecord}

保存单个簇内抽象节点的坐标记录。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HpaClusterNodeRecord(int X, int Y)` | 保存单个簇内抽象节点的坐标记录。 |
| Property | `X` | 世界横坐标。 |
| Property | `Y` | 世界纵坐标。 |

### `HpaGraphBuilder` {#type-gframework-gameplay-grid-hpa-hpagraphbuilder}

维护分层寻路网格的实时步进代价、脏簇状态与增量边界缓存， 负责执行全量构建与仅限脏簇的局部增量重建并输出不可变 `HpaAbstractGraph` 快照。

> 本类型仅由 `HierarchicalGridPathfinder` 的写侧持有，非线程安全； 每次构建产出的 `HpaAbstractGraph` 为不可变快照，可被多个查询线程无锁并发读取。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HpaGraphBuilder(int width, int height, int clusterSize, int maxEntranceWidth)` | 构造分层图增量构建器，并将所有单元格初始化为可通行代价 `1`。 |
| Property | `ClusterColumns` | 获取横向簇数量。 |
| Property | `ClusterRows` | 获取纵向簇数量。 |
| Property | `DirtyClusterCount` | 获取当前待重建的脏簇数量。 |
| Method | `BuildAll()` | 全量重建所有簇边界入口与簇内有向最短边，返回新版本的不可变抽象图快照。 Returns: 新的抽象图快照。 |
| Method | `GetCellCost(int x, int y)` | 获取指定坐标的实时步进代价。 Returns: 步进代价字节值（0 表示阻挡）。 |
| Method | `LoadCosts(ReadOnlySpan<byte> costs)` | 从外部只读字节跨度整体覆盖代价数据，并将所有簇标记为脏。 |
| Method | `LoadPassability(Func<int, int, bool> isPassable, Func<int, int, byte> getCost)` | 通过可通行与代价回调整体填充网格代价数据，并将所有簇标记为脏。 |
| Method | `RebuildDirty(ref int rebuiltClusters)` | 仅针对脏簇及其关联共享边执行增量入口重提取与簇内 Dijkstra 重算。 若当前无任何脏簇，则返回 `null` 且 `rebuiltClusters` 为 0。 Returns: 新发布的不可变快照；无脏簇时返回 `null`。 |
| Method | `SetCellCost(int x, int y, byte cost)` | 更新指定坐标的步进代价；若值发生变化则标记所属簇，位于簇边界时同步标记对应相邻簇。 |

### `HpaIntraClusterDijkstra` {#type-gframework-gameplay-grid-hpa-hpaintraclusterdijkstra}

复用扁平数组与代际时间戳的簇内四方向 Dijkstra 求解器， 既用于建图时计算入口间有向最短路，也用于查询时将起终点接入所属簇入口。

> 实例非线程安全；建图器与每个查询工作区各持有一个独立实例，预热后稳态运行零托管堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HpaIntraClusterDijkstra(int maxClusterSize)` | 为给定最大簇边长分配可复用局部 Dijkstra 工作区。 |
| Property | `CurrentGeneration` | 获取最近一次运行所对应的代际戳，供 `HpaIntraClusterDijkstra.TryGetDistance(GridRect, int, int, ref int)` 判定可达性。 |
| Method | `ComputeForward(byte[] costs, int gridWidth, GridRect clusterRect, int sourceWorldX, int sourceWorldY)` | 在指定簇矩形内从源格执行正向 Dijkstra，计算从源格离开并进入各格的最小累积代价。 |
| Method | `ComputeReverse(byte[] costs, int gridWidth, GridRect clusterRect, int goalWorldX, int goalWorldY)` | 在指定簇矩形内从目标格执行反向 Dijkstra，计算从各格出发最终进入目标格的最小累积代价。 |
| Method | `TryGetDistance(GridRect clusterRect, int worldX, int worldY, ref int distance)` | 尝试读取最近一次计算中某个簇内世界坐标的最短距离。 Returns: 若该格可达则返回 `true`。 |

### `HpaIntraEdgeRecord` {#type-gframework-gameplay-grid-hpa-hpaintraedgerecord}

保存簇内两个局部入口节点之间的有向最短边记录。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HpaIntraEdgeRecord(int LocalFrom, int LocalTo, int Weight)` | 保存簇内两个局部入口节点之间的有向最短边记录。 |
| Property | `LocalFrom` | 起点局部索引。 |
| Property | `LocalTo` | 终点局部索引。 |
| Property | `Weight` | 离开起点进入终点的累积步进代价。 |

### `HpaMinHeap` {#type-gframework-gameplay-grid-hpa-hpaminheap}

零装箱的 64 位打包最小二叉堆操作集：高 32 位存优先级（无符号比较），低 32 位存节点索引。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Pop(ulong[] heap, ref int count)` | 弹出最小优先级元素并返回其低 32 位节点索引。 Returns: 最小优先级对应的索引。 |
| Method | `Push(ref ulong[] heap, ref int count, int priority, int index)` | 向堆中压入一条 `(priority, index)` 记录；容量不足时自动倍增。 |

### `HpaPathRefiner` {#type-gframework-gameplay-grid-hpa-hpapathrefiner}

负责将抽象节点序列精细化为连续的四方向逐格路径，并复用缓存委托与 `FlatAStarWorkspace` 以避免稳态查询分配闭包或临时集合。

> 本类型仅由单个 `HierarchicalPathQueryWorkspace` 持有，非线程安全。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HpaPathRefiner(int clusterSize)` | 为给定簇边长分配局部精细化工作区并缓存实例回调委托。 |
| Method | `RefineToList(HpaAbstractGraph graph, int[] abstractPath, int abstractPathLength, GridPoint start, GridPoint goal, List<GridPoint> destination)` | 将抽象路径精细化为逐格四方向路径并写入 `destination`。 Returns: 所有同簇段均精细化成功时返回 `true`。 |
| Method | `RefineToSpan(HpaAbstractGraph graph, int[] abstractPath, int abstractPathLength, GridPoint start, GridPoint goal, Span<GridPoint> destination, ref int writtenLength)` | 将抽象路径精细化为逐格四方向路径并写入 `destination`； 若容量不足则返回 `false` 并将 `writtenLength` 置为 0。 Returns: 精细化成功且容量充足时返回 `true`。 |

### `HpaPortalPair` {#type-gframework-gameplay-grid-hpa-hpaportalpair}

表示相邻两簇共享边界上的一对双向跨簇入口节点坐标。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HpaPortalPair(int XA, int YA, int XB, int YB)` | 表示相邻两簇共享边界上的一对双向跨簇入口节点坐标。 |
| Property | `XA` | A 侧入口格横坐标。 |
| Property | `XB` | B 侧入口格横坐标。 |
| Property | `YA` | A 侧入口格纵坐标。 |
| Property | `YB` | B 侧入口格纵坐标。 |
