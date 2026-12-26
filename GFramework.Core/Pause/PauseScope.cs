// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;

namespace GFramework.Core.Pause;

/// <summary>
/// 暂停作用域，支持 using 语法自动管理暂停生命周期
/// </summary>
public class PauseScope : IDisposable
{
    private readonly IPauseStackManager _manager;
    private readonly PauseToken _token;
    private bool _disposed;

    /// <summary>
    /// 创建暂停作用域
    /// </summary>
    /// <param name="manager">暂停栈管理器</param>
    /// <param name="reason">暂停原因</param>
    /// <param name="group">暂停组</param>
    public PauseScope(IPauseStackManager manager, string reason, PauseGroup group = PauseGroup.Global)
    {
        _manager = manager ?? throw new ArgumentNullException(nameof(manager));
        _token = _manager.Push(reason, group);
    }

    /// <summary>
    /// 释放作用域，自动恢复暂停
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 释放资源；在管理器已销毁的情况下静默跳过弹出，避免退出 <see langword="using"/> 块时从 <see cref="Dispose()" /> 抛出异常。
    /// </summary>
    /// <param name="disposing">是否正在显式释放</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;

        if (!disposing)
            return;

        if (_manager is PauseStackManager stackManager)
        {
            stackManager.TryPopIfNotDisposed(_token);
            return;
        }

        try
        {
            _manager.Pop(_token);
        }
        catch (ObjectDisposedException)
        {
            // 管理器已销毁时，所有暂停状态均已在销毁流程中清理；忽略该异常以保证 Dispose 不抛异常。
        }
    }
}
