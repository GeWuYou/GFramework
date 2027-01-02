# GeWuYou.GFramework.Gameplay.Grid

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 .NET 10（`net10.0`）的零引擎、纯 C# 网格坐标、空间索引、视野遮罩与稳态零分配寻路包，适合策略战棋、塔防、Roguelike 与 RTS 地图模拟。

- **坐标与空间索引**：`GridPoint`（`Zero`、`CardinalDirections`/`AllDirections`、`Center`、`+`/`-`、`NormalizeCardinal`/`NormalizeOctant`）、`GridRect`、`QuantizedGridCullWindow`（分块对齐滞回视口裁剪）、`GridFootprint`（`IsMultiTile`、`GetOrigin`、`ClosestEdgePoint`、`DistanceBetween`）、`CircleSpanCache`，零哈希碰撞固定边界 `BoundedSpatialGrid<TItem>`（值类型 `QueryCell` 枚举器 + 零闭包 `QueryRect`/`QueryRadius`），以及单格确定性 FIFO 且支持零闭包 `Action<TItem, TState>` 与 `Span` 查询的 `UniformSpatialHashGrid<TItem>`、`SparseGridIndex<TEntity>`、`SparseRowGrid<T>` 与 `CopyOnWriteColumnGrid<T>`。
- **视线与战争迷雾**：`GridLineOfSight`（Bresenham / Supercover / 整数与浮点半径对称阴影投射）与支持零分配探索揭示（`TryMarkVisible`、`MarkExplored`、`RevealExploredRect`、`RevealExploredCircle`）、浮点半径视野及快照存档的 `GridVisibilityMask`（`Unexplored` / `Explored` / `Visible`）。
- **稳态零分配寻路**：多单位共享目标用 `FlowFieldWorkspace`（只读 `Distances` 视图与可选 4/8 向邻域模式），中小地图精确 4/8 向寻路用 `FlatAStarWorkspace`，超大型 4 向加权地图高频点对点查询用 `HierarchicalGridPathfinder`（HPA* + 增量脏簇重建）。

可独立安装在纯 C# 逻辑层，不依赖引擎、DI 容器或启动注册。

[玩法模块手册](https://gewuyou.github.io/GFramework/zh-CN/game/gameplay-packages.html)

## English

Standalone, engine-free grid coordinates, spatial indexing, line-of-sight/FOV masks, and steady-state zero-allocation pathfinding for .NET 10 (`net10.0`)—built for tactics, tower defense, roguelike, and RTS simulations.

- **Coordinates & spatial indexes**: `GridPoint` (`Zero`, `CardinalDirections`/`AllDirections`, `Center`, `+`/`-`, `NormalizeCardinal`/`NormalizeOctant`), `GridRect`, `QuantizedGridCullWindow` (chunk-aligned hysteresis viewport culling), `GridFootprint` (`IsMultiTile`, `GetOrigin`, `ClosestEdgePoint`, `DistanceBetween`), `CircleSpanCache`, collision-free fixed-bounds `BoundedSpatialGrid<TItem>` (value-type `QueryCell` enumerator and zero-closure `QueryRect`/`QueryRadius`), deterministic per-cell FIFO `UniformSpatialHashGrid<TItem>` (with zero-closure `Action<TItem, TState>` & `Span` queries), `SparseGridIndex<TEntity>`, `SparseRowGrid<T>`, and `CopyOnWriteColumnGrid<T>`.
- **LOS & fog of war**: `GridLineOfSight` (Bresenham, Supercover, integer & float-radius symmetric shadowcasting) and saveable `GridVisibilityMask` (zero-allocation `TryMarkVisible`, `MarkExplored`, `RevealExploredRect`, integer/float `RevealExploredCircle`, and FOV reveal across `Unexplored`, `Explored`, `Visible`).
- **Zero-allocation pathfinding**: choose `FlowFieldWorkspace` (with read-only `Distances` view and optional 4/8-way neighborhood mode) for many units sharing goals, `FlatAStarWorkspace` for exact 4/8-way paths on small-to-medium grids, or `HierarchicalGridPathfinder` (HPA* with incremental dirty-cluster rebuilds) for long-range queries on large weighted grids.

Install directly in pure C# simulation libraries with no engine or DI requirement.

[Gameplay Packages Manual](https://gewuyou.github.io/GFramework/game/gameplay-packages.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Grid
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Gameplay.Grid;

var mask = new GridVisibilityMask(width: 32, height: 32);
mask.BeginFrame();
mask.RevealFieldOfView(new GridPoint(8, 8), radius: 6, isOpaque: (x, y) => false);
VisibilityCellState state = mask.GetState(10, 8); // VisibilityCellState.Visible
```
