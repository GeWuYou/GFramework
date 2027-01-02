// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     <see cref="GodotRebindRow" /> 的纯 C# 交互状态机：
///     负责监听切换、冲突探测、二次确认互换、取消与恢复默认，不依赖原生 Godot 节点即可完整单元测试。
/// </summary>
public sealed class RebindRowController
{
    private readonly string _actionName;
    private readonly Func<InputBindingSnapshot> _snapshotProvider;
    private readonly Func<string, InputBindingDescriptor, bool, InputRebindResult> _rebindExecutor;
    private readonly Action<string> _resetAction;
    private readonly bool _promptOnConflict;
    private InputRebindResult? _lastResult;

    /// <summary>
    ///     使用 <see cref="InputBindingDraft" /> 初始化改键行控制器。
    /// </summary>
    /// <param name="actionName">目标动作名称。</param>
    /// <param name="draft">事务性输入绑定草稿。</param>
    /// <param name="promptOnConflict">发生键位冲突时是否先进入确认态而非立即互换（默认 <see langword="true" />）。</param>
    public RebindRowController(string actionName, InputBindingDraft draft, bool promptOnConflict = true)
        : this(
            actionName,
            (draft ?? throw new ArgumentNullException(nameof(draft))).ExportSnapshot,
            draft.TrySetPrimaryBinding,
            draft.ResetAction,
            promptOnConflict)
    {
    }

    /// <summary>
    ///     使用 <see cref="IInputBindingStore" /> 初始化改键行控制器。
    /// </summary>
    /// <param name="actionName">目标动作名称。</param>
    /// <param name="store">输入绑定存储。</param>
    /// <param name="promptOnConflict">发生键位冲突时是否先进入确认态而非立即互换（默认 <see langword="true" />）。</param>
    public RebindRowController(string actionName, IInputBindingStore store, bool promptOnConflict = true)
        : this(
            actionName,
            (store ?? throw new ArgumentNullException(nameof(store))).ExportSnapshot,
            store.TrySetPrimaryBinding,
            store.ResetAction,
            promptOnConflict)
    {
    }

