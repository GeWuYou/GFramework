// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using GFramework.Core.Abstractions.Pause;

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管局内/本地子模态栈协调器：统一管理优先级与后进先出（LIFO）弹窗层级、单活/互斥分组策略、
///     重复打开防护、打开后交互防抖窗口、<c>Esc</c>/<c>ui_cancel</c> 优先级消费钩子、
///     <see cref="IPauseStackManager" /> 暂停令牌生命周期以及面向 <see cref="GodotUiInputBridgeOptions.FocusRootResolver" /> 的焦点根解析。
/// </summary>
/// <param name="pauseManager">可选暂停栈管理器。</param>
/// <param name="allowStacking">是否允许多个模态同时堆叠（<see langword="false" /> 时新开模态自动先关闭当前栈顶模态）。</param>
/// <param name="clockMilliseconds">可选单调毫秒时钟提供器（为空时使用 <see cref="System.Environment.TickCount64" />）。</param>
public sealed class UiModalStackCoordinator(
    IPauseStackManager? pauseManager,
    bool allowStacking,
    Func<long>? clockMilliseconds) : IDisposable
{
    private readonly Func<long> _clock = clockMilliseconds ?? GetDefaultTickCountMilliseconds;
    private readonly List<ActiveModalRecord> _stack = [];
    private bool _disposed;

    /// <summary>使用默认单调时钟初始化局内/本地子模态栈协调器。</summary>
    /// <param name="pauseManager">可选暂停栈管理器。</param>
    /// <param name="allowStacking">是否允许多个模态同时堆叠（<see langword="false" /> 时新开模态自动先关闭当前全部活跃模态）。</param>
    public UiModalStackCoordinator(
        IPauseStackManager? pauseManager = null,
        bool allowStacking = true)
        : this(pauseManager, allowStacking, clockMilliseconds: null)
    {
    }

    /// <summary>获取当前活跃模态数量。</summary>
    public int Count => _stack.Count;

    /// <summary>获取当前是否存在活跃模态。</summary>
    public bool HasActiveModal => _stack.Count > 0;

    /// <summary>获取当前栈顶模态标识；栈空时返回 <see langword="null" />。</summary>
    public string? TopModalId => _stack.Count > 0 ? _stack[^1].Entry.ModalId : null;

    /// <summary>获取当前栈顶模态条目；栈空时返回 <see langword="null" />。</summary>
    public UiModalEntry? TopEntry => _stack.Count > 0 ? _stack[^1].Entry : null;

    /// <summary>
    ///     获取或设置当活跃模态栈为空或各条目均未提供有效 <see cref="UiModalEntry.FocusRootResolver" /> 时的回退焦点根解析委托。
    /// </summary>
    public Func<Control?>? FallbackFocusRootResolver
    {
        get;
        set;
    }

    /// <summary>获取或设置可选控件有效性探针（供纯托管单元测试在不触发 Godot 原生互操作的前提下验证焦点根解析）。</summary>
    internal Func<Control, bool>? FocusRootValidityCheck
    {
        get;
        set;
    }

    /// <summary>当活跃模态栈发生变化时触发。</summary>
    public event EventHandler? StackChanged;

    /// <summary>判断指定模态是否已在栈中活跃。</summary>
    /// <param name="modalId">模态标识。</param>
    /// <returns>若已在栈中则返回 <see langword="true" />。</returns>
    public bool IsOpen(string modalId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modalId);
        return FindIndex(modalId) >= 0;
    }

    /// <summary>
    ///     将模态按 <see cref="UiModalEntry.Priority" />（同优先级按 LIFO）压入栈中；
    ///     若相同 <c>ModalId</c> 已活跃则忽略并返回 <see langword="false" />。
    ///     当配置了非空 <see cref="UiModalEntry.ExclusivityGroup" /> 时，会先关闭同互斥分组内已有活跃模态。
    /// </summary>
    /// <param name="entry">待打开的模态条目。</param>
    /// <returns>成功压栈返回 <see langword="true" />；重复打开或已释放返回 <see langword="false" />。</returns>
    public bool Push(UiModalEntry entry)
    {
        ValidateEntry(entry);
        if (_disposed || FindIndex(entry.ModalId) >= 0)
        {
            return false;
        }

        var closedAny = false;
        if (!allowStacking && _stack.Count > 0)
        {
            closedAny = CloseAllCore();
        }
        else if (!string.IsNullOrWhiteSpace(entry.ExclusivityGroup))
        {
            closedAny = CloseExclusivityGroupCore(entry.ExclusivityGroup);
        }

        return CompletePush(entry, closedAny);
    }

    /// <summary>
    ///     以互斥方式压入模态：若指定了 <paramref name="exclusivityGroup" /> 或条目的 <see cref="UiModalEntry.ExclusivityGroup" />，
    ///     仅关闭该互斥分组内的既有活跃模态；若均未指定，则关闭当前全部活跃模态后再压入新条目。
    /// </summary>
    /// <param name="entry">待打开的模态条目。</param>
    /// <param name="exclusivityGroup">可选覆写互斥分组名称；为空时沿用 <paramref name="entry" /> 自身分组或执行全局互斥。</param>
    /// <returns>成功压栈返回 <see langword="true" />；重复打开或已释放返回 <see langword="false" />。</returns>
    public bool PushExclusive(UiModalEntry entry, string? exclusivityGroup = null)
    {
        ValidateEntry(entry);
        if (_disposed || FindIndex(entry.ModalId) >= 0)
        {
            return false;
        }

        var effectiveGroup = !string.IsNullOrWhiteSpace(exclusivityGroup)
            ? exclusivityGroup
            : entry.ExclusivityGroup;
        var effectiveEntry = !string.IsNullOrWhiteSpace(exclusivityGroup) &&
                             !string.Equals(entry.ExclusivityGroup, exclusivityGroup, StringComparison.Ordinal)
            ? entry with
            {
                ExclusivityGroup = exclusivityGroup,
            }
            : entry;

        var closedAny = !string.IsNullOrWhiteSpace(effectiveGroup)
            ? CloseExclusivityGroupCore(effectiveGroup)
            : CloseAllCore();

        return CompletePush(effectiveEntry, closedAny);
    }

    /// <summary>
    ///     检查指定模态（或 <paramref name="modalId" /> 为 <see langword="null" /> 时的当前栈顶模态）是否仍处于打开后的防抖保护期内。
    /// </summary>
    /// <param name="modalId">可选目标模态标识；为空时检查当前栈顶模态。</param>
    /// <returns>若目标模态处于 <see cref="UiModalEntry.ConfirmDebounceMs" /> 防抖窗口内则返回 <see langword="true" />。</returns>
    public bool IsInputDebounced(string? modalId = null)
    {
        if (_stack.Count == 0)
        {
            return false;
        }

        ActiveModalRecord record;
        if (modalId is null)
        {
            record = _stack[^1];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(modalId))
            {
                return false;
            }

            var idx = FindIndex(modalId);
            if (idx < 0)
            {
                return false;
            }

            record = _stack[idx];
        }

        return IsWithinDebounceWindow(record.OpenedAtMilliseconds, _clock(), record.Entry.ConfirmDebounceMs);
    }

    /// <summary>
    ///     自栈顶向下解析首个有效的活跃模态焦点根控件；若均未提供或无效，则回退至 <see cref="FallbackFocusRootResolver" />。
    ///     可直接绑定为 <see cref="GodotUiInputBridgeOptions.FocusRootResolver" />。
    /// </summary>
    /// <returns>当前应承接手柄/键盘导航的焦点根控件，或 <see langword="null" />。</returns>
    public Control? ResolveActiveFocusRoot()
    {
        for (var i = _stack.Count - 1; i >= 0; i--)
        {
            if (_stack[i].Entry.FocusRootResolver is not { } resolver)
            {
                continue;
            }

            var candidate = resolver();
            if (candidate is not null && IsFocusRootCandidateValid(candidate))
            {
                return candidate;
            }
        }

        if (FallbackFocusRootResolver is { } fallback)
        {
            var fallbackCandidate = fallback();
            if (fallbackCandidate is not null && IsFocusRootCandidateValid(fallbackCandidate))
            {
                return fallbackCandidate;
            }
        }

        return null;
    }

    /// <summary>从栈中移除指定模态并释放其持有的暂停令牌（不会重复触发 <c>OnDismiss</c>）。</summary>
    /// <param name="modalId">模态标识。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    public bool Remove(string modalId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modalId);
        var idx = FindIndex(modalId);
        if (idx < 0)
        {
            return false;
        }

        var record = _stack[idx];
        _stack.RemoveAt(idx);
        ReleasePause(record);
        StackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>按条目引用精确移除指定模态并释放其暂停令牌（防止同名新模态被旧外壳误删）。</summary>
    /// <param name="entry">成功压栈时记录的模态条目引用。</param>
    /// <returns>在栈中找到并移除该精确条目返回 <see langword="true" />。</returns>
    public bool Remove(UiModalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var idx = -1;
        for (var i = 0; i < _stack.Count; i++)
        {
            if (ReferenceEquals(_stack[i].Entry, entry))
            {
                idx = i;
                break;
            }
        }

        if (idx < 0)
        {
            return false;
        }

        var record = _stack[idx];
        _stack.RemoveAt(idx);
        ReleasePause(record);
        StackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    ///     按栈顶优先级处理 <c>ui_cancel</c> / <c>Esc</c>：
    ///     先执行栈顶条目的 <c>BeforeCancel</c> 钩子，未消费时若允许取消则出栈并调用 <c>OnDismiss</c>，
    ///     若栈顶禁止取消则仍返回 <see langword="true" /> 以阻断取消事件穿透至底层玩法。
    /// </summary>
    /// <returns>若存在活跃模态并消费了本次取消输入则返回 <see langword="true" />；栈空返回 <see langword="false" />。</returns>
    public bool HandleCancel()
    {
        if (_stack.Count == 0)
        {
            return false;
        }

        var top = _stack[^1];
        if (top.Entry.BeforeCancel is { } beforeCancel && beforeCancel())
        {
            return true;
        }

        if (!top.Entry.DismissOnCancel)
        {
            return true;
        }

        // BeforeCancel 可能在回调期间修改模态栈（如新压入确认弹窗或移除当前条目），必须按原引用重新定位并仅在仍位于栈顶时移除。
        if (_stack.Count == 0 || !ReferenceEquals(_stack[^1].Entry, top.Entry))
        {
            return true;
        }

        _stack.RemoveAt(_stack.Count - 1);
        ReleasePause(top);
        top.Entry.OnDismiss();
        StackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>按栈顶优先顺序关闭并清空所有活跃模态。</summary>
    public void CloseAll()
    {
        if (CloseAllCore())
        {
            StackChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        while (_stack.Count > 0)
        {
            var top = _stack[^1];
            _stack.RemoveAt(_stack.Count - 1);
            ReleasePause(top);
        }
    }

    internal static bool IsWithinDebounceWindow(long openedAtMs, long nowMs, int debounceMs)
    {
        if (debounceMs <= 0 || nowMs < openedAtMs)
        {
            return false;
        }

        return (nowMs - openedAtMs) < debounceMs;
    }

    private static void ValidateEntry(UiModalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (string.IsNullOrWhiteSpace(entry.ModalId))
        {
            throw new ArgumentException("ModalId cannot be null or whitespace.", nameof(entry));
        }

        if (entry.OnDismiss is null)
        {
            throw new ArgumentException("OnDismiss callback cannot be null.", nameof(entry));
        }
    }

    private bool CompletePush(UiModalEntry entry, bool closedAny)
    {
        if (_disposed || FindIndex(entry.ModalId) >= 0)
        {
            if (closedAny)
            {
                StackChanged?.Invoke(this, EventArgs.Empty);
            }

            return false;
        }

        PauseToken? pauseToken = null;
        if (pauseManager is not null && entry.PauseGroup.HasValue)
        {
            pauseToken = pauseManager.Push($"UiModal:{entry.ModalId}", entry.PauseGroup.Value);
        }

        var record = new ActiveModalRecord(entry, pauseToken, _clock());
        InsertByPriority(record);
        StackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void InsertByPriority(ActiveModalRecord record)
    {
        var insertAt = _stack.Count;
        while (insertAt > 0 && _stack[insertAt - 1].Entry.Priority > record.Entry.Priority)
        {
            insertAt--;
        }

        _stack.Insert(insertAt, record);
    }

    private bool CloseAllCore()
    {
        if (_stack.Count == 0)
        {
            return false;
        }

        while (_stack.Count > 0)
        {
            var top = _stack[^1];
            _stack.RemoveAt(_stack.Count - 1);
            ReleasePause(top);
            top.Entry.OnDismiss();
        }

        return true;
    }

    private bool CloseExclusivityGroupCore(string exclusivityGroup)
    {
        var closedAny = false;
        while (true)
        {
            var targetIdx = -1;
            for (var i = _stack.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_stack[i].Entry.ExclusivityGroup, exclusivityGroup, StringComparison.Ordinal))
                {
                    targetIdx = i;
                    break;
                }
            }

            if (targetIdx < 0)
            {
                break;
            }

            var record = _stack[targetIdx];
            _stack.RemoveAt(targetIdx);
            ReleasePause(record);
            closedAny = true;
            record.Entry.OnDismiss();
        }

        return closedAny;
    }

    private int FindIndex(string modalId)
    {
        for (var i = 0; i < _stack.Count; i++)
        {
            if (string.Equals(_stack[i].Entry.ModalId, modalId, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private void ReleasePause(ActiveModalRecord record)
    {
        if (pauseManager is not null && record.PauseToken is { IsValid: true } token)
        {
            pauseManager.Pop(token);
        }
    }

    private bool IsFocusRootCandidateValid(Control candidate) =>
        FocusRootValidityCheck is { } check
            ? check(candidate)
            : IsLiveGodotControlValid(candidate);

    private static long GetDefaultTickCountMilliseconds() => System.Environment.TickCount64;

    [ExcludeFromCodeCoverage(Justification = "Calls live GodotObject native validity checks.")]
    private static bool IsLiveGodotControlValid(Control candidate) =>
        GodotObject.IsInstanceValid(candidate) && !candidate.IsQueuedForDeletion();

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct ActiveModalRecord(
        UiModalEntry Entry,
        PauseToken? PauseToken,
        long OpenedAtMilliseconds);
}
