// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管单帧最大优先级音效去重器：支持显式 <see cref="BeginFrame" />/<see cref="EndFrame" /> 批处理去重
///     （同一音效在单帧内仅保留最高优先级请求，同优先级下取更高分贝增益）以及可选毫秒滑动去重窗，
///     防止同一逻辑帧内大量并发命中触发重复音效洪峰并挤占声道预算。
/// </summary>
public sealed class AudioCueFrameDeduplicator
{
    private readonly Dictionary<string, int> _pendingIndexByCue = new(StringComparer.Ordinal);
    private readonly List<PendingFrameCue> _pendingCues = [];
    private readonly Dictionary<string, WindowRecord> _windowRecords = new(StringComparer.Ordinal);
    private int _frameDepth;
    private long _arrivalCounter;

    /// <summary>获取当前是否处于显式 <see cref="BeginFrame" />..<see cref="EndFrame" /> 去重帧批处理中。</summary>
    public bool IsFrameActive => _frameDepth > 0;

    /// <summary>获取当前活跃帧批中等待冲刷的去重后音效条目数。</summary>
    public int PendingCount => _pendingCues.Count;

    /// <summary>获取最近一次去重过程中被折叠/丢弃的重复请求累计次数。</summary>
    public long DeduplicatedCount
    {
        get;
        private set;
    }

    /// <summary>
    ///     开启一个单帧去重批处理作用域（支持可重入嵌套计数，仅在最外层 <see cref="EndFrame" /> 时冲刷）。
    /// </summary>
    public void BeginFrame()
    {
        _frameDepth++;
    }

    /// <summary>
    ///     将一条标准音效请求提交到当前活跃帧批中；若同一 <see cref="AudioCuePlayRequest.CueId" /> 已存在，
    ///     仅保留更高优先级（其次更高分贝增益）的胜出请求。
    /// </summary>
    /// <param name="request">音效播放请求。</param>
    /// <returns>本次请求替换或成为当前胜出者返回 <see langword="true" />；被更高/同级既有请求折叠返回 <see langword="false" />。</returns>
    public bool EnqueueStandard(AudioCuePlayRequest request)
    {
        return EnqueueCore(PendingFrameCue.ForStandard(request, ++_arrivalCounter));
    }

    /// <summary>
    ///     将一条 2D 空间音效请求提交到当前活跃帧批中并按最大优先级合并去重。
    /// </summary>
    /// <param name="request">已解析清单与空间增益后的音效播放请求。</param>
    /// <param name="worldPosition">声源世界坐标。</param>
    /// <param name="listenerPosition">听者世界坐标。</param>
    /// <param name="spatialResult">预计算的空间衰减与声像结果。</param>
    /// <param name="gainDbOffset">调用方附加分贝增益偏移。</param>
    /// <param name="cueOptions">可选单次音效覆写选项。</param>
    /// <param name="spatialOptions">可选空间衰减配置。</param>
    /// <returns>本次请求成为胜出者返回 <see langword="true" />；被折叠返回 <see langword="false" />。</returns>
    public bool EnqueueSpatial(
        AudioCuePlayRequest request,
        Vector2 worldPosition,
        Vector2 listenerPosition,
        AudioSpatialResult spatialResult,
        float gainDbOffset,
        AudioCueOptions? cueOptions,
        AudioSpatialOptions? spatialOptions)
    {
        var entry = PendingFrameCue.ForSpatial(
            request,
            worldPosition,
            listenerPosition,
            spatialResult,
            gainDbOffset,
            cueOptions,
            spatialOptions,
            ++_arrivalCounter);
        return EnqueueCore(entry);
    }