    private RebindRowController(
        string actionName,
        Func<InputBindingSnapshot> snapshotProvider,
        Func<string, InputBindingDescriptor, bool, InputRebindResult> rebindExecutor,
        Action<string> resetAction,
        bool promptOnConflict)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        _actionName = actionName;
        _snapshotProvider = snapshotProvider;
        _rebindExecutor = rebindExecutor;
        _resetAction = resetAction;
        _promptOnConflict = promptOnConflict;
    }

    /// <summary>获取绑定的目标动作名称。</summary>
    public string ActionName => _actionName;

    /// <summary>获取当前交互状态。</summary>
    public RebindRowStatus Status { get; private set; } = RebindRowStatus.Idle;

    /// <summary>获取是否正在监听用户输入。</summary>
    public bool IsListening => Status == RebindRowStatus.Listening;

    /// <summary>获取当前挂起等待确认的冲突信息；无冲突时为 <see langword="null" />。</summary>
    public RebindConflictInfo? PendingConflict
    {
        get; private set;
    }

    /// <summary>获取最近一次输入尝试是否被规则拒绝（例如保留键或非作用域动作）。</summary>
    public bool WasLastAttemptRejected
    {
        get; private set;
    }

    /// <summary>获取最近一次被规则拒绝的候选输入绑定描述；无拒绝记录或重新开始监听/重置后为 <see langword="null" />。</summary>
    public InputBindingDescriptor? LastRejectedBinding
    {
        get; private set;
    }

    /// <summary>当状态或挂起冲突变化时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>当键位变更成功应用到草稿或存储时触发。</summary>
    public event EventHandler<RebindCommittedEventArgs>? RebindCommitted;

    /// <summary>当检测到需要用户确认的键位冲突时触发。</summary>
    public event EventHandler<RebindConflictEventArgs>? ConflictDetected;

    /// <summary>当单项恢复默认操作完成时触发。</summary>
    public event EventHandler<RebindResetEventArgs>? ResetCommitted;

    /// <summary>读取当前动作的主绑定描述（若未绑定或为 Unbound 则返回 <see langword="null" />）。</summary>
    /// <returns>主绑定描述或 <see langword="null" />。</returns>
    public InputBindingDescriptor? GetCurrentPrimaryBinding()
    {
        var snapshot = _snapshotProvider();
        foreach (var action in snapshot.Actions)
        {
            if (string.Equals(action.ActionName, _actionName, StringComparison.Ordinal))
            {
                var first = action.Bindings.Count > 0 ? action.Bindings[0] : null;
                return first is null || first.BindingKind == InputBindingKind.Unbound ? null : first;
            }
        }

        return null;
    }

    /// <summary>进入监听下一次输入的状态，并清除此前挂起的冲突与拒绝记录。</summary>
    public void BeginListening()
    {
        PendingConflict = null;
        WasLastAttemptRejected = false;
        LastRejectedBinding = null;
        Status = RebindRowStatus.Listening;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>取消当前监听或冲突确认态，回到空闲状态。</summary>
    public void Cancel()
    {
        if (Status == RebindRowStatus.Idle && PendingConflict is null)
        {
            return;
        }

        PendingConflict = null;
        Status = RebindRowStatus.Idle;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>处理监听状态下捕获到的候选输入绑定。</summary>
    /// <param name="candidate">捕获到的输入绑定描述。</param>
    /// <returns>处理结果。</returns>
    public RebindAttemptOutcome HandleCapturedBinding(InputBindingDescriptor candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (Status != RebindRowStatus.Listening)
        {
            return new RebindAttemptOutcome(Handled: false, Applied: false);
        }

        if (_promptOnConflict)
        {
            return TryApplyWithConflictPrompt(candidate);
        }

        return ApplyBindingInternal(candidate, swapIfTaken: true);
    }

    /// <summary>确认挂起的键位冲突并执行与冲突动作的键位互换。</summary>
    /// <returns>提交结果；若当前无挂起冲突则返回 <see langword="null" />。</returns>
    public InputRebindResult? ConfirmConflictSwap()
    {
        if (Status != RebindRowStatus.AwaitingConflictConfirmation || PendingConflict is null)
        {
            return null;
        }

        var proposed = PendingConflict.ProposedBinding;
        var outcome = ApplyBindingInternal(proposed, swapIfTaken: true);
        return outcome.Applied ? _lastResult : null;
    }

    /// <summary>将当前动作重置为默认绑定。</summary>
    public void ResetToDefault()
    {
        PendingConflict = null;
        WasLastAttemptRejected = false;
        LastRejectedBinding = null;
        Status = RebindRowStatus.Idle;
        _resetAction(_actionName);
        StateChanged?.Invoke(this, EventArgs.Empty);
        ResetCommitted?.Invoke(this, new RebindResetEventArgs(_actionName, GetCurrentPrimaryBinding()));
    }

    private RebindAttemptOutcome TryApplyWithConflictPrompt(InputBindingDescriptor candidate)
    {
        // 先以 swapIfTaken=false 探测：无冲突则直接生效；冲突时由 SwappedActionName 给出占用动作名。
        var probe = _rebindExecutor(_actionName, candidate, false);
        _lastResult = probe;
        if (probe.Changed)
        {
            PendingConflict = null;
            WasLastAttemptRejected = false;
            LastRejectedBinding = null;
            Status = RebindRowStatus.Idle;
            StateChanged?.Invoke(this, EventArgs.Empty);
            RebindCommitted?.Invoke(this, new RebindCommittedEventArgs(probe));
            return new RebindAttemptOutcome(Handled: true, Applied: true);
        }

        if (!string.IsNullOrEmpty(probe.SwappedActionName))
        {
            PendingConflict = new RebindConflictInfo(_actionName, probe.SwappedActionName, candidate);
            WasLastAttemptRejected = false;
            LastRejectedBinding = null;
            Status = RebindRowStatus.AwaitingConflictConfirmation;
            StateChanged?.Invoke(this, EventArgs.Empty);
            ConflictDetected?.Invoke(this, new RebindConflictEventArgs(PendingConflict));
            return new RebindAttemptOutcome(Handled: true, Applied: false, Conflict: PendingConflict);
        }

        PendingConflict = null;
        WasLastAttemptRejected = true;
        LastRejectedBinding = candidate;
        Status = RebindRowStatus.Idle;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return new RebindAttemptOutcome(Handled: true, Applied: false, Rejected: true);
    }

    private RebindAttemptOutcome ApplyBindingInternal(InputBindingDescriptor candidate, bool swapIfTaken)
    {
        var result = _rebindExecutor(_actionName, candidate, swapIfTaken);
        _lastResult = result;
        PendingConflict = null;
        WasLastAttemptRejected = !result.Changed;
        LastRejectedBinding = result.Changed ? null : candidate;
        Status = RebindRowStatus.Idle;
        StateChanged?.Invoke(this, EventArgs.Empty);

        if (result.Changed)
        {
            RebindCommitted?.Invoke(this, new RebindCommittedEventArgs(result));
            return new RebindAttemptOutcome(Handled: true, Applied: true);
        }

        return new RebindAttemptOutcome(Handled: true, Applied: false, Rejected: true);
    }
}
