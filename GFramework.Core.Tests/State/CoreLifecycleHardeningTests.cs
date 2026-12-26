// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Abstractions.State;
using GFramework.Core.Events;
using GFramework.Core.Localization;
using GFramework.Core.Logging.Appenders;
using GFramework.Core.Pause;
using GFramework.Core.State;
using GFramework.Core.StateManagement;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace GFramework.Core.Tests.State;

/// <summary>
///     验证状态机、状态存储、暂停栈、无 BOM 滚动日志与弱事件的并发与边界加固回归。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class CoreLifecycleHardeningTests
{
    /// <summary>
    ///     验证向未注册状态切换抛异常时不会提前锁死状态注册。
    /// </summary>
    [Test]
    public async Task StateMachine_ChangeToUnregistered_ShouldNotFreezeRegistration()
    {
        await using var machine = new StateMachine();
        await Assert.ThrowsAsync<InvalidOperationException>(() => machine.ChangeToAsync<DummyStateA>());

        Assert.DoesNotThrow(() => machine.Register(new DummyStateA()));
        Assert.That(await machine.ChangeToAsync<DummyStateA>(), Is.True);
    }

    /// <summary>
    ///     验证 <see cref="Store{TState}.SubscribeWithInitValue" /> 在挂起状态重放抛异常时会清理订阅避免泄漏。
    /// </summary>
    [Test]
    public void Store_SubscribeWithInitValue_WhenPendingReplayThrows_ShouldUnsubscribe()
    {
        var store = new Store<int>(0);
        store.RegisterReducer<int>((state, delta) => state + delta);

        var calls = 0;
        Assert.Throws<InvalidOperationException>(() =>
            store.SubscribeWithInitValue(value =>
            {
                calls++;
                if (calls == 1)
                {
                    store.Dispatch(1);
                }
                else if (calls == 2)
                {
                    throw new InvalidOperationException("pending replay boom");
                }
            }));

        store.Dispatch(1);
        Assert.That(calls, Is.EqualTo(2), "挂起状态重放异常后订阅应已移除，后续 Dispatch 不应再调用该监听器");
    }

    /// <summary>
    ///     验证 <see cref="PauseStackManager.DestroyAsync" /> 与并发 <see cref="PauseStackManager.IsPaused" /> 不抛锁释放异常。
    /// </summary>
    [Test]
    public async Task PauseStackManager_ConcurrentIsPausedAndDestroy_ShouldNeverThrowSynchronizationLockException()
    {
        var manager = new PauseStackManager();
        using var cts = new CancellationTokenSource();
        var unexpected = new List<Exception>();

        var reader = Task.Run(() =>
        {
            while (!cts.IsCancellationRequested)
            {
                try
                {
                    _ = manager.IsPaused();
                }
                catch (ObjectDisposedException)
                {
                    // 销毁后读到 ObjectDisposedException 属于预期契约。
                }
                catch (Exception ex)
                {
                    lock (unexpected)
                    {
                        unexpected.Add(ex);
                    }
                }
            }
        }, cts.Token);

        await Task.Delay(15, cts.Token);
        await manager.DestroyAsync();
        await cts.CancelAsync();
        await reader;

        Assert.That(unexpected, Is.Empty);
    }

    /// <summary>
    ///     验证 <see cref="LocalizationManager.TryGetText" /> 查找缺失表或键时直接返回 <see langword="false" />。
    /// </summary>
    [Test]
    public void LocalizationManager_TryGetText_WhenMissing_ShouldReturnFalse()
    {
        var manager = new LocalizationManager();
        Assert.That(manager.TryGetText("missing_table", "missing_key", out var text), Is.False);
        Assert.That(text, Is.Empty);
    }

    /// <summary>
    ///     验证 <see cref="WeakEvent{T}" /> 预编译开放调用器在多次触发中准确送达目标。
    /// </summary>
    [Test]
    public void WeakEvent_TriggerMultipleTimes_ShouldDeliverToInstanceTarget()
    {
        var weakEvent = new WeakEvent<int>();
        var receiver = new Receiver();
        using var sub = weakEvent.Register(receiver.OnValue);

        weakEvent.Trigger(10);
        weakEvent.Trigger(25);

        Assert.That(receiver.Sum, Is.EqualTo(35));
    }

    /// <summary>
    ///     验证 <see cref="RollingFileAppender" /> 写入无 UTF-8 BOM 文件，避免字节大小统计漂移。
    /// </summary>
    [Test]
    public void RollingFileAppender_ShouldWriteUtf8WithoutBom()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gframework_nobom_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var logFile = Path.Combine(tempDir, "app.log");
        try
        {
            using (var appender = new RollingFileAppender(logFile))
            {
                appender.Append(new LogEntry(DateTime.UtcNow, LogLevel.Information, "Test", "hello", Exception: null, Properties: null));
                appender.Flush();
            }

            var bytes = File.ReadAllBytes(logFile);
            Assert.That(bytes.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, Is.False);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private sealed class DummyStateA : IState
    {
        public void OnEnter(IState? from)
        {
        }

        public void OnExit(IState? to)
        {
        }

        public bool CanTransitionTo(IState target) => true;
    }

    private sealed class Receiver
    {
        public int Sum
        {
            get;
            private set;
        }

        public void OnValue(int value) => Sum += value;
    }
}
