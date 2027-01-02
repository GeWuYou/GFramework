// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     线程安全的纯内存 Steam 排行榜模拟实现，由 <c>LoopbackSteamPlatform</c> 托管并可直接用于自动化测试，
///     完整支持升/降序排名、保留最佳/强制覆盖、全球/周围/好友查询及附加详情裁剪。
/// </summary>
/// <remarks>
///     创建内存排行榜模拟客户端。
/// </remarks>
/// <param name="availabilityProbe">返回当前平台是否可用的委托；为空时默认始终可用。</param>
/// <param name="localSteamIdProvider">返回本地玩家 64 位 SteamID 的委托。</param>
/// <param name="localPersonaNameProvider">返回本地玩家昵称的委托。</param>
public sealed class InMemorySteamLeaderboardClient(
    Func<bool>? availabilityProbe = null,
    Func<ulong>? localSteamIdProvider = null,
    Func<string>? localPersonaNameProvider = null) : ISteamLeaderboardClient
{
    private readonly Lock _gate = new();
    private readonly Func<bool> _availabilityProbe = availabilityProbe ?? (static () => true);
    private readonly Func<ulong> _localSteamIdProvider = localSteamIdProvider ?? (static () => 76561199000000001UL);
    private readonly Func<string> _localPersonaNameProvider = localPersonaNameProvider ?? (static () => "MockPlayer");
    private readonly Dictionary<string, BoardState> _boards = new(StringComparer.Ordinal);
    private readonly HashSet<ulong> _friendSteamIds = [];
    private long _sequence;

    /// <inheritdoc />
    public bool IsAvailable => _availabilityProbe();

    /// <summary>配置用于 <see cref="SteamLeaderboardQueryScope.Friends" /> 查询的模拟好友 SteamID 集合。</summary>
    /// <param name="friendSteamIds">好友 64 位 SteamID 集合。</param>
    public void SetFriendSteamIds(IEnumerable<ulong> friendSteamIds)
    {
        ArgumentNullException.ThrowIfNull(friendSteamIds);
        lock (_gate)
        {
            _friendSteamIds.Clear();
            foreach (var id in friendSteamIds)
            {
                if (id != 0)
                {
                    _friendSteamIds.Add(id);
                }
            }
        }
    }

    /// <summary>预先创建或声明一个具有指定排序与展示方式的排行榜（用于测试 <c>CreateIfMissing = false</c> 场景）。</summary>
    /// <param name="leaderboardName">排行榜名称。</param>
    /// <param name="sortMethod">排序方向。</param>
    /// <param name="displayType">分数展示格式。</param>
    public void EnsureLeaderboard(
        string leaderboardName,
        SteamLeaderboardSortMethod sortMethod = SteamLeaderboardSortMethod.Descending,
        SteamLeaderboardDisplayType displayType = SteamLeaderboardDisplayType.Numeric)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(leaderboardName);
        lock (_gate)
        {
            if (!_boards.ContainsKey(leaderboardName))
            {
                _boards[leaderboardName] = new BoardState(sortMethod, displayType);
            }
        }
    }

    /// <summary>向指定排行榜预置任意玩家的测试成绩条目（排行榜不存在时自动创建）。</summary>
    /// <param name="leaderboardName">排行榜名称。</param>
    /// <param name="steamId">玩家 64 位 SteamID。</param>
    /// <param name="personaName">玩家昵称。</param>
    /// <param name="score">分数。</param>
    /// <param name="details">可选附加整数详情。</param>
    /// <param name="sortMethod">若榜单尚未创建时使用的排序方向。</param>
    public void SeedEntry(
        string leaderboardName,
        ulong steamId,
        string personaName,
        int score,
        IReadOnlyList<int>? details = null,
        SteamLeaderboardSortMethod sortMethod = SteamLeaderboardSortMethod.Descending)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(leaderboardName);
        lock (_gate)
        {
            if (!_boards.TryGetValue(leaderboardName, out var board))
            {
                board = new BoardState(sortMethod, SteamLeaderboardDisplayType.Numeric);
                _boards[leaderboardName] = board;
            }

            board.Records[steamId] = new StoredRecord(
                steamId,
                personaName ?? string.Empty,
                score,
                details is null ? [] : [.. details],
                ++_sequence);
        }
    }

    /// <summary>清空全部内存排行榜与好友配置。</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _boards.Clear();
            _friendSteamIds.Clear();
        }
    }

    /// <inheritdoc />
    public Task<SteamLeaderboardUploadResult> UploadScoreAsync(
        SteamLeaderboardUploadRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<SteamLeaderboardUploadResult>(cancellationToken);
        }

        if (!IsAvailable)
        {
            return Task.FromResult(new SteamLeaderboardUploadResult(
Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0, "Steam leaderboard service is unavailable."));
        }

        lock (_gate)
        {
            return Task.FromResult(UploadScoreUnderLock(request));
        }
    }

    /// <inheritdoc />
    public Task<SteamLeaderboardQueryResult> QueryEntriesAsync(
        SteamLeaderboardQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<SteamLeaderboardQueryResult>(cancellationToken);
        }

        if (!IsAvailable)
        {
            return Task.FromResult(new SteamLeaderboardQueryResult(
                Success: false,
                request.LeaderboardName,
                [],
                0,
                "Steam leaderboard service is unavailable.")
            {
                FailureKind = SteamLeaderboardFailureKind.Unavailable,
            });
        }

        lock (_gate)
        {
            return Task.FromResult(QueryEntriesUnderLock(request));
        }
    }

    private SteamLeaderboardUploadResult UploadScoreUnderLock(SteamLeaderboardUploadRequest request)
    {
        if (!_boards.TryGetValue(request.LeaderboardName, out var board))
        {
            if (!request.CreateIfMissing)
            {
                return new SteamLeaderboardUploadResult(
Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0,
                    $"Leaderboard '{request.LeaderboardName}' was not found.");
            }

            board = new BoardState(request.SortMethod, request.DisplayType);
            _boards[request.LeaderboardName] = board;
        }

        var localId = _localSteamIdProvider();
        var persona = _localPersonaNameProvider() ?? string.Empty;
        var previousRank = FindRank(board, localId);
        var hasPrevious = board.Records.TryGetValue(localId, out var existing);

        var shouldUpdate = request.UploadMethod == SteamLeaderboardUploadMethod.ForceUpdate ||
                           !hasPrevious ||
                           IsBetterScore(board.SortMethod, request.Score, existing!.Score);

        if (shouldUpdate)
        {
            board.Records[localId] = new StoredRecord(
                localId,
                persona,
                request.Score,
                request.Details is null ? [] : [.. request.Details],
                ++_sequence);
        }

        var newRank = FindRank(board, localId);
        return new SteamLeaderboardUploadResult(
            Success: true,
            LeaderboardName: request.LeaderboardName,
            Score: shouldUpdate ? request.Score : existing!.Score,
            ScoreChanged: shouldUpdate,
            NewGlobalRank: newRank,
            PreviousGlobalRank: previousRank);
    }

    private SteamLeaderboardQueryResult QueryEntriesUnderLock(SteamLeaderboardQueryRequest request)
    {
        if (!_boards.TryGetValue(request.LeaderboardName, out var board))
        {
            return new SteamLeaderboardQueryResult(
                Success: false,
                request.LeaderboardName,
                [],
                0,
                $"Leaderboard '{request.LeaderboardName}' was not found.")
            {
                FailureKind = SteamLeaderboardFailureKind.NotFound,
            };
        }

        var ranked = BuildRankedEntries(board, request.MaxDetailCount);
        var selected = SliceByScope(ranked, request, _localSteamIdProvider(), _friendSteamIds);
        return new SteamLeaderboardQueryResult(
            Success: true,
            LeaderboardName: request.LeaderboardName,
            Entries: selected,
            TotalEntryCount: ranked.Count);
    }

    private static List<SteamLeaderboardEntry> SliceByScope(
        List<SteamLeaderboardEntry> ranked,
        SteamLeaderboardQueryRequest request,
        ulong localSteamId,
        HashSet<ulong> friendIds)
    {
        if (ranked.Count == 0)
        {
            return [];
        }

        return request.Scope switch
        {
            SteamLeaderboardQueryScope.Global => SliceGlobal(ranked, request.RangeStart, request.RangeEnd),
            SteamLeaderboardQueryScope.GlobalAroundUser => SliceAroundUser(ranked, localSteamId, request.RangeStart, request.RangeEnd),
            SteamLeaderboardQueryScope.Friends => [.. ranked.Where(entry => entry.SteamId == localSteamId || friendIds.Contains(entry.SteamId))],
            _ => [],
        };
    }

    private static List<SteamLeaderboardEntry> SliceGlobal(List<SteamLeaderboardEntry> ranked, int startRank, int endRank)
    {
        var startIdx = Math.Max(0, startRank - 1);
        var endIdx = Math.Min(ranked.Count - 1, endRank - 1);
        if (startIdx > endIdx)
        {
            return [];
        }

        return ranked.GetRange(startIdx, endIdx - startIdx + 1);
    }

    private static List<SteamLeaderboardEntry> SliceAroundUser(
        List<SteamLeaderboardEntry> ranked,
        ulong localSteamId,
        int offsetStart,
        int offsetEnd)
    {
        var userIdx = ranked.FindIndex(entry => entry.SteamId == localSteamId);
        if (userIdx < 0)
        {
            return [];
        }

        var startIdx = Math.Clamp(userIdx + offsetStart, 0, ranked.Count - 1);
        var endIdx = Math.Clamp(userIdx + offsetEnd, 0, ranked.Count - 1);
        if (startIdx > endIdx)
        {
            return [];
        }

        return ranked.GetRange(startIdx, endIdx - startIdx + 1);
    }

    private static List<SteamLeaderboardEntry> BuildRankedEntries(BoardState board, int maxDetailCount)
    {
        var ordered = board.SortMethod == SteamLeaderboardSortMethod.Ascending
            ? board.Records.Values.OrderBy(static r => r.Score).ThenBy(static r => r.OrderSequence)
            : board.Records.Values.OrderByDescending(static r => r.Score).ThenBy(static r => r.OrderSequence);

        var result = new List<SteamLeaderboardEntry>(board.Records.Count);
        var rank = 1;
        foreach (var record in ordered)
        {
            IReadOnlyList<int> details = maxDetailCount <= 0 || record.Details.Count == 0
                ? []
                : record.Details.Count <= maxDetailCount
                    ? record.Details
                    : [.. record.Details.Take(maxDetailCount)];
            result.Add(new SteamLeaderboardEntry(record.SteamId, record.PersonaName, rank++, record.Score, details));
        }

        return result;
    }

    private static int FindRank(BoardState board, ulong steamId)
    {
        if (!board.Records.ContainsKey(steamId))
        {
            return 0;
        }

        var ordered = board.SortMethod == SteamLeaderboardSortMethod.Ascending
            ? board.Records.Values.OrderBy(static r => r.Score).ThenBy(static r => r.OrderSequence)
            : board.Records.Values.OrderByDescending(static r => r.Score).ThenBy(static r => r.OrderSequence);

        var rank = 1;
        foreach (var record in ordered)
        {
            if (record.SteamId == steamId)
            {
                return rank;
            }

            rank++;
        }

        return 0;
    }

    private static bool IsBetterScore(SteamLeaderboardSortMethod sortMethod, int candidate, int existing)
    {
        return sortMethod == SteamLeaderboardSortMethod.Ascending
            ? candidate < existing
            : candidate > existing;
    }

    private sealed class BoardState(SteamLeaderboardSortMethod sortMethod, SteamLeaderboardDisplayType displayType)
    {
        public SteamLeaderboardSortMethod SortMethod { get; } = sortMethod;

        public SteamLeaderboardDisplayType DisplayType { get; } = displayType;

        public Dictionary<ulong, StoredRecord> Records { get; } = [];
    }

    private sealed record StoredRecord(
        ulong SteamId,
        string PersonaName,
        int Score,
        IReadOnlyList<int> Details,
        long OrderSequence);
}
