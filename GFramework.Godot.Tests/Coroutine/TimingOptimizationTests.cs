// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;
using GFramework.Godot.Coroutine;

namespace GFramework.Godot.Tests.Coroutine;

/// <summary>验证 <see cref="Timing" /> 的惰性 Deferred 检查、O(1) 计数与 <see cref="ValueTask" /> 阶段等待。</summary>
[TestFixture]
[Category("Unit")]
[NonParallelizable]
public sealed class TimingOptimizationTests
{
    private Timing _timing = null!;

    /// <summary>创建仅包含托管状态的测试宿主。</summary>
    [SetUp]
    public void SetUp() => _timing = CreateHost();

    /// <summary>销毁测试宿主并清理静态注册表。</summary>
    [TearDown]
    public void TearDown() => _timing.DisposeForTests();

    /// <summary>验证无 Deferred 任务时 <see cref="GFramework.Core.Coroutine.CoroutineScheduler.HasStageWork" /> 为 <see langword="false" />。</summary>
    [Test]
    public void Deferred_HasStageWork_Should_Stay_False_Until_Deferred_Work_Is_Scheduled()
    {
        var scheduler = _timing.GetSchedulerForTests(Segment.DeferredProcess);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);

        _timing.RunCoroutineOnInstance(WaitOne(), Segment.Process);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);

        var deferredHandle = _timing.RunCoroutineOnInstance(WaitOne(), Segment.DeferredProcess);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.True);

        _timing.AdvanceProcessFrameForTests(paused: false);
        Assert.That(scheduler.IsCoroutineAlive(deferredHandle), Is.False);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);

        static IEnumerator<IYieldInstruction> WaitOne()
        {
            yield return CoroutineYield.NextFrame;
        }
    }

    /// <summary>验证 O(1) 阶段计数准确区分常规更新、忽略暂停 UI、物理与延迟阶段。</summary>
    [Test]
    public void Timing_CountCoroutines_Should_Match_Stage_And_IgnorePause_Filters()
    {
        _timing.RunCoroutineOnInstance(WaitLong(), Segment.Process);
        _timing.RunCoroutineOnInstance(WaitLong(), Segment.Process);
        _timing.RunCoroutineOnInstance(WaitLong(), Segment.ProcessIgnorePause);
        _timing.RunCoroutineOnInstance(WaitLong(), Segment.PhysicsProcess);
        _timing.RunCoroutineOnInstance(WaitLong(), Segment.DeferredProcess);

        Assert.That(_timing.ProcessCoroutines, Is.EqualTo(2));
        Assert.That(_timing.ProcessIgnorePauseCoroutines, Is.EqualTo(1));
        Assert.That(_timing.PhysicsCoroutines, Is.EqualTo(1));
        Assert.That(_timing.DeferredCoroutines, Is.EqualTo(1));

        static IEnumerator<IYieldInstruction> WaitLong()
        {
            yield return new Delay(10.0);
        }
    }

    /// <summary>验证 <see cref="Timing" /> 的 <see cref="ValueTask" /> 等待方法按阶段与暂停策略推进，并正确驱动 Deferred 标志。</summary>
    [Test]
    public async Task Timing_AsyncWaiters_Should_Complete_On_Matching_Segment_And_Respect_Pause()
    {
        var scheduler = _timing.GetSchedulerForTests(Segment.Process);
        var processWait = _timing.WaitNextFrameOnInstanceAsync(Segment.Process);
        var uiWait = _timing.WaitNextFrameOnInstanceAsync(Segment.ProcessIgnorePause);
        var physicsWait = _timing.WaitFramesOnInstanceAsync(2, Segment.PhysicsProcess);
        var deferredWait = _timing.WaitNextFrameOnInstanceAsync(Segment.DeferredProcess);
        var delayWait = _timing.DelayOnInstanceAsync(1.0 / 60.0, Segment.Process);

        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.True);

        _timing.AdvanceProcessFrameForTests(paused: true);
        Assert.That(uiWait.IsCompletedSuccessfully, Is.True);
        Assert.That(processWait.IsCompleted, Is.False);
        Assert.That(deferredWait.IsCompleted, Is.False);
        Assert.That(delayWait.IsCompleted, Is.False);
        await uiWait;

        _timing.AdvanceProcessFrameForTests(paused: false);
        Assert.That(processWait.IsCompletedSuccessfully, Is.True);
        Assert.That(deferredWait.IsCompletedSuccessfully, Is.True);
        Assert.That(delayWait.IsCompletedSuccessfully, Is.True);
        Assert.That(scheduler.HasStageWork(CoroutineExecutionStage.Deferred), Is.False);
        await processWait;
        await deferredWait;
        await delayWait;

        _timing.AdvancePhysicsFrameForTests();
        Assert.That(physicsWait.IsCompleted, Is.False);
        _timing.AdvancePhysicsFrameForTests();
        Assert.That(physicsWait.IsCompletedSuccessfully, Is.True);
        await physicsWait;
    }

    /// <summary>验证 Deferred 空闲期间持续采样真实时钟基准，避免新调度的实时延迟在首帧吞入整段空闲时间而提前完成。</summary>
    [Test]
    public async Task Deferred_IdleGap_Should_Keep_Realtime_Clock_Current_So_New_Delay_Does_Not_Finish_Early()
    {
        var now = 0.0;
        var deferredRealtime = new GodotTimeSource(() => now, useAbsoluteTime: true);
        deferredRealtime.Update();

        // 模拟长时间空闲期间的 _Process 帧：无 Deferred 工作，但实时时钟基准保持刷新。
        for (var i = 0; i < 10; i++)
        {
            now += 1.0;
            _timing.AdvanceProcessWithDeferredIdleSamplingForTests(deferredRealtime, paused: false);
        }

        // 空闲 10 秒后调度一个 1 秒实时延迟；下一个帧仅过去 0.016 秒，不得立即完成。
        var delay = _timing.DelayOnInstanceAsync(1.0, Segment.DeferredProcess, realtime: true);
        now += 0.016;
        _timing.AdvanceProcessWithDeferredIdleSamplingForTests(deferredRealtime, paused: false);
        Assert.That(delay.IsCompleted, Is.False);

        now += 1.0;
        _timing.AdvanceProcessWithDeferredIdleSamplingForTests(deferredRealtime, paused: false);
        Assert.That(delay.IsCompletedSuccessfully, Is.True);
        await delay;
    }

    /// <summary>验证 <see cref="Timing" /> 的分组时间倍率实例门面可冻结与恢复对应分组协程。</summary>
    [Test]
    public void Timing_GroupTimeScale_InstanceFacade_Should_Freeze_And_Resume_Group()
    {
        var scheduler = _timing.GetSchedulerForTests(Segment.Process);
        var completions = 0;
        _timing.SetGroupTimeScaleOnInstance("ui-fx", 0.0);
        Assert.That(_timing.GetGroupTimeScaleOnInstance("ui-fx"), Is.Zero);

        using var scope = scheduler.CreateScope();
        var handle = scope.Run(WaitOneTenth(), group: "ui-fx");

        for (var i = 0; i < 10; i++)
        {
            _timing.AdvanceProcessFrameForTests(paused: false);
        }

        Assert.That(completions, Is.Zero);
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.True);

        _timing.ResetGroupTimeScaleOnInstance("ui-fx");
        Assert.That(_timing.GetGroupTimeScaleOnInstance("ui-fx"), Is.EqualTo(1.0));

        for (var i = 0; i < 10; i++)
        {
            _timing.AdvanceProcessFrameForTests(paused: false);
        }

        Assert.That(completions, Is.EqualTo(1));
        Assert.That(scheduler.IsCoroutineAlive(handle), Is.False);

        IEnumerator<IYieldInstruction> WaitOneTenth()
        {
            yield return new Delay(0.1);
            completions++;
        }
    }

    private static Timing CreateHost()
    {
        var host = (Timing)RuntimeHelpers.GetUninitializedObject(typeof(Timing));
        host.InitializeForTests();
        return host;
    }
}
