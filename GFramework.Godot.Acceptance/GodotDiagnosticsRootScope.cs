// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.Godot.Diagnostics;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     验收或常规运行期间的诊断根目录作用域：
///     在隔离冒烟模式下自动分配唯一临时目录并于 <see cref="Dispose" /> 时自动清理，
///     在常规模式下保留宿主持久目录而不误删用户数据。
/// </summary>
public sealed class GodotDiagnosticsRootScope : IDisposable
{
    private int _disposed;

    /// <summary>初始化诊断根目录作用域。</summary>
    /// <param name="rootDirectory">诊断根目录的规范物理路径。</param>
    /// <param name="isIsolated">当前是否处于隔离验收/冒烟模式。</param>
    /// <param name="autoCleanup">释放时是否自动递归删除 <paramref name="rootDirectory" />。</param>
    /// <exception cref="ArgumentException"><paramref name="rootDirectory" /> 为空或空白时抛出。</exception>
    public GodotDiagnosticsRootScope(string rootDirectory, bool isIsolated, bool autoCleanup)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        RootDirectory = Path.GetFullPath(rootDirectory);
        IsIsolated = isIsolated;
        AutoCleanup = autoCleanup;
        Directory.CreateDirectory(RootDirectory);
    }

    /// <summary>获取诊断根目录的规范物理路径。</summary>
    public string RootDirectory
    {
        get;
    }

    /// <summary>获取该作用域是否创建于隔离验收/冒烟模式下。</summary>
    public bool IsIsolated
    {
        get;
    }

    /// <summary>获取释放作用域时是否自动清理临时目录。</summary>
    public bool AutoCleanup
    {
        get;
    }

    /// <summary>获取该作用域是否已完成释放。</summary>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>
    ///     使用当前作用域目录创建一个 <see cref="GodotDiagnosticsCoordinator" />；
    ///     隔离模式下默认跳过默认 <c>user://logs</c> 引擎日志采集，避免污染或读取本机历史日志。
    /// </summary>
    /// <param name="appVersion">当前应用版本号。</param>
    /// <param name="skipEngineLogCollection">可选覆盖是否跳过默认引擎日志采集；为空时默认与 <see cref="IsIsolated" /> 一致。</param>
    /// <param name="sessionId">可选显式会话标识。</param>
    /// <returns>新的诊断协调器实例（调用方负责释放）。</returns>
    /// <exception cref="ObjectDisposedException">作用域已释放时抛出。</exception>
    public GodotDiagnosticsCoordinator CreateCoordinator(
        string appVersion,
        bool? skipEngineLogCollection = null,
        string? sessionId = null)
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        return new GodotDiagnosticsCoordinator(
            RootDirectory,
            appVersion,
            skipEngineLogCollection: skipEngineLogCollection ?? IsIsolated,
            sessionId: sessionId);
    }

    /// <summary>幂等释放作用域；启用 <see cref="AutoCleanup" /> 时尽力删除隔离临时目录并忽略文件占用异常。</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (!AutoCleanup)
        {
            return;
        }

        try
        {
            if (Directory.Exists(RootDirectory))
            {
                Directory.Delete(RootDirectory, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 清理临时目录失败时不向关闭流程抛错。
        }
    }
}
