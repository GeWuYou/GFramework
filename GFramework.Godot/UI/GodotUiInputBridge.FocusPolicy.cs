// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;

namespace GFramework.Godot.UI;

/// <summary>
///     <see cref="GodotUiInputBridge" /> 的事件驱动焦点策略实现（<see cref="UiFocusPolicy.GamepadOnly" />）：
///     手柄模式下启用活跃焦点根内交互控件焦点并自动挂载 <see cref="GodotFocusHelper.AttachFocusScrollTracking" />；
///     键鼠模式下释放非文本焦点并将托管控件恢复为 <see cref="Control.FocusModeEnum.None" />，零逐帧轮询开销。
/// </summary>
public partial class GodotUiInputBridge
{
    /// <summary>自定义非标准控件声明参与手柄焦点管理的元数据键名。</summary>
    public const string GamepadFocusableMetaKey = "gf_gamepad_focusable";

    private readonly List<Control> _policyManagedControls = [];
    private readonly HashSet<ulong> _policyManagedIds = [];
    private readonly HashSet<ulong> _policyTrackedScrollIds = [];
    private readonly List<IDisposable> _policyScrollHandles = [];
    private SceneTree? _policyHookedTree;
    private Viewport? _policyHookedViewport;
    private bool _policyDeviceHooked;
    private bool _policyWasGamepadMode;
    private bool _policySyncQueued;

