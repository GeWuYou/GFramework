// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;
using Steamworks;

namespace GFramework.Networking.Steam.Leaderboards;

/// <summary>
///     生产环境 Steamworks 排行榜客户端实现（基于 <c>SteamUserStats</c> 与 <c>CallResult&lt;T&gt;</c>），
///     内部缓存已解析的排行榜句柄，通过 <see cref="SteamMainThreadDispatcher" /> 保证全部原生 Steamworks API
///     与 <c>CallResult&lt;T&gt;</c> 生命周期调用在主线程执行，并在平台不可用、返回无效调用句柄或超时时返回结构化失败结果。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes native Steamworks SteamUserStats CallResult APIs.")]
public sealed class SteamworksLeaderboardClient : ISteamLeaderboardClient
{
    private readonly Func<bool> _availabilityProbe;
    private readonly TimeSpan _operationTimeout;
    private readonly Action<string>? _log;
    private readonly SteamMainThreadDispatcher _mainThreadDispatcher;
    private readonly ConcurrentDictionary<string, SteamLeaderboard_t> _handleCache = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<IDisposable, byte> _activeCallResults = new();
    private readonly Lock _shutdownSync = new();
    private CancellationTokenSource _shutdownCts = new();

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
        : this(availabilityProbe, operationTimeout, log, mainThreadDispatcher: null)
    {
    }

    /// <summary>
    ///     使用指定主线程调度器创建生产环境 Steamworks 排行榜客户端。
    /// </summary>
    /// <param name="availabilityProbe">检测底层 Steamworks 是否已初始化可用的回调。</param>
    /// <param name="operationTimeout">单次异步排行榜操作超时时间（默认 15 秒）。</param>
    /// <param name="log">可选诊断日志输出回调。</param>
    /// <param name="mainThreadDispatcher">与所属平台共享的 Steam 主线程亲和性调度器。</param>
    internal SteamworksLeaderboardClient(
        Func<bool> availabilityProbe,
        TimeSpan? operationTimeout,
        Action<string>? log,
        SteamMainThreadDispatcher? mainThreadDispatcher)
    {
        _availabilityProbe = availabilityProbe ?? throw new ArgumentNullException(nameof(availabilityProbe));
        _operationTimeout = operationTimeout is { } t && t > TimeSpan.Zero ? t : TimeSpan.FromSeconds(15);
        _log = log;
        _mainThreadDispatcher = mainThreadDispatcher ?? new SteamMainThreadDispatcher();
    }

    /// <inheritdoc />
    public bool IsAvailable => _availabilityProbe();

    /// <summary>获取当前仍在追踪中的活跃排行榜 <c>CallResult</c> 句柄数量（供单元测试验证关闭清理契约）。</summary>
    internal int ActiveCallResultCount => _activeCallResults.Count;

    /// <summary>获取当前缓存的排行榜句柄数量（供单元测试验证关闭清理契约）。</summary>
    internal int CachedHandleCount => _handleCache.Count;

    /// <summary>清空已缓存的排行榜句柄（通常在平台关闭或重连时调用）。</summary>
    public void ClearCache() => _handleCache.Clear();

