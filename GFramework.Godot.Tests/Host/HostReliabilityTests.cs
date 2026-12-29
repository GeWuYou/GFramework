// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Audio;
using GFramework.Godot.Host;
using GFramework.Godot.Acceptance;
using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Tests.Host;

/// <summary>验证可恢复退出、失败观测、受控动作与宿主启动的边界。</summary>
[TestFixture]
[Category("Unit")]
public sealed class HostReliabilityTests
{
    /// <summary>确认回调失败应保留会话并允许重试。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task ConfirmationError_CanRetry()
    {
        var host = new GodotHostLifecycle();
        await host.StartAsync(() => Task.CompletedTask).ConfigureAwait(false);
        var stops = 0;
        Task Stop()
        {
            stops++;
            return Task.CompletedTask;
        }

        await Assert.ThrowsAsync<FormatException>(() => host.RequestShutdownAsync(() => throw new FormatException(), Stop)).ConfigureAwait(false);
        Assert.That(host.IsReady, Is.True);
        Assert.That(host.ConfirmationError, Is.TypeOf<FormatException>());
        Assert.That(stops, Is.Zero);
        await host.RequestShutdownAsync(confirmShutdownAsync: null, Stop).ConfigureAwait(false);
        Assert.That(stops, Is.EqualTo(1));
        Assert.That(host.ConfirmationError, Is.Null);
    }

    /// <summary>强制退出接管正在等待的确认，迟到的拒绝不能撤销清理。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task Force_UpgradesPendingConfirmation()
    {
        var host = new GodotHostLifecycle();
        var approval = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stops = 0;
        var request = host.RequestShutdownAsync(() => approval.Task, () =>
        {
            stops++;
            return Task.CompletedTask;
        });
        host.RequestForcedShutdown(() => throw new InvalidOperationException());
        await request.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        approval.SetResult(false);
        Assert.That(stops, Is.EqualTo(1));
        Assert.That(host.IsClosing, Is.True);
        Assert.That(host.HasFailed, Is.False);
    }

    /// <summary>隔离设置存储接受显式序列化器并支持类型化往返。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task AcceptanceStorage_RoundTrips()
    {
        var mode = new GodotAcceptance(["--smoke"]);
        var store = mode.CreateStorage(GodotTestsJsonContext.CreateSerializer());
        await store.WriteAsync("test", 42).ConfigureAwait(false);
        Assert.That(await store.ReadAsync<int>("test").ConfigureAwait(false), Is.EqualTo(42));
    }

    /// <summary>最终退出失败传递给共享任务，并隔离异常观察者。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task FinalQuitFailure_ReachesAllObservers()
    {
        var host = new GodotHostLifecycle();
        var observed = false;
        host.FailureObserved += (_, _) => throw new InvalidOperationException();
        host.FailureObserved += (_, _) => observed = true;
        await Assert.ThrowsAsync<FormatException>(() => host.RequestShutdownAsync(confirmShutdownAsync: null, () => Task.CompletedTask,
            _ => throw new FormatException()));
        Assert.That(host.HasFailed && observed, Is.True);
        Assert.Throws<InvalidOperationException>(() => { _ = host.StartAsync(() => Task.CompletedTask); });
    }

    /// <summary>动作不能等待自己的关闭，但可延迟触发。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task Action_CanDeferQuit()
    {
        var host = new GodotHostLifecycle();
        await host.StartAsync(() => Task.CompletedTask).ConfigureAwait(false);
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var rejected = false;
        host.TryRequestAction(async () =>
        {
            await Task.Yield();
            try
            {
                _ = host.RequestShutdownAsync(confirmShutdownAsync: null, () => Task.CompletedTask);
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            host.RequestShutdownAfterCallback(confirmShutdownAsync: null, () => Task.CompletedTask, _ => stopped.SetResult());
        });
        await stopped.Task.WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
        Assert.That(rejected, Is.True);
    }

    /// <summary>失败启动不允许业务进入，验收异常设置非零退出码。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task FailedStartup_IsNotReady()
    {
        var host = new GodotHostLifecycle();
        await host.StartAsync(() => throw new FormatException()).ConfigureAwait(false);
        Assert.That(host.IsReady, Is.False);
        var mode = new GodotAcceptance(["--capture", "image.png"]);
        Assert.That(mode.IsIsolated, Is.True);
        Assert.That(mode.Value("--capture"), Is.EqualTo("image.png"));
        var code = await GodotAcceptance.RunAsync(new GodotHostLifecycle(),
            _ => throw new FormatException(), TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        Assert.That(code, Is.Not.Zero);
    }

    /// <summary>在创建 Godot 对象前拒绝超出公开契约的配方。</summary>
    [Test]
    public void ToneSequence_RejectsInvalidMixAndNotes()
    {
        var audio = new ProceduralAudio(8000);
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.CreateToneSequence(1, [], float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.CreateToneSequence(1, [], 1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.CreateToneSequence(1, [], -0.1f));
        Assert.Throws<ArgumentException>(() => audio.CreateToneSequence(1, [(440, 0, 1)], 0));
        Assert.Throws<ArgumentException>(() => audio.CreateToneSequence(1, [(float.NaN, 1, 1)], 0));
        Assert.Throws<ArgumentException>(() => audio.CreateToneSequence(1, [(440, 1, float.PositiveInfinity)], 0));
    }

    /// <summary>用例正常结束时返回宿主退出码，参数错误在进入观测边界之前拒绝。</summary>
    /// <returns>断言及异步清理全部完成时结束的任务。</returns>
    [Test]
    public async Task Acceptance_RespectsTimeoutContract()
    {
        var lifecycle = new GodotHostLifecycle();
        var code = await GodotAcceptance.RunAsync(lifecycle, _ => Task.CompletedTask, TimeSpan.FromSeconds(10))
            .ConfigureAwait(false);
        Assert.That(code, Is.Zero);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            GodotAcceptance.RunAsync(lifecycle, _ => Task.CompletedTask, TimeSpan.FromSeconds(-2))).ConfigureAwait(false);
        Assert.That(lifecycle.HasFailed, Is.False);
    }

    /// <summary>校验音频采样与自定义多总线复位。</summary>
    [Test]
    public void Audio_EncodesAndResets()
    {
        var audio = new ProceduralAudio(31);
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.CreateSweep(34636832f, 4, 4, 1, 0, 0));
        Assert.Throws<ArgumentNullException>(() => audio.CreateToneSequence(1, null!, 0));
        Assert.Throws<ArgumentNullException>(() => audio.SynthesizeChord(1, null!, 1));
        Assert.Throws<ArgumentException>(() => audio.PackWav([1]));
        var bytes = new byte[4];
        ProceduralAudio.WriteSample(bytes, 0, -2);
        ProceduralAudio.WriteSample(bytes, 1, 2);
        Assert.That(bytes, Is.EqualTo(new byte[] { 0, 128, 255, 127 }));
        Assert.That(ProceduralAudio.EncodePcm([0f]), Is.EqualTo(new byte[2]));
        var map = new AudioBusMap { BgmTargets = [new("A", -1), new("B", -4)] };
        Assert.That(map.GetEffectiveBgmTargets(), Has.Count.EqualTo(2));
        map.Reset();
        Assert.That(map.GetEffectiveBgmTargets(), Has.Count.EqualTo(1));
    }
}
