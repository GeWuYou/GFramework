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
    /// <summary>常驻玩法覆盖层的默认渲染层级（位于常规玩法页面之上、模态对话框与开屏层之下）。</summary>
    public const int DefaultPersistentOverlayLayer = 20;

    private static readonly Color DefaultScrimColor = new(0f, 0f, 0f, 0.55f);

    private readonly Dictionary<int, CanvasLayer> _layers = [];
    private readonly Dictionary<IUiView, MountRecord> _mounts = [];
    private readonly Dictionary<string, GodotUiRouteScrimOptions> _routeScrims = new(StringComparer.Ordinal);
    private readonly List<Control> _persistentOverlays = [];
    private CanvasLayer? _persistentOverlayLayer;
    private GodotUiInputBridge? _inputBridge;

    /// <summary>
    ///     获取或设置模态遮罩样式与点击关闭策略配置。
    /// </summary>
    public GodotUiRootOptions Options { get; set; } = new();

    /// <summary>
    ///     获取或设置可选关联的 <see cref="IUiService" />；当遮罩点击关闭开启且未设置自定义回调时用于执行返回关闭。
    /// </summary>
    public IUiService? UiService
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置关联到当前 UI 根节点的 <see cref="GodotUiInputBridge" /> 实例（由 <see cref="Host.GodotRuntimeExtensions" /> 自动写入，
    ///     也支持手动挂载桥接节点时由宿主写入，避免通过节点名称查找场景树）。当底层原生节点已释放或已入删除队列时自动返回 <see langword="null" />。
    /// </summary>
    public GodotUiInputBridge? InputBridge
    {
        get
        {
            if (_inputBridge is null)
            {
                return null;
            }

            if (!GodotObject.IsInstanceValid(_inputBridge) || _inputBridge.IsQueuedForDeletion())
            {
                _inputBridge = null;
                return null;
            }

            return _inputBridge;
        }
        set => _inputBridge = value;
    }

    /// <summary>获取未触发原生有效性检查的原始桥接字段引用（仅用于无引擎单元测试）。</summary>
    internal GodotUiInputBridge? RawInputBridge => _inputBridge;

    /// <summary>
    ///     仅当 <see cref="InputBridge" /> 仍指向指定托管桥接实例时将其清空。
    /// </summary>
    /// <param name="bridge">即将卸载的托管桥接实例。</param>
    internal void ClearOwnedInputBridge(GodotUiInputBridge bridge)
    {
        if (ReferenceEquals(_inputBridge, bridge))
        {
            _inputBridge = null;
        }
    }

    /// <summary>
    ///     获取或设置可选的场景挂载根节点（例如 <see cref="Host.GodotGameHost" /> 的 <c>SceneMountRoot</c>），
    ///     用于在所有模态关闭且原焦点失效时安全回退恢复玩法 HUD 焦点。
    /// </summary>
    public Node? SceneMountRoot
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否在存在活动可见模态视图时启用 Tab / Shift+Tab 模态焦点陷阱（默认 <see langword="true" />）。
    /// </summary>
    public bool EnableModalFocusTrap { get; set; } = true;

    /// <summary>
    ///     获取当前挂载在常驻玩法覆盖层上的有效控件只读快照（自动剔除已释放节点）。
    /// </summary>
    public IReadOnlyList<Control> PersistentOverlays
    {
        get
        {
            PruneDeadPersistentOverlays();
            return [.. _persistentOverlays];
        }
    }

    /// <summary>
    ///     获取或创建独立的常驻玩法覆盖层 <see cref="CanvasLayer" />，其生命周期独立于玩法页面切换与普通 <see cref="IUiService.ClearAsync(CancellationToken)" />。
    /// </summary>
    /// <returns>挂载于本根节点下的常驻玩法覆盖层。</returns>
    public CanvasLayer GetOrCreatePersistentOverlayLayer()
    {
        if (_persistentOverlayLayer is not null &&
            GodotObject.IsInstanceValid(_persistentOverlayLayer) &&
            !_persistentOverlayLayer.IsQueuedForDeletion())
        {
            return _persistentOverlayLayer;
        }

        var layerIndex = Options?.PersistentOverlayLayer ?? DefaultPersistentOverlayLayer;
        _persistentOverlayLayer = new CanvasLayer
        {
            Name = "PersistentGameplayOverlayLayer",
            Layer = layerIndex,
            ProcessMode = ProcessModeEnum.Always,
        };
        AddChild(_persistentOverlayLayer);
        return _persistentOverlayLayer;
    }

    /// <summary>
    ///     将指定控件挂载到常驻玩法覆盖层；该控件不会因玩法页面跳转或默认 <see cref="IUiService.ClearAsync(CancellationToken)" /> 被卸载，
    ///     直至显式调用 <see cref="DetachPersistentOverlay" /> 或 <see cref="ClearPersistentOverlays" />。
    /// </summary>
    /// <param name="overlay">要挂载的常驻覆盖层控件。</param>
    public void AttachPersistentOverlay(Control overlay)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        if (!GodotObject.IsInstanceValid(overlay) || overlay.IsQueuedForDeletion())
        {
            return;
        }

        var layer = GetOrCreatePersistentOverlayLayer();
        if (overlay.GetParent() is { } parent && parent != layer)
        {
            parent.RemoveChild(overlay);
        }

        if (overlay.GetParent() != layer)
        {
            layer.AddChild(overlay);
        }

        PruneDeadPersistentOverlays();
        if (!_persistentOverlays.Contains(overlay))
        {
            _persistentOverlays.Add(overlay);
        }
    }

    /// <summary>描述常驻玩法覆盖层卸载或清理时的原生节点生命周期动作（纯托管可测试辅助枚举）。</summary>
    internal enum PersistentOverlayCleanupMode
    {
        /// <summary>节点已失效、已在删除队列中或无需额外操作。</summary>
        None,

        /// <summary>仅从常驻覆盖层容器解绑，保留节点供调用方复用。</summary>
        DetachOnly,

        /// <summary>保留父子挂载关系、立即隐藏并阻断交互后调用 <see cref="Node.QueueFree" />，防止树退场前游离节点造成 ObjectDB 泄漏。</summary>
        HideAndQueueFreeInTree,

        /// <summary>节点已不在场景树中，立即调用 <see cref="GodotObject.Free" /> 避免延迟队列未冲洗导致游离 ObjectDB 泄漏。</summary>
        FreeDetachedImmediately,
    }

    /// <summary>
    ///     判定常驻覆盖层控件在清理或卸载时应执行的释放策略（纯托管可测试辅助）：
    ///     当 <paramref name="queueFree" /> 为 <see langword="true" /> 且节点仍在场景树中时，严禁先 <c>RemoveChild</c> 再 <c>QueueFree</c>，
    ///     以免场景树立即退场时游离节点未被级联销毁而产生 ObjectDB 泄漏。
    /// </summary>
    /// <param name="isValid">节点实例是否有效。</param>
    /// <param name="isQueuedForDeletion">节点是否已处于延迟删除队列。</param>
    /// <param name="isInsideTree">节点当前是否仍在场景树内。</param>
    /// <param name="isParentedToPersistentLayer">节点当前是否挂载在常驻覆盖层容器下。</param>
    /// <param name="queueFree">调用方是否请求释放该节点。</param>
    /// <returns>应当执行的清理动作模式。</returns>
    internal static PersistentOverlayCleanupMode ResolvePersistentOverlayCleanup(
        bool isValid,
        bool isQueuedForDeletion,
        bool isInsideTree,
        bool isParentedToPersistentLayer,
        bool queueFree)
    {
        if (!isValid)
        {
            return PersistentOverlayCleanupMode.None;
        }

        if (!queueFree)
        {
            return isParentedToPersistentLayer
                ? PersistentOverlayCleanupMode.DetachOnly
                : PersistentOverlayCleanupMode.None;
        }

        if (isQueuedForDeletion)
        {
            return PersistentOverlayCleanupMode.None;
        }

        return isInsideTree
            ? PersistentOverlayCleanupMode.HideAndQueueFreeInTree
            : PersistentOverlayCleanupMode.FreeDetachedImmediately;
    }

    /// <summary>从常驻玩法覆盖层卸载指定控件，并可选择立即释放。</summary>
    /// <param name="overlay">目标常驻覆盖层控件。</param>
    /// <param name="queueFree">是否同时释放该控件节点（默认 <see langword="false" />）。</param>
    /// <returns>控件原先在追踪列表中返回 <see langword="true" />。</returns>
    public bool DetachPersistentOverlay(Control overlay, bool queueFree = false)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        var removed = _persistentOverlays.Remove(overlay);
        CleanupPersistentOverlay(overlay, queueFree);
        return removed;
    }

    /// <summary>显式清空全部挂载于常驻玩法覆盖层的控件。</summary>
    /// <param name="queueFree">是否为每个移除的控件释放节点（默认 <see langword="true" />；树内节点保留父级并隐藏后 <see cref="Node.QueueFree" />，离树游离节点直接 <see cref="GodotObject.Free" />，避免 ObjectDB 泄漏）。</param>
    public void ClearPersistentOverlays(bool queueFree = true)
    {
        Control[] snapshot = [.. _persistentOverlays];
        _persistentOverlays.Clear();
        for (var i = 0; i < snapshot.Length; i++)
        {
            CleanupPersistentOverlay(snapshot[i], queueFree);
        }
    }

    private void CleanupPersistentOverlay(Control overlay, bool queueFree)
    {
        var isValid = GodotObject.IsInstanceValid(overlay);
        var isParented = isValid &&
                         _persistentOverlayLayer is not null &&
                         GodotObject.IsInstanceValid(_persistentOverlayLayer) &&
                         overlay.GetParent() == _persistentOverlayLayer;
        var mode = ResolvePersistentOverlayCleanup(
            isValid,
            isQueuedForDeletion: isValid && overlay.IsQueuedForDeletion(),
            isInsideTree: isValid && overlay.IsInsideTree(),
            isParentedToPersistentLayer: isParented,
            queueFree);

        switch (mode)
        {
            case PersistentOverlayCleanupMode.DetachOnly:
                _persistentOverlayLayer!.RemoveChild(overlay);
                break;
            case PersistentOverlayCleanupMode.HideAndQueueFreeInTree:
                overlay.Visible = false;
                overlay.MouseFilter = Control.MouseFilterEnum.Ignore;
                overlay.QueueFree();
                break;
            case PersistentOverlayCleanupMode.FreeDetachedImmediately:
                if (isParented)
                {
                    _persistentOverlayLayer!.RemoveChild(overlay);
                }

                overlay.Free();
                break;
        }
    }

    private void PruneDeadPersistentOverlays()
    {
        for (var i = _persistentOverlays.Count - 1; i >= 0; i--)
        {
            var item = _persistentOverlays[i];
            if (!GodotObject.IsInstanceValid(item) || item.IsQueuedForDeletion())
            {
                _persistentOverlays.RemoveAt(i);
            }
        }
    }

    /// <summary>
    ///     为指定路由配置独立的遮罩背景色、显隐与点击关闭策略。
    /// </summary>
    /// <param name="routeKey">稳定路由键。</param>
    /// <param name="scrimOptions">该路由的遮罩覆盖配置。</param>
    public void ConfigureRouteScrim(string routeKey, GodotUiRouteScrimOptions scrimOptions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(routeKey);
        ArgumentNullException.ThrowIfNull(scrimOptions);
        _routeScrims[routeKey] = scrimOptions;
    }

    /// <summary>
    ///     为指定路由配置独立的遮罩背景色、点击关闭开关与显隐状态。
    /// </summary>
    /// <param name="routeKey">稳定路由键。</param>
    /// <param name="scrimColor">可选遮罩颜色。</param>
    /// <param name="dismissOnClick">可选点击遮罩关闭开关。</param>
    /// <param name="enabled">可选遮罩显隐开关。</param>
    public void ConfigureRouteScrim(
        string routeKey,
        Color? scrimColor = null,
        bool? dismissOnClick = null,
        bool? enabled = null)
    {
        ConfigureRouteScrim(routeKey, new GodotUiRouteScrimOptions(scrimColor, dismissOnClick, enabled));
    }

    /// <summary>移除指定路由的独立遮罩配置。</summary>
    /// <param name="routeKey">路由键。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    public bool ClearRouteScrim(string routeKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(routeKey);
        return _routeScrims.Remove(routeKey);
    }

    /// <summary>
    ///     按“路由显式覆盖 -> Options.RouteScrims -> UiRouteOptions -> 全局默认”顺序解析最终遮罩策略（纯托管可测试辅助）。
    /// </summary>
    /// <param name="routeOptions">路由声明选项。</param>
    /// <param name="rootOptions">宿主全局选项。</param>
    /// <param name="routeScrim">可选路由专属遮罩配置。</param>
    /// <returns>解析后的遮罩显隐、颜色与点击关闭策略。</returns>
    public static (bool ShowScrim, Color ScrimColor, bool DismissOnClick) ResolveScrimPolicy(
        UiRouteOptions routeOptions,
        GodotUiRootOptions? rootOptions,
        GodotUiRouteScrimOptions? routeScrim)
    {
        ArgumentNullException.ThrowIfNull(routeOptions);
        var showScrim = routeScrim?.Enabled ?? routeOptions.ShowScrim ?? routeOptions.Modal;
        var scrimColor = routeScrim?.ScrimColor ?? rootOptions?.ModalShieldColor ?? DefaultScrimColor;
        var dismissOnClick = routeScrim?.DismissOnClick
                             ?? routeOptions.DismissOnScrimClick
                             ?? rootOptions?.ClickShieldToDismissModal
                             ?? false;
        return (showScrim, scrimColor, dismissOnClick);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!EnableModalFocusTrap)
        {
            return;
        }

        var topModal = FindTopVisibleModalControl();
        if (topModal is not null)
        {
            _ = GodotFocusHelper.HandleFocusTrapInput(topModal, @event);
        }
    }

    /// <inheritdoc />
    public void Attach(IUiView view, int layer, long order)
    {
        if (view is not GodotUiView native)
            throw new ArgumentException("GodotUiRoot requires a GodotUiView lease.", nameof(view));

        var canvas = GetOrCreateLayer(layer);
        var policy = ResolveScrimPolicyForView(native);
        if (TryReuseExistingMount(view, native, canvas, layer, order, policy))
        {
            return;
        }

        var mount = new Control
        {
            Name = "View" + order.ToString(CultureInfo.InvariantCulture),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ProcessMode = ProcessModeEnum.Always,
        };
        mount.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        mount.Hide();
        native.Mount = mount;
        var record = new MountRecord(native, mount, layer, order);
        _mounts.Add(view, record);
        canvas.AddChild(mount);

        if (policy.ShowScrim)
        {
            record.Scrim = AttachModalShield(mount, native, policy.ScrimColor);
        }

        if (native.Control.GetParent() is { } previousParent && previousParent != mount)
        {
            previousParent.RemoveChild(native.Control);
        }

        mount.AddChild(native.Control);
    }

    private bool TryReuseExistingMount(
        IUiView view,
        GodotUiView native,
        CanvasLayer canvas,
        int layer,
        long order,
        (bool ShowScrim, Color ScrimColor, bool DismissOnClick) policy)
    {
        if (!_mounts.TryGetValue(view, out var existing))
        {
            return false;
        }

        if (!GodotObject.IsInstanceValid(existing.Mount) || existing.Mount.IsQueuedForDeletion())
        {
            _mounts.Remove(view);
            return false;
        }

        if (existing.Mount.GetParent() is { } parent && GodotObject.IsInstanceValid(parent))
        {
            if (parent != canvas)
            {
                parent.RemoveChild(existing.Mount);
                canvas.AddChild(existing.Mount);
            }
            else
            {
                // Singleton or retained reuse updates native child order as well as logical input order.
                parent.MoveChild(existing.Mount, -1);
            }
        }
        else
        {
            canvas.AddChild(existing.Mount);
        }

        existing.Layer = layer;
        existing.Order = order;
        SyncScrimVisual(existing, native, policy);
        return true;
    }

    private CanvasLayer GetOrCreateLayer(int layer)
    {
        if (_layers.TryGetValue(layer, out var canvas) &&
            GodotObject.IsInstanceValid(canvas) &&
            !canvas.IsQueuedForDeletion())
        {
            return canvas;
        }

        canvas = new CanvasLayer { Name = "UiLayer" + layer.ToString(CultureInfo.InvariantCulture), Layer = layer };
        AddChild(canvas);
        _layers[layer] = canvas;
        return canvas;
    }

    private (bool ShowScrim, Color ScrimColor, bool DismissOnClick) ResolveScrimPolicyForView(GodotUiView native)
    {
        GodotUiRouteScrimOptions? routeScrim = null;
        if (!string.IsNullOrWhiteSpace(native.RouteKey))
        {
            if (!_routeScrims.TryGetValue(native.RouteKey, out routeScrim))
            {
                Options?.RouteScrims.TryGetValue(native.RouteKey, out routeScrim);
            }
        }

        return ResolveScrimPolicy(native.Options, Options, routeScrim);
    }

    private void SyncScrimVisual(
        MountRecord record,
        GodotUiView native,
        (bool ShowScrim, Color ScrimColor, bool DismissOnClick) policy)
    {
        if (policy.ShowScrim)
        {
            if (record.Scrim is null || !GodotObject.IsInstanceValid(record.Scrim))
            {
                record.Scrim = AttachModalShield(record.Mount, native, policy.ScrimColor);
                record.Mount.MoveChild(record.Scrim, 0);
            }
            else
            {
                record.Scrim.Color = policy.ScrimColor;
                record.Scrim.Visible = true;
            }
        }
        else if (record.Scrim is not null && GodotObject.IsInstanceValid(record.Scrim))
        {
            record.Scrim.Visible = false;
        }
    }

    private ColorRect AttachModalShield(Control mount, GodotUiView native, Color shieldColor)
    {
        var shield = new ColorRect { Name = "ModalShield", Color = shieldColor, MouseFilter = Control.MouseFilterEnum.Stop };
        shield.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shield.GuiInput += @event => HandleModalShieldInput(@event, native);
        mount.AddChild(shield);
        return shield;
    }

    private void HandleModalShieldInput(InputEvent @event, GodotUiView native)
    {
        var (_, _, dismissOnClick) = ResolveScrimPolicyForView(native);
        if (!dismissOnClick)
            return;
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            return;
        if (Options?.OnModalShieldClicked is { } handler)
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
        if (!_mounts.Remove(view, out var record))
            return;
        if (view is GodotUiView owned)
            owned.Mount = null;
        if (view is GodotUiView native &&
            GodotObject.IsInstanceValid(native.Control) &&
            native.Control.GetParent() == record.Mount)
            record.Mount.RemoveChild(native.Control);
        if (GodotObject.IsInstanceValid(record.Mount) && !record.Mount.IsQueuedForDeletion())
            record.Mount.QueueFree();
    }

    /// <inheritdoc />
    public object? CaptureFocus() => GodotFocusHelper.CaptureFocusOwner(this);

    /// <inheritdoc />
    public void Focus(IUiView view)
    {
        if (view is not GodotUiView native || !native.IsAlive || !GodotObject.IsInstanceValid(native.Control))
            return;

        if (GodotFocusHelper.FocusFirstControl(native.Control))
        {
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
        var previous = bookmark as Control;
        var topVisibleView = FindTopVisibleControl();
        _ = GodotFocusHelper.RestoreFocusOrFallback(
            previous,
            fallbackRoot: topVisibleView,
            sceneMountRoot: SceneMountRoot,
            viewportContext: this);
    }

    /// <summary>
    ///     解析当前最顶层可见且处于激活态（未被上层模态覆盖）的 UI 视图根控件，供焦点策略优先锁定模态焦点边界。
    /// </summary>
    /// <returns>最顶层激活视图控件；若当前无可见激活 UI 视图则返回 <see langword="null" />。</returns>
    internal Control? TryResolveActiveFocusRoot()
    {
        if (_mounts.Count == 0)
        {
            return null;
        }

        var candidates = new List<(Control Control, bool IsModal, bool IsActive, bool IsVisible, int Layer, long Order)>(_mounts.Count);
        foreach (var record in _mounts.Values)
        {
            if (!record.View.IsAlive ||
                !GodotObject.IsInstanceValid(record.Mount) ||
                !GodotObject.IsInstanceValid(record.View.Control))
            {
                continue;
            }

            candidates.Add((
                record.View.Control,
                record.View.Options.Modal,
                record.View.IsActive,
                record.Mount.Visible && record.View.Control.Visible,
                record.Layer,
                record.Order));
        }

        return SelectActiveFocusRoot(candidates);
    }

    /// <summary>
    ///     收集当前所有处于非激活态（例如已被上层模态禁用）的视图挂载节点与控件根节点，
    ///     防止焦点策略遍历越过模态边界重新启用被覆盖视图的交互控件。
    /// </summary>
    /// <returns>应跳过遍历的非激活视图根节点集合。</returns>
    internal HashSet<Node> CollectInactiveViewRoots()
    {
        var inactive = new HashSet<Node>();
        foreach (var record in _mounts.Values)
        {
            if (!record.View.IsAlive || record.View.IsActive)
            {
                continue;
            }

            if (GodotObject.IsInstanceValid(record.Mount))
            {
                inactive.Add(record.Mount);
            }

            if (GodotObject.IsInstanceValid(record.View.Control))
            {
                inactive.Add(record.View.Control);
            }
        }

        return inactive;
    }

    /// <summary>
    ///     尝试将因被模态覆盖而延迟恢复的控件原始焦点模式移交至所属非激活 <see cref="GodotUiView" /> 的输入恢复缓存，
    ///     避免切换回 <see cref="UiFocusPolicy.Always" /> 或输入桥接退树后丢失原始 <see cref="Control.FocusModeEnum" />。
    /// </summary>
    /// <param name="control">被非激活视图覆盖的目标控件。</param>
    /// <param name="originalFocusMode">原始焦点模式。</param>
    /// <returns>已由对应非激活视图接管恢复返回 <see langword="true" />。</returns>
    internal bool TryDeferInactiveFocusModeRestore(Control control, Control.FocusModeEnum originalFocusMode)
    {
        ArgumentNullException.ThrowIfNull(control);
        foreach (var record in _mounts.Values)
        {
            if (!record.View.IsAlive || record.View.IsActive)
            {
                continue;
            }

            if (record.View.TryDeferFocusModeRestore(control, originalFocusMode))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     从已挂载视图快照集合中挑选最顶层激活焦点根（纯托管可测试辅助）：
    ///     仅考虑可见且激活的视图，优先选择最高 <c>(Layer, Order)</c> 的模态视图，其次选择最高激活普通视图。
    /// </summary>
    /// <typeparam name="TControl">控件抽象类型。</typeparam>
    /// <param name="views">已挂载视图元数据列表。</param>
    /// <returns>应作为焦点根的目标控件；无激活可见视图时返回 <see langword="null" />。</returns>
    internal static TControl? SelectActiveFocusRoot<TControl>(
        IReadOnlyList<(TControl Control, bool IsModal, bool IsActive, bool IsVisible, int Layer, long Order)> views)
        where TControl : class
    {
        ArgumentNullException.ThrowIfNull(views);
        (TControl Control, bool IsModal, bool IsActive, bool IsVisible, int Layer, long Order)? bestModal = null;
        (TControl Control, bool IsModal, bool IsActive, bool IsVisible, int Layer, long Order)? bestAny = null;

        for (var i = 0; i < views.Count; i++)
        {
            var item = views[i];
            if (!item.IsVisible || !item.IsActive)
            {
                continue;
            }

            if (item.IsModal &&
                (bestModal is null ||
                 item.Layer > bestModal.Value.Layer ||
                 (item.Layer == bestModal.Value.Layer && item.Order > bestModal.Value.Order)))
            {
                bestModal = item;
            }

            if (bestAny is null ||
                item.Layer > bestAny.Value.Layer ||
                (item.Layer == bestAny.Value.Layer && item.Order > bestAny.Value.Order))
            {
                bestAny = item;
            }
        }

        return bestModal?.Control ?? bestAny?.Control;
    }

    private Control? FindTopVisibleModalControl()
    {
        MountRecord? top = null;
        foreach (var record in _mounts.Values)
        {
            if (!record.View.Options.Modal || !record.View.IsAlive || !GodotObject.IsInstanceValid(record.Mount) || !record.Mount.Visible)
            {
                continue;
            }

            if (top is null || record.Layer > top.Layer || (record.Layer == top.Layer && record.Order > top.Order))
            {
                top = record;
            }
        }

        return top?.View.Control;
    }

    private Control? FindTopVisibleControl()
    {
        MountRecord? top = null;
        foreach (var record in _mounts.Values)
        {
            if (!record.View.IsAlive || !GodotObject.IsInstanceValid(record.Mount) || !record.Mount.Visible)
            {
                continue;
            }

            if (top is null || record.Layer > top.Layer || (record.Layer == top.Layer && record.Order > top.Order))
            {
                top = record;
            }
        }

        return top?.View.Control;
    }

    private sealed class MountRecord(GodotUiView view, Control mount, int layer, long order)
    {
        public GodotUiView View { get; } = view;
        public Control Mount { get; } = mount;
        public int Layer { get; set; } = layer;
        public long Order { get; set; } = order;
        public ColorRect? Scrim
        {
            get;
            set;
        }
    }
}
