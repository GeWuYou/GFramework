// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Gameplay.Timing;

/// <summary>
///     <see cref="ActionClock{TActorId}" /> 中单个行动单位的可序列化状态快照。
/// </summary>
/// <typeparam name="TActorId">行动单位标识类型。</typeparam>
/// <param name="ActorId">行动单位标识。</param>
/// <param name="Speed">单位速度（每时间单位获得的行动值）。</param>
/// <param name="Energy">当前已累计的行动值。</param>
/// <param name="Order">确定性平局决胜序号。</param>
public readonly record struct ActionClockActorState<TActorId>(
    TActorId ActorId,
    double Speed,
    double Energy,
    long Order)
    where TActorId : notnull;