    /// <summary>
    ///     请求在当前帧末合并执行一次焦点策略同步（自动去重，避免同帧批量建节点时重复遍历）。
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "Defers execution on live Godot SceneTree.")]
    public void RequestFocusPolicySync()
    {
        if (FocusPolicy != UiFocusPolicy.GamepadOnly || _policySyncQueued || !IsInsideTree())
        {
            return;
        }

        _policySyncQueued = true;
        CallDeferred(MethodName.FlushPendingFocusPolicySync);
    }

    /// <summary>
    ///     立即按当前 <see cref="FocusPolicy" /> 与活跃输入设备同步交互控件焦点状态与滚动跟随。
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "Traverses and mutates live Godot Control hierarchy.")]
    public void SyncFocusPolicyState()
    {
        if (FocusPolicy != UiFocusPolicy.GamepadOnly || !IsInsideTree())
        {
            return;
        }

        if (!GodotUiInputBridgeController.ShouldEnableInteractiveFocus(FocusPolicy, CurrentDevice.DeviceKind))
        {
            ClearGamepadOnlyFocusIfNeeded();
            return;
        }

        _policyWasGamepadMode = true;
        var focusRoot = ResolveActiveFocusRoot();
        if (focusRoot is null || !IsInstanceValid(focusRoot) || !focusRoot.IsVisibleInTree())
        {
            ReleaseNonTextFocus();
            return;
        }

        EnableFocusAndAttachScrollTrackers(focusRoot);
        var focusables = GodotFocusHelper.CollectFocusableControls(focusRoot);
        if (focusables.Count == 0)
        {
            ReleaseNonTextFocus();
            return;
        }

        EnsureValidFocusOwnerInRoot(focusRoot, focusables);
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport signals.")]
    private void AttachDeviceAndFocusPolicyHooks()
    {
        _joyConnectionSubscription?.Dispose();
        _joyConnectionSubscription = DeviceTracker.AttachJoyConnectionChanged();

        if (FocusPolicy == UiFocusPolicy.GamepadOnly)
        {
            AttachFocusPolicyHooks();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport signals.")]
    private void DetachDeviceAndFocusPolicyHooks()
    {
        _joyConnectionSubscription?.Dispose();
        _joyConnectionSubscription = null;
        DetachFocusPolicyHooks();
        ClearGamepadOnlyFocusIfNeeded();
        DisposePolicyScrollHandles();
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport signals.")]
    private void OnFocusPolicyChanged(UiFocusPolicy nextPolicy)
    {
        if (!IsInsideTree())
        {
            return;
        }

        if (nextPolicy == UiFocusPolicy.GamepadOnly)
        {
            AttachFocusPolicyHooks();
            SyncFocusPolicyState();
            return;
        }

        DetachFocusPolicyHooks();
        RestoreManagedControlsForAlwaysPolicy();
        DisposePolicyScrollHandles();
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport signals.")]
    private void AttachFocusPolicyHooks()
    {
        if (!_policyDeviceHooked)
        {
            _controller.DeviceChanged += OnFocusPolicyDeviceChanged;
            _policyDeviceHooked = true;
        }

        if (_policyHookedTree is null)
        {
            _policyHookedTree = GetTree();
            if (_policyHookedTree is not null)
            {
                _policyHookedTree.NodeAdded += OnFocusPolicyTreeNodeChanged;
                _policyHookedTree.NodeRemoved += OnFocusPolicyTreeNodeChanged;
            }
        }

        if (_policyHookedViewport is null)
        {
            _policyHookedViewport = GetViewport();
            if (_policyHookedViewport is not null)
            {
                _policyHookedViewport.GuiFocusChanged += OnFocusPolicyViewportFocusChanged;
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport signals.")]
    private void DetachFocusPolicyHooks()
    {
        if (_policyDeviceHooked)
        {
            _controller.DeviceChanged -= OnFocusPolicyDeviceChanged;
            _policyDeviceHooked = false;
        }

        if (_policyHookedTree is not null)
        {
            _policyHookedTree.NodeAdded -= OnFocusPolicyTreeNodeChanged;
            _policyHookedTree.NodeRemoved -= OnFocusPolicyTreeNodeChanged;
            _policyHookedTree = null;
        }

        if (_policyHookedViewport is not null && IsInstanceValid(_policyHookedViewport))
        {
            _policyHookedViewport.GuiFocusChanged -= OnFocusPolicyViewportFocusChanged;
        }

        _policyHookedViewport = null;
        _policySyncQueued = false;
    }

    [ExcludeFromCodeCoverage(Justification = "Invoked via Godot CallDeferred.")]
    private void FlushPendingFocusPolicySync()
    {
        _policySyncQueued = false;
        SyncFocusPolicyState();
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Godot InputEvent in GamepadOnly focus mode.")]
    private void HandleGamepadOnlyInput(InputEvent inputEvent)
    {
        if (CurrentDevice.DeviceKind != InputDeviceKind.Gamepad || !IsInsideTree())
        {
            return;
        }

        if (inputEvent is InputEventJoypadButton { Pressed: true })
        {
            RequestFocusPolicySync();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live device switch events.")]
    private void OnFocusPolicyDeviceChanged(object? sender, InputDeviceChangedEventArgs e)
    {
        SyncFocusPolicyState();
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live SceneTree NodeAdded/NodeRemoved signals.")]
    private void OnFocusPolicyTreeNodeChanged(Node node)
    {
        if (node is Control or CanvasLayer && CurrentDevice.DeviceKind == InputDeviceKind.Gamepad)
        {
            RequestFocusPolicySync();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Viewport GuiFocusChanged signal.")]
    private void OnFocusPolicyViewportFocusChanged(Control? focused)
    {
        if (CurrentDevice.DeviceKind != InputDeviceKind.Gamepad)
        {
            return;
        }

        if (focused is null || !GodotFocusHelper.CanReceiveFocus(focused))
        {
            RequestFocusPolicySync();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot node tree for active focus root.")]
    private Control? ResolveActiveFocusRoot()
    {
        if (FocusRootResolver?.Invoke() is { } resolved && IsInstanceValid(resolved))
        {
            return resolved;
        }

        if (GetParent() is Control parentControl && IsInstanceValid(parentControl))
        {
            return parentControl;
        }

        return GetTree()?.CurrentScene as Control;
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusMode.")]
    private void ClearGamepadOnlyFocusIfNeeded()
    {
        if (!_policyWasGamepadMode && _policyManagedControls.Count == 0)
        {
            ReleaseNonTextFocus();
            return;
        }

        _policyWasGamepadMode = false;
        ReleaseNonTextFocus();

        for (var i = 0; i < _policyManagedControls.Count; i++)
        {
            var ctrl = _policyManagedControls[i];
            if (IsInstanceValid(ctrl) && ctrl is not LineEdit and not TextEdit and not CodeEdit)
            {
                ctrl.FocusMode = Control.FocusModeEnum.None;
            }
        }

        _policyManagedControls.Clear();
        _policyManagedIds.Clear();
    }

    [ExcludeFromCodeCoverage(Justification = "Restores managed controls when returning to Always policy.")]
    private void RestoreManagedControlsForAlwaysPolicy()
    {
        _policyWasGamepadMode = false;
        _policyManagedControls.Clear();
        _policyManagedIds.Clear();
    }

    [ExcludeFromCodeCoverage(Justification = "Releases focus on live Godot Viewport.")]
    private void ReleaseNonTextFocus()
    {
        var owner = GetViewport()?.GuiGetFocusOwner();
        if (owner is not null && IsInstanceValid(owner) && owner is not LineEdit and not TextEdit and not CodeEdit)
        {
            owner.ReleaseFocus();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Traverses live Godot Controls and attaches ScrollContainer focus tracking.")]
    private void EnableFocusAndAttachScrollTrackers(Control focusRoot)
    {
        List<ScrollContainer>? newScrolls = null;
        var stack = new Stack<Node>(64);
        stack.Push(focusRoot);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current is CanvasLayer { Visible: false })
            {
                continue;
            }

            if (current is Control ctrl)
            {
                if (!ctrl.Visible)
                {
                    continue;
                }

                if (ctrl is ScrollContainer scroll && _policyTrackedScrollIds.Add(scroll.GetInstanceId()))
                {
                    newScrolls ??= [];
                    newScrolls.Add(scroll);
                }

                if (IsGamepadOnlyInteractiveControl(ctrl))
                {
                    var rect = ctrl.GetGlobalRect();
                    if (rect.Size.X >= 4f && rect.Size.Y >= 4f)
                    {
                        if (ctrl.FocusMode == Control.FocusModeEnum.None &&
                            _policyManagedIds.Add(ctrl.GetInstanceId()))
                        {
                            _policyManagedControls.Add(ctrl);
                        }

                        ctrl.FocusMode = Control.FocusModeEnum.All;
                    }
                }
            }

            for (var i = current.GetChildCount() - 1; i >= 0; i--)
            {
                stack.Push(current.GetChild(i));
            }
        }

        if (newScrolls is null)
        {
            return;
        }

        for (var i = 0; i < newScrolls.Count; i++)
        {
            _policyScrollHandles.Add(GodotFocusHelper.AttachFocusScrollTracking(newScrolls[i]));
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control interactive types.")]
    private static bool IsGamepadOnlyInteractiveControl(Control ctrl) => ctrl switch
    {
        BaseButton btn => !btn.Disabled,
        Slider slider => slider.Editable,
        SpinBox spin => spin.Editable,
        LineEdit edit => edit.Editable,
        TabBar => true,
        _ => ctrl.HasMeta(GamepadFocusableMetaKey) && ctrl.GetMeta(GamepadFocusableMetaKey).AsBool(),
    };

    [ExcludeFromCodeCoverage(Justification = "Interacts with live Godot Viewport focus APIs.")]
    private void EnsureValidFocusOwnerInRoot(Control focusRoot, IReadOnlyList<Control> focusables)
    {
        var owner = GetViewport()?.GuiGetFocusOwner();
        if (owner is not null && GodotFocusHelper.CanReceiveFocus(owner))
        {
            for (var i = 0; i < focusables.Count; i++)
            {
                if (ReferenceEquals(focusables[i], owner))
                {
                    return;
                }
            }
        }

        _ = GodotFocusHelper.FocusFirstControl(focusRoot);
    }

    [ExcludeFromCodeCoverage(Justification = "Disposes live ScrollContainer focus tracking subscriptions.")]
    private void DisposePolicyScrollHandles()
    {
        for (var i = 0; i < _policyScrollHandles.Count; i++)
        {
            _policyScrollHandles[i].Dispose();
        }

        _policyScrollHandles.Clear();
        _policyTrackedScrollIds.Clear();
    }
}
