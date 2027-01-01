// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     <see cref="GodotFocusHelper" /> 的方向焦点图自动连线与事件驱动滚动跟随扩展。
/// </summary>
public static partial class GodotFocusHelper
{
    /// <summary>表示一条由源节点沿指定方向边指向目标节点的焦点邻居连线（纯托管可测试辅助）。</summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="Source">源节点。</param>
    /// <param name="Side">焦点方向边（上/下/左/右）。</param>
    /// <param name="Target">目标邻居节点。</param>
    internal readonly record struct FocusNeighborEdge<TNode>(TNode Source, Side Side, TNode Target)
        where TNode : class;

    /// <summary>
    ///     计算纵向焦点链的方向邻居边集合（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="nodes">按从上到下排列的节点列表。</param>
    /// <param name="wrap">是否在首尾之间回环连接（默认 <see langword="true" />）。</param>
    /// <returns>生成的方向邻居连线列表。</returns>
    internal static IReadOnlyList<FocusNeighborEdge<TNode>> ComputeVerticalFocusChainEdges<TNode>(
        IReadOnlyList<TNode> nodes,
        bool wrap = true)
        where TNode : class =>
        ComputeAxisFocusChainEdges(nodes, Side.Top, Side.Bottom, wrap);

    /// <summary>
    ///     计算横向焦点链的方向邻居边集合（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="nodes">按从左到右排列的节点列表。</param>
    /// <param name="wrap">是否在首尾之间回环连接（默认 <see langword="true" />）。</param>
    /// <returns>生成的方向邻居连线列表。</returns>
    internal static IReadOnlyList<FocusNeighborEdge<TNode>> ComputeHorizontalFocusChainEdges<TNode>(
        IReadOnlyList<TNode> nodes,
        bool wrap = true)
        where TNode : class =>
        ComputeAxisFocusChainEdges(nodes, Side.Left, Side.Right, wrap);

    /// <summary>
    ///     计算“横向标签页栏 + 可选主体控件链 + 横向底部按钮栏”的完整焦点图连线（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="tabs">顶部横向标签页节点列表。</param>
    /// <param name="bodyNodes">可选中部纵向主体节点列表。</param>
    /// <param name="footerButtons">底部横向操作按钮列表。</param>
    /// <param name="wrapHorizontal">标签栏与底部栏各自横向是否回环连接。</param>
    /// <returns>生成的方向邻居连线列表。</returns>
    internal static IReadOnlyList<FocusNeighborEdge<TNode>> ComputeHorizontalTabsAndFooterEdges<TNode>(
        IReadOnlyList<TNode> tabs,
        IReadOnlyList<TNode>? bodyNodes,
        IReadOnlyList<TNode> footerButtons,
        bool wrapHorizontal = true)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(footerButtons);

        var edges = new List<FocusNeighborEdge<TNode>>();
        edges.AddRange(ComputeHorizontalFocusChainEdges(tabs, wrapHorizontal));
        edges.AddRange(ComputeHorizontalFocusChainEdges(footerButtons, wrapHorizontal));

        var hasTabs = tabs.Count > 0;
        var hasBody = bodyNodes is { Count: > 0 };
        var hasFooter = footerButtons.Count > 0;

        if (hasBody)
        {
            edges.AddRange(ComputeVerticalFocusChainEdges(bodyNodes!, wrap: false));
            var bodyFirst = bodyNodes![0];
            var bodyLast = bodyNodes[^1];

            if (hasTabs)
            {
                for (var i = 0; i < tabs.Count; i++)
                {
                    edges.Add(new FocusNeighborEdge<TNode>(tabs[i], Side.Bottom, bodyFirst));
                }

                edges.Add(new FocusNeighborEdge<TNode>(bodyFirst, Side.Top, tabs[0]));
            }

            if (hasFooter)
            {
                edges.Add(new FocusNeighborEdge<TNode>(bodyLast, Side.Bottom, footerButtons[0]));
                for (var i = 0; i < footerButtons.Count; i++)
                {
                    edges.Add(new FocusNeighborEdge<TNode>(footerButtons[i], Side.Top, bodyLast));
                }
            }
        }
        else if (hasTabs && hasFooter)
        {
            for (var i = 0; i < tabs.Count; i++)
            {
                edges.Add(new FocusNeighborEdge<TNode>(tabs[i], Side.Bottom, footerButtons[0]));
            }

            for (var i = 0; i < footerButtons.Count; i++)
            {
                edges.Add(new FocusNeighborEdge<TNode>(footerButtons[i], Side.Top, tabs[0]));
            }
        }

