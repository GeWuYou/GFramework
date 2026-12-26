// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     线程安全的有界结构化诊断事件环形缓冲区（通过 <see cref="DiagnosticTextSanitizer.SanitizePathAndSecrets" />
///     自动执行 UTF-8 BOM 清理与用户主目录路径脱敏，并分配单调递增序列号）。
/// </summary>
/// <remarks>
///     线程安全契约：所有公开方法通过内部互斥锁保护，可在任意业务、存储或宿主线程安全记录事件并供诊断包导出线程读取快照。
/// </remarks>
public sealed class DiagnosticEventRingBuffer
{
#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    private readonly Queue<DiagnosticEventEntry> _events;
    private readonly int _capacity;
    private long _nextSequence;

    /// <summary>
    ///     使用指定容量初始化结构化诊断事件环形缓冲区。
    /// </summary>
    /// <param name="capacity">保留的最大事件条数（默认 256，最小为 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> 小于或等于 0 时抛出。</exception>
    public DiagnosticEventRingBuffer(int capacity = 256)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
        _events = new Queue<DiagnosticEventEntry>(Math.Min(capacity, 256));
    }

    /// <summary>
    ///     获取缓冲区最大保留条数。
    /// </summary>
    public int Capacity => _capacity;

    /// <summary>
    ///     获取最近一次记录事件的单调序列号；尚未记录时为 <c>0</c>。
    /// </summary>
    public long LatestSequence
    {
        get
        {
            lock (_sync)
            {
                return _nextSequence;
            }
        }
    }

    /// <summary>
    ///     记录一条脱敏后的结构化诊断事件；空或纯空白消息将被忽略。
    /// </summary>
    /// <param name="category">事件分类（如 Storage、Settings、Crash）。</param>
    /// <param name="severity">事件严重级别（如 Info、Warning、Error、Fatal）。</param>
    /// <param name="message">原始事件消息（将通过 <see cref="DiagnosticTextSanitizer.SanitizePathAndSecrets" /> 自动执行 BOM 与路径脱敏）。</param>
    /// <param name="timestampUtc">可选显式 UTC 时间戳；为空时取 <see cref="DateTime.UtcNow" />。</param>
    /// <returns>成功入队时返回对应条目；空白消息返回 <see langword="null" />。</returns>
    public DiagnosticEventEntry? Record(
        string category,
        string severity,
        string message,
        DateTime? timestampUtc = null)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        var safeCategory = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        var safeSeverity = string.IsNullOrWhiteSpace(severity) ? "Info" : severity.Trim();
        var sanitized = DiagnosticTextSanitizer.SanitizePathAndSecrets(message.Trim());
        var stamp = timestampUtc?.ToUniversalTime() ?? DateTime.UtcNow;

        lock (_sync)
        {
            var seq = ++_nextSequence;
            if (_events.Count >= _capacity)
            {
                _events.Dequeue();
            }

            var entry = new DiagnosticEventEntry(seq, stamp, safeCategory, safeSeverity, sanitized);
            _events.Enqueue(entry);
            return entry;
        }
    }

    /// <summary>
    ///     获取当前缓冲区内保留的全部诊断事件副本（按序列号升序排列）。
    /// </summary>
    /// <returns>事件条目数组。</returns>
    public DiagnosticEventEntry[] Snapshot()
    {
        lock (_sync)
        {
            return [.. _events];
        }
    }

    /// <summary>
    ///     获取序列号严格大于 <paramref name="sinceSequence" /> 的新增诊断事件副本。
    /// </summary>
    /// <param name="sinceSequence">上次导出已覆盖的序列号。</param>
    /// <returns>新增事件条目数组。</returns>
    public DiagnosticEventEntry[] GetSince(long sinceSequence)
    {
        lock (_sync)
        {
            if (_events.Count == 0)
            {
                return [];
            }

            var list = new List<DiagnosticEventEntry>();
            foreach (var item in _events)
            {
                if (item.Sequence > sinceSequence)
                {
                    list.Add(item);
                }
            }

            return [.. list];
        }
    }

    /// <summary>
    ///     清空当前缓冲中的所有事件条目。
    /// </summary>
    /// <param name="resetSequence">为 <see langword="true" /> 时同时将单调序列号重置为 <c>0</c>。</param>
    public void Clear(bool resetSequence = false)
    {
        lock (_sync)
        {
            _events.Clear();
            if (resetSequence)
            {
                _nextSequence = 0;
            }
        }
    }
}
