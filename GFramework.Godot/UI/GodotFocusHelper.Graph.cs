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

    [ExcludeFromCodeCoverage(Justification = "Manages live Godot Viewport GuiFocusChanged signal lifecycle.")]
    private sealed class FocusScrollViewportTrackingHandle : IDisposable
    {
        private readonly ScrollContainer _scrollContainer;
        private Viewport? _viewport;
        private bool _disposed;

        /// <summary>初始化基于 <c>Viewport.GuiFocusChanged</c> 的事件驱动滚动跟踪句柄。</summary>
        /// <param name="scrollContainer">目标滚动容器。</param>
        /// <param name="viewport">容器当前所属视口（未入树时为 <see langword="null" />，入树后延迟挂载）。</param>
        public FocusScrollViewportTrackingHandle(ScrollContainer scrollContainer, Viewport? viewport)
        {
            _scrollContainer = scrollContainer;
            _scrollContainer.TreeExiting += OnTreeExiting;
            if (viewport is not null && GodotObject.IsInstanceValid(viewport))
            {
                AttachViewport(viewport);
            }
            else
            {
                _scrollContainer.TreeEntered += OnTreeEntered;
            }
        }

        private void AttachViewport(Viewport viewport)
        {
            _viewport = viewport;
            _viewport.GuiFocusChanged += OnGuiFocusChanged;
        }

        private void OnTreeEntered()
        {
            if (_disposed || !GodotObject.IsInstanceValid(_scrollContainer))
            {
                return;
            }

            _scrollContainer.TreeEntered -= OnTreeEntered;
            var viewport = _scrollContainer.GetViewport();
            if (viewport is not null && GodotObject.IsInstanceValid(viewport))
            {
                AttachViewport(viewport);
            }
        }

        private void OnGuiFocusChanged(Control? focusedControl)
        {
            if (_disposed ||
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
                _scrollContainer.TreeEntered -= OnTreeEntered;
                _scrollContainer.TreeExiting -= OnTreeExiting;
            }

            if (_viewport is not null && GodotObject.IsInstanceValid(_viewport))
            {
                _viewport.GuiFocusChanged -= OnGuiFocusChanged;
            }

            _viewport = null;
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
