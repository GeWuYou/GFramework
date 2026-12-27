// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Arch.Core;
using GFramework.Ecs.Arch.Abstractions;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     验证值类型内联查询积分、<see cref="ArchRuntime.Update" /> 的非法步长守卫以及 <see cref="ArchEcsModule" /> 的选项校验。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class ArchWave1BHardeningTests
{
    /// <summary>
    ///     验证测试移动系统通过值类型内联查询正确积分实体位置。
    /// </summary>
    [Test]
    public void MovementSystem_InlineQuery_ShouldIntegratePosition()
    {
        using var world = World.Create();
        var entity = world.Create(new TestMotionFixture.Position(1f, 2f), new TestMotionFixture.Velocity(3f, -4f));
        using var movement = new TestMotionFixture.MovementSystem(world);
        var runtime = new ArchRuntime(world, [movement]);

        runtime.Initialize();
        runtime.Update(0.5f);
        runtime.Stop();

        var pos = world.Get<TestMotionFixture.Position>(entity);
        Assert.Multiple(() =>
        {
            Assert.That(pos.X, Is.EqualTo(2.5f).Within(1e-5f));
            Assert.That(pos.Y, Is.EqualTo(0f).Within(1e-5f));
        });
    }

    /// <summary>
    ///     验证 <see cref="ArchRuntime.Update" /> 对非有限或负 <c>deltaTime</c> 抛出异常且不损坏运行时状态。
    /// </summary>
    /// <param name="invalidDelta">非法的步长值。</param>
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    [TestCase(float.NegativeInfinity)]
    [TestCase(-0.01f)]
    public void ArchRuntime_Update_WithInvalidDeltaTime_ShouldThrowWithoutFaultingRuntime(float invalidDelta)
    {
        using var world = World.Create();
        using var movement = new TestMotionFixture.MovementSystem(world);
        var runtime = new ArchRuntime(world, [movement]);
        runtime.Initialize();

        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.Update(invalidDelta));
        Assert.DoesNotThrow(() => runtime.Update(0.016f));
        runtime.Stop();
    }

    /// <summary>
    ///     验证默认 <see cref="ArchOptions" /> 通过 <see cref="ArchEcsModule" /> 创建的 <see cref="World" />
    ///     保留 Arch 2.2.0 默认 Chunk 字节大小（16384）与最小每 Chunk 实体数（100），不会把
    ///     <see cref="ArchOptions.WorldCapacity" />（1000）误传为 <c>chunkSizeInBytes</c>。
    /// </summary>
    [Test]
    public void ArchEcsModule_DefaultOptions_ShouldPreserveDefaultChunkSizeInsteadOfShrinkingToWorldCapacity()
    {
        var services = new ServiceCollection();
        services.AddArch();

        using var provider = services.BuildServiceProvider();
        var world = provider.GetRequiredService<World>();
        var entity = world.Create(new TestMotionFixture.Position(1f, 2f), new TestMotionFixture.Velocity(3f, 4f));

        Assert.Multiple(() =>
        {
            Assert.That(world.BaseChunkSize, Is.EqualTo(16384));
            Assert.That(world.BaseChunkEntityCount, Is.EqualTo(100));
            Assert.That(world.IsAlive(entity), Is.True);
        });
    }

    /// <summary>
    ///     验证显式配置的 <see cref="ArchOptions" /> 参数会按具名参数转发到 <see cref="World.Create" />。
    /// </summary>
    [Test]
    public void ArchEcsModule_CustomOptions_ShouldForwardChunkSizeAndEntityCount()
    {
        var services = new ServiceCollection();
        services.AddArch(options =>
        {
            options.WorldCapacity = 32;
            options.ChunkSizeInBytes = 32768;
            options.MinimumEntitiesPerChunk = 128;
            options.EntityCapacity = 128;
        });

        using var provider = services.BuildServiceProvider();
        var world = provider.GetRequiredService<World>();

        Assert.Multiple(() =>
        {
            Assert.That(world.BaseChunkSize, Is.EqualTo(32768));
            Assert.That(world.BaseChunkEntityCount, Is.EqualTo(128));
        });
    }

    /// <summary>
    ///     验证 <see cref="ArchOptions" /> 中任一容量或 Chunk 尺寸参数非正时，配置阶段立即抛出
    ///     <see cref="ArgumentOutOfRangeException" />。
    /// </summary>
    /// <param name="worldCapacity">待测 archetype 容量。</param>
    /// <param name="chunkSizeInBytes">待测 Chunk 字节大小。</param>
    /// <param name="minimumEntitiesPerChunk">待测每 Chunk 最小实体数。</param>
    /// <param name="entityCapacity">待测初始实体容量。</param>
    [TestCase(0, 16384, 100, 64)]
    [TestCase(1000, 0, 100, 64)]
    [TestCase(1000, -16, 100, 64)]
    [TestCase(1000, 16384, 0, 64)]
    [TestCase(1000, 16384, 100, 0)]
    public void ArchEcsModule_NonPositiveOptions_ShouldThrowArgumentOutOfRangeException(
        int worldCapacity,
        int chunkSizeInBytes,
        int minimumEntitiesPerChunk,
        int entityCapacity)
    {
        var services = new ServiceCollection();
        var module = new ArchEcsModule(new ArchOptions
        {
            WorldCapacity = worldCapacity,
            ChunkSizeInBytes = chunkSizeInBytes,
            MinimumEntitiesPerChunk = minimumEntitiesPerChunk,
            EntityCapacity = entityCapacity,
        });

        Assert.Throws<ArgumentOutOfRangeException>(() => module.ConfigureServices(services));
    }
}
