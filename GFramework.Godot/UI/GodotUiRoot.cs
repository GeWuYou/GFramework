// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Game.Abstractions.UI;

namespace GFramework.Godot.UI;

/// <summary>Default native UI host. Visual layers, modal shields and focus are mounted beneath this node.</summary>
/// <remarks>Attach it before constructing UiService. Stop the service before freeing this root.</remarks>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public partial class GodotUiRoot : Node, IUiHost
{
    private readonly Dictionary<int, CanvasLayer> _layers = [];
    private readonly Dictionary<IUiView, Control> _mounts = [];

    /// <summary>
    ///     获取或设置模态遮罩样式与点击关闭策略配置。
    /// </summary>
    public GodotUiRootOptions Options { get; set; } = new();

    /// <summary>
    ///     获取或设置可选关联的 <see cref="IUiService" />；当 <see cref="GodotUiRootOptions.ClickShieldToDismissModal" /> 开启且未设置自定义回调时用于执行返回关闭。
    /// </summary>
    public IUiService? UiService
    {
        get;
        set;
    }

    /// <inheritdoc />
    public void Attach(IUiView view, int layer, long order)
    {
        if (view is not GodotUiView native)
            throw new ArgumentException("GodotUiRoot requires a GodotUiView lease.", nameof(view));
        if (_mounts.TryGetValue(view, out var existing))
        {
            if (GodotObject.IsInstanceValid(existing) &&
                !existing.IsQueuedForDeletion() &&
                existing.GetParent() is { } parent &&
                GodotObject.IsInstanceValid(parent))
            {
                // Singleton reuse updates native child order as well as the service's logical input order.
                parent.MoveChild(existing, -1);
                return;
            }

            _mounts.Remove(view);
        }
        if (!_layers.TryGetValue(layer, out var canvas) ||
            !GodotObject.IsInstanceValid(canvas) ||
            canvas.IsQueuedForDeletion())
        {
            canvas = new CanvasLayer { Name = "UiLayer" + layer.ToString(CultureInfo.InvariantCulture), Layer = layer };
            AddChild(canvas);
            _layers[layer] = canvas;
        }
        var mount = new Control { Name = "View" + order.ToString(CultureInfo.InvariantCulture), MouseFilter = Control.MouseFilterEnum.Ignore, ProcessMode = ProcessModeEnum.Always };
        mount.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        mount.Hide();
        native.Mount = mount;
        _mounts.Add(view, mount);
        canvas.AddChild(mount);
        if (native.Options.Modal)
        {
            AttachModalShield(mount, native);
        }
        mount.AddChild(native.Control);
    }

    private void AttachModalShield(Control mount, GodotUiView native)
    {
        var shieldColor = Options?.ModalShieldColor ?? new Color(0f, 0f, 0f, 0.55f);
        var shield = new ColorRect { Name = "ModalShield", Color = shieldColor, MouseFilter = Control.MouseFilterEnum.Stop };
        shield.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shield.GuiInput += @event => HandleModalShieldInput(@event, native);
        mount.AddChild(shield);
    }

    private void HandleModalShieldInput(InputEvent @event, GodotUiView native)
    {
        if (Options?.ClickShieldToDismissModal != true)
            return;
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            return;
        if (Options.OnModalShieldClicked is { } handler)
        {
            handler(native);
            return;
        }

        if (native.Options.AllowBack && UiService is { } uiService)
        {
            _ = DispatchModalShieldCancelAsync(uiService, native.Options.CapturedActions.HasFlag(UiInputActionMask.Cancel));
        }
    }

    private static async Task DispatchModalShieldCancelAsync(IUiService uiService, bool capturesCancel)
    {
        try
        {
            // 在同一次排队操作内完成关闭决策：若该模态视图捕获 Cancel 则走语义动作分发（未处理时由队列内自动回退关闭），
            // 否则直接提交一次 BackAsync，避免拆成两次排队操作导致中间插入的新窗口被误关。
            if (capturesCancel)
            {
                _ = await uiService.DispatchActionAsync(UiInputAction.Cancel).ConfigureAwait(true);
            }
            else
            {
                _ = await uiService.BackAsync().ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
            // 取消关闭属于预期控制流。
        }
        catch (Exception ex)
        {
            GD.PushError($"[GodotUiRoot] Modal shield cancel failed: {ex}");
        }
    }
    /// <inheritdoc />
    public void Detach(IUiView view)
    {
        if (!_mounts.Remove(view, out var mount))
            return;
        if (view is GodotUiView owned)
            owned.Mount = null;
        if (view is GodotUiView native && GodotObject.IsInstanceValid(native.Control) && native.Control.GetParent() == mount)
            mount.RemoveChild(native.Control);
        if (GodotObject.IsInstanceValid(mount) && !mount.IsQueuedForDeletion())
            mount.QueueFree();
    }
    /// <inheritdoc />
    public object? CaptureFocus()
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree())
            return null;

        var owner = GetViewport()?.GuiGetFocusOwner();
        return owner is not null && GodotObject.IsInstanceValid(owner) && !owner.IsQueuedForDeletion()
            ? owner
            : null;
    }

    /// <inheritdoc />
    public void Focus(IUiView view)
    {
        if (view is not GodotUiView native || !native.IsAlive || !GodotObject.IsInstanceValid(native.Control))
            return;

        if (native.Control is IGodotUiInitialFocus initialFocus &&
            initialFocus.GetInitialFocusControl() is { } preferred &&
            CanReceiveFocus(preferred) &&
            preferred.GetFocusModeWithOverride() != Control.FocusModeEnum.None)
        {
            preferred.GrabFocus();
            return;
        }

        Control? fallbackTarget = null;
        foreach (var control in GodotUiView.EnumerateControls(native.Control))
        {
            if (!CanReceiveFocus(control))
                continue;

            var focusMode = control.GetFocusModeWithOverride();
            if (focusMode == Control.FocusModeEnum.All)
            {
                control.GrabFocus();
                return;
            }

            if (fallbackTarget is null && focusMode != Control.FocusModeEnum.None)
            {
                fallbackTarget = control;
            }
        }

        if (fallbackTarget is not null)
        {
            fallbackTarget.GrabFocus();
            return;
        }

        if (GodotObject.IsInstanceValid(this) && IsInsideTree())
        {
            GetViewport()?.GuiReleaseFocus();
        }
    }

    /// <inheritdoc />
    public void RestoreFocus(object? bookmark)
    {
        if (bookmark is Control control &&
            CanReceiveFocus(control) &&
            control.GetFocusModeWithOverride() != Control.FocusModeEnum.None)
        {
            control.GrabFocus();
            return;
        }

        if (GodotObject.IsInstanceValid(this) && IsInsideTree())
        {
            var currentOwner = GetViewport()?.GuiGetFocusOwner();
            if (currentOwner is null || !CanReceiveFocus(currentOwner))
            {
                GetViewport()?.GuiReleaseFocus();
            }
        }
    }

    private static bool CanReceiveFocus(Control control) =>
        GodotObject.IsInstanceValid(control) &&
        control.IsInsideTree() &&
        control.IsVisibleInTree() &&
        !control.IsQueuedForDeletion() &&
        control is not BaseButton { Disabled: true };
}
