// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Arch.Core;
using GFramework.Ecs.Arch.Components;
using GFramework.Ecs.Arch.Systems;
using NUnit.Framework;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     验证 <see cref="MovementSystem" /> 零闭包内联查询与 <see cref="ArchRuntime.Update" /> 的非法步长守卫。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ArchWave1BHardeningTests
{
    /// <summary>
    ///     验证 <see cref="MovementSystem" /> 通过值类型内联查询正确积分实体位置。
    /// </summary>
    [Test]
    public void MovementSystem_InlineQuery_ShouldIntegratePosition()
    {
        using var world = World.Create();
        var entity = world.Create(new Position(1f, 2f), new Velocity(3f, -4f));
        using var movement = new MovementSystem(world);
        var runtime = new ArchRuntime(world, [movement]);

        runtime.Initialize();
        runtime.Update(0.5f);
        runtime.Stop();

        var pos = world.Get<Position>(entity);
        Assert.Multiple(() =>
        {
            Assert.That(pos.X, Is.EqualTo(2.5f).Within(1e-5f));
            Assert.That(pos.Y, Is.EqualTo(0f).Within(1e-5f));
        });
    }

    /// <summary>
    ///     验证 <see cref="ArchRuntime.Update" /> 对非有限或负 <c>deltaTime</c> 抛出异常且不损坏运行时状态。
    /// </summary>
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    [TestCase(float.NegativeInfinity)]
    [TestCase(-0.01f)]
    public void ArchRuntime_Update_WithInvalidDeltaTime_ShouldThrowWithoutFaultingRuntime(float invalidDelta)
    {
        using var world = World.Create();
        using var movement = new MovementSystem(world);
        var runtime = new ArchRuntime(world, [movement]);
        runtime.Initialize();

        Assert.Throws<ArgumentOutOfRangeException>(() => runtime.Update(invalidDelta));
        Assert.DoesNotThrow(() => runtime.Update(0.016f));
        runtime.Stop();
    }
}