    /// <summary>
    ///     在平台关闭阶段取消在途排行榜等待、释放全部已追踪的 <c>CallResult</c> 句柄并清空句柄缓存。
    /// </summary>
    internal void Shutdown()
    {
        CancellationTokenSource previousCts;
        lock (_shutdownSync)
        {
            previousCts = _shutdownCts;
            _shutdownCts = new CancellationTokenSource();
        }

        try
        {
            previousCts.Cancel();
        }
        finally
        {
            previousCts.Dispose();
        }

        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            foreach (var callResult in _activeCallResults.Keys.ToArray())
            {
                if (_activeCallResults.TryRemove(callResult, out _))
                {
                    callResult.Dispose();
                }
            }
        });

        ClearCache();
    }

    /// <summary>在单元测试中向句柄缓存写入模拟句柄以验证关闭清理。</summary>
    /// <param name="leaderboardName">排行榜名称。</param>
    /// <param name="handle">模拟排行榜句柄。</param>
    internal void SeedHandleForTesting(string leaderboardName, SteamLeaderboard_t handle)
    {
        _handleCache[leaderboardName] = handle;
    }

    /// <summary>在单元测试中追踪一个待释放的异步调用句柄。</summary>
    /// <param name="callResult">待追踪的句柄对象。</param>
    internal void TrackCallResultForTesting(IDisposable callResult)
    {
        ArgumentNullException.ThrowIfNull(callResult);
        _activeCallResults.TryAdd(callResult, 0);
    }

    /// <summary>
    ///     可测试的主线程封送与无效句柄即时拒绝辅助入口：验证后台线程发起的调用经由
    ///     <see cref="SteamMainThreadDispatcher" /> 回到主线程创建、判定 <see cref="SteamAPICall_t.Invalid" /> 并安全释放句柄。
    /// </summary>
    /// <typeparam name="TResult">操作结果类型。</typeparam>
    /// <param name="startCall">在 Steam 主线程调用并返回原生调用句柄的委托。</param>
    /// <param name="bindCall">当调用句柄有效时在主线程创建并绑定可释放句柄与完成任务的委托。</param>
    /// <param name="unavailableResult">平台不可用时返回的结构化结果。</param>
    /// <param name="invalidCallResult">返回 <see cref="SteamAPICall_t.Invalid" /> 时立即返回的结构化结果。</param>
    /// <param name="cancellationToken">外部取消令牌。</param>
    /// <returns>异步结果任务。</returns>
    internal async Task<TResult> ExecuteMarshaledOperationAsync<TResult>(
        Func<SteamAPICall_t> startCall,
        Func<SteamAPICall_t, (IDisposable Handle, Task<TResult> Completion)> bindCall,
        TResult unavailableResult,
        TResult invalidCallResult,
        CancellationToken cancellationToken = default)
    {
        var shutdownToken = CaptureShutdownToken();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdownToken);
        timeoutCts.CancelAfter(_operationTimeout);

        var (started, handle, completion, immediate) = await _mainThreadDispatcher.InvokeAsync<(bool Started, IDisposable? Handle, Task<TResult>? Completion, TResult Immediate)>(
            () =>
            {
                if (!IsAvailable)
                {
                    return (false, null, null, unavailableResult);
                }

                var apiCall = startCall();
                if (apiCall == SteamAPICall_t.Invalid)
                {
                    return (false, null, null, invalidCallResult);
                }

                var (boundHandle, boundCompletion) = bindCall(apiCall);
                _activeCallResults.TryAdd(boundHandle, 0);
                return (true, boundHandle, boundCompletion, default!);
            },
            timeoutCts.Token).ConfigureAwait(false);

        if (!started || handle is null || completion is null)
        {
            return immediate;
        }

        try
        {
            return await completion.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        finally
        {
            ReleaseCallResult(handle);
        }
    }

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
                Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0, "Steam leaderboard service is unavailable.");
        }

        try
        {
            var (handle, _) = await ResolveHandleAsync(
                    request.LeaderboardName,
                    request.CreateIfMissing,
                    request.SortMethod,
                    request.DisplayType,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!handle.HasValue)
            {
                return new SteamLeaderboardUploadResult(
                    Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0,
                    $"Leaderboard '{request.LeaderboardName}' was not found.");
            }

            return await ExecuteUploadAsync(handle.Value, request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            return new SteamLeaderboardUploadResult(
                Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0, "Steam leaderboard upload timed out or was cancelled.");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] UploadScoreAsync('{request.LeaderboardName}') failed: {ex.Message}");
            return new SteamLeaderboardUploadResult(
                Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0, ex.Message);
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
            return CreateQueryFailure(
                request.LeaderboardName,
                SteamLeaderboardFailureKind.Unavailable,
                "Steam leaderboard service is unavailable.");
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return CreateQueryFailure(
                request.LeaderboardName,
                SteamLeaderboardFailureKind.Cancelled,
                "Steam leaderboard query was cancelled.");
        }

        try
        {
            var (handle, failureKind) = await ResolveHandleAsync(
                    request.LeaderboardName,
                    createIfMissing: false,
                    SteamLeaderboardSortMethod.Descending,
                    SteamLeaderboardDisplayType.Numeric,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!handle.HasValue)
            {
                return CreateHandleResolutionFailure(request.LeaderboardName, failureKind);
            }

            return await ExecuteQueryAsync(handle.Value, request, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return CreateQueryFailure(
                request.LeaderboardName,
                SteamLeaderboardFailureKind.Timeout,
                "Steam leaderboard query timed out.");
        }
        catch (OperationCanceledException)
        {
            return CreateQueryFailure(
                request.LeaderboardName,
                SteamLeaderboardFailureKind.Cancelled,
                "Steam leaderboard query was cancelled.");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] QueryEntriesAsync('{request.LeaderboardName}') failed: {ex.Message}");
            return CreateQueryFailure(request.LeaderboardName, SteamLeaderboardFailureKind.Unknown, ex.Message);
        }
    }

    private static SteamLeaderboardQueryResult CreateHandleResolutionFailure(
        string leaderboardName,
        SteamLeaderboardFailureKind failureKind)
    {
        var failureMessage = failureKind switch
        {
            SteamLeaderboardFailureKind.Unavailable => "Steam leaderboard service is unavailable.",
            SteamLeaderboardFailureKind.IoFailure => "Steamworks I/O failure while resolving leaderboard handle.",
            _ => $"Leaderboard '{leaderboardName}' was not found.",
        };
        return CreateQueryFailure(leaderboardName, failureKind, failureMessage);
    }

    private static SteamLeaderboardQueryResult CreateQueryFailure(
        string leaderboardName,
        SteamLeaderboardFailureKind failureKind,
        string errorMessage)
    {
        return new SteamLeaderboardQueryResult(
            Success: false,
            leaderboardName,
            [],
            0,
            errorMessage)
        {
            FailureKind = failureKind,
        };
    }

    private async Task<(SteamLeaderboard_t? Handle, SteamLeaderboardFailureKind FailureKind)> ResolveHandleAsync(
        string leaderboardName,
        bool createIfMissing,
        SteamLeaderboardSortMethod sortMethod,
        SteamLeaderboardDisplayType displayType,
        CancellationToken cancellationToken)
    {
        if (_handleCache.TryGetValue(leaderboardName, out var cached))
        {
            return (cached, SteamLeaderboardFailureKind.None);
        }

        var resolved = await ExecuteSteamCallAsync<LeaderboardFindResult_t, (SteamLeaderboard_t? Handle, SteamLeaderboardFailureKind FailureKind)>(
            () => createIfMissing
                ? SteamUserStats.FindOrCreateLeaderboard(leaderboardName, MapSortMethod(sortMethod), MapDisplayType(displayType))
                : SteamUserStats.FindLeaderboard(leaderboardName),
            static (payload, ioFailure) =>
            {
                if (ioFailure)
                {
                    return (null, SteamLeaderboardFailureKind.IoFailure);
                }

                return payload.m_bLeaderboardFound == 0
                    ? (null, SteamLeaderboardFailureKind.NotFound)
                    : (payload.m_hSteamLeaderboard, SteamLeaderboardFailureKind.None);
            },
            unavailableResult: (null, SteamLeaderboardFailureKind.Unavailable),
            invalidCallResult: (null, SteamLeaderboardFailureKind.IoFailure),
            cancellationToken).ConfigureAwait(false);

        if (resolved.Handle.HasValue)
        {
            _handleCache[leaderboardName] = resolved.Handle.Value;
        }

        return resolved;
    }

    private Task<SteamLeaderboardUploadResult> ExecuteUploadAsync(
        SteamLeaderboard_t handle,
        SteamLeaderboardUploadRequest request,
        CancellationToken cancellationToken)
    {
        var detailsArray = request.Details is { Count: > 0 } ? request.Details.ToArray() : null;
        return ExecuteSteamCallAsync<LeaderboardScoreUploaded_t, SteamLeaderboardUploadResult>(
            () => SteamUserStats.UploadLeaderboardScore(
                handle,
                MapUploadMethod(request.UploadMethod),
                request.Score,
                detailsArray,
                detailsArray?.Length ?? 0),
            (payload, ioFailure) =>
            {
                if (ioFailure || payload.m_bSuccess == 0)
                {
                    return new SteamLeaderboardUploadResult(
                        Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0, "Steamworks rejected leaderboard score upload.");
                }

                return new SteamLeaderboardUploadResult(
                    Success: true,
                    LeaderboardName: request.LeaderboardName,
                    Score: payload.m_nScore,
                    ScoreChanged: payload.m_bScoreChanged != 0,
                    NewGlobalRank: payload.m_nGlobalRankNew,
                    PreviousGlobalRank: payload.m_nGlobalRankPrevious);
            },
            unavailableResult: new SteamLeaderboardUploadResult(
                Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0, "Steam leaderboard service is unavailable."),
            invalidCallResult: new SteamLeaderboardUploadResult(
                Success: false, request.LeaderboardName, request.Score, ScoreChanged: false, 0, 0, "Steamworks returned an invalid API call handle for leaderboard upload."),
            cancellationToken);
    }

    private Task<SteamLeaderboardQueryResult> ExecuteQueryAsync(
        SteamLeaderboard_t handle,
        SteamLeaderboardQueryRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteSteamCallAsync<LeaderboardScoresDownloaded_t, SteamLeaderboardQueryResult>(
            () => SteamUserStats.DownloadLeaderboardEntries(
                handle,
                MapQueryScope(request.Scope),
                request.RangeStart,
                request.RangeEnd),
            (payload, ioFailure) =>
            {
                if (ioFailure)
                {
                    return new SteamLeaderboardQueryResult(
                        Success: false,
                        request.LeaderboardName,
                        [],
                        0,
                        "Steamworks I/O failure while downloading leaderboard entries.")
                    {
                        FailureKind = SteamLeaderboardFailureKind.IoFailure,
                    };
                }

                var entries = ReadDownloadedEntries(payload, request.MaxDetailCount);
                var totalCount = SteamUserStats.GetLeaderboardEntryCount(handle);
                return new SteamLeaderboardQueryResult(Success: true, request.LeaderboardName, entries, totalCount);
            },
            unavailableResult: new SteamLeaderboardQueryResult(
                Success: false,
                request.LeaderboardName,
                [],
                0,
                "Steam leaderboard service is unavailable.")
            {
                FailureKind = SteamLeaderboardFailureKind.Unavailable,
            },
            invalidCallResult: new SteamLeaderboardQueryResult(
                Success: false,
                request.LeaderboardName,
                [],
                0,
                "Steamworks returned an invalid API call handle for leaderboard query.")
            {
                FailureKind = SteamLeaderboardFailureKind.IoFailure,
            },
            cancellationToken);
    }

    private async Task<TResult> ExecuteSteamCallAsync<TNative, TResult>(
        Func<SteamAPICall_t> invokeNative,
        Func<TNative, bool, TResult> onCompleted,
        TResult unavailableResult,
        TResult invalidCallResult,
        CancellationToken cancellationToken)
        where TNative : struct
    {
        var shutdownToken = CaptureShutdownToken();
        using var callTimeoutCts = new CancellationTokenSource(_operationTimeout);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            shutdownToken,
            callTimeoutCts.Token);

        var tcs = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        CallResult<TNative>? handle = null;
        try
        {
            // 将全部 SteamUserStats 原生调用与 CallResult.Create/Set 封送回 Steam 主线程，避免 ConfigureAwait(false) 后在线程池调用原生接口。
            var (started, boundHandle, immediate) = await _mainThreadDispatcher
                .InvokeAsync(
                    () => TryStartSteamCall(invokeNative, onCompleted, unavailableResult, invalidCallResult, tcs),
                    linkedCts.Token)
                .ConfigureAwait(false);
            if (!started || boundHandle is null)
            {
                return immediate;
            }

            handle = boundHandle;
            return await tcs.Task.WaitAsync(linkedCts.Token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (handle is not null)
            {
                CancelCallResult(handle);
            }

            if (ex is OperationCanceledException &&
                callTimeoutCts.IsCancellationRequested &&
                !cancellationToken.IsCancellationRequested &&
                !shutdownToken.IsCancellationRequested)
            {
                throw new TimeoutException("Steam leaderboard operation timed out.", ex);
            }

            throw;
        }
        finally
        {
            if (handle is not null)
            {
                ReleaseCallResult(handle);
            }
        }
    }

    private (bool Started, CallResult<TNative>? Handle, TResult Immediate) TryStartSteamCall<TNative, TResult>(
        Func<SteamAPICall_t> invokeNative,
        Func<TNative, bool, TResult> onCompleted,
        TResult unavailableResult,
        TResult invalidCallResult,
        TaskCompletionSource<TResult> completion)
        where TNative : struct
    {
        if (!IsAvailable)
        {
            return (false, null, unavailableResult);
        }

        var apiCall = invokeNative();
        if (apiCall == SteamAPICall_t.Invalid)
        {
            return (false, null, invalidCallResult);
        }

        var callResult = CallResult<TNative>.Create((payload, ioFailure) =>
        {
            try
            {
                completion.TrySetResult(onCompleted(payload, ioFailure));
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });
        _activeCallResults.TryAdd(callResult, 0);
        callResult.Set(apiCall);
        return (true, callResult, default!);
    }

    private void CancelCallResult<TNative>(CallResult<TNative> callResult)
        where TNative : struct
    {
        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (IsAvailable && _activeCallResults.ContainsKey(callResult))
            {
                callResult.Cancel();
            }
        });
    }

    private void ReleaseCallResult(IDisposable callResult)
    {
        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (_activeCallResults.TryRemove(callResult, out _))
            {
                callResult.Dispose();
            }
        });
    }

    private CancellationToken CaptureShutdownToken()
    {
        lock (_shutdownSync)
        {
            return _shutdownCts.Token;
        }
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
