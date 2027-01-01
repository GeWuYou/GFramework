// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管局内/本地子模态栈协调器：统一管理后进先出（LIFO）弹窗层级、单活/叠层策略、
///     重复打开防护、<c>Esc</c>/<c>ui_cancel</c> 优先级消费钩子与 <see cref="IPauseStackManager" /> 暂停令牌生命周期，
///     使局内子弹窗无需绕过规则各自手写输入路由与暂停锁。
/// </summary>
/// <param name="pauseManager">可选暂停栈管理器。</param>
/// <param name="allowStacking">是否允许多个模态同时堆叠（<see langword="false" /> 时新开模态自动先关闭当前栈顶模态）。</param>
public sealed class UiModalStackCoordinator(
    IPauseStackManager? pauseManager = null,
    bool allowStacking = true) : IDisposable
{
    private readonly List<ActiveModalRecord> _stack = [];
    private bool _disposed;

    /// <summary>获取当前活跃模态数量。</summary>
    public int Count => _stack.Count;

    /// <summary>获取当前是否存在活跃模态。</summary>
    public bool HasActiveModal => _stack.Count > 0;

    /// <summary>获取当前栈顶模态标识；栈空时返回 <see langword="null" />。</summary>
    public string? TopModalId => _stack.Count > 0 ? _stack[^1].Entry.ModalId : null;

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

    /// <summary>将模态压入栈顶；若相同 <c>ModalId</c> 已活跃则忽略并返回 <see langword="false" />。</summary>
    /// <param name="entry">待打开的模态条目。</param>
    /// <returns>成功压栈返回 <see langword="true" />；重复打开或已释放返回 <see langword="false" />。</returns>
    public bool Push(UiModalEntry entry)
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

        if (_disposed || FindIndex(entry.ModalId) >= 0)
        {
            return false;
        }

        if (!allowStacking && _stack.Count > 0)
        {
            CloseAll();
        }

        PauseToken? pauseToken = null;
        if (pauseManager is not null && entry.PauseGroup.HasValue)
        {
            pauseToken = pauseManager.Push($"UiModal:{entry.ModalId}", entry.PauseGroup.Value);
        }

        _stack.Add(new ActiveModalRecord(entry, pauseToken));
        StackChanged?.Invoke(this, EventArgs.Empty);
        return true;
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

    /// <summary>按后进先出顺序关闭并清空所有活跃模态。</summary>
    public void CloseAll()
    {
        if (_stack.Count == 0)
        {
            return;
        }

        while (_stack.Count > 0)
        {
            var top = _stack[^1];
            _stack.RemoveAt(_stack.Count - 1);
            ReleasePause(top);
            top.Entry.OnDismiss();
        }

        StackChanged?.Invoke(this, EventArgs.Empty);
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

    private readonly record struct ActiveModalRecord(UiModalEntry Entry, PauseToken? PauseToken);
}
