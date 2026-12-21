// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading.Tasks.Sources;
using Godot;

namespace GFramework.Godot.Coroutine;

/// <summary>
///     将 Godot <see cref="GodotObject.Connect" /> 一次性信号回调桥接为可池化 <see cref="IValueTaskSource{TResult}" />，
///     在信号触发、取消令牌触发或宿主离树时安全断开连接并回收实例。
/// </summary>
/// <remarks>
///     信号回调与主动断开连接仅在创建该等待请求的 Godot 主线程执行；若取消令牌在后台线程触发，
///     则仅标记完成并将 <see cref="_canRecycle" /> 置为 <see langword="false" />，避免跨线程调用原生 API 或误回收仍挂载的一次性回调。
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
internal sealed class PooledSignalValueTaskSource : IValueTaskSource<Variant[]>
{
    private const int PoolLimit = 256;
    private static readonly ConcurrentStack<PooledSignalValueTaskSource> Pool = new();
    private static int _poolCount;

    private ManualResetValueTaskSourceCore<Variant[]> _core;
    private GodotObject? _target;
    private StringName? _signal;
    private Callable _callable;
    private int _ownerThreadId;
    private int _completed;
    private volatile bool _canRecycle;
    private int _returnedToPool;
    private CancellationTokenRegistration _cancelRegistration;
    private CancellationTokenRegistration _exitRegistration;

    /// <summary>获取与当前代际关联的 <see cref="ValueTask{TResult}" /> 令牌。</summary>
    internal short Token => _core.Version;

    /// <summary>
    ///     从有界池中借出或创建新的信号等待源。
    /// </summary>
    /// <returns>可初始化的等待源实例。</returns>
    internal static PooledSignalValueTaskSource Rent()
    {
        if (Pool.TryPop(out var instance))
        {
            Interlocked.Decrement(ref _poolCount);
            return instance;
        }

        return new PooledSignalValueTaskSource();
    }

    /// <summary>
    ///     将等待源连接到目标对象的指定信号，并绑定取消与离树清理回调。
    /// </summary>
    /// <param name="target">发射信号的原生对象。</param>
    /// <param name="signal">目标信号名称。</param>
    /// <param name="arity">信号参数个数（0..9）。</param>
    /// <param name="cancellationToken">调用方取消令牌。</param>
    /// <param name="treeExitToken">节点离树取消令牌。</param>
    /// <returns>连接成功时返回 <see cref="Error.Ok" />，否则返回底层错误码。</returns>
    /// <exception cref="NotSupportedException">信号参数个数超出 0..9 的支持范围。</exception>
    internal Error Connect(
        GodotObject target,
        StringName signal,
        int arity,
        CancellationToken cancellationToken,
        CancellationToken treeExitToken)
    {
        // Schedule continuations asynchronously so off-thread cancellation never runs user continuations inline on the cancelling thread.
        _core.RunContinuationsAsynchronously = true;
        _target = target;
        _signal = signal;
        _ownerThreadId = System.Environment.CurrentManagedThreadId;
        _completed = 0;
        _canRecycle = true;
        _returnedToPool = 0;
        _callable = CreateCallable(arity);

        var error = target.Connect(signal, _callable, (uint)GodotObject.ConnectFlags.OneShot);
        if (error != Error.Ok)
        {
            if (Interlocked.Exchange(ref _returnedToPool, 1) == 0)
            {
                ResetForPool();
                ReturnIfAllowed(this);
            }
            return error;
        }

        RegisterCancellationTokens(cancellationToken, treeExitToken);
        return Error.Ok;
    }

    /// <summary>
    ///     仅用于无原生引擎环境的单元测试，初始化受管状态与取消令牌监听。
    /// </summary>
    /// <param name="cancellationToken">可选外部取消令牌。</param>
    /// <param name="treeExitToken">可选离树取消令牌。</param>
    internal void BeginManagedWaitForTests(
        CancellationToken cancellationToken = default,
        CancellationToken treeExitToken = default)
    {
        _core.RunContinuationsAsynchronously = true;
        _ownerThreadId = System.Environment.CurrentManagedThreadId;
        _completed = 0;
        _canRecycle = true;
        _returnedToPool = 0;
        RegisterCancellationTokens(cancellationToken, treeExitToken);
    }

    /// <inheritdoc />
    public Variant[] GetResult(short token)
    {
        // Only reset and recycle after a valid terminal consumption.
        // Calling GetResult with a stale/mismatched token or while Pending must fail without touching live/pooled state.
        if (token != _core.Version || _core.GetStatus(token) == ValueTaskSourceStatus.Pending)
        {
            return _core.GetResult(token);
        }

        var recycle = _canRecycle;
        try
        {
            return _core.GetResult(token);
        }
        finally
        {
            // When off-thread cancellation left a one-shot Callable connected, keep _completed == 1 and skip recycling.
            if (recycle && Interlocked.Exchange(ref _returnedToPool, 1) == 0)
            {
                ResetForPool();
                ReturnIfAllowed(this);
            }
        }
    }