        return edges;
    }

    /// <summary>
    ///     计算“纵向动作列表 + 横向底部按钮栏”的焦点图连线（纯托管可测试辅助）。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="actions">纵向排列的主动作控件列表。</param>
    /// <param name="footerButtons">横向排列的底部按钮列表。</param>
    /// <param name="wrapVertical">是否将首项上方与底部按钮下方闭环回绕（默认 <see langword="false" />）。</param>
    /// <param name="wrapFooterHorizontal">底部按钮栏左右是否回环连接（默认 <see langword="true" />）。</param>
    /// <returns>生成的方向邻居连线列表。</returns>
    internal static IReadOnlyList<FocusNeighborEdge<TNode>> ComputeVerticalActionsAndFooterEdges<TNode>(
        IReadOnlyList<TNode> actions,
        IReadOnlyList<TNode> footerButtons,
        bool wrapVertical = false,
        bool wrapFooterHorizontal = true)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(footerButtons);

        var edges = new List<FocusNeighborEdge<TNode>>();
        var hasActions = actions.Count > 0;
        var hasFooter = footerButtons.Count > 0;

        edges.AddRange(ComputeVerticalFocusChainEdges(actions, wrap: wrapVertical && !hasFooter));
        edges.AddRange(ComputeHorizontalFocusChainEdges(footerButtons, wrapFooterHorizontal));

        if (hasActions && hasFooter)
        {
            var firstAction = actions[0];
            var lastAction = actions[^1];
            var firstFooter = footerButtons[0];

            edges.Add(new FocusNeighborEdge<TNode>(lastAction, Side.Bottom, firstFooter));
            for (var i = 0; i < footerButtons.Count; i++)
            {
                edges.Add(new FocusNeighborEdge<TNode>(footerButtons[i], Side.Top, lastAction));
            }

            if (wrapVertical)
            {
                edges.Add(new FocusNeighborEdge<TNode>(firstAction, Side.Top, firstFooter));
                for (var i = 0; i < footerButtons.Count; i++)
                {
                    edges.Add(new FocusNeighborEdge<TNode>(footerButtons[i], Side.Bottom, firstAction));
                }
            }
        }

        return edges;
    }

    private static List<FocusNeighborEdge<TNode>> ComputeAxisFocusChainEdges<TNode>(
        IReadOnlyList<TNode> nodes,
        Side prevSide,
        Side nextSide,
        bool wrap)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(nodes);
        var edges = new List<FocusNeighborEdge<TNode>>(nodes.Count * 2);
        if (nodes.Count < 2)
        {
            return edges;
        }

        for (var i = 0; i < nodes.Count; i++)
        {
            if (i > 0)
            {
                edges.Add(new FocusNeighborEdge<TNode>(nodes[i], prevSide, nodes[i - 1]));
            }
            else if (wrap)
            {
                edges.Add(new FocusNeighborEdge<TNode>(nodes[i], prevSide, nodes[^1]));
            }

            if (i + 1 < nodes.Count)
            {
                edges.Add(new FocusNeighborEdge<TNode>(nodes[i], nextSide, nodes[i + 1]));
            }
            else if (wrap)
            {
                edges.Add(new FocusNeighborEdge<TNode>(nodes[i], nextSide, nodes[0]));
            }
        }

        return edges;
    }

    /// <summary>
    ///     为一组纵向排列控件启用显式上下焦点邻居链（<c>FocusNeighborTop</c> / <c>FocusNeighborBottom</c>）。
    /// </summary>
    /// <param name="controls">按从上到下排列的控件列表。</param>
    /// <param name="wrap">是否在首尾之间回环连接（默认 <see langword="true" />）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor NodePaths.")]
    public static void EnableVerticalFocusChain(IReadOnlyList<Control> controls, bool wrap = true)
    {
        ArgumentNullException.ThrowIfNull(controls);
        var valid = FilterValidControls(controls);
        ApplyFocusEdges(ComputeVerticalFocusChainEdges(valid, wrap));
    }

    /// <summary>
    ///     为一组横向排列控件启用显式左右焦点邻居链（<c>FocusNeighborLeft</c> / <c>FocusNeighborRight</c>）。
    /// </summary>
    /// <param name="controls">按从左到右排列的控件列表。</param>
    /// <param name="wrap">是否在首尾之间回环连接（默认 <see langword="true" />）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor NodePaths.")]
    public static void EnableHorizontalFocusChain(IReadOnlyList<Control> controls, bool wrap = true)
    {
        ArgumentNullException.ThrowIfNull(controls);
        var valid = FilterValidControls(controls);
        ApplyFocusEdges(ComputeHorizontalFocusChainEdges(valid, wrap));
    }

    /// <summary>
    ///     为“顶部横向标签栏 + 可选主体控件链 + 底部横向操作栏”自动连线方向焦点图，
    ///     确保手柄与键盘用户可在标签页、内容区与页脚按钮之间确定性往返导航。
    /// </summary>
    /// <param name="tabs">顶部横向标签控件列表。</param>
    /// <param name="footerButtons">底部横向按钮列表。</param>
    /// <param name="bodyControls">可选中部纵向主体控件列表；为空时标签栏与页脚直连。</param>
    /// <param name="wrapHorizontal">标签栏与页脚横向导航是否首尾回环（默认 <see langword="true" />）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor NodePaths.")]
    public static void WireHorizontalTabsAndFooter(
        IReadOnlyList<Control> tabs,
        IReadOnlyList<Control> footerButtons,
        IReadOnlyList<Control>? bodyControls = null,
        bool wrapHorizontal = true)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(footerButtons);
        var validTabs = FilterValidControls(tabs);
        var validBody = bodyControls is null ? null : FilterValidControls(bodyControls);
        var validFooter = FilterValidControls(footerButtons);
        ApplyFocusEdges(ComputeHorizontalTabsAndFooterEdges(validTabs, validBody, validFooter, wrapHorizontal));
    }

    /// <summary>
    ///     为“纵向动作按钮链 + 横向底部操作栏”自动连线方向焦点图，
    ///     确保纵向列表末项向下平滑进入底部栏、底部栏各按钮向上精准返回纵向列表末项。
    /// </summary>
    /// <param name="actions">纵向排列的主动作控件列表。</param>
    /// <param name="footerButtons">底部横向操作按钮列表。</param>
    /// <param name="wrapVertical">是否将首项上方与底部栏下方闭环回绕（默认 <see langword="false" />）。</param>
    /// <param name="wrapFooterHorizontal">底部按钮栏左右导航是否首尾回环（默认 <see langword="true" />）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor NodePaths.")]
    public static void WireVerticalActionsAndFooter(
        IReadOnlyList<Control> actions,
        IReadOnlyList<Control> footerButtons,
        bool wrapVertical = false,
        bool wrapFooterHorizontal = true)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(footerButtons);
        var validActions = FilterValidControls(actions);
        var validFooter = FilterValidControls(footerButtons);
        ApplyFocusEdges(ComputeVerticalActionsAndFooterEdges(validActions, validFooter, wrapVertical, wrapFooterHorizontal));
    }

    /// <summary>
    ///     以纯事件驱动方式将焦点变更绑定到 <see cref="ScrollContainer.EnsureControlVisible" />：
    ///     当 <paramref name="controls" /> 为空时订阅 <c>Viewport.GuiFocusChanged</c>（O(深度) 祖先检查，零逐帧开销、零全树 DFS）；
    ///     提供 <paramref name="controls" /> 时订阅各控件的 <see cref="Control.FocusEntered" />；
    ///     在容器触发 <see cref="Node.TreeExiting" /> 或释放返回句柄时自动解绑全部信号。
    /// </summary>
    /// <param name="scrollContainer">需要自动跟随焦点的滚动容器。</param>
    /// <param name="controls">可选显式追踪的控件集合；为空时追踪容器子树内所有获得焦点的后代控件。</param>
    /// <returns>可用于提前解除事件绑定的 <see cref="IDisposable" /> 句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Connects to live Godot Viewport GuiFocusChanged / Control FocusEntered signals.")]
    public static IDisposable AttachFocusScrollTracking(
        ScrollContainer scrollContainer,
        IEnumerable<Control>? controls = null)
    {
        ArgumentNullException.ThrowIfNull(scrollContainer);
        if (!GodotObject.IsInstanceValid(scrollContainer) || scrollContainer.IsQueuedForDeletion())
        {
            return NoOpDisposable.Instance;
        }

        if (controls is not null)
        {
            var subscriptions = new List<(Control Control, Action Handler)>();
            foreach (var control in controls)
            {
                if (control is null || !GodotObject.IsInstanceValid(control) || control.IsQueuedForDeletion())
                {
                    continue;
                }

                void OnFocusEntered()
                {
                    if (GodotObject.IsInstanceValid(scrollContainer) &&
                        GodotObject.IsInstanceValid(control) &&
                        scrollContainer.IsInsideTree() &&
                        control.IsInsideTree())
                    {
                        scrollContainer.EnsureControlVisible(control);
                    }
                }

                control.FocusEntered += OnFocusEntered;
                subscriptions.Add((control, OnFocusEntered));
            }

            return new FocusScrollControlTrackingHandle(scrollContainer, subscriptions);
        }

        var viewport = scrollContainer.IsInsideTree() ? scrollContainer.GetViewport() : null;
        return new FocusScrollViewportTrackingHandle(scrollContainer, viewport);
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control validity.")]
    private static List<Control> FilterValidControls(IReadOnlyList<Control> controls)
    {
        var result = new List<Control>(controls.Count);
        for (var i = 0; i < controls.Count; i++)
        {
            var control = controls[i];
            if (control is not null && GodotObject.IsInstanceValid(control) && !control.IsQueuedForDeletion())
            {
                result.Add(control);
            }
        }

        return result;
    }

    /// <summary>
    ///     基于公共祖先计算两个节点之间的相对 <see cref="NodePath" /> 字符串（纯托管可测试辅助），
    ///     支持节点尚未加入 <see cref="SceneTree" /> 时的离线子树焦点图连线；若两节点不存在公共祖先则返回 <see langword="null" />。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="source">源节点。</param>
    /// <param name="target">目标节点。</param>
    /// <param name="getParent">获取父节点的委托。</param>
    /// <param name="getName">获取节点名称的委托。</param>
    /// <returns>相对路径字符串（例如 <c>"../../Footer/OkButton"</c>）；无公共祖先时返回 <see langword="null" />。</returns>
    internal static string? ComputeRelativeNodePath<TNode>(
        TNode source,
        TNode target,
        Func<TNode, TNode?> getParent,
        Func<TNode, string> getName)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(getParent);
        ArgumentNullException.ThrowIfNull(getName);

        if (ReferenceEquals(source, target))
        {
            return ".";
        }

        var sourceAncestors = new Dictionary<TNode, int>(ReferenceEqualityComparer.Instance);
        var depth = 0;
        for (var cursor = source; cursor is not null; cursor = getParent(cursor))
        {
            if (!sourceAncestors.TryAdd(cursor, depth))
            {
                break;
            }

            depth++;
        }

        var downwardNames = new List<string>();
        var commonUpSteps = -1;
        for (var cursor = target; cursor is not null; cursor = getParent(cursor))
        {
            if (sourceAncestors.TryGetValue(cursor, out var upSteps))
            {
                commonUpSteps = upSteps;
                break;
            }

            downwardNames.Add(getName(cursor));
        }

        if (commonUpSteps < 0)
        {
            return null;
        }

        var segments = new List<string>(commonUpSteps + downwardNames.Count);
        for (var i = 0; i < commonUpSteps; i++)
        {
            segments.Add("..");
        }

        for (var i = downwardNames.Count - 1; i >= 0; i--)
        {
            segments.Add(downwardNames[i]);
        }

        return segments.Count == 0 ? "." : string.Join('/', segments);
    }

    [ExcludeFromCodeCoverage(Justification = "Applies live Godot Control FocusNeighbor NodePaths.")]
    private static void ApplyFocusEdges(IReadOnlyList<FocusNeighborEdge<Control>> edges)
    {
        for (var i = 0; i < edges.Count; i++)
        {
            var edge = edges[i];
            if (!GodotObject.IsInstanceValid(edge.Source) || !GodotObject.IsInstanceValid(edge.Target))
            {
                continue;
            }

            if (TryResolveFocusPath(edge.Source, edge.Target, out var path))
            {
                SetFocusNeighborPath(edge.Source, edge.Side, path);
            }
            else
            {
                ScheduleDeferredFocusEdge(edge);
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Resolves live Godot NodePath for attached or detached subtrees.")]
    private static bool TryResolveFocusPath(Control source, Control target, out NodePath path)
    {
        if (source.IsInsideTree() && target.IsInsideTree())
        {
            path = source.GetPathTo(target);
            return true;
        }

        var relative = ComputeRelativeNodePath<Node>(
            source,
            target,
            static node => GodotObject.IsInstanceValid(node) ? node.GetParent() : null,
            static node => node.Name.ToString());
        if (relative is not null)
        {
            path = new NodePath(relative);
            return true;
        }

        path = new NodePath();
        return false;
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor NodePaths.")]
    private static void SetFocusNeighborPath(Control source, Side side, NodePath path)
    {
        switch (side)
        {
            case Side.Left:
                source.FocusNeighborLeft = path;
                break;
            case Side.Right:
                source.FocusNeighborRight = path;
                break;
            case Side.Top:
                source.FocusNeighborTop = path;
                break;
            case Side.Bottom:
                source.FocusNeighborBottom = path;
                break;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Defers live Godot FocusNeighbor wiring until detached controls enter the SceneTree.")]
    private static void ScheduleDeferredFocusEdge(FocusNeighborEdge<Control> edge)
    {
        var completed = false;
        void TryApply()
        {
            if (completed)
            {
                return;
            }

            if (!GodotObject.IsInstanceValid(edge.Source) || !GodotObject.IsInstanceValid(edge.Target))
            {
                Cleanup();
                return;
            }

            if (TryResolveFocusPath(edge.Source, edge.Target, out var resolved))
            {
                SetFocusNeighborPath(edge.Source, edge.Side, resolved);
                Cleanup();
            }
        }

        void Cleanup()
        {
            if (completed)
            {
                return;
            }

            completed = true;
            if (GodotObject.IsInstanceValid(edge.Source))
            {
                edge.Source.TreeEntered -= TryApply;
                edge.Source.TreeExiting -= Cleanup;
            }

            if (GodotObject.IsInstanceValid(edge.Target))
            {
                edge.Target.TreeEntered -= TryApply;
                edge.Target.TreeExiting -= Cleanup;
            }
        }

        edge.Source.TreeEntered += TryApply;
        edge.Source.TreeExiting += Cleanup;
        edge.Target.TreeEntered += TryApply;
        edge.Target.TreeExiting += Cleanup;
    }

    private sealed class NoOpDisposable : IDisposable
    {
        /// <summary>获取共享空可释放实例。</summary>
        public static readonly NoOpDisposable Instance = new();

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }

    /// <summary>
    ///     为 <see cref="FocusScrollViewportTrackingSession" /> 提供宿主信号挂载、视口附加与有效性查询抽象（纯托管可测试边界）。
    /// </summary>
    internal interface IFocusScrollViewportAdapter
    {
        /// <summary>获取目标滚动容器实例当前是否仍有效。</summary>
        bool IsContainerValid
        {
            get;
        }

        /// <summary>订阅容器的 <c>TreeEntered</c> 信号。</summary>
        /// <param name="handler">入树回调。</param>
        void SubscribeTreeEntered(Action handler);

        /// <summary>取消订阅容器的 <c>TreeEntered</c> 信号。</summary>
        /// <param name="handler">入树回调。</param>
        void UnsubscribeTreeEntered(Action handler);

        /// <summary>订阅容器的 <c>TreeExiting</c> 信号。</summary>
        /// <param name="handler">离树回调。</param>
        void SubscribeTreeExiting(Action handler);

        /// <summary>取消订阅容器的 <c>TreeExiting</c> 信号。</summary>
        /// <param name="handler">离树回调。</param>
        void UnsubscribeTreeExiting(Action handler);

        /// <summary>尝试将焦点变更监听挂载到容器当前所属视口。</summary>
        /// <returns>挂载成功时返回 <see langword="true" />；容器尚未获得有效视口时返回 <see langword="false" />。</returns>
        bool TryAttachViewport();

        /// <summary>从当前已挂载视口解绑焦点变更监听（未挂载或视口已失效时安全空操作）。</summary>
        void DetachViewport();
    }

    /// <summary>
    ///     管理基于 <c>Viewport.GuiFocusChanged</c> 的滚动跟踪信号订阅与幂等释放状态机（纯托管可测试核心），
    ///     仅对已实际订阅且仍有效的对象执行一次解绑，避免卸载时向 Godot 引擎解绑未连接的 <c>tree_entered</c> 信号。
    /// </summary>
    internal sealed class FocusScrollViewportTrackingSession : IDisposable
    {
        private readonly IFocusScrollViewportAdapter _adapter;
        private bool _treeEnteredSubscribed;
        private bool _treeExitingSubscribed;
        private bool _viewportAttached;
        private bool _disposed;

        /// <summary>初始化滚动跟踪信号生命周期状态机。</summary>
        /// <param name="adapter">底层容器与视口信号适配器。</param>
        /// <param name="attachViewportImmediately">是否在构造时立即尝试挂载视口。</param>
        public FocusScrollViewportTrackingSession(
            IFocusScrollViewportAdapter adapter,
            bool attachViewportImmediately)
        {
            ArgumentNullException.ThrowIfNull(adapter);
            _adapter = adapter;
            _adapter.SubscribeTreeExiting(HandleTreeExiting);
            _treeExitingSubscribed = true;

            if (attachViewportImmediately && _adapter.TryAttachViewport())
            {
                _viewportAttached = true;
            }
            else
            {
                _adapter.SubscribeTreeEntered(HandleTreeEntered);
                _treeEnteredSubscribed = true;
            }
        }

        /// <summary>获取当前跟踪会话是否已释放。</summary>
        public bool IsDisposed => _disposed;

        /// <summary>响应容器入树事件：解绑一次性的 <c>TreeEntered</c> 订阅并尝试挂载视口。</summary>
        public void HandleTreeEntered()
        {
            if (_disposed || !_adapter.IsContainerValid)
            {
                return;
            }

            if (_treeEnteredSubscribed)
            {
                _treeEnteredSubscribed = false;
                _adapter.UnsubscribeTreeEntered(HandleTreeEntered);
            }

            if (!_viewportAttached && _adapter.TryAttachViewport())
            {
                _viewportAttached = true;
            }
        }

        /// <summary>响应容器离树事件并释放全部活动订阅。</summary>
        public void HandleTreeExiting() => Dispose();

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            var containerValid = _adapter.IsContainerValid;

            if (_treeEnteredSubscribed)
            {
                _treeEnteredSubscribed = false;
                if (containerValid)
                {
                    _adapter.UnsubscribeTreeEntered(HandleTreeEntered);
                }
            }

            if (_treeExitingSubscribed)
            {
                _treeExitingSubscribed = false;
                if (containerValid)
                {
                    _adapter.UnsubscribeTreeExiting(HandleTreeExiting);
                }
            }

            if (_viewportAttached)
            {
                _viewportAttached = false;
                _adapter.DetachViewport();
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Manages live Godot Viewport GuiFocusChanged signal lifecycle.")]
    private sealed class FocusScrollViewportTrackingHandle : IDisposable
    {
        private readonly FocusScrollViewportTrackingSession _session;

        /// <summary>初始化基于 <c>Viewport.GuiFocusChanged</c> 的事件驱动滚动跟踪句柄。</summary>
        /// <param name="scrollContainer">目标滚动容器。</param>
        /// <param name="viewport">容器当前所属视口（未入树时为 <see langword="null" />，入树后延迟挂载）。</param>
        public FocusScrollViewportTrackingHandle(ScrollContainer scrollContainer, Viewport? viewport)
        {
            var adapter = new GodotViewportAdapter(scrollContainer, viewport);
            _session = new FocusScrollViewportTrackingSession(
                adapter,
                attachViewportImmediately: viewport is not null && GodotObject.IsInstanceValid(viewport));
            adapter.BindSession(_session);
        }

        /// <inheritdoc />
        public void Dispose() => _session.Dispose();

        private sealed class GodotViewportAdapter(ScrollContainer scrollContainer, Viewport? initialViewport)
            : IFocusScrollViewportAdapter
        {
            private readonly ScrollContainer _scrollContainer = scrollContainer;
            private Viewport? _initialViewport = initialViewport;
            private Viewport? _viewport;
            private FocusScrollViewportTrackingSession? _session;

            /// <summary>获取关联的 <see cref="ScrollContainer" /> 原生实例当前是否仍有效。</summary>
            public bool IsContainerValid => GodotObject.IsInstanceValid(_scrollContainer);

            /// <summary>在构造完成后绑定所属会话，以便 <c>GuiFocusChanged</c> 回调在释放后立即短路退出。</summary>
            /// <param name="session">管理本适配器生命周期的滚动跟踪会话。</param>
            public void BindSession(FocusScrollViewportTrackingSession session) => _session = session;

            /// <inheritdoc />
            public void SubscribeTreeEntered(Action handler) => _scrollContainer.TreeEntered += handler;

            /// <inheritdoc />
            public void UnsubscribeTreeEntered(Action handler) => _scrollContainer.TreeEntered -= handler;

            /// <inheritdoc />
            public void SubscribeTreeExiting(Action handler) => _scrollContainer.TreeExiting += handler;

            /// <inheritdoc />
            public void UnsubscribeTreeExiting(Action handler) => _scrollContainer.TreeExiting -= handler;

            /// <inheritdoc />
            public bool TryAttachViewport()
            {
                var candidate = _initialViewport;
                _initialViewport = null;
                if (candidate is null || !GodotObject.IsInstanceValid(candidate))
                {
                    candidate = _scrollContainer.IsInsideTree() ? _scrollContainer.GetViewport() : null;
                }

                if (candidate is null || !GodotObject.IsInstanceValid(candidate))
                {
                    return false;
                }

                _viewport = candidate;
                _viewport.GuiFocusChanged += OnGuiFocusChanged;
                return true;
            }

            /// <inheritdoc />
            public void DetachViewport()
            {
                var viewport = _viewport;
                _viewport = null;
                if (viewport is not null && GodotObject.IsInstanceValid(viewport))
                {
                    viewport.GuiFocusChanged -= OnGuiFocusChanged;
                }
            }

            private void OnGuiFocusChanged(Control? focusedControl)
            {
                if (_session is { IsDisposed: true } ||
                    focusedControl is null ||
                    !GodotObject.IsInstanceValid(focusedControl) ||
                    !GodotObject.IsInstanceValid(_scrollContainer) ||
                    !_scrollContainer.IsInsideTree())
                {
                    return;
                }

                if (_scrollContainer.IsAncestorOf(focusedControl))
                {
                    _scrollContainer.EnsureControlVisible(focusedControl);
                }
            }
        }
    }

    /// <summary>
    ///     计算顺序焦点链（<c>FocusNext</c> / <c>FocusPrevious</c>）的相邻节点配对（纯托管可测试辅助），
    ///     使键盘 <c>Tab</c> / <c>Shift+Tab</c> 导航顺序与手柄方向焦点链保持一致。
    /// </summary>
    /// <typeparam name="TNode">节点抽象类型。</typeparam>
    /// <param name="nodes">按顺序排列的节点列表。</param>
    /// <param name="wrap">是否首尾回环连接（默认 <see langword="true" />）。</param>
    /// <returns>包含源节点、上一焦点节点与下一焦点节点的三元组列表。</returns>
    internal static IReadOnlyList<(TNode Node, TNode? Previous, TNode? Next)> ComputeSequentialFocusLinks<TNode>(
        IReadOnlyList<TNode> nodes,
        bool wrap = true)
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(nodes);
        var links = new List<(TNode Node, TNode? Previous, TNode? Next)>(nodes.Count);
        if (nodes.Count == 0)
        {
            return links;
        }

        if (nodes.Count == 1)
        {
            links.Add((nodes[0], null, null));
            return links;
        }

        for (var i = 0; i < nodes.Count; i++)
        {
            var prev = i > 0 ? nodes[i - 1] : (wrap ? nodes[^1] : null);
            var next = i + 1 < nodes.Count ? nodes[i + 1] : (wrap ? nodes[0] : null);
            links.Add((nodes[i], prev, next));
        }

        return links;
    }

    /// <summary>
    ///     为一组横向控件同时连接左右方向焦点链与 <c>FocusNext</c>/<c>FocusPrevious</c> 顺序焦点链。
    /// </summary>
    /// <param name="controls">按从左到右排列的控件列表。</param>
    /// <param name="wrap">是否首尾回环（默认 <see langword="true" />）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor and FocusNext/Previous NodePaths.")]
    public static void WireFocusRow(IReadOnlyList<Control> controls, bool wrap = true)
    {
        ArgumentNullException.ThrowIfNull(controls);
        var valid = FilterValidControls(controls);
        ApplyFocusEdges(ComputeHorizontalFocusChainEdges(valid, wrap));
        ApplySequentialFocusLinks(ComputeSequentialFocusLinks(valid, wrap));
    }

    /// <summary>
    ///     为一组纵向控件同时连接上下方向焦点链与 <c>FocusNext</c>/<c>FocusPrevious</c> 顺序焦点链。
    /// </summary>
    /// <param name="controls">按从上到下排列的控件列表。</param>
    /// <param name="wrap">是否首尾回环（默认 <see langword="true" />）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor and FocusNext/Previous NodePaths.")]
    public static void WireFocusColumn(IReadOnlyList<Control> controls, bool wrap = true)
    {
        ArgumentNullException.ThrowIfNull(controls);
        var valid = FilterValidControls(controls);
        ApplyFocusEdges(ComputeVerticalFocusChainEdges(valid, wrap));
        ApplySequentialFocusLinks(ComputeSequentialFocusLinks(valid, wrap));
    }

    /// <summary>
    ///     将顶部页签栏、当前页正文控件与页脚按钮桥接为统一的方向+顺序焦点图（<c>Tab</c> 与方向键一致）。
    /// </summary>
    /// <param name="tabs">顶部横向页签列表。</param>
    /// <param name="pageControls">当前页纵向主体交互控件列表。</param>
    /// <param name="footerButtons">底部横向按钮列表。</param>
    /// <param name="wrapHorizontal">页签栏与页脚左右是否回环（默认 <see langword="true" />）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNeighbor and FocusNext/Previous NodePaths.")]
    public static void WireTabPageBridge(
        IReadOnlyList<Control> tabs,
        IReadOnlyList<Control>? pageControls,
        IReadOnlyList<Control> footerButtons,
        bool wrapHorizontal = true)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(footerButtons);
        var validTabs = FilterValidControls(tabs);
        var validPage = pageControls is null ? null : FilterValidControls(pageControls);
        var validFooter = FilterValidControls(footerButtons);

        ApplyFocusEdges(ComputeHorizontalTabsAndFooterEdges(validTabs, validPage, validFooter, wrapHorizontal));
        var sequence = new List<Control>(validTabs.Count + (validPage?.Count ?? 0) + validFooter.Count);
        sequence.AddRange(validTabs);
        if (validPage is not null)
        {
            sequence.AddRange(validPage);
        }

        sequence.AddRange(validFooter);
        ApplySequentialFocusLinks(ComputeSequentialFocusLinks(sequence, wrap: true));
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control FocusNext and FocusPrevious NodePaths.")]
    private static void ApplySequentialFocusLinks(
        IReadOnlyList<(Control Node, Control? Previous, Control? Next)> links)
    {
        for (var i = 0; i < links.Count; i++)
        {
            var (node, previous, next) = links[i];
            if (!GodotObject.IsInstanceValid(node))
            {
                continue;
            }

            if (previous is not null && GodotObject.IsInstanceValid(previous) &&
                TryResolveFocusPath(node, previous, out var prevPath))
            {
                node.FocusPrevious = prevPath;
            }
            else
            {
                node.FocusPrevious = new NodePath();
            }

            if (next is not null && GodotObject.IsInstanceValid(next) &&
                TryResolveFocusPath(node, next, out var nextPath))
            {
                node.FocusNext = nextPath;
            }
            else
            {
                node.FocusNext = new NodePath();
            }
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Manages live Godot Control FocusEntered signal lifecycle.")]
    private sealed class FocusScrollControlTrackingHandle : IDisposable
    {
        private readonly ScrollContainer _scrollContainer;
        private readonly List<(Control Control, Action Handler)> _subscriptions;
        private bool _disposed;

        /// <summary>初始化基于控件 <see cref="Control.FocusEntered" /> 的事件驱动滚动跟踪句柄。</summary>
        /// <param name="scrollContainer">目标滚动容器。</param>
        /// <param name="subscriptions">已绑定的控件及回调清单。</param>
        public FocusScrollControlTrackingHandle(
            ScrollContainer scrollContainer,
            List<(Control Control, Action Handler)> subscriptions)
        {
            _scrollContainer = scrollContainer;
            _subscriptions = subscriptions;
            _scrollContainer.TreeExiting += OnTreeExiting;
        }

        private void OnTreeExiting() => Dispose();

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (GodotObject.IsInstanceValid(_scrollContainer))
            {
                _scrollContainer.TreeExiting -= OnTreeExiting;
            }

            for (var i = 0; i < _subscriptions.Count; i++)
            {
                var (control, handler) = _subscriptions[i];
                if (GodotObject.IsInstanceValid(control))
                {
                    control.FocusEntered -= handler;
                }
            }

            _subscriptions.Clear();
        }
    }
}
