// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;

namespace GFramework.Core.Pause;

/// <summary>
///     基于引用计数共享暂停原因的作用域对象，支持 <see langword="using" /> 语法自动配对推入与释放共享暂停。
/// </summary>
public sealed class SharedPauseScope : IDisposable
{
    private readonly IPauseStackManager _manager;
    private readonly string _reason;
    private readonly PauseGroup _group;
    private int _disposed;

    /// <summary>
    ///     创建共享暂停作用域并立即调用 <see cref="IPauseStackManager.PushShared" /> 递增引用计数。
    /// </summary>
    /// <param name="manager">暂停栈管理器。</param>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <exception cref="ArgumentNullException"><paramref name="manager" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="reason" /> 为空或空白时抛出。</exception>
    public SharedPauseScope(IPauseStackManager manager, string reason, PauseGroup group = PauseGroup.Global)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        _manager = manager;
        _reason = reason;
        _group = group;
        _manager.PushShared(_reason, _group);
    }

    /// <summary>
    ///     幂等释放作用域并递减对应共享暂停原因的引用计数；管理器已销毁时静默忽略以避免在退出 <see langword="using" /> 块时抛异常。
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (_manager is PauseStackManager stackManager)
        {
            stackManager.TryPopSharedIfNotDisposed(_reason, _group);
            return;
        }

        try
        {
            _manager.PopShared(_reason, _group);
        }
        catch (ObjectDisposedException)
        {
            // 管理器已销毁时，所有暂停状态均已在销毁流程中清理；忽略该异常以保证 Dispose 不抛异常。
        }
    }
}