    /// <inheritdoc />
    public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);

    /// <inheritdoc />
    public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
        => _core.OnCompleted(continuation, state, token, flags);

    private static void ReturnIfAllowed(PooledSignalValueTaskSource instance)
    {
        if (Interlocked.Increment(ref _poolCount) <= PoolLimit)
        {
            Pool.Push(instance);
            return;
        }

        Interlocked.Decrement(ref _poolCount);
    }

    /// <summary>
    ///     完成一次信号触发；仅第一个到达的终态会交付给 <see cref="_core" />。
    /// </summary>
    /// <param name="args">信号携带的参数数组。</param>
    internal void CompleteSignal(Variant[] args)
    {
        if (Interlocked.CompareExchange(ref _completed, 1, 0) != 0)
        {
            return;
        }

        DisposeRegistrations();
        _target = null;
        _signal = null;
        _callable = default;
        _core.SetResult(args);
    }

    private void CancelFromToken(CancellationToken token)
    {
        if (Interlocked.CompareExchange(ref _completed, 1, 0) != 0)
        {
            return;
        }

        var target = _target;
        var signal = _signal;
        var callable = _callable;
        DisposeRegistrations();
        _target = null;
        _signal = null;
        _callable = default;

        if (System.Environment.CurrentManagedThreadId == _ownerThreadId)
        {
            // 主线程取消可以立刻安全断开原生信号连接并允许实例回池复用。
            if (target != null && signal != null && GodotObject.IsInstanceValid(target) && target.IsConnected(signal, callable))
            {
                target.Disconnect(signal, callable);
            }
        }
        else
        {
            // 后台线程不可直接调用 Godot 场景树 API，放弃回池以避免残留的一次性回调误触已复用实例。
            _canRecycle = false;
        }

        _core.SetException(token.CanBeCanceled
            ? new OperationCanceledException(token)
            : new OperationCanceledException("Signal wait was cancelled."));
    }

    private void RegisterCancellationTokens(CancellationToken cancellationToken, CancellationToken treeExitToken)
    {
        if (cancellationToken.CanBeCanceled)
        {
            _cancelRegistration = cancellationToken.Register(
                static state =>
                {
                    var pair = (CancelState)state!;
                    pair.Source.CancelFromToken(pair.Token);
                },
                new CancelState(this, cancellationToken));
        }

        if (treeExitToken.CanBeCanceled && Volatile.Read(ref _completed) == 0)
        {
            _exitRegistration = treeExitToken.Register(
                static state =>
                {
                    var pair = (CancelState)state!;
                    pair.Source.CancelFromToken(pair.Token);
                },
                new CancelState(this, treeExitToken));
        }

        if (Volatile.Read(ref _completed) != 0)
        {
            DisposeRegistrations();
        }
    }

    private void DisposeRegistrations()
    {
        var cancel = _cancelRegistration;
        _cancelRegistration = default;
        cancel.Dispose();

        var exit = _exitRegistration;
        _exitRegistration = default;
        exit.Dispose();
    }

    private void ResetForPool()
    {
        DisposeRegistrations();
        _core.Reset();
        _target = null;
        _signal = null;
        _callable = default;
        _ownerThreadId = 0;
        _completed = 0;
        _canRecycle = false;
    }

    private Callable CreateCallable(int arity) => arity switch
    {
        0 => Callable.From(() => CompleteSignal([])),
        1 => Callable.From<Variant>(a => CompleteSignal([a])),
        2 => Callable.From<Variant, Variant>((a, b) => CompleteSignal([a, b])),
        3 => Callable.From<Variant, Variant, Variant>((a, b, c) => CompleteSignal([a, b, c])),
        4 => Callable.From<Variant, Variant, Variant, Variant>((a, b, c, d) => CompleteSignal([a, b, c, d])),
        5 => Callable.From<Variant, Variant, Variant, Variant, Variant>((a, b, c, d, e) => CompleteSignal([a, b, c, d, e])),
        6 => Callable.From<Variant, Variant, Variant, Variant, Variant, Variant>((a, b, c, d, e, f) => CompleteSignal([a, b, c, d, e, f])),
        7 => Callable.From<Variant, Variant, Variant, Variant, Variant, Variant, Variant>((a, b, c, d, e, f, g) => CompleteSignal([a, b, c, d, e, f, g])),
        8 => Callable.From<Variant, Variant, Variant, Variant, Variant, Variant, Variant, Variant>((a, b, c, d, e, f, g, h) => CompleteSignal([a, b, c, d, e, f, g, h])),
        9 => Callable.From<Variant, Variant, Variant, Variant, Variant, Variant, Variant, Variant, Variant>((a, b, c, d, e, f, g, h, i) => CompleteSignal([a, b, c, d, e, f, g, h, i])),
        _ => throw new NotSupportedException(
            string.Create(CultureInfo.InvariantCulture, $"Signals with {arity} arguments exceed the maximum supported arity of 9.")),
    };

    private sealed class CancelState(PooledSignalValueTaskSource source, CancellationToken token)
    {
        internal readonly PooledSignalValueTaskSource Source = source;
        internal readonly CancellationToken Token = token;
    }
}
