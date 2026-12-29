// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common.Persistence;

/// <summary>
///     纯托管、零依赖、确定性且零分配的脏态防抖刷盘策略状态机：
///     统一管理脏修订号追踪、防抖静默窗、最小刷盘间隔节流、最大脏龄饥饿逃生、高优先级直通以及在途刷盘成败回收。
/// </summary>
/// <remarks>
///     <para>
///         本类型位于零引擎、零 DI 的 <c>GFramework.Gameplay.Common</c> 程序集中，严格遵守纯领域层隔离边界
///         （<c>GF_Arch_001</c>），可直接嵌入无头模拟、单元测试或独立纯 C# 核心库，而不引入任何文件 I/O、异步调度器或宿主容器依赖。
///     </para>
///     <para>
///         在完整游戏运行时中，本策略与 <c>GFramework.Game.Data.GuardedSaveWorkflow&lt;TProfile, TCheckpoint&gt;</c>
///         形成职责互补：前者在纯领域层负责确定性的“何时值得刷盘、当前应刷哪一修订号、失败后如何安全重试”窗口决策，
///         后者在应用/数据层负责双槽守卫落盘、指纹校验、代际隔离与并发队列编排。
///     </para>
///     <para>
///         本类型非线程安全；如在多线程环境中访问，请由调用方在外层同步。
///     </para>
/// </remarks>
public sealed class DirtyFlushDebouncePolicy
{
    private DirtyFlushDebounceOptions? _options;
    private long _autoRevisionCounter;

    /// <summary>
    ///     使用可选防抖配置初始化脏态防抖策略状态机。
    /// </summary>
    /// <param name="options">
    ///     可选防抖与节流配置；为 <see langword="null" /> 时表示立即刷盘模式（不等待静默期与最小间隔）。
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="options" /> 非空且包含非有限或负时间窗参数时抛出。
    /// </exception>
    public DirtyFlushDebouncePolicy(DirtyFlushDebounceOptions? options = null)
    {
        options?.Validate(nameof(options));
        _options = options;
    }

    /// <summary>
    ///     获取或设置当前生效的防抖与节流配置；为 <see langword="null" /> 时表示无延迟立即刷盘模式。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">设置的配置包含非有限或负时间窗参数时抛出。</exception>
    public DirtyFlushDebounceOptions? Options
    {
        get => _options;
        set
        {
            value?.Validate(nameof(value));
            _options = value;
        }
    }

    /// <summary>获取当前是否存在尚未预约刷盘的脏状态。</summary>
    public bool IsDirty
    {
        get;
        private set;
    }

    /// <summary>获取当前待刷盘脏状态对应的修订号。</summary>
    public long DirtyRevision
    {
        get;
        private set;
    }

    /// <summary>获取最近一次已确认成功落盘的修订号；尚未成功落盘时为 <c>0</c>。</summary>
    public long LastFlushedRevision
    {
        get;
        private set;
    }

    /// <summary>获取是否已有至少一次成功落盘的修订号记录。</summary>
    public bool HasFlushedRevision
    {
        get;
        private set;
    }

    /// <summary>获取当前是否存在已预约但尚未收到成败通知的在途刷盘修订号。</summary>
    public bool HasInFlightRevision
    {
        get;
        private set;
    }

    /// <summary>获取当前在途刷盘对应的修订号；无在途刷盘时为 <c>0</c>。</summary>
    public long InFlightRevision
    {
        get;
        private set;
    }

    /// <summary>获取当前脏状态是否带有绕过静默期与最小间隔的高优先级刷盘标记。</summary>
    public bool PendingHighPriorityFlush
    {
        get;
        private set;
    }

    /// <summary>获取自最近一次脏标记以来已经过的静默秒数。</summary>
    public double IdleElapsedSeconds
    {
        get;
        private set;
    }

    /// <summary>获取当前脏周期自首次变脏以来累计滞留的秒数。</summary>
    public double DirtyAgeSeconds
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取自最近一次预约刷盘以来经过的秒数；在首次预约刷盘前（或 <see cref="Reset" /> 后）为
    ///     <see cref="double.PositiveInfinity" />，使首次常规刷盘不受最小间隔阻塞。
    /// </summary>
    public double SinceLastFlushSeconds
    {
        get;
        private set;
    } = double.PositiveInfinity;

