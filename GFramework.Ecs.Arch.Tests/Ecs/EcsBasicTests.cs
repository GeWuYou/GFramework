// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Arch.Core;
using GFramework.Core.Architectures;
using GFramework.Ecs.Arch.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     验证 <see cref="ArchEcsModule" /> 在 Architecture 中的组合、系统更新与停止/销毁生命周期。
/// </summary>
[TestFixture]
[Category("Integration")]
[Experimental("GFrameworkECS")]
public class EcsBasicTests
{
    private TestArchitecture? _architecture;
    private World? _world;
    private IArchRuntime? _ecsModule;

    /// <summary>Stops the real participant and releases its provider-owned World.</summary>
    [TearDown]
    public async Task TearDown()
    {
        if (_architecture is not null)
        {
            await _architecture.DestroyAsync().ConfigureAwait(false);
        }

        _architecture = null;
        _world = null;
        _ecsModule = null;
    }

    /// <summary>Uses standard DI constructor injection and the production lifecycle adapter.</summary>
    private void InitializeEcsModule(bool withSystem = true)
    {
        _architecture = new TestArchitecture(new ArchEcsModule(), withSystem);
        _architecture.Initialize();
        _ecsModule = _architecture.Services.GetRequiredService<IArchRuntime>();
        _world = _architecture.Services.GetRequiredService<World>();
    }

    /// <summary>Minimal ECS composition root for behavioral tests.</summary>
    /// <param name="module">The ECS module to register.</param>
    /// <param name="withSystem">Whether to register the test movement system.</param>
    private sealed class TestArchitecture(ArchEcsModule module, bool withSystem) : Architecture
    {
        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services)
        {
            services.AddModule(module);
            if (withSystem)
            {
                services.AddSingleton<global::Arch.System.ISystem<float>, TestMotionFixture.MovementSystem>();
            }
        }
    }

    /// <summary>验证模块初始化后正确向容器注册 World 与 IArchRuntime。</summary>
    [Test]
    public void InitializeEcs_Should_Register_World_And_Runtime()
    {
        InitializeEcsModule();

        Assert.That(_world, Is.Not.Null, "World should be created");
        Assert.That(_ecsModule, Is.Not.Null, "Runtime should be registered");
        Assert.That(_world!.Size, Is.EqualTo(0), "Initial entity count should be 0");
    }

    /// <summary>验证测试移动系统在单帧更新中正确推进实体位置。</summary>
    [Test]
    public void MovementSystem_Should_Update_Entity_Position()
    {
        InitializeEcsModule();

        var entity = _world!.Create(new TestMotionFixture.Position(0, 0), new TestMotionFixture.Velocity(10, 5));

        _ecsModule!.Update(1.0f);

        ref var pos = ref _world.Get<TestMotionFixture.Position>(entity);
        Assert.That(pos.X, Is.EqualTo(10).Within(0.001f), "X position should be 10");
        Assert.That(pos.Y, Is.EqualTo(5).Within(0.001f), "Y position should be 5");
    }

    /// <summary>验证多实体在连续多帧更新中按速度累积位置变化。</summary>
    [Test]
    public void MovementSystem_Should_Update_Multiple_Entities_And_Accumulate_Across_Frames()
    {
        InitializeEcsModule();

        var entities = new Entity[10];
        for (var i = 0; i < 10; i++)
        {
            entities[i] = _world!.Create(new TestMotionFixture.Position(0, 0), new TestMotionFixture.Velocity(i, i * 2));
        }

        _ecsModule!.Update(1.0f);
        _ecsModule.Update(0.5f);

        for (var i = 0; i < 10; i++)
        {
            ref var pos = ref _world!.Get<TestMotionFixture.Position>(entities[i]);
            Assert.That(
                pos.X,
                Is.EqualTo(i * 1.5f).Within(0.001f),
                string.Create(CultureInfo.InvariantCulture, $"Entity {i} X position mismatch"));
            Assert.That(
                pos.Y,
                Is.EqualTo(i * 3.0f).Within(0.001f),
                string.Create(CultureInfo.InvariantCulture, $"Entity {i} Y position mismatch"));
        }
    }

    /// <summary>验证未注册任何系统时调用 Update 不会抛出异常也不会修改组件数据。</summary>
    [Test]
    public void Update_WithNoSystems_Should_Complete_Without_Throwing()
    {
        InitializeEcsModule(withSystem: false);
        var entity = _world!.Create(new TestMotionFixture.Position(3, 4), new TestMotionFixture.Velocity(10, 10));

        Assert.DoesNotThrow(() => _ecsModule!.Update(1.0f));

        ref var pos = ref _world.Get<TestMotionFixture.Position>(entity);
        Assert.That(pos.X, Is.EqualTo(3f).Within(0.001f));
        Assert.That(pos.Y, Is.EqualTo(4f).Within(0.001f));
    }

    /// <summary>验证在 World 仍存活时调用 Stop 会停止后续系统更新并禁止重新初始化。</summary>
    [Test]
    public void Stop_Should_Halt_System_Updates_And_Prevent_Restart()
    {
        InitializeEcsModule();
        var entity = _world!.Create(new TestMotionFixture.Position(0, 0), new TestMotionFixture.Velocity(10, 5));

        _ecsModule!.Stop();

        Assert.Throws<InvalidOperationException>(() => _ecsModule.Initialize());
        Assert.DoesNotThrow(() => _ecsModule.Update(1.0f));
        ref var pos = ref _world.Get<TestMotionFixture.Position>(entity);
        Assert.That(pos.X, Is.EqualTo(0f).Within(0.001f));
        Assert.That(pos.Y, Is.EqualTo(0f).Within(0.001f));
    }

    /// <summary>验证架构销毁会停止运行时并释放容器托管的服务作用域。</summary>
    [Test]
    public async Task DestroyAsync_Should_Stop_Runtime_And_Dispose_Services()
    {
        InitializeEcsModule();
        _world!.Create(new TestMotionFixture.Position(0, 0), new TestMotionFixture.Velocity(10, 5));

        await _architecture!.DestroyAsync().ConfigureAwait(false);

        Assert.Throws<InvalidOperationException>(() => _ecsModule!.Initialize());
        Assert.Throws<ObjectDisposedException>(() => _architecture.Services.GetRequiredService<IArchRuntime>());

        _architecture = null;
        _world = null;
        _ecsModule = null;
    }
}
