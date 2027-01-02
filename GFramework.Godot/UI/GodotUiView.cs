// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;

namespace GFramework.Godot.UI;

/// <summary>Owns a Godot Control instance and preserves its authored input settings across activation changes.</summary>
/// <remarks>The UI service disposes this lease on the Godot thread. Scene scripts never need a page-provider interface.</remarks>
public sealed class GodotUiView : IUiView, IUiActionTarget, IUiOptionsAwareView
{
    private readonly Dictionary<Control, (Control.MouseFilterEnum Mouse, Control.FocusModeEnum Focus)> _input = [];
    private readonly Node.ProcessModeEnum _processMode;
    private readonly bool _ownsControl;
    private readonly Action? _onDisposed;
    private bool _disposed;
    private bool _active;

    /// <summary>Creates an owned lease around a detached scene.</summary>
    /// <param name="control">Detached scene instance, transferred to this lease.</param>
    /// <param name="options">Registered route policy.</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public GodotUiView(Control control, UiRouteOptions options)
        : this(control, options, ownsControl: true, routeKey: null)
    {
    }

    /// <summary>Creates a native view wrapper with explicit ownership and route key metadata.</summary>
    /// <param name="control">Target Godot Control instance.</param>
    /// <param name="options">Registered route policy.</param>
    /// <param name="ownsControl">When <see langword="false" />, disposing the view hides and restores authored input without calling <see cref="Node.QueueFree" />.</param>
    /// <param name="routeKey">Optional stable route key used for per-route scrim and diagnostics resolution.</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public GodotUiView(Control control, UiRouteOptions options, bool ownsControl, string? routeKey = null)
        : this(control, options, ownsControl, routeKey, hideImmediately: true)
    {
    }

