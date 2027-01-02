// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Loopback;

/// <summary>
///     验证依赖本机临时目录协调文件的 Wave 0 回环套接字释放状态、统计提交、预初始化 Rich Presence 冲刷、
///     初始不可加入大厅与建/加房失败保留原大厅集成契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class Wave0SteamReliabilityIntegrationTests
{
    /// <summary>
    ///     验证 <see cref="LoopbackSteamSocketsBackend.IsDisposed" /> 在释放前后正确切换状态。
    /// </summary>
    [Test]
    public void LoopbackSocketsBackend_IsDisposed_ShouldTransitionOnDispose()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-sock-").FullName;
        try
        {
            var loopbackBackend = new LoopbackSteamSocketsBackend(mockDir, 76561199000030002UL);
            Assert.That(loopbackBackend.IsDisposed, Is.False);
            loopbackBackend.Dispose();
            Assert.That(loopbackBackend.IsDisposed, Is.True);
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证 <see cref="LoopbackSteamPlatform.StoreStats" /> 随初始化/关闭生命周期变化，
    ///     且初始化前写入的 Rich Presence 状态会在 <see cref="LoopbackSteamPlatform.Initialize" /> 时立即冲刷。
    /// </summary>
    [Test]
    public void LoopbackPlatform_StoreStatsAndPreInitRichPresence_ShouldFollowLifecycle()
    {
        using var loopback = new LoopbackSteamPlatform();
        loopback.SetRichPresenceStatus("InMenu", "LoopbackPreInit");
        var storeBeforeInit = loopback.StoreStats();
        var hasStatusBeforeInit = loopback.RichPresence.ContainsKey("status");

        loopback.Initialize();
        var storeAfterInit = loopback.StoreStats();
        var statusAfterInit = loopback.RichPresence["status"];

        loopback.Shutdown();
        var storeAfterShutdown = loopback.StoreStats();

        // 验证 ClearRichPresenceKeys(["status"]) 会同步清除缓存，重启后不再复活旧状态。
        loopback.Initialize();
        loopback.ClearRichPresenceKeys(["status"]);
        var hasStatusAfterClear = loopback.RichPresence.ContainsKey("status");
        loopback.Shutdown();
        loopback.Initialize();
        var hasStatusAfterRestart = loopback.RichPresence.ContainsKey("status");

        Assert.Multiple(() =>
        {
            Assert.That(storeBeforeInit, Is.False);
            Assert.That(hasStatusBeforeInit, Is.False);
            Assert.That(storeAfterInit, Is.True);
            Assert.That(statusAfterInit, Is.EqualTo("InMenu: LoopbackPreInit"));
            Assert.That(storeAfterShutdown, Is.False);
            Assert.That(hasStatusAfterClear, Is.False);
            Assert.That(hasStatusAfterRestart, Is.False);
        });
    }

    /// <summary>
    ///     验证回环平台在 <c>initiallyJoinable = false</c> 创建大厅时对公开检索隐藏并拒绝加入，
    ///     直到房主显式调用 <see cref="LoopbackSteamPlatform.SetLobbyJoinable" /> 开放加入。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackPlatform_CreateLobbyAsync_InitiallyJoinableFalse_ShouldBlockJoiningUntilReEnabled()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-joinable-").FullName;
        try
        {
            using var host = CreateInitializedLoopbackPeer(mockDir, 76561199000030301UL);
            using var guest = CreateInitializedLoopbackPeer(mockDir, 76561199000030302UL);

            var metadata = new Dictionary<string, string>(StringComparer.Ordinal) { ["phase"] = "preparing" };
            var created = await host.CreateLobbyAsync(
                4,
                SteamLobbyVisibility.Public,
                initiallyJoinable: false,
                metadata).ConfigureAwait(false);
            Assert.That(created.Success, Is.True);
            var lobbyId = created.Lobby!.LobbyId;

            var publicWhileClosed = await guest.RequestPublicLobbiesAsync().ConfigureAwait(false);
            var joinWhileClosed = await guest.JoinLobbyAsync(lobbyId).ConfigureAwait(false);

            host.SetLobbyJoinable(lobbyId, joinable: true);
            var joinAfterOpen = await guest.JoinLobbyAsync(lobbyId).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(created.Lobby.Metadata["phase"], Is.EqualTo("preparing"));
                Assert.That(publicWhileClosed.Lobbies, Is.Empty);
                Assert.That(joinWhileClosed.Success, Is.False);
                Assert.That(joinAfterOpen.Success, Is.True);
            });
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证建房或加房失败时完整保留调用方原有活跃大厅与 Rich Presence <c>connect</c> 字段，
    ///     仅在新大厅成功建立或加入后才离开旧大厅。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackPlatform_FailedCreateOrJoin_ShouldPreservePreviousLobbyUntilNewLobbySucceeds()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-preserve-").FullName;
        try
        {
            using var hostA = CreateInitializedLoopbackPeer(mockDir, 76561199000030401UL);
            using var hostB = CreateInitializedLoopbackPeer(mockDir, 76561199000030402UL);
            using var guest = CreateInitializedLoopbackPeer(mockDir, 76561199000030403UL);

            var lobbyA = (await hostA.CreateLobbyAsync(4, SteamLobbyVisibility.Public).ConfigureAwait(false)).Lobby!.LobbyId;
            var closedLobbyB = (await hostB.CreateLobbyAsync(4, SteamLobbyVisibility.Public, initiallyJoinable: false).ConfigureAwait(false)).Lobby!.LobbyId;

            var invalidMeta = new Dictionary<string, string>(StringComparer.Ordinal) { [new string('k', 512)] = "too-long" };
            var failedCreate = await hostA.CreateLobbyAsync(4, SteamLobbyVisibility.Public, invalidMeta).ConfigureAwait(false);
            var failedJoinMissing = await hostA.JoinLobbyAsync(999999999999UL).ConfigureAwait(false);
            var joinedA = await guest.JoinLobbyAsync(lobbyA).ConfigureAwait(false);
            var failedJoinClosedB = await guest.JoinLobbyAsync(closedLobbyB).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(failedCreate.Success, Is.False);
                Assert.That(failedJoinMissing.Success, Is.False);
                Assert.That(hostA.ActiveLobbyId, Is.EqualTo(lobbyA));
                Assert.That(hostA.RichPresence["connect"], Does.Contain(lobbyA.ToString(CultureInfo.InvariantCulture)));
                Assert.That(joinedA.Success, Is.True);
                Assert.That(failedJoinClosedB.Success, Is.False);
                Assert.That(guest.ActiveLobbyId, Is.EqualTo(lobbyA));
                Assert.That(guest.IsLobbyMember(lobbyA, guest.LocalSteamId), Is.True);
                Assert.That(guest.RichPresence["connect"], Does.Contain(lobbyA.ToString(CultureInfo.InvariantCulture)));
            });

            hostB.SetLobbyJoinable(closedLobbyB, joinable: true);
            var switchedToB = await guest.JoinLobbyAsync(closedLobbyB).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(switchedToB.Success, Is.True);
                Assert.That(guest.ActiveLobbyId, Is.EqualTo(closedLobbyB));
                Assert.That(guest.IsLobbyMember(lobbyA, guest.LocalSteamId), Is.False);
                Assert.That(guest.IsLobbyMember(closedLobbyB, guest.LocalSteamId), Is.True);
                Assert.That(guest.RichPresence["connect"], Does.Contain(closedLobbyB.ToString(CultureInfo.InvariantCulture)));
            });
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证切换大厅期间若离开旧大厅因锁争用超时失败，回环平台会捕获异常、回滚新大厅落盘或成员写入、
    ///     保留原有活跃大厅状态并返回失败结果。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackPlatform_SwitchLobbyWhenPreviousLeaveTimesOut_ShouldRollbackNewLobbyAndPreservePrevious()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-rollback-").FullName;
        try
        {
            using var hostA = CreateInitializedLoopbackPeer(mockDir, 76561199000030601UL, TimeSpan.FromMilliseconds(60));
            using var hostB = CreateInitializedLoopbackPeer(mockDir, 76561199000030602UL, TimeSpan.FromMilliseconds(60));

            var lobbyA = (await hostA.CreateLobbyAsync(4, SteamLobbyVisibility.Public).ConfigureAwait(false)).Lobby!.LobbyId;
            var lobbyB = (await hostB.CreateLobbyAsync(4, SteamLobbyVisibility.Public).ConfigureAwait(false)).Lobby!.LobbyId;

            var lobbyALockPath = Path.Combine(mockDir, $"lobby_{lobbyA.ToString(CultureInfo.InvariantCulture)}.lock");
            await using (new FileStream(lobbyALockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None).ConfigureAwait(false))
            {
                var failedSwitchCreate = await hostA.CreateLobbyAsync(4, SteamLobbyVisibility.Public).ConfigureAwait(false);
                var lobbyFilesAfterCreate = Directory.GetFiles(mockDir, "lobby_*.json");
                var failedSwitchJoin = await hostA.JoinLobbyAsync(lobbyB).ConfigureAwait(false);

                Assert.Multiple(() =>
                {
                    Assert.That(failedSwitchCreate.Success, Is.False);
                    Assert.That(lobbyFilesAfterCreate, Has.Length.EqualTo(2));
                    Assert.That(failedSwitchJoin.Success, Is.False);
                    Assert.That(hostA.ActiveLobbyId, Is.EqualTo(lobbyA));
                    Assert.That(hostA.RichPresence["connect"], Does.Contain(lobbyA.ToString(CultureInfo.InvariantCulture)));
                    Assert.That(hostB.IsLobbyMember(lobbyB, hostA.LocalSteamId), Is.False);
                });
            }
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证新建大厅回滚在文件锁被占用的情况下绝不无锁强删大厅文件，而是登记为待重试清理，
    ///     在锁释放后的 <see cref="LoopbackSteamPlatform.RunCallbacks" /> 与 <see cref="LoopbackSteamPlatform.Shutdown" /> 中持锁完成清理。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoopbackPlatform_DeferredRollback_ShouldNeverDeleteUnlockedAndRetryOnCallbacksAndShutdown()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-deferred-rollback-").FullName;
        try
        {
            using var host = CreateInitializedLoopbackPeer(mockDir, 76561199000030701UL, TimeSpan.FromMilliseconds(40));
            const ulong orphanByCallbacks = 109775240000990001UL;
            const ulong orphanByShutdown = 109775240000990002UL;
            var path1 = WriteMockHostedLobby(mockDir, orphanByCallbacks, host.LocalSteamId);
            var path2 = WriteMockHostedLobby(mockDir, orphanByShutdown, host.LocalSteamId);
            var lock1 = Path.Combine(mockDir, $"lobby_{orphanByCallbacks.ToString(CultureInfo.InvariantCulture)}.lock");
            var lock2 = Path.Combine(mockDir, $"lobby_{orphanByShutdown.ToString(CultureInfo.InvariantCulture)}.lock");

            await using (new FileStream(lock1, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None).ConfigureAwait(false))
            {
                host.TryRollbackCreatedLobby(orphanByCallbacks);
                host.RunCallbacks();
                Assert.That(File.Exists(path1), Is.True);
                Assert.That(host.PendingRollbackLobbyCount, Is.EqualTo(1));
            }

            host.RunCallbacks();
            Assert.That(File.Exists(path1), Is.False);
            Assert.That(host.PendingRollbackLobbyCount, Is.Zero);

            await using (new FileStream(lock2, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None).ConfigureAwait(false))
            {
                host.TryRollbackCreatedLobby(orphanByShutdown);
                Assert.That(File.Exists(path2), Is.True);
                Assert.That(host.PendingRollbackLobbyCount, Is.EqualTo(1));
            }

            host.Shutdown();
            Assert.That(File.Exists(path2), Is.False);
            Assert.That(host.PendingRollbackLobbyCount, Is.Zero);
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    /// <summary>
    ///     验证延迟回滚清理在读取大厅 JSON 或删除文件遭遇瞬态 <see cref="IOException" /> 时，
    ///     不会错误移出待清理队列，并在阻塞解除后的下一次 <see cref="LoopbackSteamPlatform.RunCallbacks" /> 中彻底清理。
    /// </summary>
    [Test]
    public void LoopbackPlatform_DeferredRollback_ShouldRetryWhenReadOrDeleteThrowsTransientIoException()
    {
        var mockDir = Directory.CreateTempSubdirectory("gframework-steam-wave0-io-retry-").FullName;
        try
        {
            using var host = CreateInitializedLoopbackPeer(mockDir, 76561199000030801UL, TimeSpan.FromMilliseconds(40));
            const ulong readBlockedLobby = 109775240000991001UL;
            const ulong deleteBlockedLobby = 109775240000991002UL;
            var readBlockedPath = WriteMockHostedLobby(mockDir, readBlockedLobby, host.LocalSteamId);
            var deleteBlockedPath = WriteMockHostedLobby(mockDir, deleteBlockedLobby, host.LocalSteamId);

            host.SetRollbackFileOperationsForTesting(
                readFileText: static _ => throw new IOException("Simulated transient read share violation."));
            host.TryRollbackCreatedLobby(readBlockedLobby);
            host.RunCallbacks();
            Assert.That(File.Exists(readBlockedPath), Is.True);
            Assert.That(host.PendingRollbackLobbyCount, Is.EqualTo(1));

            host.SetRollbackFileOperationsForTesting(
                deleteFileStrict: static _ => throw new IOException("Simulated transient delete share violation."));
            host.TryRollbackCreatedLobby(deleteBlockedLobby);
            host.RunCallbacks();
            Assert.That(File.Exists(readBlockedPath), Is.True);
            Assert.That(File.Exists(deleteBlockedPath), Is.True);
            Assert.That(host.PendingRollbackLobbyCount, Is.EqualTo(2));

            host.SetRollbackFileOperationsForTesting();
            host.RunCallbacks();
            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(readBlockedPath), Is.False);
                Assert.That(File.Exists(deleteBlockedPath), Is.False);
                Assert.That(host.PendingRollbackLobbyCount, Is.Zero);
            });
        }
        finally
        {
            TryDeleteDirectory(mockDir);
        }
    }

    private static string WriteMockHostedLobby(string mockDir, ulong lobbyId, ulong hostSteamId)
    {
        var path = Path.Combine(mockDir, $"lobby_{lobbyId.ToString(CultureInfo.InvariantCulture)}.json");
        var record = new LoopbackSteamPlatform.MockLobbyRecord(
            lobbyId,
            hostSteamId,
            Joinable: true,
            MaxMembers: 4,
            SteamLobbyVisibility.Public,
            [hostSteamId],
            new Dictionary<string, string>(StringComparer.Ordinal));
        LoopbackSteamPlatform.WriteJsonAtomic(path, record, LoopbackSteamJsonContext.Default.MockLobbyRecord);
        return path;
    }

    private static LoopbackSteamPlatform CreateInitializedLoopbackPeer(
        string mockDir,
        ulong steamId,
        TimeSpan? lobbyOperationTimeout = null)
    {
        var platformOptions = lobbyOperationTimeout.HasValue
            ? new SteamPlatformOptions { LobbyOperationTimeout = lobbyOperationTimeout.Value }
            : null;
        var platform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            MockDirectory = mockDir,
            LocalSteamId = steamId,
            PlatformOptions = platformOptions,
        });
        platform.Initialize();
        return platform;
    }

    private static void TryDeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
