// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Extensions;

/// <summary>
///     Godot 节点运行时扩展方法，提供空安全有效性判定、异步就绪等待、子树查询与延迟调用辅助。
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public static class NodeExtensions
{
    /// <summary>
    ///     如果节点尚未完成就绪，则等待 <see cref="Node.SignalName.Ready" /> 信号；
    ///     若节点已就绪、已失效、已加入删除队列或在就绪前离开场景树，则立即返回而不永久挂起。
    /// </summary>
    /// <param name="node">要等待其准备就绪的节点。</param>
    /// <param name="cancellationToken">可选取消令牌；取消时中止等待并解绑信号。</param>
    /// <returns>表示异步等待完成的任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> 被取消时抛出。</exception>
    public static async Task WaitUntilReadyAsync(this Node node, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(node);
        cancellationToken.ThrowIfCancellationRequested();
        _ = await WaitUntilReadyCoreAsync(node, cancellationToken).ConfigureAwait(true);
    }

    private static async Task<bool> WaitUntilReadyCoreAsync(Node node, CancellationToken cancellationToken)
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

        var cancellationRegistration = cancellationToken.CanBeCanceled
            ? cancellationToken.Register(
                static (state, token) => CancelWaitCompletion((TaskCompletionSource<bool>)state!, token),
                completion)
            : default;

        try
        {
            await using (cancellationRegistration.ConfigureAwait(true))
            {
                if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
                    return false;

                if (node.IsNodeReady())
                    return true;

                cancellationToken.ThrowIfCancellationRequested();
                var becameReady = await completion.Task.ConfigureAwait(true);
                return becameReady && GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion();
            }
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
    ///     使用调用方的取消令牌取消等待任务（纯托管可测试辅助），确保 <see cref="OperationCanceledException.CancellationToken" /> 与调用方令牌一致。
    /// </summary>
    /// <param name="completion">等待就绪的任务完成源。</param>
    /// <param name="cancellationToken">触发取消的令牌。</param>
    internal static void CancelWaitCompletion(TaskCompletionSource<bool> completion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(completion);
        completion.TrySetCanceled(cancellationToken);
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
    ///     将当前节点所属视口的输入事件标记为已处理，防止事件继续传播。
    /// </summary>
    /// <param name="node">要处理输入事件的节点实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    public static void SetInputAsHandled(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.GetViewport()?.SetInputAsHandled();
    }

    /// <summary>
    ///     获取指定路径的节点，如果不存在则创建一个新的节点并作为子节点加入。
    /// </summary>
    /// <typeparam name="T">节点类型，必须继承自 <see cref="Node" /> 且具有无参构造函数。</typeparam>
    /// <param name="node">父节点。</param>
    /// <param name="path">子节点名称或路径。</param>
    /// <returns>找到的现有节点或新创建的节点。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="path" /> 为空或空白时抛出。</exception>
    public static T GetOrCreateNode<T>(this Node node, string path)
        where T : Node, new()
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (node.GetNodeOrNull<T>(path) is { } found)
            return found;

        // 在加入场景树前先设置 Name，确保 _EnterTree/_Ready 期间节点路径即已稳定
        var created = new T { Name = path };
        node.AddChild(created);
        return created;
    }

    /// <summary>
    ///     遍历节点的所有直接子节点，并对指定类型的子节点执行特定操作。
    /// </summary>
    /// <typeparam name="T">要筛选的节点类型。</typeparam>
    /// <param name="node">扩展方法的目标节点。</param>
    /// <param name="action">对符合条件的子节点执行的操作。</param>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 或 <paramref name="action" /> 为 <see langword="null" /> 时抛出。</exception>
    public static void ForEachChild<T>(this Node node, Action<T> action) where T : Node
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(action);

        foreach (var child in node.GetChildren())
            if (child is T t)
                action(t);
    }

    /// <summary>
    ///     禁用节点所在场景树根视口的 GUI 输入处理。
    /// </summary>
    /// <param name="node">扩展方法的目标节点。</param>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    public static void DisableInput(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.GetTree().Root is Viewport vp)
            vp.GuiDisableInput = true;
    }

    /// <summary>
    ///     启用节点所在场景树根视口的 GUI 输入处理。
    /// </summary>
    /// <param name="node">扩展方法的目标节点。</param>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    public static void EnableInput(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.GetTree().Root is Viewport vp)
            vp.GuiDisableInput = false;
    }

    /// <summary>
    ///     安全地延迟调用指定方法，确保节点有效后再执行。
    /// </summary>
    /// <param name="node">扩展方法的目标节点。</param>
    /// <param name="method">要延迟调用的方法名。</param>
    public static void SafeCallDeferred(this Node? node, string method)
    {
        if (node.IsValidNode())
            node!.CallDeferred(method);
    }

    /// <summary>
    ///     将指定有效节点转换为目标类型 <typeparamref name="T" />。
    /// </summary>
    /// <typeparam name="T">目标节点类型，必须继承自 <see cref="Node" />。</typeparam>
    /// <param name="node">要转换的节点对象，可以为 <see langword="null" />。</param>
    /// <returns>转换后的目标类型节点。</returns>
    /// <exception cref="InvalidCastException">当节点无效或类型不匹配时抛出。</exception>
    public static T OfType<T>(this Node? node) where T : Node
    {
        if (node.IsValidNode() && node is T t)
            return t;
        throw new InvalidCastException($"Cannot cast {node} to {typeof(T)}");
    }
}
