// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
#if NET9_0_OR_GREATER
using System.Threading;
#endif
using GFramework.Networking.Abstractions.Authority;

namespace GFramework.Networking.Authority;

/// <summary>
///     按席位维护单调递增命令序号与最近裁决缓存的权威防重放保护器。
/// </summary>
/// <typeparam name="TVerdict">每个席位最近一次执行结果的缓存类型。</typeparam>
/// <remarks>
///     线程安全：全部方法均通过内部互斥锁保护。每次 <see cref="TryAccept" /> 接受新序号时都会签发一个唯一的
///     <see cref="SeatCommandAcceptHandle" />；调用方在完成领域执行后通过 <see cref="TryRecordVerdict" />
///     提交该句柄，从而保证 <see cref="Reset" /> 或 <see cref="RestoreSeatState" /> 之前的迟到裁决无法覆盖重置后的新条目。
/// </remarks>
public sealed class SeatCommandSequenceGuard<TVerdict>
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif

    private readonly Dictionary<int, SeatSequenceEntry> _entries = [];
    private long _nextAcceptToken;

    /// <summary>
    ///     检查指定席位提交的命令序号是否有效、可接受或命中幂等重放缓存。
    /// </summary>
    /// <param name="seat">1 起始的权威席位编号。</param>
    /// <param name="sequence">客户端提交的严格递增序号（必须大于 0 且小于 <see cref="long.MaxValue" />）。</param>
    /// <param name="cachedVerdict">当返回 <see cref="SequenceCheckOutcome.IdempotentReplay" /> 时输出缓存的裁决。</param>
    /// <param name="acceptHandle">当返回 <see cref="SequenceCheckOutcome.Accepted" /> 时输出用于后续写入裁决的唯一句柄。</param>
    /// <returns>序号检查结果分类。</returns>
    public SequenceCheckOutcome TryAccept(
        int seat,
        long sequence,
        out TVerdict? cachedVerdict,
        out SeatCommandAcceptHandle acceptHandle)
    {
        cachedVerdict = default;
        acceptHandle = default;
        if (sequence <= 0 || sequence == long.MaxValue)
        {
            return SequenceCheckOutcome.InvalidSequence;
        }

        lock (_gate)
        {
            if (_entries.TryGetValue(seat, out var existing))
            {
                if (sequence == existing.LastSequence && existing.HasVerdict)
                {
                    cachedVerdict = existing.LastVerdict;
                    return SequenceCheckOutcome.IdempotentReplay;
                }

                if (sequence <= existing.LastSequence)
                {
                    return SequenceCheckOutcome.Replayed;
                }
            }

            var token = checked(++_nextAcceptToken);
            _entries[seat] = new SeatSequenceEntry(sequence, token, HasVerdict: false, default);
            acceptHandle = new SeatCommandAcceptHandle(seat, sequence, token);
            return SequenceCheckOutcome.Accepted;
        }
    }

    /// <summary>
    ///     使用 <see cref="TryAccept" /> 签发的唯一句柄记录权威裁决；若该条目已被后续序号、
    ///     <see cref="Reset" /> 或 <see cref="RestoreSeatState" /> 替换，则安全忽略并返回 <see langword="false" />。
    /// </summary>
    /// <param name="acceptHandle">对应接受调用返回的句柄。</param>
    /// <param name="verdict">权威执行裁决。</param>
    /// <returns>成功写入当前条目返回 <see langword="true" />；句柄过期或无效返回 <see langword="false" />。</returns>
    public bool TryRecordVerdict(SeatCommandAcceptHandle acceptHandle, TVerdict verdict)
    {
        if (acceptHandle.AcceptToken <= 0)
        {
            return false;
        }

        lock (_gate)
        {
            if (!_entries.TryGetValue(acceptHandle.Seat, out var existing)
                || existing.LastSequence != acceptHandle.Sequence
                || existing.AcceptToken != acceptHandle.AcceptToken)
            {
                return false;
            }

            _entries[acceptHandle.Seat] = new SeatSequenceEntry(
                acceptHandle.Sequence,
                acceptHandle.AcceptToken,
                HasVerdict: true,
                verdict);
            return true;
        }
    }

    /// <summary>
    ///     查询指定席位最近一次被接受的命令序号；尚无记录时返回 0。
    /// </summary>
    /// <param name="seat">权威席位编号。</param>
    /// <returns>最近已接受的序号。</returns>
    public long GetLastSequence(int seat)
    {
        lock (_gate)
        {
            return _entries.TryGetValue(seat, out var existing) ? existing.LastSequence : 0;
        }
    }

    /// <summary>
    ///     从检查点或持久化存档恢复某席位的最近已处理序号（不含旧裁决缓存，并使此前签发的句柄全部失效）。
    /// </summary>
    /// <param name="seat">权威席位编号。</param>
    /// <param name="lastSequence">已处理的最新序号（0..long.MaxValue - 1）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lastSequence" /> 超出合法范围时抛出。</exception>
    public void RestoreSeatState(int seat, long lastSequence)
    {
        if (lastSequence < 0 || lastSequence == long.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lastSequence),
                lastSequence,
                "Restored sequence must be non-negative and less than long.MaxValue.");
        }

        lock (_gate)
        {
            var token = checked(++_nextAcceptToken);
            _entries[seat] = new SeatSequenceEntry(lastSequence, token, HasVerdict: false, default);
        }
    }

    /// <summary>
    ///     清空全部席位的序号与裁决缓存（并使此前签发的句柄全部失效）。
    /// </summary>
    public void Reset()
    {
        lock (_gate)
        {
            _entries.Clear();
        }
    }

    private readonly record struct SeatSequenceEntry(
        long LastSequence,
        long AcceptToken,
        bool HasVerdict,
        TVerdict? LastVerdict);
}
