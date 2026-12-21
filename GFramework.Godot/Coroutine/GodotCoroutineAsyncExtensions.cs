// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Coroutine;

/// <summary>
///     为 Godot <see cref="Node" /> 提供基于离树令牌与池化 <see cref="ValueTask{TResult}" /> 的零/低分配信号及生命周期异步扩展。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public static class GodotCoroutineAsyncExtensions
{
    private static readonly Dictionary<(Type TargetType, StringName Signal), int> SignalArityCache = [];
    private static StringName? _nameKey;
    private static StringName? _argsKey;
    private static int _mainThreadId;

    /// <summary>
    ///     获取与当前节点场景树生命周期绑定的取消令牌；节点离开场景树时自动取消并在 <see cref="Node.TreeExited" /> 时释放。
    /// </summary>
    /// <param name="node">目标节点。</param>
    /// <returns>若节点仍在树内且未排队删除则返回其缓存令牌，否则返回已取消令牌。</returns>
    public static CancellationToken GetTreeExitCancellationToken(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Timing.GetTreeExitCancellationToken(node);
    }

    /// <summary>
    ///     使用 <see cref="GodotObject.ConnectFlags.OneShot" /> 与池化 <see cref="System.Threading.Tasks.Sources.IValueTaskSource{TResult}" />
    ///     异步等待节点上的指定信号，在取消令牌触发或节点退出场景树时自动断开连接。
    /// </summary>
    /// <param name="node">目标节点。</param>
    /// <param name="signal">要等待的信号名称。</param>
    /// <param name="cancellationToken">可选外部取消令牌。</param>
    /// <returns>信号触发时的参数数组；节点无效或等待被取消时抛出 <see cref="OperationCanceledException" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 或 <paramref name="signal" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentException">节点未声明指定信号。</exception>
    public static ValueTask<Variant[]> WaitForSignalAsync(
        this Node node,
        StringName signal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(signal);
        if (cancellationToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled<Variant[]>(cancellationToken);
        }

        if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion())
        {
            return ValueTask.FromCanceled<Variant[]>(new CancellationToken(canceled: true));
        }

        var treeExitToken = node.IsInsideTree() ? node.GetTreeExitCancellationToken() : CancellationToken.None;
        if (treeExitToken.IsCancellationRequested)
        {
            return ValueTask.FromCanceled<Variant[]>(treeExitToken);
        }

        if (!node.HasSignal(signal))
        {
            throw new ArgumentException($"Node '{node.GetType().Name}' does not define signal '{signal}'.", nameof(signal));
        }

        var arity = ResolveSignalArity(node, signal);
        var source = PooledSignalValueTaskSource.Rent();
        var error = source.Connect(node, signal, arity, cancellationToken, treeExitToken);
        if (error != Error.Ok)
        {
            return ValueTask.FromException<Variant[]>(
                new InvalidOperationException($"Failed to connect one-shot listener to signal '{signal}': {error}."));
        }

        return new ValueTask<Variant[]>(source, source.Token);
    }

    private static int ResolveSignalArity(Node node, StringName signal)
    {
        var currentThreadId = System.Environment.CurrentManagedThreadId;
        var canUseCache = _mainThreadId == 0 || _mainThreadId == currentThreadId;
        if (_mainThreadId == 0)
        {
            _mainThreadId = currentThreadId;
        }

        var key = (node.GetType(), signal);
        if (canUseCache && SignalArityCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var nameKey = _nameKey ??= "name";
        var argsKey = _argsKey ??= "args";
        foreach (var entry in node.GetSignalList())
        {
            if (entry.TryGetValue(nameKey, out var nameVariant) && nameVariant.AsStringName() == signal)
            {
                var arity = entry.TryGetValue(argsKey, out var argsVariant)
                    ? argsVariant.AsGodotArray().Count
                    : 0;
                if (canUseCache)
                {
                    SignalArityCache[key] = arity;
                }

                return arity;
            }
        }

        throw new ArgumentException($"Signal metadata for '{signal}' was not found on '{node.GetType().Name}'.", nameof(signal));
    }
}
