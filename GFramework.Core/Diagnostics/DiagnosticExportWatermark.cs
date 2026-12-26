// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     线程安全的单调诊断包导出水位游标管理器：
///     在并发或连续导出场景下分配严格递增的导出序号，并在导出成功后单调推进告警、卡顿、事件与引擎日志字节偏移水位。
/// </summary>
/// <remarks>
///     线程安全契约：所有公开方法均受内部互斥锁保护；<see cref="Commit" /> 忽略过期序号（<c>exportIndex &lt; _lastCommittedExportIndex</c>），
///     确保乱序完成的后台导出任务不会倒退已提交的水位游标。
/// </remarks>
public sealed class DiagnosticExportWatermark
{
#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    private int _reservedExportIndex;
    private int _committedExportIndex;
    private DateTime? _lastExportedUtc;
    private long _lastAlertSequence;
    private long _lastHitchSequence;
    private long _lastEventSequence;
    private long _lastEngineLogByteOffset;

    /// <summary>
    ///     捕获当前已提交的水位游标只读快照。
    /// </summary>
    /// <returns>当前水位游标快照。</returns>
    public DiagnosticExportWatermarkSnapshot Capture()
    {
        lock (_sync)
        {
            return CreateSnapshotLocked();
        }
    }

    /// <summary>
    ///     为即将执行的新一次诊断导出预分配下一个单调递增导出序号，并返回导出前的已提交水位快照。
    /// </summary>
    /// <returns>包含新分配导出序号与上次已提交水位快照的元组。</returns>
    public (int NextExportIndex, DiagnosticExportWatermarkSnapshot PreviousWatermark) ReserveNextExport()
    {
        lock (_sync)
        {
            var previous = CreateSnapshotLocked();
            _reservedExportIndex++;
            return (_reservedExportIndex, previous);
        }
    }

    /// <summary>
    ///     在导出写盘成功后提交本次已覆盖的水位边界；若已有更新序号的导出先一步提交，则忽略该过期提交以防止水位倒退。
    /// </summary>
    /// <param name="exportIndex">由 <see cref="ReserveNextExport" /> 分配的导出序号。</param>
    /// <param name="exportedUtc">本次导出的 UTC 时间。</param>
    /// <param name="lastAlertSequence">本次已覆盖的告警序列号或计数。</param>
    /// <param name="lastHitchSequence">本次已覆盖的卡顿样本序列号。</param>
    /// <param name="lastEventSequence">本次已覆盖的诊断事件序列号。</param>
    /// <param name="engineLogByteOffset">本次已读取的引擎活动日志字节偏移量。</param>
    /// <returns>水位已更新返回 <see langword="true" />；过期序号被忽略返回 <see langword="false" />。</returns>
    public bool Commit(
        int exportIndex,
        DateTime exportedUtc,
        long lastAlertSequence,
        long lastHitchSequence,
        long lastEventSequence,
        long engineLogByteOffset)
    {
        lock (_sync)
        {
            if (exportIndex < _committedExportIndex)
            {
                return false;
            }

            _committedExportIndex = exportIndex;
            _lastExportedUtc = exportedUtc.ToUniversalTime();
            _lastAlertSequence = Math.Max(_lastAlertSequence, lastAlertSequence);
            _lastHitchSequence = Math.Max(_lastHitchSequence, lastHitchSequence);
            _lastEventSequence = Math.Max(_lastEventSequence, lastEventSequence);
            _lastEngineLogByteOffset = Math.Max(0L, engineLogByteOffset);
            return true;
        }
    }

    /// <summary>
    ///     将导出序号与全部增量水位重置为初始状态。
    /// </summary>
    public void Reset()
    {
        lock (_sync)
        {
            _reservedExportIndex = 0;
            _committedExportIndex = 0;
            _lastExportedUtc = null;
            _lastAlertSequence = 0;
            _lastHitchSequence = 0;
            _lastEventSequence = 0;
            _lastEngineLogByteOffset = 0;
        }
    }

    private DiagnosticExportWatermarkSnapshot CreateSnapshotLocked()
    {
        return new DiagnosticExportWatermarkSnapshot(
            _committedExportIndex,
            _lastExportedUtc,
            _lastAlertSequence,
            _lastHitchSequence,
            _lastEventSequence,
            _lastEngineLogByteOffset);
    }
}
