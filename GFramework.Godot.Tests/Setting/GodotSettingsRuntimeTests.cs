// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;
using Godot;
using Moq;

namespace GFramework.Godot.Tests.Setting;

/// <summary>设置保存与宿主关闭的边界测试，使用显式完成源代替时间延迟。</summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSettingsRuntimeTests
{
    /// <summary>连续编辑期间只启动一次补写，关闭先阻止修改再等待所有写入。</summary>
    /// <returns>关闭并验证释放后的任务。</returns>
    [Test]
    public async Task StopDrainsTheLatestChangeAndDisposesOnce()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var owned = new Mock<IDisposable>();
        var saves = 0;
        var runtime = new GodotSettingsRuntime(_ => Task.CompletedTask,
            () => ++saves == 1 ? gate.Task : Task.CompletedTask, owned.Object);
        Assert.Throws<InvalidOperationException>(() => { _ = runtime.RequestSaveAsync(); });
        await runtime.InitializeAsync().ConfigureAwait(false);
        Assert.That(runtime.IsAcceptingChanges, Is.True);
        var write = runtime.RequestSaveAsync();
        Assert.That(runtime.RequestSaveAsync(), Is.SameAs(write));
        Assert.That(runtime.RequestSaveAsync(), Is.SameAs(write));
        var close = runtime.DisposeAsync().AsTask();
        Assert.That(close.IsCompleted, Is.False);
        Assert.That(runtime.IsAcceptingChanges, Is.False);
        Assert.Throws<InvalidOperationException>(() => { _ = runtime.RequestSaveAsync(); });
        owned.Verify(resource => resource.Dispose(), Times.Never);
        gate.SetResult();
        await close.ConfigureAwait(false);
        await runtime.DisposeAsync().ConfigureAwait(false);
        Assert.That(saves, Is.EqualTo(2));
        owned.Verify(resource => resource.Dispose(), Times.Once);
    }

    /// <summary>加载可重试，首次关闭时的保存失败保留最新数据与独占资源。</summary>
    /// <returns>重试成功的任务。</returns>
    [Test]
    public async Task RetriesFailuresWithoutDiscardingChanges()
    {
        var loads = 0;
        var writes = 0;
        var owned = new Mock<IDisposable>();
        var runtime = new GodotSettingsRuntime(
            _ => ++loads == 1 ? throw new InvalidOperationException() : Task.CompletedTask,
            () => ++writes < 3 ? Task.FromException(new IOException()) : Task.CompletedTask, owned.Object);
        await Assert.ThrowsAsync<InvalidOperationException>(() => runtime.InitializeAsync()).ConfigureAwait(false);
        Assert.That(runtime.IsAcceptingChanges, Is.False);
        await runtime.InitializeAsync().ConfigureAwait(false);
        await runtime.InitializeAsync().ConfigureAwait(false);
        Assert.That(loads, Is.EqualTo(2));
        await Assert.ThrowsAsync<IOException>(() => runtime.RequestSaveAsync()).ConfigureAwait(false);
        await Assert.ThrowsAsync<IOException>(() => runtime.DisposeAsync().AsTask()).ConfigureAwait(false);
        owned.Verify(resource => resource.Dispose(), Times.Never);
        await runtime.DisposeAsync().ConfigureAwait(false);
        Assert.That(writes, Is.EqualTo(3));
        owned.Verify(resource => resource.Dispose(), Times.Once);
    }

    /// <summary>取消不提交默认值，启动中的关闭与重复初始化都等待原任务。</summary>
    /// <returns>初始化收尾任务。</returns>
    [Test]
    public async Task StopJoinsInitialization()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runtime = new GodotSettingsRuntime(_ => gate.Task, () => throw new InvalidOperationException());
        await Assert.CatchAsync<OperationCanceledException>(() => runtime.InitializeAsync(new CancellationToken(canceled: true))).ConfigureAwait(false);
        var load = runtime.InitializeAsync();
        Assert.That(runtime.InitializeAsync(), Is.SameAs(load));
        Assert.That(runtime.StopAsync(), Is.SameAs(load));
        gate.SetResult();
        await load.ConfigureAwait(false);
        Assert.That(runtime.IsAcceptingChanges, Is.False);
        Assert.Throws<InvalidOperationException>(() => { _ = runtime.InitializeAsync(); });
        await runtime.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>保存回调内又发生编辑时不会并行写入，取消后可重新刷新。</summary>
    /// <returns>取消与重试均被观察后的任务。</returns>
    [Test]
    public async Task ReentrantEditJoinsTheWriter()
    {
        var writes = 0;
        Task? nested = null;
        GodotSettingsRuntime? runtime = null;
        Task Save()
        {
            if (++writes == 1)
            {
                nested = runtime!.RequestSaveAsync();
                return Task.FromCanceled(new CancellationToken(canceled: true));
            }

            return Task.CompletedTask;
        }

        runtime = new GodotSettingsRuntime(_ => Task.CompletedTask, Save);
        await runtime.InitializeAsync().ConfigureAwait(false);
        var first = runtime.RequestSaveAsync();
        Assert.That(nested, Is.SameAs(first));
        Assert.That(first.IsCanceled, Is.True);
        Assert.That(writes, Is.EqualTo(1));
        await runtime.DisposeAsync().ConfigureAwait(false);
        Assert.That(writes, Is.EqualTo(2));
    }

    /// <summary>旧格式只接受可无损往返的逻辑键，显示数据也保持同一实例。</summary>
    [Test]
    public void AdaptsLegacyValuesWithoutEngine()
    {
        var descriptor = GodotInputBindingStore.LogicalKey(Key.A);
        Assert.That(GodotInputBindingStore.TryGetLogicalKey(descriptor, out var key), Is.True);
        Assert.That(key, Is.EqualTo(Key.A));
        Assert.Throws<ArgumentOutOfRangeException>(() => GodotInputBindingStore.LogicalKey(Key.None));
        foreach (var code in new[] { "invalid", "key:65:1:0:0", "key:0" })
        {
            var invalid = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, code, "A");
            Assert.That(GodotInputBindingStore.TryGetLogicalKey(invalid, out _), Is.False);
        }

        var graphics = new GraphicsSettings { Fullscreen = true };
        var adapter = GodotGraphicsSettings.ForData(graphics);
        Assert.That(adapter.Data, Is.SameAs(graphics));
        adapter.Reset();
        Assert.That(graphics.Fullscreen, Is.EqualTo(new GraphicsSettings().Fullscreen));
    }

    /// <summary>保存失败后显式调用 DiscardPending 可放弃挂起写入并允许 DisposeAsync 释放独占资源。</summary>
    /// <returns>验证释放后的任务。</returns>
    [Test]
    public async Task DiscardPending_AllowsDisposeToReleaseOwnedResourceAfterSaveFailure()
    {
        var owned = new Mock<IDisposable>();
        var runtime = new GodotSettingsRuntime(
            _ => Task.CompletedTask,
            () => Task.FromException(new IOException("disk full")),
            owned.Object);

        await runtime.InitializeAsync().ConfigureAwait(false);
        await Assert.ThrowsAsync<IOException>(() => runtime.RequestSaveAsync()).ConfigureAwait(false);
        await Assert.ThrowsAsync<IOException>(() => runtime.DisposeAsync().AsTask()).ConfigureAwait(false);
        owned.Verify(resource => resource.Dispose(), Times.Never);

        runtime.DiscardPending();
        await runtime.DisposeAsync().ConfigureAwait(false);
        owned.Verify(resource => resource.Dispose(), Times.Once);
    }

    /// <summary>在途保存期间调用 DiscardPending 后若该次保存失败，不应重新标脏已放弃的数据；后续新增修改仍应保留待保存。</summary>
    /// <returns>验证两种顺序后的任务。</returns>
    [Test]
    public async Task DiscardPending_DuringInFlightSaveFailure_Should_NotRedirtyDiscardedButKeepNewChanges()
    {
        var firstGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var owned = new Mock<IDisposable>();
        var saveCount = 0;
        var runtime = new GodotSettingsRuntime(
            _ => Task.CompletedTask,
            () => ++saveCount == 1 ? firstGate.Task : Task.CompletedTask,
            owned.Object);

        await runtime.InitializeAsync().ConfigureAwait(false);
        var inFlight = runtime.RequestSaveAsync();
        runtime.DiscardPending();
        firstGate.SetException(new IOException("transient failure"));

        await Assert.ThrowsAsync<IOException>(() => inFlight).ConfigureAwait(false);
        await runtime.DisposeAsync().ConfigureAwait(false);
        Assert.That(saveCount, Is.EqualTo(1));
        owned.Verify(resource => resource.Dispose(), Times.Once);

        // 验证在途放弃后又新增修改：旧保存失败不能抹除新修改。
        var secondGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondSaves = 0;
        var secondRuntime = new GodotSettingsRuntime(
            _ => Task.CompletedTask,
            () => ++secondSaves == 1 ? secondGate.Task : Task.CompletedTask);

        await secondRuntime.InitializeAsync().ConfigureAwait(false);
        var secondInFlight = secondRuntime.RequestSaveAsync();
        secondRuntime.DiscardPending();
        _ = secondRuntime.RequestSaveAsync();
        secondGate.SetException(new IOException("first batch failed"));

        await Assert.ThrowsAsync<IOException>(() => secondInFlight).ConfigureAwait(false);
        await secondRuntime.DisposeAsync().ConfigureAwait(false);
        Assert.That(secondSaves, Is.EqualTo(2));
    }
}