    /// <summary>
    ///     使用显式单调修订号标记状态已变脏；若该修订号不高于已成功落盘的 <see cref="LastFlushedRevision" />，
    ///     则自动短路跳过，避免触发重复持久化。
    /// </summary>
    /// <param name="revision">调用方维护的状态修订号或单调版本号。</param>
    /// <param name="highPriority">
    ///     为 <see langword="true" /> 时标记为高优先级刷盘，在下次评估时绕过
    ///     <see cref="DirtyFlushDebounceOptions.IdleSeconds" /> 与
    ///     <see cref="DirtyFlushDebounceOptions.MinIntervalSeconds" />。
    /// </param>
    public void MarkDirty(long revision, bool highPriority = false)
    {
        AdvanceAutoRevisionFloor(revision);
        if (HasFlushedRevision && revision <= LastFlushedRevision)
        {
            return;
        }

        MarkDirtyCore(revision, highPriority);
    }

    /// <summary>
    ///     由策略内部分配下一个严格单调递增的修订号并标记状态为脏。
    /// </summary>
    /// <param name="highPriority">是否为高优先级立即刷盘请求。</param>
    /// <returns>本次分配的新修订号。</returns>
    public long MarkDirty(bool highPriority = false)
    {
        var revision = NextAutoRevision();
        MarkDirtyCore(revision, highPriority);
        return revision;
    }

    /// <summary>
    ///     按确定性时间步长推进内部计时器。
    /// </summary>
    /// <param name="deltaSeconds">时间增量（秒）；非有限值或小于等于 <c>0</c> 的值会被忽略。</param>
    public void Step(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
        {
            return;
        }

        if (double.IsFinite(SinceLastFlushSeconds))
        {
            SinceLastFlushSeconds += deltaSeconds;
        }

        if (IsDirty)
        {
            IdleElapsedSeconds += deltaSeconds;
            DirtyAgeSeconds += deltaSeconds;
        }
    }

    /// <summary>
    ///     先按给定时间步长推进计时器，再无副作用地判断当前是否满足刷盘条件（不消耗脏标记，便于纯判定与测试）。
    /// </summary>
    /// <param name="deltaSeconds">可选时间增量（秒，默认 <c>0.0</c>）。</param>
    /// <returns>当前满足刷盘条件返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool ShouldFlush(double deltaSeconds = 0.0)
    {
        Step(deltaSeconds);
        return EvaluateReady();
    }

    /// <summary>
    ///     预约当前脏修订号进入在途刷盘状态；既可在 <see cref="ShouldFlush" /> 返回 <see langword="true" /> 后调用，
    ///     也可在切场景、退出或显式保存时直接预约当前脏修订号而不等待防抖窗口结束。
    /// </summary>
    /// <param name="revision">预约成功时输出被占位的修订号；失败时为 <c>0</c>。</param>
    /// <returns>成功预约返回 <see langword="true" />；无有效脏修订号、已落盘或同版本/更新版本已在途时返回 <see langword="false" />。</returns>
    public bool TryReserveFlush(out long revision)
    {
        if (!IsDirty)
        {
            revision = 0;
            return false;
        }

        if (HasFlushedRevision && DirtyRevision <= LastFlushedRevision)
        {
            ClearDirtyState();
            revision = 0;
            return false;
        }

        if (HasInFlightRevision && DirtyRevision <= InFlightRevision)
        {
            revision = 0;
            return false;
        }

        revision = DirtyRevision;
        InFlightRevision = revision;
        HasInFlightRevision = true;
        ClearDirtyState();
        SinceLastFlushSeconds = 0.0;
        return true;
    }

