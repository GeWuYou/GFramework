// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Extensions;

/// <summary>
///     节点扩展方法类，提供对Godot节点的扩展功能
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public static class NodeExtensions
{
    /// <summary>
    ///     安全地将节点加入删除队列，在下一帧开始时释放节点资源
    /// </summary>
    /// <param name="node">要释放的节点实例</param>
    public static void QueueFreeX(this Node? node)
    {
        // 检查节点是否为空
        if (node is null)
            return;

        // 检查节点实例是否有效
        if (!GodotObject.IsInstanceValid(node))
            return;

        // 检查节点是否已经加入删除队列
        if (node.IsQueuedForDeletion())
            return;

        // 延迟调用QueueFree方法，避免在当前帧中直接删除节点
        node.CallDeferred(Node.MethodName.QueueFree);
    }

    /// <summary>
    ///     立即释放节点资源，不等待下一帧
    /// </summary>
    /// <param name="node">要立即释放的节点实例</param>
    public static void FreeX(this Node? node)
    {
        // 检查节点是否为空
        if (node is null)
            return;

        // 检查节点实例是否有效
        if (!GodotObject.IsInstanceValid(node))
            return;

        // 检查节点是否已经加入删除队列
        if (node.IsQueuedForDeletion())
            return;

        // 立即释放节点资源
        node.Free();
    }

    /// <summary>
    ///     如果节点尚未完成就绪，则等待 <see cref="Node.SignalName.Ready" /> 信号；
    ///     若节点已就绪、已失效、已加入删除队列或在就绪前离开场景树，则立即返回而不永久挂起。
    /// </summary>
    /// <param name="node">要等待其准备就绪的节点。</param>
    /// <returns>表示异步操作的任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    public static async Task WaitUntilReadyAsync(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        _ = await WaitUntilReadyCoreAsync(node).ConfigureAwait(true);
    }

    /// <summary>
    ///     如果节点尚未完成就绪，则等待 <see cref="Node.SignalName.Ready" /> 信号后执行回调函数。
    ///     若节点已就绪则立即执行回调；若节点已失效、已加入删除队列或在就绪前离开场景树，则直接跳过回调而不永久挂起。
    /// </summary>
    /// <param name="node">要等待其准备就绪的节点。</param>
    /// <param name="callback">节点准备就绪后要执行的回调函数。</param>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 或 <paramref name="callback" /> 为 <see langword="null" /> 时抛出。</exception>
    public static void WaitUntilReady(this Node node, Action callback)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(callback);

        if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
            return;

        if (node.IsNodeReady())
        {
            callback();
            return;
        }

        _ = WaitAsync();
        return;

        // 异步等待节点准备就绪并仅在成功就绪且节点仍有效时执行回调
        async Task WaitAsync()
        {
            if (await WaitUntilReadyCoreAsync(node).ConfigureAwait(true))
                callback();
        }
    }

    private static async Task<bool> WaitUntilReadyCoreAsync(Node node)
    {
        if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
            return false;

        if (node.IsNodeReady())
            return true;

        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var onReady = Callable.From(() => completion.TrySetResult(true));
        var onExiting = Callable.From(() => completion.TrySetResult(false));

        node.Connect(Node.SignalName.Ready, onReady, (uint)GodotObject.ConnectFlags.OneShot);
        node.Connect(Node.SignalName.TreeExiting, onExiting, (uint)GodotObject.ConnectFlags.OneShot);

        try
        {
            if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
                return false;

            if (node.IsNodeReady())
                return true;

            var becameReady = await completion.Task.ConfigureAwait(true);
            return becameReady && GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion();
        }
        finally
        {
            if (GodotObject.IsInstanceValid(node))
            {
                if (node.IsConnected(Node.SignalName.Ready, onReady))
                    node.Disconnect(Node.SignalName.Ready, onReady);

                if (node.IsConnected(Node.SignalName.TreeExiting, onExiting))
                    node.Disconnect(Node.SignalName.TreeExiting, onExiting);
            }
        }
    }


    /// <summary>
    ///     检查节点是否有效：
    ///     1. 非 <see langword="null" />
    ///     2. Godot 实例仍然存在（未被释放）
    ///     3. 未加入删除队列
    ///     4. 已经加入 SceneTree
    /// </summary>
    /// <param name="node">待检查的节点。</param>
    /// <returns>节点有效且在场景树中时返回 <see langword="true" />。</returns>
    public static bool IsValidNode(this Node? node)
    {
        return node is not null &&
               GodotObject.IsInstanceValid(node) &&
               !node.IsQueuedForDeletion() &&
               node.IsInsideTree();
    }

    /// <summary>
    ///     检查节点是否无效：
    ///     1. 为 <see langword="null" />，或者
    ///     2. Godot 实例已被释放，或者
    ///     3. 已加入删除队列，或者
    ///     4. 尚未加入 SceneTree
    ///     返回 <see langword="true" /> 表示该节点不可用。
    /// </summary>
    /// <param name="node">待检查的节点。</param>
    /// <returns>节点不可用时返回 <see langword="true" />。</returns>
    public static bool IsInvalidNode(this Node? node)
    {
        return !node.IsValidNode();
    }

    /// <summary>
    ///     将当前节点的输入事件标记为已处理，防止事件继续向父节点传播。
    /// </summary>
    /// <param name="node">要处理输入事件的节点实例</param>
    public static void SetInputAsHandled(this Node node)
    {
        // 获取节点的视口并标记输入事件为已处理
        node.GetViewport().SetInputAsHandled();
    }

    /// <summary>
    ///     设置节点所在场景树的暂停状态
    /// </summary>
    /// <param name="node">要操作的节点对象</param>
    /// <param name="paused">暂停状态标识，默认为true表示暂停，false表示恢复运行</param>
    public static void Paused(this Node node, bool paused = true)
    {
        var tree = node.GetTree();
        tree.Paused = paused;
    }

    /// <summary>
    ///     查找指定名称的子节点并将其转换为指定类型
    /// </summary>
    /// <typeparam name="T">要转换到的目标节点类型</typeparam>
    /// <param name="node">要在其子节点中进行查找的父节点</param>
    /// <param name="name">要查找的子节点名称</param>
    /// <param name="recursive">是否递归查找所有层级的子节点，默认为true</param>
    /// <returns>找到的子节点转换为指定类型后的结果，如果未找到或转换失败则返回null</returns>
    public static T? FindChildX<T>(this Node node, string name, bool recursive = true)
        where T : Node
    {
        var child = node.FindChild(name, recursive, owned: false);
        return child as T;
    }

    /// <summary>
    ///     获取指定路径的节点，如果不存在则创建一个新的节点
    /// </summary>
    /// <typeparam name="T">节点类型，必须继承自Node且具有无参构造函数</typeparam>
    /// <param name="node">父节点</param>
    /// <param name="path">节点路径</param>
    /// <returns>找到的现有节点或新创建的节点</returns>
    public static T GetOrCreateNode<T>(this Node node, string path)
        where T : Node, new()
    {
        // 尝试获取现有节点
        if (node.GetNodeOrNull<T>(path) is { } found)
            return found;

        // 在加入场景树前先设置 Name，确保 _EnterTree/_Ready 期间节点路径即已稳定
        var created = new T { Name = path };
        node.AddChild(created);
        return created;
    }

    /// <summary>
    ///     异步添加子节点并等待其准备就绪
    /// </summary>
    /// <param name="parent">父节点</param>
    /// <param name="child">要添加的子节点</param>
    /// <returns>异步任务</returns>
    public static async Task AddChildXAsync(this Node parent, Node child)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(child);
        parent.AddChild(child);
        await child.WaitUntilReadyAsync().ConfigureAwait(true);
    }

    /// <summary>
    ///     获取父节点并将其转换为指定类型
    /// </summary>
    /// <typeparam name="T">要转换到的目标节点类型</typeparam>
    /// <param name="node">当前节点</param>
    /// <returns>父节点转换为指定类型后的结果，如果转换失败则返回null</returns>
    public static T? GetParentX<T>(this Node node) where T : Node
    {
        return node.GetParent() as T;
    }

    /// <summary>
    ///     获取场景树的根节点的第一个子节点
    /// </summary>
    /// <param name="node">扩展方法的目标节点</param>
    /// <returns>根节点的第一个子节点</returns>
    public static Node GetRootNodeX(this Node node)
    {
        return node.GetTree().Root.GetChild(0);
    }

    /// <summary>
    ///     遍历节点的所有子节点，并对指定类型的子节点执行特定操作
    /// </summary>
    /// <typeparam name="T">要筛选的节点类型</typeparam>
    /// <param name="node">扩展方法的目标节点</param>
    /// <param name="action">对符合条件的子节点执行的操作</param>
    public static void ForEachChild<T>(this Node node, Action<T> action) where T : Node
    {
        foreach (var child in node.GetChildren())
            if (child is T t)
                action(t);
    }

    /// <summary>
    ///     禁用节点所在场景树的输入处理功能
    /// </summary>
    /// <param name="node">扩展方法的目标节点</param>
    public static void DisableInput(this Node node)
    {
        // 检查根节点是否为Viewport类型，如果是则禁用GUI输入
        if (node.GetTree().Root is Viewport vp)
            vp.GuiDisableInput = true;
    }

    /// <summary>
    ///     启用节点所在场景树的输入处理功能
    /// </summary>
    /// <param name="node">扩展方法的目标节点</param>
    public static void EnableInput(this Node node)
    {
        // 检查根节点是否为Viewport类型，如果是则启用GUI输入
        if (node.GetTree().Root is Viewport vp)
            vp.GuiDisableInput = false;
    }

    /// <summary>
    ///     打印节点的路径信息到控制台
    /// </summary>
    /// <param name="node">扩展方法的目标节点</param>
    public static void LogNodePath(this Node node)
    {
        GD.Print($"[NodePath] {node.GetPath()}");
    }

    /// <summary>
    ///     以树形结构递归打印节点及其所有子节点的名称
    /// </summary>
    /// <param name="node">扩展方法的目标节点</param>
    /// <param name="indent">缩进字符串，用于显示层级关系</param>
    public static void PrintTreeX(this Node node, string indent = "")
    {
        GD.Print($"{indent}- {node.Name}");

        // 递归打印所有子节点
        foreach (var child in node.GetChildren())
            child.PrintTreeX(indent + "  ");
    }

    /// <summary>
    ///     安全地延迟调用指定方法，确保节点有效后再执行
    /// </summary>
    /// <param name="node">扩展方法的目标节点</param>
    /// <param name="method">要延迟调用的方法名</param>
    public static void SafeCallDeferred(this Node? node, string method)
    {
        // 检查节点是否为空且实例是否有效，有效时才执行延迟调用
        if (node.IsValidNode())
            node!.CallDeferred(method);
    }


    /// <summary>
    ///     将指定节点转换为目标类型T
    /// </summary>
    /// <typeparam name="T">目标节点类型，必须继承自Node</typeparam>
    /// <param name="node">要转换的节点对象，可以为null</param>
    /// <returns>转换后的目标类型节点</returns>
    /// <exception cref="InvalidCastException">当节点无效或类型不匹配时抛出</exception>
    public static T OfType<T>(this Node? node) where T : Node
    {
        // 检查节点是否有效且类型匹配
        if (node.IsValidNode() && node is T t)
            return t;
        throw new InvalidCastException($"Cannot cast {node} to {typeof(T)}");
    }
}
