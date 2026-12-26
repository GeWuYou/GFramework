// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Setting;

/// <summary>在初始化、合并写入与宿主退出之间协调单份设置，保留调用方的序列化格式。</summary>
/// <remarks>
/// 在同一 Godot 主线程上下文调用，委托在该线程读取当前数据。初始化和保存委托不得等待本实例的操作。
/// 每次修改后请求保存，在退出时等待停止；失败后可重新刷新。只释放显式移交的资源。
/// </remarks>
/// <param name="initialize">读取并应用初始设置。</param>
/// <param name="save">保存最新设置，失败应抛出异常。</param>
/// <param name="ownedResource">可选的独占资源。共享存储由宿主另行释放。</param>
/// <exception cref="ArgumentNullException">任一委托为空。</exception>
public sealed class GodotSettingsRuntime(Func<CancellationToken, Task> initialize, Func<Task> save,
    IDisposable? ownedResource = null) : IAsyncDisposable
{
    private readonly Func<CancellationToken, Task> _initialize = initialize ?? throw new ArgumentNullException(nameof(initialize));
    private readonly Func<Task> _save = save ?? throw new ArgumentNullException(nameof(save));
    private Task? _initializing;
    private Task? _writing;
    private bool _initialized;
    private bool _dirty;
    private long _discardGeneration;
    private bool _stopping;
    private bool _disposed;

    /// <summary>仅初始化成功且未开始关闭时允许提交更改。</summary>
    public bool IsAcceptingChanges => _initialized && !_stopping;

    /// <summary>加载并应用一次。并发调用共享首次调用的取消令牌，失败后可重试。</summary>
    /// <param name="cancellationToken">传给初始化委托的令牌。</param>
    /// <returns>当前初始化任务。</returns>
    /// <exception cref="InvalidOperationException">已经开始关闭。</exception>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_stopping)
        {
            throw new InvalidOperationException("Settings are stopping.");
        }

        if (_initialized)
        {
            return Task.CompletedTask;
        }

        if (_initializing is not null)
        {
            return _initializing;
        }

        return StartOperation(initialize: true, cancellationToken);
    }

    /// <summary>登记修改。若已有写入，则在该写入完成后合并保存最新值。</summary>
    /// <returns>包括当前批次内追加写入的任务。委托错误传递给所有等待方。</returns>
    /// <exception cref="InvalidOperationException">初始化尚未成功或已停止接收修改。</exception>
    public Task RequestSaveAsync()
    {
        if (!IsAcceptingChanges)
        {
            throw new InvalidOperationException("Settings are not accepting changes.");
        }

        _dirty = true;
        return FlushAsync();
    }

    /// <summary>等待在途保存，或重试失败后保留的修改。没有修改时不写入。</summary>
    /// <returns>本轮保存任务。</returns>
    public Task FlushAsync() => _writing ?? (_dirty
        ? StartOperation(initialize: false, CancellationToken.None)
        : Task.CompletedTask);

    /// <summary>立即停止接收新修改，等待初始化或最后一批写入。重复调用可重试保存。</summary>
    /// <returns>需要在宿主退出前等待的任务。</returns>
    public Task StopAsync()
    {
        _stopping = true;
        return _initializing ?? FlushAsync();
    }

    /// <summary>放弃尚未落盘的挂起修改标记，使后续 <see cref="FlushAsync" /> 或 <see cref="DisposeAsync" /> 可在明确放弃重试时完成资源释放。</summary>
    /// <remarks>
    ///     若存在在途保存，本次放弃不会取消正在执行的写入，但该次写入失败时不会重新标脏已放弃的数据；
    ///     在调用本方法之后新产生的 <see cref="RequestSaveAsync" /> 修改仍会保留待保存状态。
    /// </remarks>
    public void DiscardPending()
    {
        _discardGeneration++;
        _dirty = false;
    }

    /// <summary>停止并在成功后释放独占资源。保存失败时保留资源供调用者重试。</summary>
    /// <returns>停止与释放的异步操作。</returns>
    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(true);
        if (!_disposed)
        {
            _disposed = true;
            ownedResource?.Dispose();
        }
    }

    private Task StartOperation(bool initialize, CancellationToken cancellationToken)
    {
        // 先公开占位任务，再进入可能同步回调的原生委托，防止嵌套启动第二个写入器。
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (initialize)
        {
            _initializing = completion.Task;
        }
        else
        {
            _writing = completion.Task;
        }

        _ = RunAsync(completion, initialize, cancellationToken);
        return completion.Task;
    }

    private async Task RunAsync(TaskCompletionSource completion, bool initialize, CancellationToken cancellationToken)
    {
        var attemptDiscardGeneration = _discardGeneration;
        try
        {
            if (initialize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await _initialize(cancellationToken).ConfigureAwait(true);
                _initialized = true;
            }
            else
            {
                while (_dirty)
                {
                    attemptDiscardGeneration = _discardGeneration;
                    _dirty = false;
                    await _save().ConfigureAwait(true);
                }
            }

            completion.SetResult();
        }
        catch (OperationCanceledException error)
        {
            if (!initialize && _discardGeneration == attemptDiscardGeneration)
            {
                _dirty = true;
            }

            completion.SetCanceled(error.CancellationToken);
        }
        catch (Exception error)
        {
            if (!initialize && _discardGeneration == attemptDiscardGeneration)
            {
                _dirty = true;
            }

            completion.SetException(error);
        }
        finally
        {
            if (initialize)
            {
                _initializing = null;
            }
            else
            {
                _writing = null;
            }
        }
    }
}