    /// <summary>
    ///     通知指定修订号的刷盘操作已成功提交：清理匹配的在途状态、单调推进 <see cref="LastFlushedRevision" />，
    ///     并在当前脏修订号已被覆盖时清理过期脏标记。
    /// </summary>
    /// <param name="revision">已成功落盘的修订号。</param>
    public void NotifyFlushSucceeded(long revision)
    {
        AdvanceAutoRevisionFloor(revision);
        if (HasInFlightRevision && InFlightRevision == revision)
        {
            HasInFlightRevision = false;
            InFlightRevision = 0;
        }

        if (!HasFlushedRevision || revision > LastFlushedRevision)
        {
            LastFlushedRevision = revision;
            HasFlushedRevision = true;
        }

        if (IsDirty && DirtyRevision <= LastFlushedRevision)
        {
            ClearDirtyState();
        }
    }

    /// <summary>
    ///     通知指定修订号的刷盘操作失败：清理匹配的在途状态，并在不存在更新的脏标记、在途修订号或已成功落盘修订号时，
    ///     安全恢复脏状态以允许后续重试，避免旧失败覆盖更新的脏修订号。
    /// </summary>
    /// <param name="revision">失败的刷盘修订号。</param>
    public void NotifyFlushFailed(long revision)
    {
        AdvanceAutoRevisionFloor(revision);
        if (HasInFlightRevision && InFlightRevision == revision)
        {
            HasInFlightRevision = false;
            InFlightRevision = 0;
        }

        // 仅当不存在更新的脏修订、在途修订或已成功落盘修订时才回恢复脏标记，避免过期失败回退新状态。
        if (!IsDirty &&
            (!HasFlushedRevision || revision > LastFlushedRevision) &&
            (!HasInFlightRevision || revision > InFlightRevision))
        {
            IsDirty = true;
            DirtyRevision = revision;
            IdleElapsedSeconds = 0.0;
            DirtyAgeSeconds = 0.0;
        }
    }

    /// <summary>
    ///     将策略状态完整重置回初始干净态，同时保留当前 <see cref="Options" /> 并将
    ///     <see cref="SinceLastFlushSeconds" /> 恢复为 <see cref="double.PositiveInfinity" />。
    /// </summary>
    public void Reset()
    {
        ClearDirtyState();
        DirtyRevision = 0;
        LastFlushedRevision = 0;
        HasFlushedRevision = false;
        HasInFlightRevision = false;
        InFlightRevision = 0;
        SinceLastFlushSeconds = double.PositiveInfinity;
        _autoRevisionCounter = 0;
    }

    private void MarkDirtyCore(long revision, bool highPriority)
    {
        if (!IsDirty)
        {
            IsDirty = true;
            DirtyAgeSeconds = 0.0;
        }

        DirtyRevision = revision;
        IdleElapsedSeconds = 0.0;
        if (highPriority)
        {
            PendingHighPriorityFlush = true;
        }
    }

    private bool EvaluateReady()
    {
        if (!IsDirty)
        {
            return false;
        }

        if (HasFlushedRevision && DirtyRevision <= LastFlushedRevision)
        {
            ClearDirtyState();
            return false;
        }

        if (HasInFlightRevision && DirtyRevision <= InFlightRevision)
        {
            return false;
        }

        if (PendingHighPriorityFlush || _options is null)
        {
            return true;
        }

        if (_options.MaxDirtyAgeSeconds > 0.0 && DirtyAgeSeconds >= _options.MaxDirtyAgeSeconds)
        {
            return true;
        }

        return IdleElapsedSeconds >= _options.IdleSeconds &&
               SinceLastFlushSeconds >= _options.MinIntervalSeconds;
    }

    private void ClearDirtyState()
    {
        IsDirty = false;
        PendingHighPriorityFlush = false;
        IdleElapsedSeconds = 0.0;
        DirtyAgeSeconds = 0.0;
    }

    private void AdvanceAutoRevisionFloor(long revision)
    {
        if (revision > _autoRevisionCounter)
        {
            _autoRevisionCounter = revision;
        }
    }

    private long NextAutoRevision()
    {
        var floor = _autoRevisionCounter;
        if (HasFlushedRevision && LastFlushedRevision > floor)
        {
            floor = LastFlushedRevision;
        }

        if (HasInFlightRevision && InFlightRevision > floor)
        {
            floor = InFlightRevision;
        }

        if (IsDirty && DirtyRevision > floor)
        {
            floor = DirtyRevision;
        }

        _autoRevisionCounter = floor + 1;
        return _autoRevisionCounter;
    }
}
