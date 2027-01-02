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
| Target Frameworks | `net10.0` |
| Namespaces | 1 |
| Documented Types | 17 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-gameplay-grid) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Gameplay.Grid`](#ns-gframework-gameplay-grid) | 17 |

## `GFramework.Gameplay.Grid` {#ns-gframework-gameplay-grid}

### `CircleRowSpan` {#type-gframework-gameplay-grid-circlerowspan}

`public readonly struct CircleRowSpan`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CircleRowSpan(int Dy, int MinDx, int MaxDx)` | — |
| Property | `int Dy { get; init; }` | — |
| Property | `int MaxDx { get; init; }` | — |
| Property | `int MinDx { get; init; }` | — |

### `CircleSpanCache` {#type-gframework-gameplay-grid-circlespancache}

`public static class CircleSpanCache`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IEnumerable<GridPoint> EnumerateCells(GridPoint center, int radius)` | — |
| Method | `ReadOnlySpan<CircleRowSpan> GetRowSpans(int radius)` | — |
| Method | `void ForEachCell(GridPoint center, int radius, GridRect bounds, Action<int, int> visitor)` | — |

### `CopyOnWriteColumnGrid<T>` {#type-gframework-gameplay-grid-copyonwritecolumngrid-1}

`public sealed class CopyOnWriteColumnGrid<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CopyOnWriteColumnGrid(int width, int height, T defaultValue)` | — |
| Property | `GridRect Bounds { get; }` | — |
| Property | `int Height { get; }` | — |
| Property | `int Width { get; }` | — |
| Property | `T this[GridPoint point] { get; set; }` | — |
| Property | `T this[int x, int y] { get; set; }` | — |
| Method | `bool InBounds(GridPoint point)` | — |
| Method | `bool InBounds(int x, int y)` | — |
| Method | `bool SharesColumnWith(CopyOnWriteColumnGrid<T> other, int x)` | — |
| Method | `CopyOnWriteColumnGrid<T> Clone()` | — |
| Method | `ReadOnlySpan<T> GetColumnSpan(int x)` | — |
| Method | `void Fill(T value)` | — |

### `FlatAStarWorkspace` {#type-gframework-gameplay-grid-flatastarworkspace}

`public sealed class FlatAStarWorkspace`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FlatAStarWorkspace(int width, int height)` | — |
| Property | `int Height { get; }` | — |
| Property | `int LastEvaluatedNodeCount { get; }` | — |
| Property | `int Width { get; }` | — |
| Method | `bool TryFindPath(GridPoint start, GridPoint goal, Func<int, int, bool> isPassable, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Method | `bool TryFindPath(GridPoint start, GridPoint goal, Func<int, int, bool> isPassable, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Method | `bool TryFindPath<TState>(GridPoint start, GridPoint goal, Func<int, int, TState, bool> isPassable, TState state, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Method | `bool TryFindPath<TState>(GridPoint start, GridPoint goal, Func<int, int, TState, bool> isPassable, TState state, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Method | `bool TryFindPathToAny(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Method | `bool TryFindPathToAny(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Method | `bool TryFindPathToAny<TState>(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, List<GridPoint> path, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Method | `bool TryFindPathToAny<TState>(GridPoint start, ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, Span<GridPoint> buffer, out int pathLength, bool allowDiagonal, bool preventCornerCutting, Func<int, int, TState, int>? getStepCost, int maxEvaluatedNodes, GridRect? activeBounds)` | — |
| Field | `const int DiagonalCost` | — |
| Field | `const int StraightCost` | — |

### `FlowFieldWorkspace` {#type-gframework-gameplay-grid-flowfieldworkspace}

`public sealed class FlowFieldWorkspace`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FlowFieldWorkspace(int width, int height)` | — |
| Property | `bool HasBakedDirections { get; }` | — |
| Property | `int Height { get; }` | — |
| Property | `int Width { get; }` | — |
| Method | `bool TryGetBakedDirection(int x, int y, out float dirX, out float dirY)` | — |
| Method | `int GetDistance(GridPoint point)` | — |
| Method | `int GetDistance(int x, int y)` | — |
| Method | `int OpenRegion(GridRect openedRegion, Func<int, int, bool> isPassable)` | — |
| Method | `int OpenRegion<TState>(GridRect openedRegion, Func<int, int, TState, bool> isPassable, TState state)` | — |
| Method | `int OpenRegions(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable)` | — |
| Method | `int OpenRegions<TState>(ReadOnlySpan<GridRect> openedRegions, Func<int, int, TState, bool> isPassable, TState state)` | — |
| Method | `int OpenRegionsWeighted(ReadOnlySpan<GridRect> openedRegions, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost)` | — |
| Method | `int OpenRegionsWeighted<TState>(ReadOnlySpan<GridRect> openedRegions, Func<int, int, TState, bool> isPassable, Func<int, int, TState, int> getStepCost, TState state, int maxStepCost)` | — |
| Method | `int OpenRegionWeighted(GridRect openedRegion, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost)` | — |
| Method | `ValueTuple<float, float> GetCellDirection(int x, int y)` | — |
| Method | `ValueTuple<float, float> SampleSmoothDirection(float gridX, float gridY)` | — |
| Method | `void BakeDirections()` | — |
| Method | `void BakeDirections(bool useCenteredDifference)` | — |
| Method | `void BakeDirections(GridRect region, bool useCenteredDifference)` | — |
| Method | `void Compute(IEnumerable<GridPoint> goals, Func<int, int, bool> isPassable)` | — |
| Method | `void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable)` | — |
| Method | `void Compute(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, GridRect activeBounds)` | — |
| Method | `void Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state)` | — |
| Method | `void Compute<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, TState state, GridRect activeBounds)` | — |
| Method | `void ComputeWeighted(ReadOnlySpan<GridPoint> goals, Func<int, int, bool> isPassable, Func<int, int, int> getStepCost, int maxStepCost, GridRect? activeBounds)` | — |
| Method | `void ComputeWeighted<TState>(ReadOnlySpan<GridPoint> goals, Func<int, int, TState, bool> isPassable, Func<int, int, TState, int> getStepCost, TState state, int maxStepCost, GridRect? activeBounds)` | — |
| Field | `const int UnreachableDistance` | — |

### `GridFootprint` {#type-gframework-gameplay-grid-gridfootprint}

`public readonly struct GridFootprint`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridFootprint(int Width, int Height)` | — |
| Property | `bool IsValid { get; }` | — |
| Property | `GridFootprint Unit { get; }` | — |
| Property | `int CellCount { get; }` | — |
| Property | `int Height { get; init; }` | — |
| Property | `int Width { get; init; }` | — |
| Method | `bool ContainsContinuous(GridPoint origin, float x, float y)` | — |
| Method | `bool TryResolveOverlapSeparation(GridPoint origin, float x, float y, float radius, out float pushX, out float pushY)` | — |
| Method | `double EuclideanDistanceTo(GridPoint origin, GridPoint target)` | — |
| Method | `float EuclideanDistanceToContinuous(GridPoint origin, float x, float y)` | — |
| Method | `GridRect ToRect(GridPoint origin)` | — |
| Method | `IEnumerable<GridPoint> EnumerateCells(GridPoint origin)` | — |
| Method | `IEnumerable<GridPoint> EnumerateOrthogonalPerimeter(GridPoint origin)` | — |
| Method | `int ChebyshevDistanceBetween(GridPoint originA, GridFootprint footprintA, GridPoint originB, GridFootprint footprintB)` | — |
| Method | `int ManhattanDistanceBetween(GridPoint originA, GridFootprint footprintA, GridPoint originB, GridFootprint footprintB)` | — |
| Method | `ValueTuple<float, float> GetContinuousCenter(GridPoint origin)` | — |

### `GridLineOfSight` {#type-gframework-gameplay-grid-gridlineofsight}

`public static class GridLineOfSight`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool HasLineOfSight(GridPoint from, GridPoint to, Func<int, int, bool> isOpaque, bool supercover)` | — |
| Method | `bool TraceLine(GridPoint from, GridPoint to, Span<GridPoint> buffer, out int count)` | — |
| Method | `void ComputeFieldOfView(GridPoint origin, float radius, GridRect bounds, Func<int, int, bool> isOpaque, Action<int, int> markVisible)` | — |
| Method | `void ComputeFieldOfView(GridPoint origin, int radius, GridRect bounds, Func<int, int, bool> isOpaque, Action<int, int> markVisible)` | — |

### `GridPoint` {#type-gframework-gameplay-grid-gridpoint}

`public readonly struct GridPoint`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridPoint(int X, int Y)` | — |
| Property | `int X { get; init; }` | — |
| Property | `int Y { get; init; }` | — |
| Method | `GridPoint Offset(int dx, int dy)` | — |
| Method | `int ChebyshevTo(GridPoint other)` | — |
| Method | `int DistanceSquaredTo(GridPoint other)` | — |
| Method | `int ManhattanTo(GridPoint other)` | — |
| Method | `void WriteNeighbors(Span<GridPoint> output)` | — |

### `GridRect` {#type-gframework-gameplay-grid-gridrect}

`public readonly struct GridRect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridRect(int X, int Y, int Width, int Height)` | — |
| Property | `bool IsEmpty { get; }` | — |
| Property | `GridPoint Origin { get; }` | — |
| Property | `GridRect Empty { get; }` | — |
| Property | `int Area { get; }` | — |
| Property | `int Bottom { get; }` | — |
| Property | `int Height { get; init; }` | — |
| Property | `int Right { get; }` | — |
| Property | `int Width { get; init; }` | — |
| Property | `int X { get; init; }` | — |
| Property | `int Y { get; init; }` | — |
| Method | `bool Contains(GridPoint point)` | — |
| Method | `bool Contains(GridRect other)` | — |
| Method | `bool Contains(int x, int y)` | — |
| Method | `bool Intersects(GridRect other)` | — |
| Method | `GridPoint Clamp(GridPoint point)` | — |
| Method | `GridRect FromInclusive(GridPoint a, GridPoint b)` | — |
| Method | `GridRect Inflate(int margin)` | — |
| Method | `GridRect Intersect(GridRect other)` | — |
| Method | `IEnumerable<GridPoint> EnumeratePoints()` | — |
| Method | `int ChebyshevDistanceTo(GridPoint point)` | — |
| Method | `int ManhattanDistanceTo(GridPoint point)` | — |

### `GridVisibilityMask` {#type-gframework-gameplay-grid-gridvisibilitymask}

`public sealed class GridVisibilityMask`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridVisibilityMask(int width, int height)` | — |
| Property | `GridRect Bounds { get; }` | — |
| Property | `int Height { get; }` | — |
| Property | `int Width { get; }` | — |
| Method | `bool IsExplored(int x, int y)` | — |
| Method | `bool IsVisible(int x, int y)` | — |
| Method | `bool MarkExplored(int x, int y)` | — |
| Method | `bool TryMarkVisible(int x, int y, out bool newlyExplored)` | — |
| Method | `GridVisibilityMaskState CaptureState()` | — |
| Method | `int RevealExploredCircle(float cx, float cy, float radius)` | — |
| Method | `int RevealExploredCircle(GridPoint origin, int radius)` | — |
| Method | `int RevealExploredRect(GridRect rect)` | — |
| Method | `VisibilityCellState GetState(int x, int y)` | — |
| Method | `void BeginFrame()` | — |
| Method | `void MarkVisible(int x, int y)` | — |
| Method | `void Reset()` | — |
| Method | `void RestoreState(GridVisibilityMaskState state)` | — |
| Method | `void RevealCircle(float cx, float cy, float radius)` | — |
| Method | `void RevealCircle(GridPoint origin, int radius)` | — |
| Method | `void RevealFieldOfView(GridPoint origin, float radius, Func<int, int, bool> isOpaque)` | — |
| Method | `void RevealFieldOfView(GridPoint origin, int radius, Func<int, int, bool> isOpaque)` | — |

### `GridVisibilityMaskState` {#type-gframework-gameplay-grid-gridvisibilitymaskstate}

`public readonly struct GridVisibilityMaskState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GridVisibilityMaskState(int Width, int Height, byte[] Cells)` | — |
| Property | `byte[] Cells { get; init; }` | — |
| Property | `int Height { get; init; }` | — |
| Property | `int Width { get; init; }` | — |

### `HierarchicalGridPathfinder` {#type-gframework-gameplay-grid-hierarchicalgridpathfinder}

`public sealed class HierarchicalGridPathfinder`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HierarchicalGridPathfinder(int width, int height, int clusterSize, int maxEntranceWidth)` | — |
| Property | `int AbstractNodeCount { get; }` | — |
| Property | `int ClusterColumns { get; }` | — |
| Property | `int ClusterRows { get; }` | — |
| Property | `int ClusterSize { get; }` | — |
| Property | `int DirtyClusterCount { get; }` | — |
| Property | `int Height { get; }` | — |
| Property | `int MaxEntranceWidth { get; }` | — |
| Property | `int Width { get; }` | — |
| Property | `long GraphVersion { get; }` | — |
| Method | `bool TryFindAbstractPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, List<GridPoint> portalDestination, int maxAbstractNodes)` | — |
| Method | `bool TryFindPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, List<GridPoint> destination, int maxAbstractNodes)` | — |
| Method | `bool TryFindPath(GridPoint start, GridPoint goal, HierarchicalPathQueryWorkspace workspace, Span<GridPoint> destination, out int writtenLength, int maxAbstractNodes)` | — |
| Method | `byte GetCellCost(int x, int y)` | — |
| Method | `HierarchicalPathQueryWorkspace CreateQueryWorkspace()` | — |
| Method | `int RebuildDirtyClusters()` | — |
| Method | `void Build()` | — |
| Method | `void LoadCosts(ReadOnlySpan<byte> costs)` | — |
| Method | `void LoadPassability(Func<int, int, bool> isPassable, Func<int, int, byte>? getCost)` | — |
| Method | `void SetCellCost(int x, int y, byte cost)` | — |

### `HierarchicalPathQueryWorkspace` {#type-gframework-gameplay-grid-hierarchicalpathqueryworkspace}

`public sealed class HierarchicalPathQueryWorkspace`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int ClusterSize { get; }` | — |
| Property | `int GridHeight { get; }` | — |
| Property | `int GridWidth { get; }` | — |
| Property | `int LastEvaluatedAbstractNodeCount { get; }` | — |

### `SparseGridIndex<T>` {#type-gframework-gameplay-grid-sparsegridindex-1}

`public sealed class SparseGridIndex<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SparseGridIndex(IEqualityComparer<T>? comparer)` | — |
| Property | `int EntityCount { get; }` | — |
| Property | `int OccupiedCellCount { get; }` | — |
| Method | `bool IsAreaFree(GridRect rect)` | — |
| Method | `bool IsAreaFree(GridRect rect, T ignoreEntity)` | — |
| Method | `bool IsOccupied(GridPoint cell)` | — |
| Method | `bool Remove(T entity)` | — |
| Method | `bool TryAdd(T entity, GridPoint cell)` | — |
| Method | `bool TryAdd(T entity, GridPoint origin, GridFootprint footprint)` | — |
| Method | `bool TryAdd(T entity, GridRect rect)` | — |
| Method | `bool TryGetAt(GridPoint cell, out T entity)` | — |
| Method | `bool TryGetRect(T entity, out GridRect rect)` | — |
| Method | `void Clear()` | — |
| Method | `void QueryRegion(GridRect region, ISet<T> results)` | — |

### `SparseRowGrid<T>` {#type-gframework-gameplay-grid-sparserowgrid-1}

`public sealed class SparseRowGrid<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SparseRowGrid(int width, int height, T defaultValue)` | — |
| Property | `int AllocatedRowCount { get; }` | — |
| Property | `int Height { get; }` | — |
| Property | `int Width { get; }` | — |
| Property | `T this[int x, int y] { get; set; }` | — |
| Method | `bool InBounds(int x, int y)` | — |
| Method | `bool TryGet(int x, int y, out T value)` | — |
| Method | `bool TryGetRowSpan(int y, out ReadOnlySpan<T> row)` | — |
| Method | `void Clear()` | — |
| Method | `void ClearRow(int y)` | — |

### `UniformSpatialHashGrid<TItem>` {#type-gframework-gameplay-grid-uniformspatialhashgrid-1}

`public sealed class UniformSpatialHashGrid<TItem>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UniformSpatialHashGrid(float cellSize, int bucketCount, int initialCapacity)` | — |
| Property | `float CellSize { get; }` | — |
| Property | `int Count { get; }` | — |
| Method | `int QueryRadius(float centerX, float centerY, float radius, Action<TItem> visitor)` | — |
| Method | `int QueryRadius(float centerX, float centerY, float radius, ICollection<TItem> results)` | — |
| Method | `int QueryRadius(float centerX, float centerY, float radius, Span<TItem> destination)` | — |
| Method | `int QueryRect(float minX, float minY, float maxX, float maxY, ICollection<TItem> results)` | — |
| Method | `void Clear()` | — |
| Method | `void Insert(TItem item, float x, float y)` | — |

### `VisibilityCellState` {#type-gframework-gameplay-grid-visibilitycellstate}

`public enum VisibilityCellState`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Explored` | — |
| Field | `Unexplored` | — |
| Field | `Visible` | — |
