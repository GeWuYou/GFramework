// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Steamworks;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     承载 <see cref="SteamworksUgcClient" /> 的原生 SteamUGC 封送调用、结果解析与句柄生命周期清理辅助方法。
/// </summary>
public sealed partial class SteamworksUgcClient
{
    private async Task<SteamUgcQueryResult> ExecuteQueryItemsCoreAsync(
        PublishedFileId_t[] nativeIds,
        CancellationToken cancellationToken)
    {
        var queryHandle = UGCQueryHandle_t.Invalid;
        try
        {
            return await ExecuteSteamCallAsync<SteamUGCQueryCompleted_t, SteamUgcQueryResult>(
                () =>
                {
                    queryHandle = SteamUGC.CreateQueryUGCDetailsRequest(nativeIds, (uint)nativeIds.Length);
                    return queryHandle == UGCQueryHandle_t.Invalid
                        ? SteamAPICall_t.Invalid
                        : SteamUGC.SendQueryUGCRequest(queryHandle);
                },
                (payload, ioFailure) => ReadQueryCompletedResult(queryHandle, payload, ioFailure),
                unavailableResult: new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Unavailable, UnavailableError),
                invalidCallResult: new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.IoFailure, "Steamworks returned an invalid UGC query handle."),
                cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Timeout, "Steam UGC query timed out.");
        }
        catch (OperationCanceledException)
        {
            return new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Cancelled, "Steam UGC query was cancelled.");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] QueryItemsAsync failed: {ex.Message}");
            return new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.Unknown, ex.Message);
        }
        finally
        {
            ReleaseQueryHandleOnMainThread(queryHandle);
        }
    }

    private async Task<SteamUgcOperationResult> ExecuteSubscriptionCallAsync<TNative>(
        ulong publishedFileId,
        Func<SteamAPICall_t> startNativeCall,
        Func<TNative, EResult> extractResult,
        string operationLabel,
        CancellationToken cancellationToken)
        where TNative : struct
    {
        try
        {
            return await ExecuteSteamCallAsync<TNative, SteamUgcOperationResult>(
                startNativeCall,
                (payload, ioFailure) =>
                {
                    if (ioFailure)
                    {
                        return SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.IoFailure, $"Steamworks I/O failure during {operationLabel}.");
                    }

                    var result = extractResult(payload);
                    return result == EResult.k_EResultOK
                        ? SteamUgcOperationResult.Succeeded(publishedFileId)
                        : SteamUgcOperationResult.Failed(publishedFileId, MapSteamResult(result), $"Steamworks {operationLabel} failed ({result}).");
                },
                unavailableResult: SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unavailable, UnavailableError),
                invalidCallResult: SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.IoFailure, $"Steamworks returned an invalid API call handle for {operationLabel}."),
                cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Timeout, $"Steam UGC {operationLabel} timed out.");
        }
        catch (OperationCanceledException)
        {
            return SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Cancelled, $"Steam UGC {operationLabel} was cancelled.");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] {operationLabel}({publishedFileId.ToString(CultureInfo.InvariantCulture)}) failed: {ex.Message}");
            return SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unknown, ex.Message);
        }
    }

    private async Task<SteamUgcOperationResult> ExecuteDownloadItemCoreAsync(
        ulong publishedFileId,
        bool highPriority,
        CancellationToken cancellationToken)
    {
        var shutdownToken = CaptureShutdownToken();
        using var callTimeoutCts = new CancellationTokenSource(_operationTimeout);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            shutdownToken,
            callTimeoutCts.Token);

        var tcs = new TaskCompletionSource<SteamUgcOperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        Callback<DownloadItemResult_t>? callback = null;
        try
        {
            var (started, boundCallback, immediate) = await _mainThreadDispatcher
                .InvokeAsync(
                    () => TryStartDownloadOnMainThread(publishedFileId, highPriority, tcs),
                    linkedCts.Token)
                .ConfigureAwait(false);
            if (!started || boundCallback is null)
            {
                return immediate;
            }

            callback = boundCallback;
            return await tcs.Task.WaitAsync(linkedCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (callTimeoutCts.IsCancellationRequested &&
                                                 !cancellationToken.IsCancellationRequested &&
                                                 !shutdownToken.IsCancellationRequested)
        {
            return SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Timeout, "Steam UGC download timed out.");
        }
        catch (OperationCanceledException)
        {
            return SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Cancelled, "Steam UGC download was cancelled.");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] DownloadItem({publishedFileId.ToString(CultureInfo.InvariantCulture)}) failed: {ex.Message}");
            return SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unknown, ex.Message);
        }
        finally
        {
            if (callback is not null)
            {
                ReleaseCallback(callback);
            }
        }
    }

    private (bool Started, Callback<DownloadItemResult_t>? Handle, SteamUgcOperationResult Immediate)
        TryStartDownloadOnMainThread(
            ulong publishedFileId,
            bool highPriority,
            TaskCompletionSource<SteamUgcOperationResult> completion)
    {
        if (!IsAvailable)
        {
            return (false, null, SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.Unavailable, UnavailableError));
        }

        var nativeId = new PublishedFileId_t(publishedFileId);
        var state = (SteamUgcItemState)SteamUGC.GetItemState(nativeId);
        if (state.HasFlag(SteamUgcItemState.Installed) && !state.HasFlag(SteamUgcItemState.NeedsUpdate))
        {
            return (false, null, SteamUgcOperationResult.Succeeded(publishedFileId));
        }

        var callback = Callback<DownloadItemResult_t>.Create(payload =>
        {
            if (payload.m_nPublishedFileId.m_PublishedFileId != publishedFileId)
            {
                return;
            }

            var result = payload.m_eResult == EResult.k_EResultOK
                ? SteamUgcOperationResult.Succeeded(publishedFileId)
                : SteamUgcOperationResult.Failed(
                    publishedFileId,
                    MapSteamResult(payload.m_eResult),
                    $"Steamworks DownloadItem failed ({payload.m_eResult}).");
            completion.TrySetResult(result);
        });
        _activeCallbacks.TryAdd(callback, 0);

        if (!SteamUGC.DownloadItem(nativeId, highPriority))
        {
            ReleaseCallback(callback);
            return (false, null, SteamUgcOperationResult.Failed(publishedFileId, SteamUgcFailureKind.IoFailure, "Steamworks rejected DownloadItem request."));
        }

        return (true, callback, default);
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
                throw new TimeoutException("Steam UGC operation timed out.", ex);
            }

            throw;
        }
        finally
        {
            if (handle is not null)
            {
                ReleaseCallback(handle);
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
        _activeCallbacks.TryAdd(callResult, 0);
        callResult.Set(apiCall);
        return (true, callResult, default!);
    }

    private T ExecuteSyncSafely<T>(Func<T> nativeCall, T fallback, string operationLabel)
    {
        try
        {
            return _mainThreadDispatcher.Invoke(
                () => IsAvailable ? nativeCall() : fallback,
                _operationTimeout);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[Steam] {operationLabel} ignored error: {ex.Message}");
            return fallback;
        }
    }

    private static ulong[] ReadSubscribedItemIdsNative(bool includeLocallyDisabled)
    {
        var count = SteamUGC.GetNumSubscribedItems(includeLocallyDisabled);
        if (count == 0)
        {
            return [];
        }

        var buffer = new PublishedFileId_t[count];
        var written = SteamUGC.GetSubscribedItems(buffer, count, includeLocallyDisabled);
        if (written == 0)
        {
            return [];
        }

        var ids = new ulong[Math.Min(written, (uint)buffer.Length)];
        for (var i = 0; i < ids.Length; i++)
        {
            ids[i] = buffer[i].m_PublishedFileId;
        }

        return ids;
    }

    private static (bool Succeeded, SteamUgcItemInstallInfo Info) ReadInstallInfoNative(ulong publishedFileId)
    {
        var nativeId = new PublishedFileId_t(publishedFileId);
        var state = (SteamUgcItemState)SteamUGC.GetItemState(nativeId);
        if (!SteamUGC.GetItemInstallInfo(nativeId, out var sizeOnDisk, out var folder, InstallFolderBufferChars, out var timestamp) ||
            string.IsNullOrWhiteSpace(folder))
        {
            return (false, default);
        }

        DateTimeOffset? updatedAt = timestamp > 0 ? DateTimeOffset.FromUnixTimeSeconds(timestamp) : null;
        return (true, new SteamUgcItemInstallInfo(
            publishedFileId,
            IsInstalled: true,
            folder,
            sizeOnDisk,
            updatedAt,
            state | SteamUgcItemState.Installed));
    }

    private static SteamUgcQueryResult ReadQueryCompletedResult(
        UGCQueryHandle_t queryHandle,
        SteamUGCQueryCompleted_t payload,
        bool ioFailure)
    {
        if (ioFailure)
        {
            return new SteamUgcQueryResult(Success: false, [], SteamUgcFailureKind.IoFailure, "Steamworks I/O failure while querying UGC details.");
        }

        if (payload.m_eResult != EResult.k_EResultOK)
        {
            return new SteamUgcQueryResult(
                Success: false,
                [],
                MapSteamResult(payload.m_eResult),
                $"Steamworks UGC query failed ({payload.m_eResult}).");
        }

        var count = payload.m_unNumResultsReturned;
        var items = new List<SteamUgcItemDetails>((int)Math.Min(count, int.MaxValue));
        for (uint i = 0; i < count; i++)
        {
            if (!SteamUGC.GetQueryUGCResult(queryHandle, i, out var details) ||
                details.m_eResult != EResult.k_EResultOK ||
                details.m_nPublishedFileId == PublishedFileId_t.Invalid)
            {
                continue;
            }

            items.Add(ProjectNativeDetails(details));
        }

        return new SteamUgcQueryResult(Success: true, items, SteamUgcFailureKind.None, ErrorMessage: null);
    }

    private static SteamUgcItemDetails ProjectNativeDetails(SteamUGCDetails_t details)
    {
        var id = details.m_nPublishedFileId.m_PublishedFileId;
        var state = (SteamUgcItemState)SteamUGC.GetItemState(details.m_nPublishedFileId);
        string? installDir = null;
        if (SteamUGC.GetItemInstallInfo(details.m_nPublishedFileId, out _, out var folder, InstallFolderBufferChars, out _) &&
            !string.IsNullOrWhiteSpace(folder))
        {
            installDir = folder;
        }

        return new SteamUgcItemDetails(
            id,
            details.m_rgchTitle ?? string.Empty,
            details.m_rgchDescription ?? string.Empty,
            details.m_ulSteamIDOwner,
            ParseTags(details.m_rgchTags),
            details.m_rtimeCreated > 0 ? DateTimeOffset.FromUnixTimeSeconds(details.m_rtimeCreated) : null,
            details.m_rtimeUpdated > 0 ? DateTimeOffset.FromUnixTimeSeconds(details.m_rtimeUpdated) : null,
            details.m_ulTotalFilesSize,
            state,
            installDir);
    }

    private static string[] ParseTags(string? rawTags)
    {
        if (string.IsNullOrWhiteSpace(rawTags))
        {
            return [];
        }

        return rawTags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static bool TryBuildPublishedFileIdArray(IReadOnlyList<ulong> ids, out PublishedFileId_t[] nativeIds)
    {
        if (ids.Count == 0)
        {
            nativeIds = [];
            return false;
        }

        var result = new List<PublishedFileId_t>(ids.Count);
        var seen = new HashSet<ulong>();
        for (var i = 0; i < ids.Count; i++)
        {
            var id = ids[i];
            if (id == 0)
            {
                nativeIds = [];
                return false;
            }

            if (seen.Add(id))
            {
                result.Add(new PublishedFileId_t(id));
            }
        }

        nativeIds = [.. result];
        return nativeIds.Length > 0;
    }

    private void ReleaseQueryHandleOnMainThread(UGCQueryHandle_t queryHandle)
    {
        if (queryHandle == UGCQueryHandle_t.Invalid)
        {
            return;
        }

        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (IsAvailable)
            {
                _ = SteamUGC.ReleaseQueryUGCRequest(queryHandle);
            }
        });
    }

    private void CancelCallResult<TNative>(CallResult<TNative> callResult)
        where TNative : struct
    {
        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (IsAvailable && _activeCallbacks.ContainsKey(callResult))
            {
                callResult.Cancel();
            }
        });
    }

    private void ReleaseCallback(IDisposable handle)
    {
        _mainThreadDispatcher.InvokeOrEnqueue(() =>
        {
            if (_activeCallbacks.TryRemove(handle, out _))
            {
                handle.Dispose();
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

    private static SteamUgcFailureKind MapSteamResult(EResult result)
    {
        return result switch
        {
            EResult.k_EResultOK => SteamUgcFailureKind.None,
            EResult.k_EResultFileNotFound => SteamUgcFailureKind.NotFound,
            EResult.k_EResultAccessDenied => SteamUgcFailureKind.AccessDenied,
            EResult.k_EResultInvalidParam => SteamUgcFailureKind.InvalidRequest,
            EResult.k_EResultTimeout => SteamUgcFailureKind.Timeout,
            EResult.k_EResultCancelled => SteamUgcFailureKind.Cancelled,
            EResult.k_EResultNoConnection or EResult.k_EResultServiceUnavailable => SteamUgcFailureKind.Unavailable,
            EResult.k_EResultFail or EResult.k_EResultBusy => SteamUgcFailureKind.IoFailure,
            _ => SteamUgcFailureKind.Unknown,
        };
    }
}
