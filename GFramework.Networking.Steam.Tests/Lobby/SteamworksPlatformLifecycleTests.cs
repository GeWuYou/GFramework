// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Threading;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Steam.Leaderboards;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;
using Steamworks;

namespace GFramework.Networking.Steam.Tests.Lobby;

/// <summary>
///     验证 <see cref="SteamworksPlatform" /> 的主线程亲和性清理调度与关闭时原生套接字后端失效顺序。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SteamworksPlatformLifecycleTests
{
    private static readonly IPacketCodec<string> Utf8Codec = new DelegatePacketCodec<string>(
        static value => Encoding.UTF8.GetBytes(value),
        TryDecodeUtf8);

    /// <summary>
    ///     验证 <see cref="SteamMainThreadDispatcher" /> 在已绑定主线程上同步执行、在后台线程上入队并在主线程按 FIFO 排空。
    /// </summary>
    [Test]
    public void SteamMainThreadDispatcher_ShouldExecuteInlineOnOwnerThreadAndQueueFromBackgroundThreads()
    {
        var dispatcher = new SteamMainThreadDispatcher();
        var ownerThreadId = Environment.CurrentManagedThreadId;
        dispatcher.BindCurrentThread();

        var events = new List<(string Label, int ThreadId)>();
        dispatcher.InvokeOrEnqueue(() => events.Add(("inline", Environment.CurrentManagedThreadId)));
        Assert.Multiple(() =>
        {
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0], Is.EqualTo(("inline", ownerThreadId)));
            Assert.That(dispatcher.PendingActionCount, Is.EqualTo(0));
        });

        RunOnBackgroundThread(() =>
        {
            dispatcher.InvokeOrEnqueue(() => events.Add(("bg-1", Environment.CurrentManagedThreadId)));
            dispatcher.InvokeOrEnqueue(() => events.Add(("bg-2", Environment.CurrentManagedThreadId)));
        });

        Assert.Multiple(() =>
        {
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(dispatcher.PendingActionCount, Is.EqualTo(2));
        });

        dispatcher.Drain();
        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.PendingActionCount, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(
            [
                ("inline", ownerThreadId),
                ("bg-1", ownerThreadId),
                ("bg-2", ownerThreadId),
            ]));
        });

        RunOnBackgroundThread(() =>
            dispatcher.InvokeOrEnqueue(() => events.Add(("dropped", Environment.CurrentManagedThreadId))));
        Assert.That(dispatcher.PendingActionCount, Is.EqualTo(1));
        dispatcher.Reset();
        Assert.That(dispatcher.PendingActionCount, Is.EqualTo(0));
        dispatcher.Drain();
        Assert.That(events, Has.Count.EqualTo(3));
    }

    /// <summary>
    ///     验证后台线程调用 <see cref="SteamworksPlatform.ReleaseCallResult" /> 时不会在后台线程释放句柄，
    ///     而是等待主线程排空时在所属主线程执行 <see cref="IDisposable.Dispose" />。
    /// </summary>
    [Test]
    public void SteamworksPlatform_ReleaseCallResultFromBackgroundThread_ShouldDeferDisposeToOwnerThread()
    {
        var ownerThreadId = Environment.CurrentManagedThreadId;
        var shutdownCalls = 0;
        using var platform = new SteamworksPlatform(options: null, shutdownSteamApi: () => shutdownCalls++);
        platform.MarkInitializedForTesting();

        var callResult = new ThreadRecordingDisposable();
        platform.TrackCallResult(callResult);

        RunOnBackgroundThread(() => platform.ReleaseCallResult(callResult));

        Assert.Multiple(() =>
        {
            Assert.That(callResult.DisposeCount, Is.EqualTo(0));
            Assert.That(platform.PendingMainThreadActionCount, Is.EqualTo(1));
        });

        platform.DrainMainThreadActions();

        Assert.Multiple(() =>
        {
            Assert.That(callResult.DisposeCount, Is.EqualTo(1));
            Assert.That(callResult.DisposedThreadId, Is.EqualTo(ownerThreadId));
            Assert.That(platform.PendingMainThreadActionCount, Is.EqualTo(0));
        });

        platform.Shutdown();
        Assert.That(shutdownCalls, Is.EqualTo(1));
        Assert.That(callResult.DisposeCount, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证 <see cref="SteamworksPlatform.Shutdown" /> 会先关闭并失效全部活跃 <see cref="SteamworksSocketsBackend" />，
    ///     再清空活跃列表并调用 <c>SteamAPI.Shutdown</c>，确保后续 <see cref="SteamPeerTransport{TEnvelope}.Dispose" /> 不再触碰原生接口。
    /// </summary>
    [Test]
    public void SteamworksPlatform_Shutdown_ShouldDisposeAllActiveBackendsBeforeSteamApiShutdown()
    {
        var timeline = new List<string>();
        var native = new RecordingNativeSockets(timeline);
        using var platform = new SteamworksPlatform(
            options: null,
            shutdownSteamApi: () => timeline.Add("steam_api_shutdown"));

        var backend = new SteamworksSocketsBackend(
            onDisposed: _ => timeline.Add("backend_disposed"),
            maxMessagesPerReceive: 64,
            maxMessageSizeBytes: 4096,
            native: native);
        platform.MarkInitializedForTesting(backend);

        var transport = new SteamPeerTransport<string>(Utf8Codec, backend);
        Assert.That(transport.StartHost(76561198000000901UL, maxClients: 2), Is.True);
        backend.EnqueueEvent(new SteamSocketEvent(
            10u,
            1u,
            76561198000000902UL,
            SteamConnectionState.None,
            SteamConnectionState.Connecting));
        backend.EnqueueEvent(new SteamSocketEvent(
            10u,
            1u,
            76561198000000902UL,
            SteamConnectionState.Connecting,
            SteamConnectionState.Connected));
        transport.Poll();

        timeline.Clear();
        platform.Shutdown();

        var shutdownIndex = timeline.IndexOf("steam_api_shutdown");
        Assert.Multiple(() =>
        {
            Assert.That(backend.IsDisposed, Is.True);
            Assert.That(platform.ActiveBackendCount, Is.EqualTo(0));
            Assert.That(transport.IsActive, Is.False);
            Assert.That(transport.IsConnected, Is.False);
            Assert.That(transport.CanReconnect, Is.False);
            Assert.That(transport.ConnectionState, Is.EqualTo(PeerConnectionState.Disconnected));
            Assert.That(shutdownIndex, Is.GreaterThan(0));
            Assert.That(timeline.IndexOf("close_connection:10"), Is.GreaterThanOrEqualTo(0).And.LessThan(shutdownIndex));
            Assert.That(timeline.IndexOf("close_listen:1"), Is.GreaterThanOrEqualTo(0).And.LessThan(shutdownIndex));
            Assert.That(timeline.IndexOf("backend_disposed"), Is.GreaterThanOrEqualTo(0).And.LessThan(shutdownIndex));
        });

        var countAfterShutdown = timeline.Count;
        transport.Dispose();
        Assert.That(timeline, Has.Count.EqualTo(countAfterShutdown));
    }

    /// <summary>
    ///     验证 <see cref="SteamworksPlatform.Shutdown" /> 在调用底层 <c>SteamAPI.Shutdown</c> 前释放所有已追踪的排行榜
    ///     <c>CallResult</c> 句柄并清空排行榜句柄缓存。
    /// </summary>
    [Test]
    public void SteamworksPlatform_Shutdown_ShouldDisposeTrackedLeaderboardCallsAndClearCacheBeforeSteamShutdown()
    {
        var timeline = new List<string>();
        using var platform = new SteamworksPlatform(
            options: null,
            shutdownSteamApi: () => timeline.Add("steam_api_shutdown"));
        platform.MarkInitializedForTesting();

        var leaderboards = (SteamworksLeaderboardClient)platform.Leaderboards;
        leaderboards.SeedHandleForTesting("daily", new SteamLeaderboard_t(777UL));
        var trackedCall = new TimelineDisposable(timeline, "leaderboard_call_disposed");
        leaderboards.TrackCallResultForTesting(trackedCall);

        Assert.Multiple(() =>
        {
            Assert.That(leaderboards.CachedHandleCount, Is.EqualTo(1));
            Assert.That(leaderboards.ActiveCallResultCount, Is.EqualTo(1));
        });

        platform.Shutdown();

        Assert.Multiple(() =>
        {
            Assert.That(leaderboards.CachedHandleCount, Is.Zero);
            Assert.That(leaderboards.ActiveCallResultCount, Is.Zero);
            Assert.That(timeline, Is.EqualTo((string[])["leaderboard_call_disposed", "steam_api_shutdown"]));
        });
    }

    /// <summary>
    ///     验证 <see cref="SteamMainThreadDispatcher.Invoke{T}" /> 超时放弃排队中的工作项后，
    ///     后续主线程 <see cref="SteamMainThreadDispatcher.Drain" /> 绝不会延迟执行该陈旧写入；
    ///     若主线程已开始执行该项，则等待执行结束并返回实际结果。
    /// </summary>
    [Test]
    public void SteamMainThreadDispatcher_InvokeTimeout_ShouldSkipAbandonedWorkAndAwaitAlreadyRunningWork()
    {
        var dispatcher = new SteamMainThreadDispatcher();
        dispatcher.BindCurrentThread();

        var abandonedExecuted = 0;
        Exception? capturedTimeout = null;
        var bgThread = new Thread(() =>
        {
            try
            {
                _ = dispatcher.Invoke(() =>
                {
                    Interlocked.Increment(ref abandonedExecuted);
                    return 1;
                }, TimeSpan.FromMilliseconds(30));
            }
            catch (Exception ex)
            {
                capturedTimeout = ex;
            }
        })
        {
            IsBackground = true,
        };
        bgThread.Start();
        bgThread.Join();

        Assert.That(capturedTimeout, Is.TypeOf<TimeoutException>());
        dispatcher.Drain();
        Assert.That(abandonedExecuted, Is.Zero);

        // 若主线程在超时前已进入 Running，调用方应等待其完成并拿到实际结果而非出现“报超时却已生效”分裂。
        using var started = new ManualResetEventSlim(initialState: false);
        using var allowFinish = new ManualResetEventSlim(initialState: false);
        var inFlightResult = 0;
        var inFlightThread = new Thread(() =>
        {
            inFlightResult = dispatcher.Invoke(() =>
            {
                started.Set();
                allowFinish.Wait(TimeSpan.FromSeconds(3));
                return 99;
            }, TimeSpan.FromMilliseconds(40));
        })
        {
            IsBackground = true,
        };
        inFlightThread.Start();

        Assert.That(SpinWait.SpinUntil(() => dispatcher.PendingActionCount > 0, TimeSpan.FromSeconds(3)), Is.True);
        var drainThread = new Thread(() => dispatcher.Drain()) { IsBackground = true };
        drainThread.Start();

        Assert.That(started.Wait(TimeSpan.FromSeconds(3)), Is.True);
        Thread.Sleep(80);
        allowFinish.Set();
        drainThread.Join();
        inFlightThread.Join();

        Assert.That(inFlightResult, Is.EqualTo(99));
    }

    private sealed class TimelineDisposable(List<string> timeline, string label) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => timeline.Add(label);
    }

    private static void RunOnBackgroundThread(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        })
        {
            IsBackground = true,
        };
        thread.Start();
        thread.Join();
        if (captured is not null)
        {
            throw new AssertionException("Background thread action threw unexpectedly.", captured);
        }
    }

    private static bool TryDecodeUtf8(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out string? envelope,
        out string? error)
    {
        envelope = Encoding.UTF8.GetString(payload);
        error = null;
        return true;
    }

    private sealed class ThreadRecordingDisposable : IDisposable
    {
        /// <summary>获取 <see cref="Dispose" /> 被调用的次数。</summary>
        internal int DisposeCount
        {
            get; private set;
        }

        /// <summary>获取最近一次执行 <see cref="Dispose" /> 的托管线程 ID。</summary>
        internal int DisposedThreadId
        {
            get; private set;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            DisposeCount++;
            DisposedThreadId = Environment.CurrentManagedThreadId;
        }
    }

    private sealed class RecordingNativeSockets(List<string> timeline) : ISteamworksNativeSockets
    {
        private readonly List<string> _timeline = timeline;

        /// <inheritdoc />
        public EResult GetConnectionRealTimeStatus(uint connection, ref SteamNetConnectionRealTimeStatus_t status)
        {
            _timeline.Add($"status:{connection}");
            return EResult.k_EResultOK;
        }

        /// <inheritdoc />
        public uint CreateListenSocketP2P(int virtualPort, SteamNetworkingConfigValue_t[]? options)
        {
            _timeline.Add("create_listen");
            return 1u;
        }

        /// <inheritdoc />
        public void CloseListenSocket(uint listenSocket)
        {
            _timeline.Add($"close_listen:{listenSocket}");
        }

        /// <inheritdoc />
        public uint ConnectP2P(ulong remoteSteamId, int virtualPort, SteamNetworkingConfigValue_t[]? options)
        {
            _timeline.Add("connect");
            return 2u;
        }

        /// <inheritdoc />
        public EResult AcceptConnection(uint connection)
        {
            _timeline.Add($"accept:{connection}");
            return EResult.k_EResultOK;
        }

        /// <inheritdoc />
        public void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)
        {
            _timeline.Add($"close_connection:{connection}");
        }

        /// <inheritdoc />
        public EResult SendMessageToConnection(uint connection, IntPtr data, uint size, int sendFlags)
        {
            _timeline.Add($"send:{connection}");
            return EResult.k_EResultOK;
        }

        /// <inheritdoc />
        public void FlushMessagesOnConnection(uint connection)
        {
            _timeline.Add($"flush:{connection}");
        }

        /// <inheritdoc />
        public int ReceiveMessagesOnConnection(uint connection, IntPtr[] buffer, int maxMessages)
        {
            return 0;
        }

        /// <inheritdoc />
        public bool TryReadMessageMetadata(IntPtr messagePtr, out IntPtr payloadPtr, out int payloadSize)
        {
            payloadPtr = IntPtr.Zero;
            payloadSize = 0;
            return false;
        }

        /// <inheritdoc />
        public void CopyPayload(IntPtr payloadPtr, byte[] destination, int length)
        {
        }

        /// <inheritdoc />
        public void ReleaseMessage(IntPtr messagePtr)
        {
        }
    }
}
