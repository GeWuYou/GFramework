// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using Arch.Core;
using BenchmarkDotNet.Attributes;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Abstractions;
using ArchSystem = Arch.System.ISystem<float>;

namespace GFramework.Benchmarks.Ecs;

/// <summary>
///     测量 <see cref="ArchRuntime.Update" /> 在大规模实体批量更新时关闭与开启统计采集的吞吐及分配差异。
/// </summary>
[BenchmarkCategory("Macro", "Allocation")]
public class ArchRuntimeBenchmarks
{
    private World _directWorld = null!;
    private World _statsWorld = null!;
    private ArchRuntime _directRuntime = null!;
    private ArchRuntime _statsRuntime = null!;

    /// <summary>
    ///     获取或设置每个 ECS 世界中创建的实体数量。
    /// </summary>
    [Params(0, 1_000, 10_000, 100_000)]
    public int EntityCount
    {
        get; set;
    }

    /// <summary>
    ///     初始化两个独立的 <see cref="World" /> 与 <see cref="ArchRuntime" />，并预填充实体。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _directWorld = World.Create();
        _statsWorld = World.Create();

        PopulateWorld(_directWorld, EntityCount);
        PopulateWorld(_statsWorld, EntityCount);

        _directRuntime = new ArchRuntime(
            _directWorld,
            [new InlineMovementSystem(_directWorld)],
            new ArchOptions { EnableStatistics = false });
        _statsRuntime = new ArchRuntime(
            _statsWorld,
            [new InlineMovementSystem(_statsWorld)],
            new ArchOptions { EnableStatistics = true });

        _directRuntime.Initialize();
        _statsRuntime.Initialize();
    }

    /// <summary>
    ///     停止运行时并销毁两个原生 <see cref="World" />。
    /// </summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _directRuntime.Stop();
        _statsRuntime.Stop();
        World.Destroy(_directWorld);
        World.Destroy(_statsWorld);
    }

    /// <summary>
    ///     测量关闭统计（直通路径）下的单帧实体位置更新性能与零分配行为。
    /// </summary>
    /// <returns>更新后的世界实体数。</returns>
    [Benchmark]
    public int Update_DirectNativePath()
    {
        _directRuntime.Update(1f / 60f);
        return _directWorld.Size;
    }

    /// <summary>
    ///     测量开启统计采集时的单帧实体位置更新开销。
    /// </summary>
    /// <returns>更新后的世界实体数。</returns>
    [Benchmark]
    public int Update_WithStatistics()
    {
        _statsRuntime.Update(1f / 60f);
        return _statsWorld.Size;
    }

    private static void PopulateWorld(World world, int count)
    {
        for (var i = 0; i < count; i++)
        {
            world.Create(new Position(i, i * 0.5f), new Velocity(1.5f, -0.5f));
        }
    }

    /// <summary>
    ///     使用值类型 <see cref="IForEach{T0, T1}" /> 执行零闭包分配实体推进的测试系统。
    /// </summary>
    /// <param name="world">所属 ECS 世界。</param>
    private sealed class InlineMovementSystem(World world) : ArchSystem
    {
        private readonly QueryDescription _query = new QueryDescription().WithAll<Position, Velocity>();

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void BeforeUpdate(in float t)
        {
        }

        /// <inheritdoc />
        public void Update(in float t)
        {
            var step = new MoveForEach(t);
            world.InlineQuery<MoveForEach, Position, Velocity>(in _query, ref step);
        }

        /// <inheritdoc />
        public void AfterUpdate(in float t)
        {
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }

    /// <summary>
    ///     无闭包分配的位置积分值类型访客。
    /// </summary>
    /// <param name="deltaTime">当前帧步长。</param>
    private readonly struct MoveForEach(float deltaTime) : IForEach<Position, Velocity>
    {
        /// <inheritdoc />
        public void Update(ref Position t0, ref Velocity t1)
        {
            t0.X += t1.X * deltaTime;
            t0.Y += t1.Y * deltaTime;
        }
    }

    /// <summary>
    ///     基准测试私有的二维位置组件。
    /// </summary>
    /// <param name="x">初始 X 坐标。</param>
    /// <param name="y">初始 Y 坐标。</param>
    [StructLayout(LayoutKind.Auto)]
    private struct Position(float x, float y)
    {
        /// <summary>
        ///     获取或设置 X 坐标。
        /// </summary>
        public float X { get; set; } = x;

        /// <summary>
        ///     获取或设置 Y 坐标。
        /// </summary>
        public float Y { get; set; } = y;
    }

    /// <summary>
    ///     基准测试私有的二维速度组件。
    /// </summary>
    /// <param name="x">初始 X 方向速度。</param>
    /// <param name="y">初始 Y 方向速度。</param>
    [StructLayout(LayoutKind.Auto)]
    private struct Velocity(float x, float y)
    {
        /// <summary>
        ///     获取或设置 X 方向速度。
        /// </summary>
        public float X { get; set; } = x;

        /// <summary>
        ///     获取或设置 Y 方向速度。
        /// </summary>
        public float Y { get; set; } = y;
    }
}
