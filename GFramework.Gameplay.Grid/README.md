# Gameplay Grid

Grid coordinates, spatial indexing, distance fields, and pathfinding for .NET 8, 9 and 10. Install GeWuYou.GFramework.Gameplay.Grid directly in a pure C# project. No engine, DI container or startup registration is required.

- `GridPoint`, `GridRect`, and `GridFootprint`: integer coordinates, bounds clipping, and multi-cell footprints (write cardinal neighbors into caller-owned spans).
- `SparseGridIndex<TEntity>` and `CopyOnWriteColumnGrid<T>`: sparse footprint occupancy indexing and copy-on-write column storage.
- `FlowFieldWorkspace`: reusable multi-source orthogonal BFS distance field with optional `activeBounds` clipping, weighted Dial's algorithm (`ComputeWeighted`, computing minimum remaining to-goal cost by paying each destination cell's entry cost when stepping toward a goal), zero-allocation incremental relaxation (`OpenRegion` / `OpenRegions`, intended for unweighted full-grid distance fields), smooth bilinear direction sampling, and optional cached direction baking (`BakeDirections` / `TryGetBakedDirection`).
- `FlatAStarWorkspace`: reusable flat-array A* pathfinder with generation-stamped resets and a 64-bit packed binary min-heap. Supports 4-way and 8-way movement, corner-cutting prevention, custom integer step costs, node evaluation budgets, `activeBounds` clipping, and `List<GridPoint>` / `Span<GridPoint>` output overloads with zero steady-state heap allocations.

See [Simulation and rules](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/core/utility.md).