    /// <summary>
    ///     结束当前帧批并在最外层作用域关闭时按优先级降序（同优先级按到达序）依次派发所有去重后的胜出音效。
    /// </summary>
    /// <param name="dispatchStandard">派发标准音效请求的回调。</param>
    /// <param name="dispatchSpatial">可选派发 2D 空间音效请求的回调。</param>
    /// <returns>本次冲刷实际派发的去重胜出条目数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dispatchStandard" /> 为空引用时抛出。</exception>
    public int EndFrame(
        Action<AudioCuePlayRequest> dispatchStandard,
        Action<PendingFrameCue>? dispatchSpatial = null)
    {
        ArgumentNullException.ThrowIfNull(dispatchStandard);
        if (_frameDepth <= 0)
        {
            return 0;
        }

        _frameDepth--;
        if (_frameDepth > 0)
        {
            return 0;
        }

        if (_pendingCues.Count == 0)
        {
            return 0;
        }

        var snapshot = _pendingCues.ToArray();
        _pendingCues.Clear();
        _pendingIndexByCue.Clear();

        Array.Sort(snapshot, static (left, right) =>
        {
            var prioCmp = right.Request.Priority.CompareTo(left.Request.Priority);
            return prioCmp != 0 ? prioCmp : left.ArrivalOrder.CompareTo(right.ArrivalOrder);
        });

        for (var i = 0; i < snapshot.Length; i++)
        {
            var item = snapshot[i];
            if (item.IsSpatial && dispatchSpatial is not null)
            {
                dispatchSpatial(item);
            }
            else
            {
                dispatchStandard(item.Request);
            }
        }

        return snapshot.Length;
    }

    /// <summary>
    ///     检查当前音效请求在给定毫秒去重窗口内是否允许放行（不提前提交窗口记录，避免后续声道分配失败阻塞重试）。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="priority">当前请求优先级。</param>
    /// <param name="nowMsec">当前单调毫秒时间戳。</param>
    /// <param name="windowMsec">去重时间窗（毫秒；为 <c>0</c> 时始终放行）。</param>
    /// <returns>允许继续尝试分配声道返回 <see langword="true" />；被窗口去重拦截返回 <see langword="false" />。</returns>
    public bool CanAdmitInWindow(string cueId, int priority, ulong nowMsec, ulong windowMsec)
    {
        if (windowMsec == 0UL || string.IsNullOrWhiteSpace(cueId))
        {
            return true;
        }

        if (_windowRecords.TryGetValue(cueId, out var existing) &&
            nowMsec >= existing.TimestampMsec &&
            nowMsec - existing.TimestampMsec < windowMsec &&
            priority <= existing.HighestPriority)
        {
            DeduplicatedCount++;
            return false;
        }

        return true;
    }

    /// <summary>
    ///     在音效成功通过声道准入与资源解析后提交本次去重窗口记录。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="priority">本次准入的请求优先级。</param>
    /// <param name="nowMsec">准入时刻的单调毫秒时间戳。</param>
    public void CommitWindowAdmission(string cueId, int priority, ulong nowMsec)
    {
        if (string.IsNullOrWhiteSpace(cueId))
        {
            return;
        }

        _windowRecords[cueId] = new WindowRecord(nowMsec, priority);
    }

    /// <summary>
    ///     在未启用显式帧批时按给定毫秒去重窗口判定当前音效请求是否应放行并立即提交窗口记录；
    ///     窗口期内仅放行严格高于上次准入优先级的同标识请求。
    /// </summary>
    /// <param name="cueId">音效标识键。</param>
    /// <param name="priority">当前请求优先级。</param>
    /// <param name="nowMsec">当前单调毫秒时间戳。</param>
    /// <param name="windowMsec">去重时间窗（毫秒；为 <c>0</c> 时始终放行）。</param>
    /// <returns>允许播放返回 <see langword="true" />；被窗口去重拦截返回 <see langword="false" />。</returns>
    public bool TryAdmitInWindow(string cueId, int priority, ulong nowMsec, ulong windowMsec)
    {
        if (!CanAdmitInWindow(cueId, priority, nowMsec, windowMsec))
        {
            return false;
        }

        if (windowMsec > 0UL)
        {
            CommitWindowAdmission(cueId, priority, nowMsec);
        }

        return true;
    }

    /// <summary>清空全部待冲刷条目、窗口状态与统计计数。</summary>
    public void Reset()
    {
        _frameDepth = 0;
        _arrivalCounter = 0L;
        _pendingCues.Clear();
        _pendingIndexByCue.Clear();
        _windowRecords.Clear();
        DeduplicatedCount = 0L;
    }

