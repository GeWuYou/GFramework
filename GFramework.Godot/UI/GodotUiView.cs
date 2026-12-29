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
    {
        Control = control ?? throw new ArgumentNullException(nameof(control));
        Options = options ?? throw new ArgumentNullException(nameof(options));
        _ownsControl = ownsControl;
        RouteKey = routeKey;
        _processMode = control.ProcessMode;
        control.Hide();
    }

    /// <summary>Gets the optional route key associated with this native view.</summary>
    public string? RouteKey
    {
        get;
    }

    /// <summary>Gets whether this view retains its Control instance instead of freeing it on close.</summary>
    public bool RetainInstance => Options.RetainInstance || !_ownsControl;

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
        if (!_ownsControl)
        {
            RestoreAuthoredInput();
            if (GodotObject.IsInstanceValid(Control) && !Control.IsQueuedForDeletion())
            {
                Control.Visible = false;
            }

            return ValueTask.CompletedTask;
        }

        _input.Clear();
        if (GodotObject.IsInstanceValid(Control) && !Control.IsQueuedForDeletion())
            Control.QueueFree();
        return ValueTask.CompletedTask;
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
