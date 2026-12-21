// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine;

/// <summary>
///     绑定一次 <c>WhenAny</c>、<c>WithTimeout</c> 或 <c>TryWithTimeout</c> 竞速的全部兄弟子协程，
///     在首个子协程终结的瞬间立即取消其余兄弟句柄，防止延迟预热或同帧靠后败者继续推进。
/// </summary>
internal sealed class CoroutineRaceGroup(CoroutineScheduler scheduler)
{
    private readonly List<CoroutineHandle> _handles = [];
    private List<bool>? _killedByRace;

    /// <summary>获取是否已有首个子协程终结并锁定胜者。</summary>
    internal bool IsSettled
    {
        get; private set;
    }

    /// <summary>获取首个终结子协程的注册索引；尚未终结时为 <c>-1</c>。</summary>
    internal int WinnerIndex
    {
        get; private set;
    } = -1;

    /// <summary>获取首个终结子协程的结果快照。</summary>
    internal CoroutineResult WinnerResult
    {
        get; private set;
    }

    /// <summary>
    ///     在子协程工厂执行或预热前登记句柄，确保任何同步终结都能映射回精确索引。
    /// </summary>
    /// <param name="handle">新分配的子协程句柄。</param>
    internal void Register(CoroutineHandle handle)
    {
        _handles.Add(handle);
        _killedByRace?.Add(false);
    }

    /// <summary>
    ///     查询指定索引的兄弟子协程是否由本竞速组在胜者终结时主动取消。
    /// </summary>
    /// <param name="index">子协程注册索引。</param>
    /// <returns>若曾由本竞速组调用 <c>Kill</c> 则返回 <see langword="true" />。</returns>
    internal bool WasKilledByRace(int index)
        => _killedByRace != null && index >= 0 && index < _killedByRace.Count && _killedByRace[index];

    /// <summary>
    ///     查询指定句柄是否由本竞速组在胜者终结时主动取消。
    /// </summary>
    /// <param name="handle">要检查的子协程句柄。</param>
    /// <returns>若曾由本竞速组调用 <c>Kill</c> 则返回 <see langword="true" />。</returns>
    internal bool WasKilledByRace(CoroutineHandle handle)
    {
        if (_killedByRace == null)
        {
            return false;
        }

        var index = _handles.IndexOf(handle);
        return index >= 0 && index < _killedByRace.Count && _killedByRace[index];
    }

    /// <summary>
    ///     由调度器在子协程终结时调用；首个到达者锁定胜者并立即取消其余仍存活的兄弟句柄。
    /// </summary>
    /// <param name="handle">刚刚终结的子协程句柄。</param>
    /// <param name="result">该子协程的终结结果。</param>
    internal void NotifyChildCompleted(CoroutineHandle handle, CoroutineResult result)
    {
        if (IsSettled)
        {
            return;
        }

        var index = _handles.IndexOf(handle);
        if (index < 0)
        {
            return;
        }

        IsSettled = true;
        WinnerIndex = index;
        WinnerResult = result;
        EnsureKillFlags();
        for (var i = 0; i < _handles.Count; i++)
        {
            if (i == index)
            {
                continue;
            }

            var sibling = _handles[i];
            if (!scheduler.IsCoroutineAlive(sibling))
            {
                continue;
            }

            _killedByRace![i] = true;
            scheduler.Kill(sibling);
        }
    }

    /// <summary>
    ///     在直接调用 <see cref="CoroutineRaceGroup" /> 外完成判定前确保取消标记列表与句柄数量对齐。
    /// </summary>
    private void EnsureKillFlags()
    {
        _killedByRace ??= new List<bool>(_handles.Count);
        while (_killedByRace.Count < _handles.Count)
        {
            _killedByRace.Add(false);
        }
    }
}