    private bool EnqueueCore(PendingFrameCue candidate)
    {
        var cueId = candidate.Request.CueId;
        if (string.IsNullOrWhiteSpace(cueId))
        {
            return false;
        }

        if (!_pendingIndexByCue.TryGetValue(cueId, out var existingIdx))
        {
            _pendingIndexByCue[cueId] = _pendingCues.Count;
            _pendingCues.Add(candidate);
            return true;
        }

        DeduplicatedCount++;
        var existing = _pendingCues[existingIdx];
        if (ShouldReplace(existing.Request, candidate.Request))
        {
            _pendingCues[existingIdx] = candidate;
            return true;
        }

        return false;
    }

    private static bool ShouldReplace(AudioCuePlayRequest current, AudioCuePlayRequest candidate)
    {
        if (candidate.Priority != current.Priority)
        {
            return candidate.Priority > current.Priority;
        }

        var currentGain = float.IsFinite(current.GainDb) ? current.GainDb : 0f;
        var candidateGain = float.IsFinite(candidate.GainDb) ? candidate.GainDb : 0f;
        return candidateGain > currentGain;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct WindowRecord(ulong TimestampMsec, int HighestPriority);

    /// <summary>
    ///     表示一条在当前去重帧批中等待冲刷的音效载荷（支持标准与 2D 空间两类调度）。
    /// </summary>
    /// <param name="Request">已解析清单与空间增益后的音效播放请求。</param>
    /// <param name="IsSpatial">是否为 2D 空间音效载荷。</param>
    /// <param name="WorldPosition">声源世界坐标。</param>
    /// <param name="ListenerPosition">听者世界坐标。</param>
    /// <param name="SpatialResult">预计算的空间衰减与声像结果。</param>
    /// <param name="GainDbOffset">调用方附加分贝增益偏移。</param>
    /// <param name="CueOptions">可选单次音效覆写选项。</param>
    /// <param name="SpatialOptions">可选空间衰减配置。</param>
    /// <param name="ArrivalOrder">同帧内单调递增到达序（同优先级时保持先到先播）。</param>
    [StructLayout(LayoutKind.Auto)]
    public readonly record struct PendingFrameCue(
        AudioCuePlayRequest Request,
        bool IsSpatial,
        Vector2 WorldPosition,
        Vector2 ListenerPosition,
        AudioSpatialResult SpatialResult,
        float GainDbOffset,
        AudioCueOptions? CueOptions,
        AudioSpatialOptions? SpatialOptions,
        long ArrivalOrder)
    {
        /// <summary>构造标准音效待冲刷载荷。</summary>
        /// <param name="request">标准音效请求。</param>
        /// <param name="arrivalOrder">到达顺序号。</param>
        /// <returns>标准载荷实例。</returns>
        internal static PendingFrameCue ForStandard(AudioCuePlayRequest request, long arrivalOrder) =>
            new(request, IsSpatial: false, Vector2.Zero, Vector2.Zero, default, 0f, CueOptions: null, SpatialOptions: null, arrivalOrder);

        /// <summary>构造 2D 空间音效待冲刷载荷。</summary>
        /// <param name="request">空间音效请求。</param>
        /// <param name="worldPosition">声源世界坐标。</param>
        /// <param name="listenerPosition">听者世界坐标。</param>
        /// <param name="spatialResult">空间衰减结果。</param>
        /// <param name="gainDbOffset">附加分贝偏移。</param>
        /// <param name="cueOptions">单次音效覆写选项。</param>
        /// <param name="spatialOptions">空间衰减配置。</param>
        /// <param name="arrivalOrder">到达顺序号。</param>
        /// <returns>2D 空间载荷实例。</returns>
        internal static PendingFrameCue ForSpatial(
            AudioCuePlayRequest request,
            Vector2 worldPosition,
            Vector2 listenerPosition,
            AudioSpatialResult spatialResult,
            float gainDbOffset,
            AudioCueOptions? cueOptions,
            AudioSpatialOptions? spatialOptions,
            long arrivalOrder) =>
            new(request, IsSpatial: true, worldPosition, listenerPosition, spatialResult, gainDbOffset, cueOptions, spatialOptions, arrivalOrder);
    }
}
