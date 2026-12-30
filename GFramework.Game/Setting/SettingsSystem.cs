// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Events;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Runtime;
using GFramework.Game.Setting.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Setting;

/// <summary>
/// Applies and persists settings through an explicitly supplied model.
/// Notifications are optional constructor dependencies; no architecture or global context is consulted.
/// </summary>
public sealed class SettingsSystem : ISettingsSystem
{
    private readonly ISettingsModel _model;
    private readonly Action<object>? _publishEvent;
    private readonly IGameDispatcher _dispatcher;
    private readonly ILogger? _observerLogger;

    /// <summary>Creates the coordinator without starting I/O or applying settings.</summary>
    /// <param name="model">Settings data and applicator registry.</param>
    /// <param name="publishEvent">Optional notification callback, invoked after the corresponding operation.</param>
    /// <param name="dispatcher">Host callback dispatcher; defaults to direct execution for thread-neutral settings.</param>
    /// <param name="observerLogger">Notification diagnostics; defaults to Trace.</param>
    public SettingsSystem(ISettingsModel model, Action<object>? publishEvent = null, IGameDispatcher? dispatcher = null,
        ILogger? observerLogger = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
        _observerLogger = observerLogger;
        _publishEvent = publishEvent;
        _dispatcher = dispatcher ?? new InlineGameDispatcher();
    }

    /// <inheritdoc />
    public async Task ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var errors = new List<Exception>();
        foreach (var applicator in _model.AllApplicators())
        {
            var error = await TryApplyAsync(applicator, cancellationToken).ConfigureAwait(false);
            if (error is not null)
                errors.Add(error);
        }
        if (errors.Count != 0)
            throw new AggregateException("One or more settings applicators failed.", errors);
        ObserverNotification.Notify(_publishEvent, (object)new SettingsAppliedAllEvent(), _observerLogger);
    }

    /// <inheritdoc />
    public async Task ApplyAsync<T>(CancellationToken cancellationToken = default) where T : class, IResetApplyAbleSettings
    {
        cancellationToken.ThrowIfCancellationRequested();
        var applicator = _model.GetApplicator<T>();
        if (applicator is null)
            return;
        var error = await TryApplyAsync(applicator, cancellationToken).ConfigureAwait(false);
        if (error is not null)
            throw new AggregateException("Settings application failed.", error);
    }

    /// <inheritdoc />
    public Task SaveAllAsync(CancellationToken cancellationToken = default) => _model.SaveAllAsync(cancellationToken);

    /// <inheritdoc />
    public Task RequestSaveAsync(CancellationToken cancellationToken = default) => _model.RequestSaveAsync(cancellationToken);

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default) => _model.FlushAsync(cancellationToken);

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken = default) => _model.StopAsync(cancellationToken);

    /// <inheritdoc />
    public void DiscardPending() => _model.DiscardPending();

    /// <summary>
    ///     宿主退出阶段的健壮停止与重试落盘辅助：
    ///     若底层模型支持写保护感知则直接委托执行；否则按 <paramref name="maxAttempts" /> 重试
    ///     <see cref="ISettingsModel.StopAsync" /> / <see cref="ISettingsModel.FlushAsync" />，并在需要时放弃失败挂起修订。
    /// </summary>
    /// <param name="maxAttempts">最大落盘尝试次数（必须大于等于 <c>1</c>，默认 <c>2</c>）。</param>
    /// <param name="retryDelay">相邻两次重试之间的等待间隔；为空时默认使用 <c>50ms</c>。</param>
    /// <param name="discardPendingOnFailure">全部尝试失败后是否自动调用 <see cref="DiscardPending" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>结构化退出冲刷结果。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts" /> 小于 <c>1</c> 或 <paramref name="retryDelay" /> 为负时抛出。</exception>
    public async Task<SettingsShutdownFlushResult> FlushOnShutdownAsync(
        int maxAttempts = 2,
        TimeSpan? retryDelay = null,
        bool discardPendingOnFailure = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        var effectiveDelay = retryDelay ?? TimeSpan.FromMilliseconds(50);
        if (effectiveDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retryDelay), effectiveDelay, "Retry delay cannot be negative.");
        }

        if (_model is ISettingsShutdownFlushProvider provider)
        {
            return await provider.FlushOnShutdownAsync(
                maxAttempts,
                effectiveDelay,
                discardPendingOnFailure,
                cancellationToken).ConfigureAwait(false);
        }

        Exception? lastError = null;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (attempt == 1)
                {
                    await _model.StopAsync(cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await _model.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

                return new SettingsShutdownFlushResult(Succeeded: true, Attempts: attempt);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                lastError = exception;
                if (attempt < maxAttempts && effectiveDelay > TimeSpan.Zero)
                {
                    await Task.Delay(effectiveDelay, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        if (discardPendingOnFailure)
        {
            _model.DiscardPending();
        }

        return new SettingsShutdownFlushResult(
            Succeeded: false,
            Attempts: maxAttempts,
            SkippedDueToWriteProtection: false,
            LastError: lastError);
    }

    /// <inheritdoc />
    public async Task ResetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _model.ResetAll();
        await ApplyAllAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task ResetAsync<T>(CancellationToken cancellationToken = default)
        where T : class, ISettingsData, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        _model.Reset<T>();

        var errors = new List<Exception>();
        foreach (var applicator in _model.AllApplicators())
        {
            if (applicator.DataType != typeof(T))
            {
                continue;
            }

            var error = await TryApplyAsync(applicator, cancellationToken).ConfigureAwait(false);
            if (error is not null)
            {
                errors.Add(error);
            }
        }

        if (errors.Count != 0)
        {
            throw new AggregateException("Settings application failed.", errors);
        }
    }

    /// <summary>Publishes application results while allowing independent applicators to continue after failure.</summary>
    /// <param name="applicator">Settings applicator.</param>
    /// <param name="cancellationToken">Cancels admission or a cancellable applicator.</param>
    private async Task<Exception?> TryApplyAsync(IApplyAbleSettings applicator, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ObserverNotification.Notify(_publishEvent, (object)new SettingsApplyingEvent<IApplyAbleSettings>(applicator), _observerLogger);
        try
        {
            await _dispatcher.InvokeAsync(() => applicator.ApplyAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
            ObserverNotification.Notify(_publishEvent, (object)new SettingsAppliedEvent<IApplyAbleSettings>(applicator, success: true), _observerLogger);
            return null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ObserverNotification.Notify(_publishEvent, (object)new SettingsAppliedEvent<IApplyAbleSettings>(applicator, success: false, exception), _observerLogger);
            return exception;
        }
    }
}