    /// <summary>Creates a native view wrapper with explicit control over whether the control is hidden immediately on construction.</summary>
    /// <param name="control">Target Godot Control instance.</param>
    /// <param name="options">Registered route policy.</param>
    /// <param name="ownsControl">Whether this view owns and frees the underlying control on disposal.</param>
    /// <param name="routeKey">Optional stable route key.</param>
    /// <param name="hideImmediately">When <see langword="false" />, defers hiding until the UI service accepts the mount.</param>
    /// <param name="onDisposed">Optional callback invoked when this view lease is disposed.</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    internal GodotUiView(
        Control control,
        UiRouteOptions options,
        bool ownsControl,
        string? routeKey,
        bool hideImmediately,
        Action? onDisposed = null)
    {
        Control = control ?? throw new ArgumentNullException(nameof(control));
        Options = options ?? throw new ArgumentNullException(nameof(options));
        _ownsControl = ownsControl;
        _onDisposed = onDisposed;
        RouteKey = routeKey;
        _processMode = control.ProcessMode;
        if (hideImmediately)
        {
            control.Hide();
        }
    }

    /// <summary>Gets whether <see cref="OpenAsync" /> has started for this view lease.</summary>
    internal bool HasOpened
    {
        get;
        private set;
    }

    /// <summary>Gets the optional route key associated with this native view.</summary>
    public string? RouteKey
    {
        get;
    }

    /// <summary>Gets whether this view is currently interactive and not covered by a higher modal view.</summary>
    public bool IsActive => _active;

    /// <summary>Gets whether this view retains its Control instance instead of freeing it on close.</summary>
    public bool RetainInstance => Options.RetainInstance || !_ownsControl;

    /// <summary>
    ///     Gets whether this view owns the underlying <see cref="Control" /> and frees it via <see cref="Node.QueueFree" />
    ///     when disposed (including during <see cref="GFramework.Game.UI.UiService.StopAsync" /> for retained views).
    /// </summary>
    public bool OwnsControl => _ownsControl;

    /// <summary>Gets the owned native view for mounting and native focus handling.</summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public Control Control
    {
        get;
    }
    /// <summary>Gets the route policy shared with the service.</summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public UiRouteOptions Options
    {
        get;
        private set;
    }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public void ApplyEffectiveOptions(UiRouteOptions options)
    {
        Options = options ?? throw new ArgumentNullException(nameof(options));
    }
    /// <summary>Gets or sets the host-owned mount, including any modal shield.</summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    internal Control? Mount
    {
        get; set;
    }
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public bool IsAlive => !_disposed && GodotObject.IsInstanceValid(Control) && !Control.IsQueuedForDeletion();
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        HasOpened = true;
        Control.ProcessMode = ResolveProcessMode(_processMode, Options.ContinueProcessingWhenPaused);
        return Control is IGodotUiLifecycle lifecycle ? lifecycle.OpenAsync(cancellationToken) : Task.CompletedTask;
    }

    /// <summary>Prevents an inherited mode from adopting the Always-processing UI mount while preserving explicit authored modes.</summary>
    /// <param name="authoredMode">The view root mode before mounting.</param>
    /// <param name="continueWhenPaused">Whether route policy explicitly keeps the view running during scene pause.</param>
    /// <returns>The effective root mode used while the view is open.</returns>
    internal static Node.ProcessModeEnum ResolveProcessMode(Node.ProcessModeEnum authoredMode, bool continueWhenPaused)
    {
        if (continueWhenPaused)
        {
            return Node.ProcessModeEnum.Always;
        }
        return authoredMode == Node.ProcessModeEnum.Inherit ? Node.ProcessModeEnum.Pausable : authoredMode;
    }
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public Task CloseAsync(CancellationToken cancellationToken = default) =>
        Control is IGodotUiLifecycle lifecycle ? lifecycle.CloseAsync(cancellationToken) : Task.CompletedTask;
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public void SetVisible(bool visible)
    {
        if (!IsAlive)
            return;
        Control.Visible = visible;
        if (Mount is not null && GodotObject.IsInstanceValid(Mount))
            Mount.Visible = visible;
    }
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public void SetActive(bool active)
    {
        if (!IsAlive)
            return;
        var changed = _active != active;
        _active = active;
        if (active)
        {
            foreach (var pair in _input)
            {
                if (!GodotObject.IsInstanceValid(pair.Key))
                    continue;
                pair.Key.MouseFilter = pair.Value.Mouse;
                pair.Key.FocusMode = pair.Value.Focus;
            }
            _input.Clear();
            if (changed && Control is IGodotUiActivation activation)
                activation.OnActivated();
        }
        else
        {
            foreach (var item in EnumerateControls(Control))
            {
                if (item.MouseFilter == Control.MouseFilterEnum.Ignore &&
                    item.FocusMode == Control.FocusModeEnum.None)
                {
                    continue;
                }

                if (!_input.ContainsKey(item))
                    _input[item] = (item.MouseFilter, item.FocusMode);
                item.MouseFilter = Control.MouseFilterEnum.Ignore;
                item.FocusMode = Control.FocusModeEnum.None;
                if (item.IsInsideTree())
                    item.ReleaseFocus();
            }
            if (changed && Control is IGodotUiActivation activation)
                activation.OnDeactivated();
        }
    }

    /// <summary>
    ///     当本视图当前被上层模态覆盖处于非激活态时，接管指定子控件的原始 <see cref="Control.FocusModeEnum" /> 恢复值，
    ///     将其写入内部恢复缓存而不立即启用控件，待模态关闭视图重新激活（或非托管视图释放）时统一恢复。
    /// </summary>
    /// <param name="control">属于本视图子树的目标控件。</param>
    /// <param name="originalFocusMode">焦点策略记录的原始焦点模式。</param>
    /// <returns>成功移交至本视图恢复缓存返回 <see langword="true" />。</returns>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    internal bool TryDeferFocusModeRestore(Control control, Control.FocusModeEnum originalFocusMode)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (_active || !IsAlive || !GodotObject.IsInstanceValid(control) || control.IsQueuedForDeletion())
        {
            return false;
        }

        if (!IsSameOrDescendant(Control, control))
        {
            return false;
        }

        return UpdateSavedFocusMode(_input, control, control.MouseFilter, originalFocusMode);
    }

    /// <summary>
    ///     在非激活视图的输入恢复缓存中写入待恢复的原始焦点模式，保留已缓存的原始 <see cref="Control.MouseFilterEnum" />（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TControl">控件键类型。</typeparam>
    /// <param name="savedInput">视图输入恢复缓存表。</param>
    /// <param name="control">目标控件引用。</param>
    /// <param name="currentMouseFilter">控件当前的鼠标过滤模式（仅当缓存尚无记录时使用）。</param>
    /// <param name="originalFocusMode">退出焦点策略后应恢复的原始焦点模式。</param>
    /// <returns>始终返回 <see langword="true" />。</returns>
    internal static bool UpdateSavedFocusMode<TControl>(
        Dictionary<TControl, (Control.MouseFilterEnum Mouse, Control.FocusModeEnum Focus)> savedInput,
        TControl control,
        Control.MouseFilterEnum currentMouseFilter,
        Control.FocusModeEnum originalFocusMode)
        where TControl : notnull
    {
        ArgumentNullException.ThrowIfNull(savedInput);
        if (savedInput.TryGetValue(control, out var existing))
        {
            savedInput[control] = (existing.Mouse, originalFocusMode);
            return true;
        }

        savedInput[control] = (currentMouseFilter, originalFocusMode);
        return true;
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Walks live Godot Node parent chain.")]
    private static bool IsSameOrDescendant(Node root, Node candidate)
    {
        for (Node? current = candidate; current is not null && GodotObject.IsInstanceValid(current); current = current.GetParent())
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return false;
    }
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken = default) =>
        Control is IUiActionTarget target ? target.HandleActionAsync(action, cancellationToken) : Task.FromResult(false);
    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    public ValueTask DisposeAsync()
    {
        if (_disposed)
            return ValueTask.CompletedTask;
        _disposed = true;
        try
        {
            var isValid = GodotObject.IsInstanceValid(Control);
            var isQueuedForDeletion = isValid && Control.IsQueuedForDeletion();
            var isInsideTree = isValid && Control.IsInsideTree();
            _ = TryDisposeControl(
                _ownsControl,
                isValid,
                isQueuedForDeletion,
                isInsideTree,
                restoreAuthoredInput: RestoreAuthoredInput,
                hideControl: () => Control.Visible = false,
                queueFreeControl: () =>
                {
                    _input.Clear();
                    Control.QueueFree();
                },
                freeControlImmediately: () =>
                {
                    _input.Clear();
                    Control.Free();
                });
            if (_ownsControl)
            {
                _input.Clear();
            }
        }
        finally
        {
            _onDisposed?.Invoke();
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    ///     根据所有权与节点存活状态执行视图释放决策（纯托管可测试辅助）：
    ///     非托管控件恢复原始输入属性并隐藏且不释放；托管控件仅在实例有效且未入删除队列时执行 <c>QueueFree</c>，避免重复释放。
    /// </summary>
    /// <param name="ownsControl">视图是否拥有底层控件释放权。</param>
    /// <param name="isValid">底层原生实例当前是否有效。</param>
    /// <param name="isQueuedForDeletion">底层原生实例是否已加入删除队列。</param>
    /// <param name="restoreAuthoredInput">恢复非托管控件原始输入属性（<c>MouseFilter</c>/<c>FocusMode</c>）的回调。</param>
    /// <param name="hideControl">隐藏非托管控件的回调。</param>
    /// <param name="queueFreeControl">将托管控件加入删除队列的回调。</param>
    /// <returns>实际触发了原生控件释放时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    internal static bool TryDisposeControl(
        bool ownsControl,
        bool isValid,
        bool isQueuedForDeletion,
        Action restoreAuthoredInput,
        Action hideControl,
        Action queueFreeControl) =>
        TryDisposeControl(
            ownsControl,
            isValid,
            isQueuedForDeletion,
            isInsideTree: true,
            restoreAuthoredInput,
            hideControl,
            queueFreeControl,
            freeControlImmediately: queueFreeControl);

    /// <summary>
    ///     根据所有权、节点存活状态与在树状态执行视图释放决策（纯托管可测试辅助）：
    ///     非托管控件恢复原始输入属性并隐藏且不释放；托管控件在树内时执行 <c>QueueFree</c>，离树孤儿节点立即执行 <c>Free</c> 防止退出泄漏。
    /// </summary>
    /// <param name="ownsControl">视图是否拥有底层控件释放权。</param>
    /// <param name="isValid">底层原生实例当前是否有效。</param>
    /// <param name="isQueuedForDeletion">底层原生实例是否已加入删除队列。</param>
    /// <param name="isInsideTree">底层原生实例当前是否仍在场景树内。</param>
    /// <param name="restoreAuthoredInput">恢复非托管控件原始输入属性（<c>MouseFilter</c>/<c>FocusMode</c>）的回调。</param>
    /// <param name="hideControl">隐藏非托管控件的回调。</param>
    /// <param name="queueFreeControl">将仍在树内的托管控件加入删除队列的回调。</param>
    /// <param name="freeControlImmediately">立即释放离树孤儿托管控件的回调。</param>
    /// <returns>实际触发了原生控件释放时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    internal static bool TryDisposeControl(
        bool ownsControl,
        bool isValid,
        bool isQueuedForDeletion,
        bool isInsideTree,
        Action restoreAuthoredInput,
        Action hideControl,
        Action queueFreeControl,
        Action freeControlImmediately)
    {
        ArgumentNullException.ThrowIfNull(restoreAuthoredInput);
        ArgumentNullException.ThrowIfNull(hideControl);
        ArgumentNullException.ThrowIfNull(queueFreeControl);
        ArgumentNullException.ThrowIfNull(freeControlImmediately);

        if (!ownsControl)
        {
            restoreAuthoredInput();
            if (isValid && !isQueuedForDeletion)
            {
                hideControl();
            }

            return false;
        }

        if (isValid && !isQueuedForDeletion)
        {
            if (isInsideTree)
            {
                queueFreeControl();
            }
            else
            {
                freeControlImmediately();
            }

            return true;
        }

        return false;
    }

    /// <summary>
    ///     安全释放从未打开但由框架托管的预创建保留控件（纯托管可测试辅助），避免对已释放或已入删除队列的节点重复释放。
    /// </summary>
    /// <param name="isValid">控件实例是否有效。</param>
    /// <param name="isQueuedForDeletion">控件是否已加入删除队列。</param>
    /// <param name="queueFreeControl">执行延迟释放的回调。</param>
    /// <returns>实际触发释放返回 <see langword="true" />。</returns>
    internal static bool TryDisposeUnusedControl(bool isValid, bool isQueuedForDeletion, Action queueFreeControl) =>
        TryDisposeUnusedControl(isValid, isQueuedForDeletion, isInsideTree: true, queueFreeControl, freeControlImmediately: queueFreeControl);

    /// <summary>
    ///     根据在树状态安全释放从未打开但由框架托管的预创建保留控件（纯托管可测试辅助）：
    ///     在树内调用 <c>QueueFree</c>，离树孤儿控件立即调用 <c>Free</c> 避免关停时发生 <c>ObjectDB</c> 泄漏。
    /// </summary>
    /// <param name="isValid">控件实例是否有效。</param>
    /// <param name="isQueuedForDeletion">控件是否已加入删除队列。</param>
    /// <param name="isInsideTree">控件当前是否仍在场景树内。</param>
    /// <param name="queueFreeControl">对在树控件执行延迟释放的回调。</param>
    /// <param name="freeControlImmediately">对离树孤儿控件执行立即释放的回调。</param>
    /// <returns>实际触发释放返回 <see langword="true" />。</returns>
    internal static bool TryDisposeUnusedControl(
        bool isValid,
        bool isQueuedForDeletion,
        bool isInsideTree,
        Action queueFreeControl,
        Action freeControlImmediately)
    {
        ArgumentNullException.ThrowIfNull(queueFreeControl);
        ArgumentNullException.ThrowIfNull(freeControlImmediately);
        if (!isValid || isQueuedForDeletion)
        {
            return false;
        }

        if (isInsideTree)
        {
            queueFreeControl();
        }
        else
        {
            freeControlImmediately();
        }

        return true;
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    private void RestoreAuthoredInput()
    {
        foreach (var pair in _input)
        {
            if (!GodotObject.IsInstanceValid(pair.Key))
            {
                continue;
            }

            pair.Key.MouseFilter = pair.Value.Mouse;
            pair.Key.FocusMode = pair.Value.Focus;
        }

        _input.Clear();
    }
    /// <summary>Visits native controls in pre-order using an explicit stack without recursive iterator allocations.</summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot Control/Node native runtime.")]
    internal static IEnumerable<Control> EnumerateControls(Node node)
    {
        var stack = new Stack<Node>();
        stack.Push(node);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current is Control control)
                yield return control;

            var childCount = current.GetChildCount();
            for (var i = childCount - 1; i >= 0; i--)
            {
                stack.Push(current.GetChild(i));
            }
        }
    }
}
