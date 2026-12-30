// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Typography;

/// <summary>
///     纯托管可卸载信号追踪状态机（镜像 <see cref="GodotTextScaleCoordinator{TRole, TPreset}" /> 的 <c>TreeExiting</c>/<c>TreeEntered</c> 生命周期契约，
///     便于在不依赖原生 Godot 场景树的单元测试中验证无泄漏退订行为）。
/// </summary>
[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.All)]
internal sealed class TrackedNodeLifecycleController : IDisposable
{
    private readonly Action<Action> _subscribeExiting;
    private readonly Action<Action> _unsubscribeExiting;
    private readonly Action<Action> _subscribeEntered;
    private readonly Action<Action> _unsubscribeEntered;
    private readonly Func<bool> _isQueuedForDeletion;
    private readonly Action _onRemovedFromActive;
    private readonly Action _onReenteredActive;
    private readonly Action _exitingHandler;
    private readonly Action _enteredHandler;
    private bool _signalsBound;
    private bool _disposed;

    /// <summary>初始化纯托管生命周期绑定控制器。</summary>
    /// <param name="subscribeExiting">订阅退出事件委托。</param>
    /// <param name="unsubscribeExiting">退订退出事件委托。</param>
    /// <param name="subscribeEntered">订阅进入事件委托。</param>
    /// <param name="unsubscribeEntered">退订进入事件委托。</param>
    /// <param name="isQueuedForDeletion">查询节点是否已标记待释放的委托。</param>
    /// <param name="onRemovedFromActive">退出树时从活跃集移除的回调。</param>
    /// <param name="onReenteredActive">重新进入树时恢复并重应用的回调。</param>
    public TrackedNodeLifecycleController(
        Action<Action> subscribeExiting,
        Action<Action> unsubscribeExiting,
        Action<Action> subscribeEntered,
        Action<Action> unsubscribeEntered,
        Func<bool> isQueuedForDeletion,
        Action onRemovedFromActive,
        Action onReenteredActive)
    {
        _subscribeExiting = subscribeExiting ?? throw new ArgumentNullException(nameof(subscribeExiting));
        _unsubscribeExiting = unsubscribeExiting ?? throw new ArgumentNullException(nameof(unsubscribeExiting));
        _subscribeEntered = subscribeEntered ?? throw new ArgumentNullException(nameof(subscribeEntered));
        _unsubscribeEntered = unsubscribeEntered ?? throw new ArgumentNullException(nameof(unsubscribeEntered));
        _isQueuedForDeletion = isQueuedForDeletion ?? throw new ArgumentNullException(nameof(isQueuedForDeletion));
        _onRemovedFromActive = onRemovedFromActive ?? throw new ArgumentNullException(nameof(onRemovedFromActive));
        _onReenteredActive = onReenteredActive ?? throw new ArgumentNullException(nameof(onReenteredActive));
        _exitingHandler = HandleExiting;
        _enteredHandler = HandleEntered;
    }

    /// <summary>获取当前是否处于已订阅信号状态。</summary>
    public bool IsBound => _signalsBound;

    /// <summary>幂等绑定退出与进入信号处理器。</summary>
    public void Attach()
    {
        if (_disposed || _signalsBound)
        {
            return;
        }

        _signalsBound = true;
        _subscribeExiting(_exitingHandler);
        _subscribeEntered(_enteredHandler);
    }

    /// <summary>幂等退订退出与进入信号处理器。</summary>
    public void Detach()
    {
        if (!_signalsBound)
        {
            return;
        }

        _signalsBound = false;
        _unsubscribeExiting(_exitingHandler);
        _unsubscribeEntered(_enteredHandler);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Detach();
    }

    private void HandleExiting()
    {
        if (!_disposed)
        {
            _onRemovedFromActive();
        }

        if (_disposed || _isQueuedForDeletion())
        {
            Detach();
        }
    }

    private void HandleEntered()
    {
        if (_disposed)
        {
            Detach();
            return;
        }

        _onReenteredActive();
    }
}
