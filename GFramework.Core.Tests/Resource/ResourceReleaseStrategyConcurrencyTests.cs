// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Resource;
using GFramework.Core.Resource;
using NUnit.Framework;

namespace GFramework.Core.Tests.Resource;

/// <summary>
///     验证 <see cref="ResourceManager" /> 在锁外调用自定义释放策略且不与外部锁形成 AB-BA 死锁。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ResourceReleaseStrategyConcurrencyTests
{
    /// <summary>
    ///     验证释放租约时自定义 <see cref="IResourceReleaseStrategy.ShouldRelease" /> 可安全跨线程重入查询管理器而不死锁。
    /// </summary>
    [Test]
    public void ReleaseLease_ShouldInvokeReleaseStrategyOutsideInternalGate()
    {
        using var manager = new ResourceManager();
        var loader = new TestResourceLoader();
        loader.AddTestData("assets/sample.bin", "payload");
        manager.RegisterLoader(loader);

        var crossThreadCheckSucceeded = false;
        manager.SetReleaseStrategy(new DelegateReleaseStrategy((path, _) =>
        {
            // 若 ShouldRelease 仍在内部锁内被调用，此处跨线程等待 IsLoaded 将立即死锁。
            var task = Task.Run(() => manager.IsLoaded<TestResource>(path));
            crossThreadCheckSucceeded = task.Wait(TimeSpan.FromSeconds(2)) && task.Result;
            return true;
        }));

        using (var handle = manager.Acquire<TestResource>("assets/sample.bin"))
        {
            Assert.That(handle.Resource, Is.Not.Null);
        }

        Assert.Multiple(() =>
        {
            Assert.That(crossThreadCheckSucceeded, Is.True);
            Assert.That(manager.IsLoaded<TestResource>("assets/sample.bin"), Is.False);
        });
    }

    /// <summary>
    ///     验证锁外评估策略期间若策略被替换为另一个允许释放的策略，管理器会重新评估新策略并正确卸载资源。
    /// </summary>
    [Test]
    public void ReleaseLease_WhenStrategySwappedDuringEvaluation_ShouldReevaluateCurrentStrategy()
    {
        using var manager = new ResourceManager();
        var loader = new TestResourceLoader();
        loader.AddTestData("assets/swapped.bin", "payload");
        manager.RegisterLoader(loader);

        var secondStrategyCalled = false;
        var secondStrategy = new DelegateReleaseStrategy((_, _) =>
        {
            secondStrategyCalled = true;
            return true;
        });

        manager.SetReleaseStrategy(new DelegateReleaseStrategy((_, _) =>
        {
            manager.SetReleaseStrategy(secondStrategy);
            return true;
        }));

        using (var handle = manager.Acquire<TestResource>("assets/swapped.bin"))
        {
            Assert.That(handle.Resource, Is.Not.Null);
        }

        Assert.Multiple(() =>
        {
            Assert.That(secondStrategyCalled, Is.True);
            Assert.That(manager.IsLoaded<TestResource>("assets/swapped.bin"), Is.False);
        });
    }

    private sealed class DelegateReleaseStrategy(Func<string, int, bool> predicate) : IResourceReleaseStrategy
    {
        public bool ShouldRelease(string path, int refCount) => predicate(path, refCount);
    }
}
