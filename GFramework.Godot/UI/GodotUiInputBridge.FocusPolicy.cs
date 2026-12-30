// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.Input;

namespace GFramework.Godot.UI;

/// <summary>
///     <see cref="GodotUiInputBridge" /> 的事件驱动焦点策略实现（<see cref="UiFocusPolicy.GamepadOnly" />）：
///     手柄模式下仅对当前最顶层激活视图/模态内交互控件启用焦点并自动挂载 <see cref="GodotFocusHelper.AttachFocusScrollTracking" />；
///     键鼠模式下将所有受管非文本交互控件（含默认 <see cref="Control.FocusModeEnum.All" /> 按钮）切换为 <see cref="Control.FocusModeEnum.None" /> 并释放非文本焦点；
///     离开该策略时精确恢复各控件原始 <see cref="Control.FocusModeEnum" />，零逐帧轮询且绝不穿透激活模态边界。
/// </summary>
public partial class GodotUiInputBridge
{
    /// <summary>自定义非标准控件声明参与手柄焦点管理的元数据键名。</summary>
    public const string GamepadFocusableMetaKey = "gf_gamepad_focusable";

    private readonly FocusPolicyModeTracker<Control> _focusPolicyTracker = new();
    private readonly ScrollTrackingLeaseRegistry<ScrollContainer> _policyScrollRegistry = new();
    private SceneTree? _policyHookedTree;
    private Viewport? _policyHookedViewport;
    private IUiService? _policyHookedService;
    private IUiService? _pendingRestoreHookedService;
    private bool _policyDeviceHooked;
    private bool _policySyncQueued;
    private bool _pendingRestoreQueued;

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

        var inactiveRoots = ResolveInactiveViewRoots();
        var focusRoot = ResolveActiveFocusRoot();
        var enableFocus = GodotUiInputBridgeController.ShouldEnableInteractiveFocus(FocusPolicy, CurrentDevice.DeviceKind);

        if (!enableFocus)
        {
            ApplyKeyboardMouseFocusPolicy(focusRoot, inactiveRoots);
            return;
        }

        if (focusRoot is null || !IsInstanceValid(focusRoot) || !focusRoot.IsVisibleInTree())
        {
            ReleaseNonTextFocus();
            return;
        }

