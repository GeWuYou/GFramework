// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Host;

/// <summary>
///     为 <see cref="GodotGameHost" /> 提供非致命 UI 动作观测边界与宿主自有资源/节点逆序幂等释放扩展。
/// </summary>
public abstract partial class GodotGameHost
{
    private readonly HostOwnedResourceTracker _ownedResources = new();

    /// <summary>
    ///     在非致命观测边界内执行同步 UI 回调：忽略预期的 <see cref="OperationCanceledException" />，
    ///     捕获其余异常并路由至可选错误回调与 <see cref="OnNonFatalUiActionFailed" />，不会触发宿主致命退出。
    /// </summary>
    /// <param name="action">要执行的同步 UI 动作。</param>
    /// <param name="context">可选动作上下文标签（用于日志与错误定位）。</param>
    /// <param name="onError">可选的局部错误处理回调；其内部异常会被隔离。</param>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ObserveNonFatalUiAction(Action action, string? context = null, Action<Exception>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        ObserveNonFatalSyncCore(action, context, onError, OnNonFatalUiActionFailed);
    }

    /// <summary>
    ///     在非致命观测边界内派发异步 UI 回调，避免在 UI 事件处理中使用 <c>async void</c> 或遗漏未观察任务异常；
    ///     <see cref="OperationCanceledException" /> 视为预期取消，其余异常通过 <paramref name="onError" /> 与
    ///     <see cref="OnNonFatalUiActionFailed" /> 记录且不会触发宿主致命退出。
    /// </summary>
    /// <param name="action">要观测执行的异步 UI 动作。</param>
    /// <param name="context">可选动作上下文标签（用于日志与错误定位）。</param>
    /// <param name="onError">可选的局部错误处理回调；其内部异常会被隔离。</param>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ObserveNonFatalUiAction(Func<Task> action, string? context = null, Action<Exception>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        _ = ObserveNonFatalAsyncCore(action, context, onError, OnNonFatalUiActionFailed);
    }

    /// <summary>
    ///     向宿主登记一个受管的 <see cref="IDisposable" /> 实例，在宿主优雅停机或退出场景树时按登记逆序幂等释放；
    ///     重复登记同一引用会被忽略，宿主机已停机后登记会立即释放。
    /// </summary>
    /// <typeparam name="TDisposable">可释放资源类型。</typeparam>
    /// <param name="disposable">待托管的资源实例。</param>
    /// <returns>原样返回 <paramref name="disposable" /> 以便链式赋值。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="disposable" /> 为 <see langword="null" /> 时抛出。</exception>
    public TDisposable RegisterOwnedDisposable<TDisposable>(TDisposable disposable)
        where TDisposable : IDisposable
    {
        ArgumentNullException.ThrowIfNull(disposable);
        return _ownedResources.Register(
            disposable,
            static item => item.Dispose(),
            ex => OnNonFatalUiActionFailed(ex, "OwnedDisposable.Dispose"));
    }

    /// <summary>
    ///     向宿主登记一个受管的 Godot <see cref="Node" /> 实例，在宿主优雅停机或退出场景树时按登记逆序幂等释放：
    ///     仍在场景树中的节点直接调用 <see cref="Node.QueueFree" />，未入树的游离节点调用 <see cref="GodotObject.Free" />，
    ///     防止退出阶段残留游离 <c>ObjectDB</c> 实例。
    /// </summary>
    /// <typeparam name="TNode">节点类型。</typeparam>
    /// <param name="node">待托管的节点实例。</param>
    /// <returns>原样返回 <paramref name="node" /> 以便链式赋值。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    public TNode RegisterOwnedNode<TNode>(TNode node)
        where TNode : Node
    {
        ArgumentNullException.ThrowIfNull(node);
        return _ownedResources.Register(
            node,
            ReleaseOwnedNodeSafely,
            ex => OnNonFatalUiActionFailed(ex, "OwnedNode.Release"));
    }

    /// <summary>
    ///     当 <see cref="ObserveNonFatalUiAction(Action, string?, Action{Exception}?)" /> 或其异步重载捕获到非致命异常时调用；
    ///     默认通过 <see cref="GD.PushError(string)" /> 记录日志，子类可覆写以桥接结构化日志或诊断事件。
    /// </summary>
    /// <param name="exception">捕获到的非致命异常。</param>
    /// <param name="context">调用方提供的可选动作上下文标签。</param>
    protected virtual void OnNonFatalUiActionFailed(Exception exception, string? context)
    {
        ArgumentNullException.ThrowIfNull(exception);
        GD.PushError(FormatNonFatalUiActionMessage(exception, context));
    }

    /// <summary>按逆序幂等释放宿主所有已登记的资源与原生节点。</summary>
    private void ReleaseOwnedResources()
    {
        _ = _ownedResources.ReleaseAll(ex => OnNonFatalUiActionFailed(ex, "HostOwnedResources.ReleaseAll"));
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot native Node validity and QueueFree/Free APIs.")]
    private static void ReleaseOwnedNodeSafely(Node node)
    {
        if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
        {
            return;
        }

        if (node.IsInsideTree())
        {
            node.QueueFree();
            return;
        }

        node.Free();
    }

    /// <summary>纯托管可测试的同步非致命 UI 动作观测核心。</summary>
    internal static void ObserveNonFatalSyncCore(
        Action action,
        string? context,
        Action<Exception>? onError,
        Action<Exception, string?> reportError)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(reportError);
        try
        {
            action();
        }
        catch (OperationCanceledException)
        {
            // 预期取消不视为非致命故障。
        }
        catch (Exception ex)
        {
            NotifyNonFatalFailure(ex, context, onError, reportError);
        }
    }

    /// <summary>纯托管可测试的异步非致命 UI 动作观测核心。</summary>
    internal static async Task ObserveNonFatalAsyncCore(
        Func<Task> action,
        string? context,
        Action<Exception>? onError,
        Action<Exception, string?> reportError)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(reportError);
        try
        {
            var task = action()
                ?? throw new InvalidOperationException("Non-fatal UI action delegate returned null.");
            await task.ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 预期取消不视为非致命故障。
        }
        catch (Exception ex)
        {
            NotifyNonFatalFailure(ex, context, onError, reportError);
        }
    }

    /// <summary>格式化非致命 UI 动作的统一错误日志消息（纯托管可测试辅助）。</summary>
    internal static string FormatNonFatalUiActionMessage(Exception exception, string? context)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return string.IsNullOrWhiteSpace(context)
            ? $"[GodotGameHost] Non-fatal UI action failed: {exception}"
            : $"[GodotGameHost] Non-fatal UI action '{context.Trim()}' failed: {exception}";
    }

    private static void NotifyNonFatalFailure(
        Exception exception,
        string? context,
        Action<Exception>? onError,
        Action<Exception, string?> reportError)
    {
        if (onError is not null)
        {
            try
            {
                onError(exception);
            }
            catch (Exception)
            {
                // 隔离局部错误回调异常，确保仍向宿主上报原始异常。
            }
        }

        try
        {
            reportError(exception, context);
        }
        catch (Exception)
        {
            // 防止观测边界自身抛出未捕获异常。
        }
    }
}
