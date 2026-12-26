# Gameplay Grid

Grid coordinates, spatial indexing, distance fields, and pathfinding for .NET 8, 9 and 10. Install GeWuYou.GFramework.Gameplay.Grid directly in a pure C# project. No engine, DI container or startup registration is required.

- `GridPoint`, `GridRect`, `GridFootprint`, and `CircleSpanCache`: integer coordinates, bounds clipping, continuous containment/distance/overlap separation (`ContainsContinuous`, `EuclideanDistanceToContinuous`, `TryResolveOverlapSeparation`), multi-cell footprints, and cached integer-radius disk row spans (`CircleRowSpan`).
- `SparseGridIndex<TEntity>`, `UniformSpatialHashGrid<TItem>`, `SparseRowGrid<T>`, and `CopyOnWriteColumnGrid<T>` (including `SharesColumnWith`): sparse footprint occupancy indexing, zero-allocation uniform spatial hashing, lazy row-allocated sparse grids, and copy-on-write column storage.
- `GridLineOfSight` and `GridVisibilityMask`: pure C# Bresenham/Supercover line-of-sight, symmetric recursive shadowcasting FOV, and reusable tri-state visibility masks (`VisibilityCellState`: `Unexplored`, `Explored`, `Visible`) with deterministic `CaptureState()` / `RestoreState(GridVisibilityMaskState)` save-and-restore support (validating width, height, cell count, and enum values).
- `FlowFieldWorkspace`: reusable multi-source orthogonal BFS distance field with optional `activeBounds` clipping, weighted Dial's algorithm (`ComputeWeighted`), zero-allocation incremental relaxation (`OpenRegion` / `OpenRegions` and weighted `OpenRegionWeighted` / `OpenRegionsWeighted`), smooth bilinear direction sampling, and optional cached direction baking (full or partial `GridRect` with optional centered-difference gradients via `BakeDirections`).
- `FlatAStarWorkspace`: reusable flat-array A* pathfinder with generation-stamped resets and a 64-bit packed binary min-heap. Supports 4-way and 8-way movement, multi-goal search (`TryFindPathToAny`), corner-cutting prevention, custom integer step costs, node evaluation budgets, `activeBounds` clipping, and `List<GridPoint>` / `Span<GridPoint>` output overloads with zero steady-state heap allocations.
- `HierarchicalGridPathfinder` & `HierarchicalPathQueryWorkspace`: pure C# AOT-compatible HPA* (Hierarchical A*) 4-way weighted grid pathfinder (`byte` cost: `0` = blocked, `1..255` = step cost). Splits large grids into clusters, extracts optimal shared-border entrances, packs directed intra-cluster and cross-cluster edges into an immutable CSR snapshot with incremental `RebuildDirtyClusters()` support, and serves lock-free concurrent read-only queries with zero steady-state heap allocations per caller-owned workspace.

## Pathfinding Selection Guide

- Use `FlowFieldWorkspace` when many units share a few goals.
- Use `FlatAStarWorkspace` for small-to-medium grids, exact global optimality, or 8-way movement with corner-cutting rules.
- Use `HierarchicalGridPathfinder` for high-frequency, long-distance point-to-point queries across large 4-way weighted grids.

See [Simulation and rules](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/core/utility.md).
