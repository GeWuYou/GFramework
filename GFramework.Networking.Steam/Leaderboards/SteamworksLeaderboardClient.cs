// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Steamworks;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     生产环境 Steamworks 排行榜客户端实现（基于 <c>SteamUserStats</c> 与 <c>CallResult&lt;T&gt;</c>），
///     内部缓存已解析的排行榜句柄并在平台不可用或超时时返回结构化失败结果而不抛出未捕获异常。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes native Steamworks SteamUserStats CallResult APIs.")]
public sealed class SteamworksLeaderboardClient : ISteamLeaderboardClient
{
    private readonly Func<bool> _availabilityProbe;
    private readonly TimeSpan _operationTimeout;
    private readonly Action<string>? _log;
    private readonly ConcurrentDictionary<string, SteamLeaderboard_t> _handleCache = new(StringComparer.Ordinal);

    /// <summary>
    ///     创建生产环境 Steamworks 排行榜客户端。
    /// </summary>
    /// <param name="availabilityProbe">检测底层 Steamworks 是否已初始化可用的回调。</param>
    /// <param name="operationTimeout">单次异步排行榜操作超时时间（默认 15 秒）。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    public SteamworksLeaderboardClient(
        Func<bool> availabilityProbe,
        TimeSpan? operationTimeout = null,
        Action<string>? log = null)
    {
        _availabilityProbe = availabilityProbe ?? throw new ArgumentNullException(nameof(availabilityProbe));
        _operationTimeout = operationTimeout is { } t && t > TimeSpan.Zero ? t : TimeSpan.FromSeconds(15);
        _log = log;
    }

    /// <inheritdoc />
    public bool IsAvailable => _availabilityProbe();

    /// <summary>清空已缓存的排行榜句柄（通常在平台关闭或重连时调用）。</summary>
    public void ClearCache() => _handleCache.Clear();

    /// <inheritdoc />
    public async Task<SteamLeaderboardUploadResult> UploadScoreAsync(
        SteamLeaderboardUploadRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();

        if (!IsAvailable)
        {
            return new SteamLeaderboardUploadResult(
                false, request.LeaderboardName, request.Score, false, 0, 0, "Steam leaderboard service is unavailable.");
        }

        try
        {
            var handle = await ResolveHandleAsync(
                    request.LeaderboardName,
                    request.CreateIfMissing,
                    request.SortMethod,
                    request.DisplayType,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!handle.HasValue)
            {
                return new SteamLeaderboardUploadResult(
                    false, request.LeaderboardName, request.Score, false, 0, 0,
                    $"Leaderboard '{request.LeaderboardName}' was not found.");
            }

            return await ExecuteUploadAsync(handle.Value, request, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return new SteamLeaderboardUploadResult(
                false, request.LeaderboardName, request.Score, false, 0, 0, "Steam leaderboard upload timed out or was cancelled.");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] UploadScoreAsync('{request.LeaderboardName}') failed: {ex.Message}");
            return new SteamLeaderboardUploadResult(
                false, request.LeaderboardName, request.Score, false, 0, 0, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<SteamLeaderboardQueryResult> QueryEntriesAsync(
        SteamLeaderboardQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();

        if (!IsAvailable)
        {
            return new SteamLeaderboardQueryResult(
                false, request.LeaderboardName, [], 0, "Steam leaderboard service is unavailable.");
        }

        try
        {
            var handle = await ResolveHandleAsync(
                    request.LeaderboardName,
                    createIfMissing: false,
                    SteamLeaderboardSortMethod.Descending,
                    SteamLeaderboardDisplayType.Numeric,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!handle.HasValue)
            {
                return new SteamLeaderboardQueryResult(
                    false, request.LeaderboardName, [], 0, $"Leaderboard '{request.LeaderboardName}' was not found.");
            }

            return await ExecuteQueryAsync(handle.Value, request, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return new SteamLeaderboardQueryResult(
                false, request.LeaderboardName, [], 0, "Steam leaderboard query timed out or was cancelled.");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] QueryEntriesAsync('{request.LeaderboardName}') failed: {ex.Message}");
            return new SteamLeaderboardQueryResult(false, request.LeaderboardName, [], 0, ex.Message);
        }
    }

    private async Task<SteamLeaderboard_t?> ResolveHandleAsync(
        string leaderboardName,
        bool createIfMissing,
        SteamLeaderboardSortMethod sortMethod,
        SteamLeaderboardDisplayType displayType,
        CancellationToken cancellationToken)
    {
        if (_handleCache.TryGetValue(leaderboardName, out var cached))
        {
            return cached;
        }

        var tcs = new TaskCompletionSource<SteamLeaderboard_t?>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var callResult = CallResult<LeaderboardFindResult_t>.Create((payload, ioFailure) =>
        {
            if (ioFailure || payload.m_bLeaderboardFound == 0)
            {
                tcs.TrySetResult(null);
            }
            else
            {
                tcs.TrySetResult(payload.m_hSteamLeaderboard);
            }
        });

        var apiCall = createIfMissing
            ? SteamUserStats.FindOrCreateLeaderboard(leaderboardName, MapSortMethod(sortMethod), MapDisplayType(displayType))
            : SteamUserStats.FindLeaderboard(leaderboardName);
        callResult.Set(apiCall);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_operationTimeout);
        var resolved = await tcs.Task.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        if (resolved.HasValue)
        {
            _handleCache[leaderboardName] = resolved.Value;
        }

        return resolved;
    }

    private async Task<SteamLeaderboardUploadResult> ExecuteUploadAsync(
        SteamLeaderboard_t handle,
        SteamLeaderboardUploadRequest request,
        CancellationToken cancellationToken)
    {
        var tcs = new TaskCompletionSource<SteamLeaderboardUploadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var callResult = CallResult<LeaderboardScoreUploaded_t>.Create((payload, ioFailure) =>
        {
            if (ioFailure || payload.m_bSuccess == 0)
            {
                tcs.TrySetResult(new SteamLeaderboardUploadResult(
                    false, request.LeaderboardName, request.Score, false, 0, 0, "Steamworks rejected leaderboard score upload."));
                return;
            }

            tcs.TrySetResult(new SteamLeaderboardUploadResult(
                Success: true,
                LeaderboardName: request.LeaderboardName,
                Score: payload.m_nScore,
                ScoreChanged: payload.m_bScoreChanged != 0,
                NewGlobalRank: payload.m_nGlobalRankNew,
                PreviousGlobalRank: payload.m_nGlobalRankPrevious));
        });

        var detailsArray = request.Details is { Count: > 0 } ? request.Details.ToArray() : null;
        var apiCall = SteamUserStats.UploadLeaderboardScore(
            handle,
            MapUploadMethod(request.UploadMethod),
            request.Score,
            detailsArray,
            detailsArray?.Length ?? 0);
        callResult.Set(apiCall);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_operationTimeout);
        return await tcs.Task.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
    }

    private async Task<SteamLeaderboardQueryResult> ExecuteQueryAsync(
        SteamLeaderboard_t handle,
        SteamLeaderboardQueryRequest request,
        CancellationToken cancellationToken)
    {
        var tcs = new TaskCompletionSource<SteamLeaderboardQueryResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var callResult = CallResult<LeaderboardScoresDownloaded_t>.Create((payload, ioFailure) =>
        {
            if (ioFailure)
            {
                tcs.TrySetResult(new SteamLeaderboardQueryResult(
                    false, request.LeaderboardName, [], 0, "Steamworks I/O failure while downloading leaderboard entries."));
                return;
            }

            var entries = ReadDownloadedEntries(payload, request.MaxDetailCount);
            var totalCount = SteamUserStats.GetLeaderboardEntryCount(handle);
            tcs.TrySetResult(new SteamLeaderboardQueryResult(true, request.LeaderboardName, entries, totalCount));
        });

        var apiCall = SteamUserStats.DownloadLeaderboardEntries(
            handle,
            MapQueryScope(request.Scope),
            request.RangeStart,
            request.RangeEnd);
        callResult.Set(apiCall);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_operationTimeout);
        return await tcs.Task.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
    }

    private static List<SteamLeaderboardEntry> ReadDownloadedEntries(
        LeaderboardScoresDownloaded_t payload,
        int maxDetailCount)
    {
        var count = Math.Max(0, payload.m_cEntryCount);
        var entries = new List<SteamLeaderboardEntry>(count);
        var detailBuffer = maxDetailCount > 0 ? new int[maxDetailCount] : null;

        for (var i = 0; i < count; i++)
        {
            if (!SteamUserStats.GetDownloadedLeaderboardEntry(
                    payload.m_hSteamLeaderboardEntries,
                    i,
                    out var entry,
                    detailBuffer,
                    maxDetailCount))
            {
                continue;
            }

            var detailCount = Math.Clamp(entry.m_cDetails, 0, maxDetailCount);
            IReadOnlyList<int> details = detailCount > 0 && detailBuffer is not null
                ? detailBuffer.Take(detailCount).ToArray()
                : [];
            var persona = SteamFriends.GetFriendPersonaName(entry.m_steamIDUser) ?? string.Empty;
            entries.Add(new SteamLeaderboardEntry(
                entry.m_steamIDUser.m_SteamID,
                persona,
                entry.m_nGlobalRank,
                entry.m_nScore,
                details));
        }

        return entries;
    }

    private static ELeaderboardSortMethod MapSortMethod(SteamLeaderboardSortMethod sortMethod) => sortMethod switch
    {
        SteamLeaderboardSortMethod.Ascending => ELeaderboardSortMethod.k_ELeaderboardSortMethodAscending,
        _ => ELeaderboardSortMethod.k_ELeaderboardSortMethodDescending,
    };

    private static ELeaderboardDisplayType MapDisplayType(SteamLeaderboardDisplayType displayType) => displayType switch
    {
        SteamLeaderboardDisplayType.TimeSeconds => ELeaderboardDisplayType.k_ELeaderboardDisplayTypeTimeSeconds,
        SteamLeaderboardDisplayType.TimeMilliseconds => ELeaderboardDisplayType.k_ELeaderboardDisplayTypeTimeMilliSeconds,
        _ => ELeaderboardDisplayType.k_ELeaderboardDisplayTypeNumeric,
    };

    private static ELeaderboardUploadScoreMethod MapUploadMethod(SteamLeaderboardUploadMethod method) => method switch
    {
        SteamLeaderboardUploadMethod.ForceUpdate => ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodForceUpdate,
        _ => ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest,
    };

    private static ELeaderboardDataRequest MapQueryScope(SteamLeaderboardQueryScope scope) => scope switch
    {
        SteamLeaderboardQueryScope.GlobalAroundUser => ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobalAroundUser,
        SteamLeaderboardQueryScope.Friends => ELeaderboardDataRequest.k_ELeaderboardDataRequestFriends,
        _ => ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal,
    };
}
