// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine.Instructions;

/// <summary>
///     等待一组协程中的任意一个完成（不再存活），并记录首个观察到的完成索引与句柄。
/// </summary>
/// <remarks>
///     完成检查使用零分配索引循环，仅在调度器驱动线程使用。该指令本身不拥有或取消其余未完成的协程；
///     需要结构化取消败者子协程时，请使用 <see cref="CoroutineContext.WhenAny(IEnumerable{IEnumerator{IYieldInstruction}})" />。
/// </remarks>
public sealed class WaitForAnyCoroutine : IYieldInstruction
{
    private readonly CoroutineScheduler _scheduler;
    private readonly IReadOnlyList<CoroutineHandle> _handles;

    /// <summary>
    ///     创建等待任意协程完成的指令。
    /// </summary>
    /// <param name="scheduler">协程调度器，用于检查各句柄是否仍存活。</param>
    /// <param name="handles">非空的协程句柄列表。</param>
    /// <exception cref="ArgumentNullException"><paramref name="scheduler" /> 或 <paramref name="handles" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentException"><paramref name="handles" /> 为空。</exception>
    public WaitForAnyCoroutine(CoroutineScheduler scheduler, IReadOnlyList<CoroutineHandle> handles)
    {
        _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        _handles = handles ?? throw new ArgumentNullException(nameof(handles));
        if (_handles.Count == 0)
        {
            throw new ArgumentException("At least one coroutine handle is required.", nameof(handles));
        }
    }

    /// <summary>
    ///     获取首个观察到完成的协程在 <c>handles</c> 中的索引；尚未完成时为 <c>-1</c>。
    /// </summary>
    public int CompletedIndex
    {
        get; private set;
    } = -1;

    /// <summary>
    ///     获取首个观察到完成的协程句柄；尚未完成时为 <see langword="default" />。
    /// </summary>
    public CoroutineHandle CompletedHandle
    {
        get; private set;
    }

    /// <summary>
    ///     获取一个值，指示列表中是否至少有一个协程已不再存活。
    /// </summary>
    public bool IsDone
    {
        get
        {
            if (CompletedIndex >= 0)
            {
                return true;
            }

            for (var i = 0; i < _handles.Count; i++)
            {
                var handle = _handles[i];
                if (!_scheduler.IsCoroutineAlive(handle))
                {
                    CompletedIndex = i;
                    CompletedHandle = handle;
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    ///     更新方法；该指令在读取 <see cref="IsDone" /> 时直接完成检查。
    /// </summary>
    /// <param name="deltaTime">自上一帧以来的时间间隔。</param>
    public void Update(double deltaTime)
    {
        // 无需累积时间，保持与 WaitForAllCoroutines 一致的检查时机。
    }
}
