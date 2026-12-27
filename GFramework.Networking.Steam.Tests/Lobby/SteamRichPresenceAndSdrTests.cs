// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using GFramework.Networking.Steam.Storage;
using GFramework.Networking.Steam.Transport;
using NUnit.Framework;
using Steamworks;

namespace GFramework.Networking.Steam.Tests.Lobby;

/// <summary>
///     验证非破坏性 <see cref="SteamRichPresenceHelper" />、<see cref="SteamRelayNetworkHelper" />、
///     原生位掩码映射以及离线/空平台安全降级契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class SteamRichPresenceAndSdrTests
{
    /// <summary>验证 SteamRichPresenceHelper 更新与清理 steam_display 时绝不破坏 connect、status 或外部自定义键。</summary>
    [Test]
    public void SteamRichPresenceHelper_ShouldUpdateAndClearNonDestructively()
    {
        using var platform = new LoopbackSteamPlatform();
        platform.Initialize();
        platform.SetRichPresenceKey("connect", "+connect_lobby 12345");
        platform.SetRichPresenceStatus("Online", "Lobby");
        platform.SetRichPresenceKey("external_tag", "keep-me");

        var helper = new SteamRichPresenceHelper(platform);
        helper.SetDisplay("#Status_InMatch", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["map"] = "Arena",
            ["score"] = "3-1",
        });

        Assert.Multiple(() =>
        {
            Assert.That(platform.RichPresence["steam_display"], Is.EqualTo("#Status_InMatch"));
            Assert.That(platform.RichPresence["map"], Is.EqualTo("Arena"));
            Assert.That(platform.RichPresence["score"], Is.EqualTo("3-1"));
            Assert.That(platform.RichPresence["connect"], Is.EqualTo("+connect_lobby 12345"));
            Assert.That(platform.RichPresence["status"], Is.EqualTo("Online: Lobby"));
            Assert.That(platform.RichPresence["external_tag"], Is.EqualTo("keep-me"));
        });

        // 切换模板时自动清理旧托管键 score，但保留 connect/status/external_tag。
        helper.SetDisplay("#Status_Menu", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["screen"] = "Title",
        });

        Assert.Multiple(() =>
        {
            Assert.That(platform.RichPresence["steam_display"], Is.EqualTo("#Status_Menu"));
            Assert.That(platform.RichPresence["screen"], Is.EqualTo("Title"));
            Assert.That(platform.RichPresence.ContainsKey("map"), Is.False);
            Assert.That(platform.RichPresence.ContainsKey("score"), Is.False);
            Assert.That(platform.RichPresence["connect"], Is.EqualTo("+connect_lobby 12345"));
            Assert.That(platform.RichPresence["external_tag"], Is.EqualTo("keep-me"));
        });

        helper.ClearDisplay();
        Assert.Multiple(() =>
        {
            Assert.That(helper.CurrentDisplayToken, Is.Null);
            Assert.That(platform.RichPresence.ContainsKey("steam_display"), Is.False);
            Assert.That(platform.RichPresence.ContainsKey("screen"), Is.False);
            Assert.That(platform.RichPresence["connect"], Is.EqualTo("+connect_lobby 12345"));
            Assert.That(platform.RichPresence["status"], Is.EqualTo("Online: Lobby"));
            Assert.That(platform.RichPresence["external_tag"], Is.EqualTo("keep-me"));
            Assert.Throws<ArgumentException>(() => helper.SetToken("connect", "forbidden"));
            Assert.Throws<ArgumentException>(() => helper.SetToken("steam_display", "forbidden"));
        });
    }

    /// <summary>验证 SDR 就绪助手在就绪、终态失败与超时三种路径下的返回语义。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task WaitForRelayNetworkReadyAsync_ShouldHandleReadyTerminalFailureAndTimeout()
    {
        using var readyPlatform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            SimulatedRelayAvailability = SteamRelayNetworkAvailability.NeverTried,
        });
        readyPlatform.Initialize();

        var readyStatus = await readyPlatform.WaitForRelayNetworkReadyAsync(
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);

        using var failedPlatform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            SimulatedRelayAvailability = SteamRelayNetworkAvailability.Failed,
        });
        failedPlatform.Initialize();
        var failedStatus = await failedPlatform.WaitForRelayNetworkReadyAsync(
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);

        using var waitingPlatform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            SimulatedRelayAvailability = SteamRelayNetworkAvailability.Attempting,
        });
        waitingPlatform.Initialize();
        var timedOutStatus = await waitingPlatform.WaitForRelayNetworkReadyAsync(
            TimeSpan.FromMilliseconds(35),
            TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(readyPlatform.RelayAccessRequested, Is.True);
            Assert.That(readyStatus.IsReady, Is.True);
            Assert.That(failedStatus.IsTerminalFailure, Is.True);
            Assert.That(timedOutStatus.IsReady, Is.False);
            Assert.That(timedOutStatus.Availability, Is.EqualTo(SteamRelayNetworkAvailability.Attempting));
        });
    }

    /// <summary>验证原生枚举位掩码映射以及空平台和未初始化原生平台对全部新接口的安全降级。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task NativeMappings_AndNullOrUninitializedPlatforms_ShouldDegradeSafely()
    {
        var combinedFlags = (uint)(EChatMemberStateChange.k_EChatMemberStateChangeLeft
            | EChatMemberStateChange.k_EChatMemberStateChangeDisconnected);
        var mappedChange = SteamworksPlatform.MapMemberStateChange(combinedFlags);
        var mappedRelay = SteamworksPlatform.MapRelayAvailability(ESteamNetworkingAvailability.k_ESteamNetworkingAvailability_Current);

        using var nullPlatform = new NullSteamPlatform();
        using var uninitialized = new SteamworksPlatform();

        var nullChat = await nullPlatform.SendLobbyChatMessageAsync(123UL, "hi").ConfigureAwait(false);
        var uninitChat = await uninitialized.SendLobbyChatMessageAsync(123UL, "hi").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(mappedChange, Is.EqualTo(SteamLobbyMemberStateChange.Left | SteamLobbyMemberStateChange.Disconnected));
            Assert.That(mappedRelay, Is.EqualTo(SteamRelayNetworkAvailability.Current));

            Assert.That(nullPlatform.RemoteStorage.IsAvailable, Is.False);
            Assert.That(nullPlatform.TryGetStat("k", out int _), Is.False);
            Assert.That(nullPlatform.TryGetStat("k", out float _), Is.False);
            Assert.That(nullPlatform.GetAchievement("a", out _), Is.False);
            Assert.That(nullPlatform.ClearAchievement("a"), Is.False);
            Assert.That(nullPlatform.IndicateAchievementProgress("a", 1, 10), Is.False);
            Assert.That(nullPlatform.GetRelayNetworkStatus().IsTerminalFailure, Is.True);
            Assert.That(nullPlatform.SetRichPresenceKey("k", "v"), Is.False);
            Assert.That(nullChat, Is.False);

            Assert.That(uninitialized.RemoteStorage.IsAvailable, Is.False);
            Assert.That(uninitialized.TryGetStat("k", out int _), Is.False);
            Assert.That(uninitialized.TryGetStat("k", out float _), Is.False);
            Assert.That(uninitialized.GetAchievement("a", out _), Is.False);
            Assert.That(uninitialized.ClearAchievement("a"), Is.False);
            Assert.That(uninitialized.IndicateAchievementProgress("a", 1, 10), Is.False);
            Assert.That(uninitialized.GetRelayNetworkStatus().IsTerminalFailure, Is.True);
            Assert.That(uninitialized.SetRichPresenceKey("k", "v"), Is.False);
            Assert.That(uninitChat, Is.False);
        });
    }

    /// <summary>验证在单线程同步上下文中启用 pumpCallbacks 轮询 SDR 时，每次 RunCallbacks 都在同一上下文线程执行。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task WaitForRelayNetworkReadyAsync_WhenPumpCallbacksEnabled_ShouldPreserveSynchronizationContextAcrossPolls()
    {
        var recordedCallbacks = new List<(SynchronizationContext? Context, int ThreadId)>();
        using var platform = new CallbackTrackingSteamPlatform(recordedCallbacks, readyOnCallbackCount: 3);
        using var hostContext = new SingleThreadSynchronizationContext();
        var waitTaskSource = new TaskCompletionSource<Task<SteamRelayNetworkStatus>>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        hostContext.Post(
            _ => waitTaskSource.SetResult(
                platform.WaitForRelayNetworkReadyAsync(
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromMilliseconds(5),
                    pumpCallbacks: true)),
            state: null);

        var waitTask = await waitTaskSource.Task.ConfigureAwait(false);
        var status = await waitTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status.IsReady, Is.True);
            Assert.That(recordedCallbacks, Has.Count.EqualTo(3));
            foreach (var (context, threadId) in recordedCallbacks)
            {
                Assert.That(context, Is.SameAs(hostContext));
                Assert.That(threadId, Is.EqualTo(hostContext.ThreadId));
            }
        });
    }

    /// <summary>模拟独占回调线程的单线程同步上下文，用于验证异步轮询期间的线程亲和性。</summary>
    private sealed class SingleThreadSynchronizationContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<Action> _callbacks = [];
        private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Thread _thread;

        /// <summary>启动专用单线程回调泵并等待其同步上下文安装就绪。</summary>
        public SingleThreadSynchronizationContext()
        {
            _thread = new Thread(Run)
            {
                IsBackground = true,
            };
            _thread.Start();
            _ready.Task.GetAwaiter().GetResult();
        }

        /// <summary>获取承载所有回调的托管线程标识。</summary>
        public int ThreadId => _thread.ManagedThreadId;

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state) => _callbacks.Add(() => d(state));

        /// <summary>停止回调泵并等待专用线程安全退出。</summary>
        public void Dispose()
        {
            _callbacks.CompleteAdding();
            if (!_thread.Join(TimeSpan.FromSeconds(5)))
            {
                throw new InvalidOperationException("Test synchronization context thread did not stop.");
            }

            _callbacks.Dispose();
        }

        private void Run()
        {
            SetSynchronizationContext(this);
            _ready.TrySetResult();
            foreach (var callback in _callbacks.GetConsumingEnumerable())
            {
                callback();
            }
        }
    }

    /// <summary>记录每次 <see cref="RunCallbacks" /> 调用线程与同步上下文并在指定轮询次数后转为 SDR 就绪的测试替身。</summary>
    private sealed class CallbackTrackingSteamPlatform(
        List<(SynchronizationContext? Context, int ThreadId)> recordedCallbacks,
        int readyOnCallbackCount) : ISteamPlatform
    {
        /// <inheritdoc />
        public bool IsAvailable => true;

        /// <inheritdoc />
        public bool IsMockMode => true;

        /// <inheritdoc />
        public string DiagnosticsMode => "test";

        /// <inheritdoc />
        public SteamInitFailureKind InitFailureKind => SteamInitFailureKind.None;

        /// <inheritdoc />
        public string InitFailureDetail => string.Empty;

        /// <inheritdoc />
        public LocalizedMessage StatusNotice => LocalizedMessage.Of("steam.test");

        /// <inheritdoc />
        public ulong LocalSteamId => 1UL;

        /// <inheritdoc />
        public string LocalPersonaName => "TestPlayer";

        /// <inheritdoc />
        public ulong ActiveLobbyId => 0;

        /// <inheritdoc />
        public ISteamRemoteStorage RemoteStorage => NullSteamRemoteStorage.Instance;

        /// <inheritdoc />
        public event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested
        {
            add
            {
            }
            remove
            {
            }
        }

        /// <inheritdoc />
        public event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated
        {
            add
            {
            }
            remove
            {
            }
        }

        /// <inheritdoc />
        public event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged
        {
            add
            {
            }
            remove
            {
            }
        }

        /// <inheritdoc />
        public event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived
        {
            add
            {
            }
            remove
            {
            }
        }

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void RunCallbacks()
        {
            recordedCallbacks.Add((SynchronizationContext.Current, Environment.CurrentManagedThreadId));
        }

        /// <inheritdoc />
        public void Shutdown()
        {
        }

        /// <inheritdoc />
        public void SetRichPresenceStatus(string statusKey, string? detail = null)
        {
        }

        /// <inheritdoc />
        public bool SetRichPresenceKey(string key, string? value) => false;

        /// <inheritdoc />
        public void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens = null)
        {
        }

        /// <inheritdoc />
        public void ClearRichPresenceKeys(IEnumerable<string> keys)
        {
        }

        /// <inheritdoc />
        public void UnlockAchievement(string achievementId)
        {
        }

        /// <inheritdoc />
        public void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)
        {
        }

        /// <inheritdoc />
        public bool GetAchievement(string achievementId, out bool achieved)
        {
            achieved = false;
            return false;
        }

        /// <inheritdoc />
        public bool ClearAchievement(string achievementId, bool storeStats = true) => false;

        /// <inheritdoc />
        public bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress) => false;

        /// <inheritdoc />
        public string? GetCurrentGameLanguage() => null;

        /// <inheritdoc />
        public bool? IsLobbyMember(ulong lobbyId, ulong steamId) => null;

        /// <inheritdoc />
        public bool IsSubscribedApp(uint appId) => false;

        /// <inheritdoc />
        public bool OpenStoreOverlay(uint appId) => false;

        /// <inheritdoc />
        public bool SetStat(string statName, int value, bool storeStats = true) => false;

        /// <inheritdoc />
        public bool SetStat(string statName, float value, bool storeStats = true) => false;

        /// <inheritdoc />
        public bool TryGetStat(string statName, out int value)
        {
            value = 0;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetStat(string statName, out float value)
        {
            value = 0f;
            return false;
        }

        /// <inheritdoc />
        public void EnsureRelayNetworkAccess()
        {
        }

        /// <inheritdoc />
        public SteamRelayNetworkStatus GetRelayNetworkStatus()
        {
            var availability = recordedCallbacks.Count >= readyOnCallbackCount
                ? SteamRelayNetworkAvailability.Current
                : SteamRelayNetworkAvailability.Attempting;
            return new SteamRelayNetworkStatus(
                availability,
                availability,
                availability,
                IsPingMeasurementInProgress: availability != SteamRelayNetworkAvailability.Current,
                DebugMessage: "Simulated SDR poll.");
        }

        /// <inheritdoc />
        public Task<SteamLobbyOperationResult> CreateLobbyAsync(
            int maxMembers,
            SteamLobbyVisibility visibility,
            IReadOnlyDictionary<string, string>? metadata = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));

        /// <inheritdoc />
        public Task<SteamLobbyOperationResult> JoinLobbyAsync(
            ulong lobbyId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyOperationResult(Success: false, Error: StatusNotice));

        /// <inheritdoc />
        public Task<SteamLobbyListResult> RequestPublicLobbiesAsync(
            SteamLobbyQueryOptions? query = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new SteamLobbyListResult(Success: false, [], StatusNotice));

        /// <inheritdoc />
        public void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)
        {
        }

        /// <inheritdoc />
        public void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)
        {
        }

        /// <inheritdoc />
        public void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)
        {
        }

        /// <inheritdoc />
        public void SetLobbyJoinable(ulong lobbyId, bool joinable)
        {
        }

        /// <inheritdoc />
        public void LeaveLobby(ulong lobbyId)
        {
        }

        /// <inheritdoc />
        public Task<bool> SendLobbyChatMessageAsync(
            ulong lobbyId,
            string message,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public bool OpenInviteOverlay(ulong lobbyId) => false;

        /// <inheritdoc />
        public SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(
            IPacketCodec<TEnvelope> codec,
            ulong lobbyId,
            int maxClients,
            SteamPeerTransportOptions? options = null) =>
            throw new InvalidOperationException("Not used in SDR readiness test.");

        /// <inheritdoc />
        public SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(
            IPacketCodec<TEnvelope> codec,
            ulong lobbyId,
            ulong hostSteamId,
            SteamPeerTransportOptions? options = null) =>
            throw new InvalidOperationException("Not used in SDR readiness test.");

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