        ApplyGamepadFocusPolicy(focusRoot, inactiveRoots);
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
        DetachPendingRestoreHook();
        RestoreTrackedFocusModes(ResolveInactiveViewRoots(), allowPendingHook: false);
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
            DetachPendingRestoreHook();
            AttachFocusPolicyHooks();
            SyncFocusPolicyState();
            return;
        }

        DetachFocusPolicyHooks();
        RestoreTrackedFocusModes(ResolveInactiveViewRoots(), allowPendingHook: true);
        DisposePolicyScrollHandles();
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Viewport signals.")]
    private void AttachFocusPolicyHooks()
    {
        DetachPendingRestoreHook();
        if (!_policyDeviceHooked)
        {
            _controller.DeviceChanged += OnFocusPolicyDeviceChanged;
            _policyDeviceHooked = true;
        }

        if (_policyHookedService is null && Service is { } service)
        {
            _policyHookedService = service;
            _policyHookedService.SnapshotChanged += OnFocusPolicyUiSnapshotChanged;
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
            _policyHookedViewport?.GuiFocusChanged += OnFocusPolicyViewportFocusChanged;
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

        _policyHookedService?.SnapshotChanged -= OnFocusPolicyUiSnapshotChanged;
        _policyHookedService = null;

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

    [ExcludeFromCodeCoverage(Justification = "Handles live UI stack snapshot updates.")]
    private void OnFocusPolicyUiSnapshotChanged(UiStackSnapshot snapshot)
    {
        if (!snapshot.IsStopping)
        {
            RequestFocusPolicySync();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live SceneTree NodeAdded/NodeRemoved signals.")]
    private void OnFocusPolicyTreeNodeChanged(Node node)
    {
        if (node is Control or CanvasLayer)
        {
            RequestFocusPolicySync();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Handles live Viewport GuiFocusChanged signal.")]
    private void OnFocusPolicyViewportFocusChanged(Control? focused)
    {
        if (CurrentDevice.DeviceKind != InputDeviceKind.Gamepad)
        {
            if (focused is not null && IsInstanceValid(focused) && !IsTextInputControl(focused))
            {
                focused.ReleaseFocus();
            }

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

        if (GetParent() is GodotUiRoot uiRoot && IsInstanceValid(uiRoot))
        {
            if (uiRoot.TryResolveActiveFocusRoot() is { } activeUiView)
            {
                return activeUiView;
            }

            if (uiRoot.SceneMountRoot is Control sceneControl && IsInstanceValid(sceneControl))
            {
                return sceneControl;
            }
        }
        else if (GetParent() is Control parentControl && IsInstanceValid(parentControl))
        {
            return parentControl;
        }

        return GetTree()?.CurrentScene as Control;
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects GodotUiRoot for covered inactive views.")]
    private HashSet<Node>? ResolveInactiveViewRoots() =>
        GetParent() is GodotUiRoot uiRoot && IsInstanceValid(uiRoot)
            ? uiRoot.CollectInactiveViewRoots()
            : null;

    [ExcludeFromCodeCoverage(Justification = "Applies KB/M focus suppression across active controls.")]
    private void ApplyKeyboardMouseFocusPolicy(Control? focusRoot, HashSet<Node>? inactiveRoots)
    {
        ReleaseNonTextFocus();
        var discovered = focusRoot is not null && IsInstanceValid(focusRoot) && focusRoot.IsVisibleInTree()
            ? CollectPolicyControls(focusRoot, inactiveRoots, collectScrolls: false, out _)
            : [];

        _focusPolicyTracker.ApplyKeyboardMouse(
            discovered,
            isAlive: static c => IsInstanceValid(c) && !c.IsQueuedForDeletion(),
            isSkipped: c => IsInsideInactiveView(c, inactiveRoots),
            getMode: static c => c.FocusMode,
            setMode: static (c, mode) => c.FocusMode = mode);
    }

    [ExcludeFromCodeCoverage(Justification = "Applies Gamepad focus enablement and scroll tracking on active root.")]
    private void ApplyGamepadFocusPolicy(Control focusRoot, HashSet<Node>? inactiveRoots)
    {
        var discovered = CollectPolicyControls(focusRoot, inactiveRoots, collectScrolls: true, out var newScrolls);
        _focusPolicyTracker.ApplyGamepad(
            discovered,
            isAlive: static c => IsInstanceValid(c) && !c.IsQueuedForDeletion(),
            isSkipped: c => IsInsideInactiveView(c, inactiveRoots),
            getMode: static c => c.FocusMode,
            setMode: static (c, mode) => c.FocusMode = mode);

        if (newScrolls is null)
        {
            return;
        }

        for (var i = 0; i < newScrolls.Count; i++)
        {
            var scroll = newScrolls[i];
            _ = _policyScrollRegistry.TryAttach(
                scroll,
                static s => GodotFocusHelper.AttachFocusScrollTracking(s),
                static (s, onExit) => s.TreeExiting += onExit,
                static (s, onExit) =>
                {
                    if (IsInstanceValid(s))
                    {
                        s.TreeExiting -= onExit;
                    }
                });
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Restores tracked controls to original FocusMode values or defers to inactive views.")]
    private void RestoreTrackedFocusModes(HashSet<Node>? inactiveRoots, bool allowPendingHook)
    {
        var uiRoot = GetParent() as GodotUiRoot;
        Func<Control, Control.FocusModeEnum, bool>? handoff = uiRoot is not null && IsInstanceValid(uiRoot)
            ? uiRoot.TryDeferInactiveFocusModeRestore
            : null;

        _focusPolicyTracker.RestoreAll(
            isAlive: static c => IsInstanceValid(c) && !c.IsQueuedForDeletion(),
            isSkipped: c => IsInsideInactiveView(c, inactiveRoots),
            setMode: static (c, mode) => c.FocusMode = mode,
            tryDeferToInactiveOwner: handoff);

        if (allowPendingHook && _focusPolicyTracker.TrackedCount > 0 && FocusPolicy != UiFocusPolicy.GamepadOnly && IsInsideTree())
        {
            AttachPendingRestoreHook();
        }
        else
        {
            DetachPendingRestoreHook();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Subscribes to UI snapshot changes while deferred focus restores remain pending.")]
    private void AttachPendingRestoreHook()
    {
        if (_pendingRestoreHookedService is null && Service is { } service)
        {
            _pendingRestoreHookedService = service;
            _pendingRestoreHookedService.SnapshotChanged += OnPendingRestoreUiSnapshotChanged;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Unsubscribes deferred focus restore snapshot listener.")]
    private void DetachPendingRestoreHook()
    {
        _pendingRestoreHookedService?.SnapshotChanged -= OnPendingRestoreUiSnapshotChanged;
        _pendingRestoreHookedService = null;
        _pendingRestoreQueued = false;
    }

    [ExcludeFromCodeCoverage(Justification = "Handles UI stack snapshot updates while deferred restores are pending.")]
    private void OnPendingRestoreUiSnapshotChanged(UiStackSnapshot snapshot)
    {
        if (snapshot.IsStopping || _pendingRestoreQueued || !IsInsideTree())
        {
            return;
        }

        _pendingRestoreQueued = true;
        CallDeferred(MethodName.FlushPendingFocusRestores);
    }

    [ExcludeFromCodeCoverage(Justification = "Invoked via Godot CallDeferred to flush pending focus mode restores.")]
    private void FlushPendingFocusRestores()
    {
        _pendingRestoreQueued = false;
        if (FocusPolicy == UiFocusPolicy.GamepadOnly || !IsInsideTree() || _focusPolicyTracker.TrackedCount == 0)
        {
            DetachPendingRestoreHook();
            return;
        }

        RestoreTrackedFocusModes(ResolveInactiveViewRoots(), allowPendingHook: true);
    }

    [ExcludeFromCodeCoverage(Justification = "Releases focus on live Godot Viewport.")]
    private void ReleaseNonTextFocus()
    {
        var owner = GetViewport()?.GuiGetFocusOwner();
        if (owner is not null && IsInstanceValid(owner) && !IsTextInputControl(owner))
        {
            owner.ReleaseFocus();
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Traverses live Godot Controls skipping inactive view subtrees.")]
    private List<Control> CollectPolicyControls(
        Control focusRoot,
        HashSet<Node>? inactiveRoots,
        bool collectScrolls,
        out List<ScrollContainer>? newScrolls)
    {
        var interactiveControls = new List<Control>();
        newScrolls = null;
        var stack = new Stack<Node>(64);
        stack.Push(focusRoot);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (inactiveRoots is not null && inactiveRoots.Contains(current))
            {
                continue;
            }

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

                if (collectScrolls && ctrl is ScrollContainer scroll && !_policyScrollRegistry.IsTracked(scroll))
                {
                    newScrolls ??= [];
                    newScrolls.Add(scroll);
                }

                if (IsGamepadOnlyInteractiveControl(ctrl) && !IsTextInputControl(ctrl))
                {
                    var rect = ctrl.GetGlobalRect();
                    if (rect.Size.X >= 4f && rect.Size.Y >= 4f)
                    {
                        interactiveControls.Add(ctrl);
                    }
                }
            }

            for (var i = current.GetChildCount() - 1; i >= 0; i--)
            {
                stack.Push(current.GetChild(i));
            }
        }

        return interactiveControls;
    }

    [ExcludeFromCodeCoverage(Justification = "Checks Godot node ancestry against inactive view roots.")]
    private static bool IsInsideInactiveView(Node node, HashSet<Node>? inactiveRoots)
    {
        if (inactiveRoots is null || inactiveRoots.Count == 0)
        {
            return false;
        }

        var current = node;
        while (current is not null && IsInstanceValid(current))
        {
            if (inactiveRoots.Contains(current))
            {
                return true;
            }

            current = current.GetParent();
        }

        return false;
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control text input types.")]
    private static bool IsTextInputControl(Control ctrl) => ctrl is LineEdit or TextEdit or CodeEdit;

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control interactive types.")]
    private static bool IsGamepadOnlyInteractiveControl(Control ctrl) => ctrl switch
    {
        BaseButton btn => !btn.Disabled,
        Slider slider => slider.Editable,
        SpinBox spin => spin.Editable,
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
    private void DisposePolicyScrollHandles() => _policyScrollRegistry.DisposeAll();

    /// <summary>
    ///     纯托管滚动容器焦点追踪租约登记表：在滚动容器离开场景树（<c>TreeExiting</c>）时自动移除记录并释放旧句柄，
    ///     确保可复用视图重新挂树后能够重新挂接焦点滚动跟随。
    /// </summary>
    /// <typeparam name="TScroll">滚动容器抽象引用类型。</typeparam>
    internal sealed class ScrollTrackingLeaseRegistry<TScroll>
        where TScroll : class
    {
        private readonly Dictionary<TScroll, Entry> _entries = new(ReferenceEqualityComparer.Instance);

        /// <summary>获取当前活跃追踪的滚动容器数量。</summary>
        public int Count => _entries.Count;

        /// <summary>检查指定滚动容器是否已处于活跃追踪状态。</summary>
        public bool IsTracked(TScroll scroll) => _entries.ContainsKey(scroll);

        /// <summary>为指定滚动容器挂接焦点滚动追踪与离树自动清理；已追踪时跳过并返回 <see langword="false" />。</summary>
        public bool TryAttach(
            TScroll scroll,
            Func<TScroll, IDisposable> createHandle,
            Action<TScroll, Action> subscribeExit,
            Action<TScroll, Action> unsubscribeExit)
        {
            ArgumentNullException.ThrowIfNull(scroll);
            ArgumentNullException.ThrowIfNull(createHandle);
            ArgumentNullException.ThrowIfNull(subscribeExit);
            ArgumentNullException.ThrowIfNull(unsubscribeExit);

            if (_entries.ContainsKey(scroll))
            {
                return false;
            }

            var handle = createHandle(scroll);
            var entry = new Entry(handle, OnExit, unsubscribeExit);
            _entries[scroll] = entry;
            try
            {
                subscribeExit(scroll, entry.OnExit);
            }
            catch
            {
                _entries.Remove(scroll);
                handle.Dispose();
                throw;
            }

            return true;

            void OnExit()
            {
                if (_entries.Remove(scroll, out var removed))
                {
                    removed.Unsubscribe(scroll, removed.OnExit);
                    removed.Handle.Dispose();
                }
            }
        }

        /// <summary>解绑全部离树回调、释放全部焦点滚动追踪句柄并清空登记表。</summary>
        public void DisposeAll()
        {
            if (_entries.Count == 0)
            {
                return;
            }

            var snapshot = _entries.ToArray();
            _entries.Clear();
            for (var i = 0; i < snapshot.Length; i++)
            {
                var (scroll, entry) = snapshot[i];
                entry.Unsubscribe(scroll, entry.OnExit);
                entry.Handle.Dispose();
            }
        }

        private sealed record Entry(IDisposable Handle, Action OnExit, Action<TScroll, Action> Unsubscribe);
    }

    /// <summary>
    ///     纯托管焦点策略状态追踪器：记录所有受管交互控件首次接触时的原始 <see cref="Control.FocusModeEnum" />，
    ///     支持键鼠禁用、手柄启用、跳过非激活视图以及退出策略时精确还原原始模式。
    /// </summary>
    /// <typeparam name="TControl">控件抽象引用类型。</typeparam>
    internal sealed class FocusPolicyModeTracker<TControl>
        where TControl : class
    {
        private readonly Dictionary<TControl, Control.FocusModeEnum> _originalModes = new(ReferenceEqualityComparer.Instance);

        /// <summary>获取当前已追踪的控件数量。</summary>
        public int TrackedCount => _originalModes.Count;

        /// <summary>
        ///     应用键鼠模式：记录新发现的非跳过交互控件的原始焦点模式，并将所有存活且非跳过的受管控件设为
        ///     <see cref="Control.FocusModeEnum.None" />，防止点击后残留按钮焦点被空格或回车误触发。
        /// </summary>
        public void ApplyKeyboardMouse(
            IReadOnlyList<TControl> activeControls,
            Func<TControl, bool> isAlive,
            Func<TControl, bool> isSkipped,
            Func<TControl, Control.FocusModeEnum> getMode,
            Action<TControl, Control.FocusModeEnum> setMode)
        {
            for (var i = 0; i < activeControls.Count; i++)
            {
                var ctrl = activeControls[i];
                if (!isAlive(ctrl) || isSkipped(ctrl))
                {
                    continue;
                }

                _ = _originalModes.TryAdd(ctrl, getMode(ctrl));
            }

            PruneAndUpdate(isAlive, isSkipped, static (ctrl, _, apply) => apply(ctrl, Control.FocusModeEnum.None), setMode);
        }

        /// <summary>
        ///     应用手柄模式：记录当前激活焦点根内所有非跳过交互控件的原始焦点模式并将其切换为
        ///     <see cref="Control.FocusModeEnum.All" />，绝不触碰非激活/被模态覆盖的控件。
        /// </summary>
        public void ApplyGamepad(
            IReadOnlyList<TControl> activeControls,
            Func<TControl, bool> isAlive,
            Func<TControl, bool> isSkipped,
            Func<TControl, Control.FocusModeEnum> getMode,
            Action<TControl, Control.FocusModeEnum> setMode)
        {
            PruneDead(isAlive);
            for (var i = 0; i < activeControls.Count; i++)
            {
                var ctrl = activeControls[i];
                if (!isAlive(ctrl) || isSkipped(ctrl))
                {
                    continue;
                }

                _ = _originalModes.TryAdd(ctrl, getMode(ctrl));
                setMode(ctrl, Control.FocusModeEnum.All);
            }
        }

        private void PruneDead(Func<TControl, bool> isAlive)
        {
            if (_originalModes.Count == 0)
            {
                return;
            }

            List<TControl>? dead = null;
            foreach (var ctrl in _originalModes.Keys)
            {
                if (!isAlive(ctrl))
                {
                    dead ??= [];
                    dead.Add(ctrl);
                }
            }

            if (dead is null)
            {
                return;
            }

            for (var i = 0; i < dead.Count; i++)
            {
                _originalModes.Remove(dead[i]);
            }
        }

        /// <summary>
        ///     离开 <see cref="UiFocusPolicy.GamepadOnly" /> 策略时恢复所有存活且非跳过控件的原始焦点模式；
        ///     对于当前仍被非激活模态视图覆盖的控件，优先通过 <paramref name="tryDeferToInactiveOwner" /> 移交至视图恢复缓存，
        ///     未被移交的条目继续保留在追踪表中直至覆盖解除后恢复，绝不丢弃其原始焦点模式。
        /// </summary>
        public void RestoreAll(
            Func<TControl, bool> isAlive,
            Func<TControl, bool> isSkipped,
            Action<TControl, Control.FocusModeEnum> setMode,
            Func<TControl, Control.FocusModeEnum, bool>? tryDeferToInactiveOwner = null)
        {
            if (_originalModes.Count == 0)
            {
                return;
            }

            List<TControl>? resolved = null;
            foreach (var (ctrl, originalMode) in _originalModes)
            {
                if (!isAlive(ctrl))
                {
                    resolved ??= [];
                    resolved.Add(ctrl);
                    continue;
                }

                if (!isSkipped(ctrl))
                {
                    setMode(ctrl, originalMode);
                    resolved ??= [];
                    resolved.Add(ctrl);
                    continue;
                }

                if (tryDeferToInactiveOwner?.Invoke(ctrl, originalMode) == true)
                {
                    resolved ??= [];
                    resolved.Add(ctrl);
                }
            }

            if (resolved is null)
            {
                return;
            }

            for (var i = 0; i < resolved.Count; i++)
            {
                _originalModes.Remove(resolved[i]);
            }
        }

        private void PruneAndUpdate(
            Func<TControl, bool> isAlive,
            Func<TControl, bool> isSkipped,
            Action<TControl, Control.FocusModeEnum, Action<TControl, Control.FocusModeEnum>> update,
            Action<TControl, Control.FocusModeEnum> setMode)
        {
            List<TControl>? dead = null;
            foreach (var (ctrl, originalMode) in _originalModes)
            {
                if (!isAlive(ctrl))
                {
                    dead ??= [];
                    dead.Add(ctrl);
                    continue;
                }

                if (!isSkipped(ctrl))
                {
                    update(ctrl, originalMode, setMode);
                }
            }

            if (dead is null)
            {
                return;
            }

            for (var i = 0; i < dead.Count; i++)
            {
                _originalModes.Remove(dead[i]);
            }
        }
    }
}
