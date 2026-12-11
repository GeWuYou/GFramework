// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Networking.Abstractions.Authority;

/// <summary>
///     表示当前对局战后全员确认屏障的不可变状态快照。
/// </summary>
public sealed record HostPostMatchBarrierState
{
    private static readonly IReadOnlyList<int> _emptySeats = Array.AsReadOnly(Array.Empty<int>());

    /// <summary>
    ///     初始化战后确认屏障状态快照。
    /// </summary>
    /// <param name="generation">该快照对应的对局代数。</param>
    /// <param name="confirmedSeats">已完成确认的在线席位编号（建议按升序排列）；构造时会执行防御性拷贝。</param>
    /// <param name="requiredCount">当前需要确认的在线席位总数（含主机）。</param>
    /// <param name="allConfirmed">全部在线席位是否均已确认。</param>
    public HostPostMatchBarrierState(
        int generation,
        IReadOnlyList<int>? confirmedSeats,
        int requiredCount,
        bool allConfirmed)
    {
        Generation = generation;
        RequiredCount = requiredCount;
        AllConfirmed = allConfirmed;
        if (confirmedSeats is null || confirmedSeats.Count == 0)
        {
            ConfirmedSeats = _emptySeats;
        }
        else
        {
            var copy = new int[confirmedSeats.Count];
            for (var i = 0; i < confirmedSeats.Count; i++)
            {
                copy[i] = confirmedSeats[i];
            }

            ConfirmedSeats = Array.AsReadOnly(copy);
        }
    }

    /// <summary>
    ///     获取该屏障状态所属的对局代数。
    /// </summary>
    public int Generation
    {
        get;
    }

    /// <summary>
    ///     获取已完成确认的在线席位只读列表。
    /// </summary>
    public IReadOnlyList<int> ConfirmedSeats
    {
        get;
    }

    /// <summary>
    ///     获取当前需要确认的在线席位总数。
    /// </summary>
    public int RequiredCount
    {
        get;
    }

    /// <summary>
    ///     获取一个值，指示全部在线席位是否均已完成确认。
    /// </summary>
    public bool AllConfirmed
    {
        get;
    }

    /// <inheritdoc />
    public bool Equals(HostPostMatchBarrierState? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (Generation != other.Generation
            || RequiredCount != other.RequiredCount
            || AllConfirmed != other.AllConfirmed
            || ConfirmedSeats.Count != other.ConfirmedSeats.Count)
        {
            return false;
        }

        for (var i = 0; i < ConfirmedSeats.Count; i++)
        {
            if (ConfirmedSeats[i] != other.ConfirmedSeats[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Generation);
        hash.Add(RequiredCount);
        hash.Add(AllConfirmed);
        for (var i = 0; i < ConfirmedSeats.Count; i++)
        {
            hash.Add(ConfirmedSeats[i]);
        }

        return hash.ToHashCode();
    }
}
