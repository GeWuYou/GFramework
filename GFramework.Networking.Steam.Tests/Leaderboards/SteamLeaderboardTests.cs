// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Leaderboards;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using NUnit.Framework;
using Steamworks;

namespace GFramework.Networking.Steam.Tests.Leaderboards;

/// <summary>
///     验证 <see cref="ISteamLeaderboardClient" />、<see cref="InMemorySteamLeaderboardClient" />、
///     <see cref="LoopbackSteamPlatform" /> 与 <see cref="NullSteamPlatform" /> 的排行榜上传与查询行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SteamLeaderboardTests
{
    /// <summary>验证回环平台初始化前拒绝上传、初始化后支持 KeepBest 与降序排名。</summary>
    [Test]
    public async Task LoopbackPlatformLeaderboards_Should_RespectAvailabilityAndKeepBest()
    {
        using var platform = CreateInitializedPlatformWithSeededBoard(initialize: false);

        var unavailable = await platform.Leaderboards.UploadScoreAsync(
            new SteamLeaderboardUploadRequest("daily_score", 500, CreateIfMissing: true));
        Assert.That(unavailable.Success, Is.False);

        platform.Initialize();
        Assert.That(platform.Leaderboards.IsAvailable, Is.True);

        var firstUpload = await platform.Leaderboards.UploadScoreAsync(
            new SteamLeaderboardUploadRequest("daily_score", 950, SteamLeaderboardUploadMethod.KeepBest, [1, 2, 3]));
        Assert.Multiple(() =>
        {
            Assert.That(firstUpload.Success, Is.True);
            Assert.That(firstUpload.ScoreChanged, Is.True);
            Assert.That(firstUpload.NewGlobalRank, Is.EqualTo(2));
            Assert.That(firstUpload.PreviousGlobalRank, Is.EqualTo(0));
        });

        var worseUpload = await platform.Leaderboards.UploadScoreAsync(
            new SteamLeaderboardUploadRequest("daily_score", 600, SteamLeaderboardUploadMethod.KeepBest));
        Assert.Multiple(() =>
        {
            Assert.That(worseUpload.Success, Is.True);
            Assert.That(worseUpload.ScoreChanged, Is.False);
            Assert.That(worseUpload.Score, Is.EqualTo(950));
        });
    }

    /// <summary>验证全球榜、玩家周围榜、好友榜查询及详情数量上限裁剪。</summary>
    [Test]
    public async Task LoopbackPlatformLeaderboards_Should_QueryGlobalAroundUserAndFriendsScopes()
    {
        using var platform = CreateInitializedPlatformWithSeededBoard(initialize: true);
        _ = await platform.Leaderboards.UploadScoreAsync(
            new SteamLeaderboardUploadRequest("daily_score", 950, SteamLeaderboardUploadMethod.KeepBest, [1, 2, 3]));

        var global = await platform.Leaderboards.QueryEntriesAsync(
            new SteamLeaderboardQueryRequest("daily_score", SteamLeaderboardQueryScope.Global, 1, 2, MaxDetailCount: 2));
        Assert.Multiple(() =>
        {
            Assert.That(global.Success, Is.True);
            Assert.That(global.TotalEntryCount, Is.EqualTo(4));
            Assert.That(global.Entries, Has.Count.EqualTo(2));
            Assert.That(global.Entries[0].PersonaName, Is.EqualTo("Alice"));
            Assert.That(global.Entries[0].Details, Is.EqualTo([10, 20]));
            Assert.That(global.Entries[1].PersonaName, Is.EqualTo("LocalHero"));
            Assert.That(global.Entries[1].GlobalRank, Is.EqualTo(2));
        });

        var around = await platform.Leaderboards.QueryEntriesAsync(
            new SteamLeaderboardQueryRequest("daily_score", SteamLeaderboardQueryScope.GlobalAroundUser, -1, 1));
        Assert.That(around.Entries, Has.Count.EqualTo(3));

        var friends = await platform.Leaderboards.QueryEntriesAsync(
            new SteamLeaderboardQueryRequest("daily_score", SteamLeaderboardQueryScope.Friends, 1, 10));
        Assert.That(friends.Entries, Has.Count.EqualTo(2));
        Assert.That(friends.Entries[0].PersonaName, Is.EqualTo("LocalHero"));
        Assert.That(friends.Entries[1].PersonaName, Is.EqualTo("Bob"));
    }

    /// <summary>验证升序竞速榜与 NullSteamPlatform 的空操作退化行为。</summary>
    [Test]
    public async Task AscendingBoardAndNullPlatform_Should_BehaveAsDocumented()
    {
        var mock = new InMemorySteamLeaderboardClient();
        mock.SeedEntry("speedrun_ms", 200UL, "Fast", 12_000, sortMethod: SteamLeaderboardSortMethod.Ascending);
        var upload = await mock.UploadScoreAsync(new SteamLeaderboardUploadRequest(
            "speedrun_ms",
            10_500,
            SteamLeaderboardUploadMethod.KeepBest,
            SortMethod: SteamLeaderboardSortMethod.Ascending,
            DisplayType: SteamLeaderboardDisplayType.TimeMilliseconds));

        Assert.That(upload.Success, Is.True);
        Assert.That(upload.NewGlobalRank, Is.EqualTo(1));

        using var nullPlatform = new NullSteamPlatform();
        Assert.That(nullPlatform.Leaderboards.IsAvailable, Is.False);
        var nullResult = await nullPlatform.Leaderboards.QueryEntriesAsync(new SteamLeaderboardQueryRequest("speedrun_ms"));
        Assert.That(nullResult.Success, Is.False);
    }

    /// <summary>
    ///     验证 <see cref="SteamworksLeaderboardClient" /> 对 <see cref="SteamAPICall_t.Invalid" /> 立即失败而不等待 15 秒超时，
    ///     且后台线程调用的原生启动、句柄绑定与释放均经由 <see cref="SteamMainThreadDispatcher" /> 回到主线程执行。
    /// </summary>
    [Test]
    public void SteamworksLeaderboardClient_ShouldRejectInvalidApiCallImmediatelyAndMarshalToMainThread()
    {
        var dispatcher = new SteamMainThreadDispatcher();
        var ownerThreadId = Environment.CurrentManagedThreadId;
        dispatcher.BindCurrentThread();
        var client = new SteamworksLeaderboardClient(
            static () => true,
            operationTimeout: TimeSpan.FromSeconds(15),
            log: null,
            mainThreadDispatcher: dispatcher);

        var stopwatch = Stopwatch.StartNew();
        var invalidResult = client.ExecuteMarshaledOperationAsync(
            static () => SteamAPICall_t.Invalid,
            static _ => throw new AssertionException("Bind should not run for SteamAPICall_t.Invalid."),
            unavailableResult: "unavailable",
            invalidCallResult: "invalid-call").GetAwaiter().GetResult();
        stopwatch.Stop();

        var startThreadId = 0;
        var bindThreadId = 0;
        var disposeThreadId = 0;
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        var bgOperation = Task.Run(() => client.ExecuteMarshaledOperationAsync(
            () =>
            {
                startThreadId = Environment.CurrentManagedThreadId;
                return new SteamAPICall_t(12345UL);
            },
            _ =>
            {
                bindThreadId = Environment.CurrentManagedThreadId;
                return (new CallbackDisposable(() => disposeThreadId = Environment.CurrentManagedThreadId), completion.Task);
            },
            unavailableResult: "unavailable",
            invalidCallResult: "invalid-call"));

        // 保持在已绑定的主线程上等待入队并排空，避免 async await 切换到其他线程池线程。
        Assert.That(SpinWait.SpinUntil(() => dispatcher.PendingActionCount > 0, TimeSpan.FromSeconds(3)), Is.True);
        dispatcher.Drain();
        Assert.That(client.ActiveCallResultCount, Is.EqualTo(1));

        completion.SetResult("ok");
        var okResult = bgOperation.GetAwaiter().GetResult();
        Assert.That(SpinWait.SpinUntil(() => dispatcher.PendingActionCount > 0 || disposeThreadId != 0, TimeSpan.FromSeconds(3)), Is.True);
        dispatcher.Drain();

        Assert.Multiple(() =>
        {
            Assert.That(invalidResult, Is.EqualTo("invalid-call"));
            Assert.That(stopwatch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(2)));
            Assert.That(okResult, Is.EqualTo("ok"));
            Assert.That(startThreadId, Is.EqualTo(ownerThreadId));
            Assert.That(bindThreadId, Is.EqualTo(ownerThreadId));
            Assert.That(disposeThreadId, Is.EqualTo(ownerThreadId));
            Assert.That(client.ActiveCallResultCount, Is.Zero);
        });
    }

    private sealed class CallbackDisposable(Action onDispose) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => onDispose();
    }

    private static LoopbackSteamPlatform CreateInitializedPlatformWithSeededBoard(bool initialize)
    {
        var platform = new LoopbackSteamPlatform(new LoopbackSteamOptions
        {
            LocalSteamId = 76561199000000100UL,
            PersonaName = "LocalHero",
        });
        if (initialize)
        {
            platform.Initialize();
        }

        platform.MockLeaderboards.SeedEntry("daily_score", 76561199000000001UL, "Alice", 1200, [10, 20, 30]);
        platform.MockLeaderboards.SeedEntry("daily_score", 76561199000000002UL, "Bob", 800, [5]);
        platform.MockLeaderboards.SeedEntry("daily_score", 76561199000000003UL, "Charlie", 400);
        platform.MockLeaderboards.SetFriendSteamIds([76561199000000002UL]);
        return platform;
    }
}
