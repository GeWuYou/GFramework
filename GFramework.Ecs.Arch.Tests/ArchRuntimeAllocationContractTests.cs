// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using Arch.Core;
using GFramework.Ecs.Arch.Abstractions;
using ArchSystem = Arch.System.ISystem<float>;

namespace GFramework.Ecs.Arch.Tests;

/// <summary>
///     验证 <see cref="ArchRuntime.Update" /> 在关闭统计时保持稳态零托管堆分配契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class ArchRuntimeAllocationContractTests
{
    /// <summary>
    ///     验证禁用统计时的 <see cref="ArchRuntime.Update" /> 配合值类型查询访客在连续帧更新中分配 0 字节。
    /// </summary>
    /// <param name="entities">Include empty and large worlds under the same steady-state contract.</param>
    [TestCase(0)]
    [TestCase(256)]
    [TestCase(1000)]
    [TestCase(10000)]
    [TestCase(100000)]
    public void ArchRuntime_UpdateWithStatisticsDisabled_ShouldAllocateZeroBytes(int entities)
    {
        var world = World.Create();
        ArchRuntime? runtime = null;
        try
        {
            Entity trackedEntity = default;
            for (var i = 0; i < entities; i++)
            {
                var created = world.Create(new TestPosition(i, i * 0.5f), new TestVelocity(2f, -1f));
                if (i == 0)
                {
                    trackedEntity = created;
                }
            }

            runtime = new ArchRuntime(
                world,
                [new ZeroAllocMovementSystem(world)],
                new ArchOptions { EnableStatistics = false });
            runtime.Initialize();

            for (var frame = 0; frame < 10; frame++)
            {
                runtime.Update(1f / 60f);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 0; frame < 100; frame++)
            {
                runtime.Update(1f / 60f);
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            var finalPositionX = entities == 0 ? 0 : world.Get<TestPosition>(trackedEntity).X;
            Assert.Multiple(() =>
            {
                Assert.That(world.Size, Is.EqualTo(entities));
                if (entities > 0)
                {
                    Assert.That(finalPositionX, Is.GreaterThan(0f), "Tracked entity position must advance during Update.");
                }

                Assert.That(allocated, Is.Zero, "ArchRuntime.Update with statistics disabled must allocate 0 bytes.");
            });
        }
        finally
        {
            runtime?.Stop();
            World.Destroy(world);
        }
    }

    /// <summary>
    ///     测试专用二维位置组件。
    /// </summary>
    /// <param name="x">X 轴坐标。</param>
    /// <param name="y">Y 轴坐标。</param>
    [StructLayout(LayoutKind.Auto)]
    private struct TestPosition(float x, float y)
    {
        /// <summary>
        ///     获取或设置 X 轴坐标。
        /// </summary>
        public float X
        {
            get; set;
        } = x;

        /// <summary>
        ///     获取或设置 Y 轴坐标。
        /// </summary>
        public float Y
        {
            get; set;
        } = y;
    }

    /// <summary>
    ///     测试专用二维速度组件。
    /// </summary>
    /// <param name="x">X 轴速度。</param>
    /// <param name="y">Y 轴速度。</param>
    [StructLayout(LayoutKind.Auto)]
    private struct TestVelocity(float x, float y)
    {
        /// <summary>
        ///     获取或设置 X 轴速度。
        /// </summary>
        public float X
        {
            get; set;
        } = x;

        /// <summary>
        ///     获取或设置 Y 轴速度。
        /// </summary>
        public float Y
        {
            get; set;
        } = y;
    }

    /// <summary>
    ///     使用值类型 <see cref="IForEach{T0, T1}" /> 避免闭包捕获分配的测试系统。
    /// </summary>
    /// <param name="world">所属 ECS 世界。</param>
    private sealed class ZeroAllocMovementSystem(World world) : ArchSystem
    {
        private readonly QueryDescription _query = new QueryDescription().WithAll<TestPosition, TestVelocity>();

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
            var step = new MoveStep(t);
            world.InlineQuery<MoveStep, TestPosition, TestVelocity>(in _query, ref step);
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
    ///     零分配实体位置积分值类型访客。
    /// </summary>
    /// <param name="deltaTime">当前帧步长。</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly struct MoveStep(float deltaTime) : IForEach<TestPosition, TestVelocity>
    {
        /// <inheritdoc />
        public void Update(ref TestPosition t0, ref TestVelocity t1)
        {
            t0.X += t1.X * deltaTime;
            t0.Y += t1.Y * deltaTime;
        }
    }
}
