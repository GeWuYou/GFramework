// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Core.Time;

/// <summary>
///     确定性回合制 / ATB 能量条行动时钟调度器：
///     各单位按自身 <c>Speed</c> 积累能量至 <see cref="ActionThreshold" /> 后触发行动，
///     支持平局确定性决胜、行动顺序前瞻预览（<see cref="PeekTurnOrder" />）与无损状态快照恢复。
/// </summary>
/// <typeparam name="TActorId">行动单位标识类型。</typeparam>
public sealed class ActionClock<TActorId>
    where TActorId : notnull
{
    private readonly Dictionary<TActorId, int> _indexByActor;
    private readonly List<ActorEntry> _actors = [];
    private long _nextOrder;

    private struct ActorEntry
    {
        public TActorId ActorId;
        public double Speed;
        public double Energy;
        public long Order;
    }

    /// <summary>
    ///     使用指定行动阈值初始化行动时钟。
    /// </summary>
    /// <param name="actionThreshold">触发一次行动所需的能量阈值（必须为有限正数，默认 100）。</param>
    /// <param name="comparer">可选单位标识比较器。</param>
    public ActionClock(double actionThreshold = 100.0, IEqualityComparer<TActorId>? comparer = null)
    {
        if (!double.IsFinite(actionThreshold) || actionThreshold <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(actionThreshold), actionThreshold, "Action threshold must be finite and positive.");
        }

        ActionThreshold = actionThreshold;
        _indexByActor = new Dictionary<TActorId, int>(comparer);
    }

    /// <summary>获取单次行动所需的能量阈值。</summary>
    public double ActionThreshold
    {
        get;
    }

    /// <summary>获取当前已注册的行动单位数量。</summary>
    public int ActorCount => _actors.Count;

    /// <summary>注册一个行动单位；若已存在则更新其速度与能量。</summary>
    /// <param name="actorId">行动单位标识。</param>
    /// <param name="speed">速度（非负有限数）。</param>
    /// <param name="initialEnergy">初始能量（有限数，默认 0）。</param>
    public void Register(TActorId actorId, double speed, double initialEnergy = 0.0)
    {
        ValidateNonNegativeFinite(speed, nameof(speed));
        ValidateFinite(initialEnergy, nameof(initialEnergy));

        if (_indexByActor.TryGetValue(actorId, out var idx))
        {
            var entry = _actors[idx];
            entry.Speed = speed;
            entry.Energy = initialEnergy;
            _actors[idx] = entry;
            return;
        }

        _indexByActor[actorId] = _actors.Count;
        _actors.Add(new ActorEntry
        {
            ActorId = actorId,
            Speed = speed,
            Energy = initialEnergy,
            Order = ++_nextOrder,
        });
    }

    /// <summary>移除指定行动单位。</summary>
    /// <param name="actorId">行动单位标识。</param>
    /// <returns>原本存在并成功移除返回 <see langword="true" />。</returns>
    public bool Unregister(TActorId actorId)
    {
        if (!_indexByActor.TryGetValue(actorId, out var idx))
        {
            return false;
        }

        var lastIndex = _actors.Count - 1;
        if (idx != lastIndex)
        {
            var moved = _actors[lastIndex];
            _actors[idx] = moved;
            _indexByActor[moved.ActorId] = idx;
        }

        _actors.RemoveAt(lastIndex);
        _indexByActor.Remove(actorId);
        return true;
    }

    /// <summary>修改已注册单位的速度。</summary>
    /// <param name="actorId">行动单位标识。</param>
    /// <param name="speed">新的非负有限速度。</param>
    /// <returns>单位存在并更新成功返回 <see langword="true" />。</returns>
    public bool SetSpeed(TActorId actorId, double speed)
    {
        ValidateNonNegativeFinite(speed, nameof(speed));
        if (!_indexByActor.TryGetValue(actorId, out var idx))
        {
            return false;
        }

        var entry = _actors[idx];
        entry.Speed = speed;
        _actors[idx] = entry;
        return true;
    }

    /// <summary>为已注册单位增减行动能量（可用于拉条/推条效果）。</summary>
    /// <param name="actorId">行动单位标识。</param>
    /// <param name="delta">能量增量（可正可负，必须有限）。</param>
    /// <returns>单位存在并更新成功返回 <see langword="true" />。</returns>
    public bool AddEnergy(TActorId actorId, double delta)
    {
        ValidateFinite(delta, nameof(delta));
        if (!_indexByActor.TryGetValue(actorId, out var idx))
        {
            return false;
        }

        var entry = _actors[idx];
        entry.Energy += delta;
        _actors[idx] = entry;
        return true;
    }

    /// <summary>获取指定单位当前能量；未注册时返回 <c>0</c>。</summary>
    /// <param name="actorId">行动单位标识。</param>
    /// <returns>当前能量值。</returns>
    public double GetEnergy(TActorId actorId) => _indexByActor.TryGetValue(actorId, out var idx) ? _actors[idx].Energy : 0.0;

    /// <summary>
    ///     推进时钟至下一个达到 <see cref="ActionThreshold" /> 的单位，扣除其一次行动阈值能量并输出该单位与本次流逝的时间单位。
    ///     同帧并列达标时按较高剩余能量优先、其次按注册先后顺序确定性决胜。
    /// </summary>
    /// <param name="readyActor">输出下一个行动单位。</param>
    /// <param name="elapsedUnits">输出本次推进流逝的时间单位（已达标单位直接行动时为 <c>0</c>）。</param>
    /// <returns>找到可行动单位返回 <see langword="true" />；无单位或全部未达标且速度为 0 返回 <see langword="false" />。</returns>
    public bool AdvanceToNextActor(out TActorId readyActor, out double elapsedUnits)
    {
        if (!TrySelectNextActor(_actors, ActionThreshold, out var winnerIdx, out elapsedUnits))
        {
            readyActor = default!;
            return false;
        }

        AdvanceEnergies(_actors, elapsedUnits);
        var winner = _actors[winnerIdx];
        winner.Energy -= ActionThreshold;
        _actors[winnerIdx] = winner;
        readyActor = winner.ActorId;
        return true;
    }

    /// <summary>
    ///     在不修改当前时钟状态的前提下，前瞻模拟并填充未来最多 <c>destination.Length</c> 次行动的单位序列。
    /// </summary>
    /// <param name="destination">接收前瞻行动顺序的目标缓冲区。</param>
    /// <returns>实际写入的行动次数。</returns>
    public int PeekTurnOrder(Span<TActorId> destination)
    {
        if (destination.IsEmpty || _actors.Count == 0)
        {
            return 0;
        }

        var scratch = new List<ActorEntry>(_actors);
        var count = 0;
        while (count < destination.Length)
        {
            if (!TrySelectNextActor(scratch, ActionThreshold, out var winnerIdx, out var elapsed))
            {
                break;
            }

            AdvanceEnergies(scratch, elapsed);
            var winner = scratch[winnerIdx];
            winner.Energy -= ActionThreshold;
            scratch[winnerIdx] = winner;
            destination[count++] = winner.ActorId;
        }

        return count;
    }

    /// <summary>导出当前所有单位状态的可序列化快照。</summary>
    /// <returns>按内部顺序排列的单位状态数组。</returns>
    public ActionClockActorState<TActorId>[] CaptureState()
    {
        var result = new ActionClockActorState<TActorId>[_actors.Count];
        for (var i = 0; i < _actors.Count; i++)
        {
            var a = _actors[i];
            result[i] = new ActionClockActorState<TActorId>(a.ActorId, a.Speed, a.Energy, a.Order);
        }

        return result;
    }

    /// <summary>从快照恢复全部单位状态与决胜序号。</summary>
    /// <param name="states">待恢复的单位状态集合。</param>
    public void RestoreState(ReadOnlySpan<ActionClockActorState<TActorId>> states)
    {
        _actors.Clear();
        _indexByActor.Clear();
        _nextOrder = 0;
        for (var i = 0; i < states.Length; i++)
        {
            var s = states[i];
            ValidateNonNegativeFinite(s.Speed, nameof(states));
            ValidateFinite(s.Energy, nameof(states));
            _indexByActor[s.ActorId] = _actors.Count;
            _actors.Add(new ActorEntry
            {
                ActorId = s.ActorId,
                Speed = s.Speed,
                Energy = s.Energy,
                Order = s.Order,
            });
            if (s.Order > _nextOrder)
            {
                _nextOrder = s.Order;
            }
        }
    }

    private static bool TrySelectNextActor(
        List<ActorEntry> actors,
        double threshold,
        out int winnerIndex,
        out double minElapsed)
    {
        winnerIndex = -1;
        minElapsed = double.PositiveInfinity;

        for (var i = 0; i < actors.Count; i++)
        {
            var actor = actors[i];
            double neededTime;
            if (actor.Energy >= threshold)
            {
                neededTime = 0.0;
            }
            else if (actor.Speed > 0.0)
            {
                neededTime = (threshold - actor.Energy) / actor.Speed;
            }
            else
            {
                continue;
            }

            if (winnerIndex < 0 || IsBetterCandidate(actor, neededTime, actors[winnerIndex], minElapsed))
            {
                winnerIndex = i;
                minElapsed = neededTime;
            }
        }

        if (winnerIndex < 0)
        {
            minElapsed = 0.0;
            return false;
        }

        return true;
    }

    private static bool IsBetterCandidate(
        ActorEntry candidate,
        double candidateTime,
        ActorEntry currentBest,
        double bestTime)
    {
        const double epsilon = 1e-12;
        if (candidateTime + epsilon < bestTime)
        {
            return true;
        }

        if (Math.Abs(candidateTime - bestTime) <= epsilon)
        {
            var candidateEnergyAfter = candidate.Energy + (candidate.Speed * candidateTime);
            var bestEnergyAfter = currentBest.Energy + (currentBest.Speed * bestTime);
            if (candidateEnergyAfter > bestEnergyAfter + epsilon)
            {
                return true;
            }

            if (Math.Abs(candidateEnergyAfter - bestEnergyAfter) <= epsilon)
            {
                return candidate.Order < currentBest.Order;
            }
        }

        return false;
    }

    private static void AdvanceEnergies(List<ActorEntry> actors, double elapsedUnits)
    {
        if (elapsedUnits <= 0.0)
        {
            return;
        }

        for (var i = 0; i < actors.Count; i++)
        {
            var a = actors[i];
            if (a.Speed > 0.0)
            {
                a.Energy += a.Speed * elapsedUnits;
                actors[i] = a;
            }
        }
    }

    private static void ValidateFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be finite.");
        }
    }

    private static void ValidateNonNegativeFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be finite and non-negative.");
        }
    }
}
