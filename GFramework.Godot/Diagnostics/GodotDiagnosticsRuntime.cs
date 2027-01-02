// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.Host;
using GFramework.Godot.Logging;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     一站式 Godot 运行时诊断装配器：
///     统一接线 <see cref="GodotLog.Provider" />（以非拥有适配器保护进程级提供器不被误释放）、
///     <see cref="GodotDiagnosticsCoordinator" /> 全局未处理异常捕获、可选 <see cref="GodotHostLifecycle" /> 故障转发，
///     以及支持主题令牌自动解析与优雅降级的 <see cref="GodotFailureOverlay" />。
/// </summary>
public sealed class GodotDiagnosticsRuntime : IDisposable
{
    private readonly GodotDiagnosticsRuntimeOptions _options;
    private readonly bool _ownsCoordinator;
    private readonly bool _ownsLoggerFactory;
    private readonly ILogger _failureLogger;
    private readonly Action<Exception, string>? _overlayPresenterOverride;
    private readonly Action<Exception, string>? _writeCrashReportOverride;
    private readonly Action? _markCleanShutdownOverride;
    private readonly Lock _lifecycleSync = new();
    private readonly Lock _sessionStateSync = new();
    private readonly List<IDisposable> _lifecycleHandles = [];
    private DirectGlobalCrashSubscription? _crashHandlerSubscription;
    private Exception? _lastObservedFailure;
    private string? _lastObservedContext;
    private bool _sessionClosed;
    private int _hasObservedFailure;
    private int _disposed;

    /// <summary>
    ///     使用指定选项初始化一站式 Godot 运行时诊断装配器；
    ///     传入既有 <paramref name="coordinator" /> 或设置 <see cref="GodotDiagnosticsRuntimeOptions.RootDirectory" /> 时同时启用磁盘崩溃落盘，
    ///     两者均为空时以无磁盘纯内存模式工作（仍完整接线日志、全局异常捕获、宿主生命周期故障转发与覆盖层）。
    /// </summary>
    /// <param name="options">诊断运行时配置选项。</param>
    /// <param name="coordinator">可选既有诊断协调器（传入时由调用方保留其释放所有权）。</param>
    /// <param name="loggerFactory">可选既有日志工厂（传入时由调用方保留其释放所有权）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotDiagnosticsRuntime(
        GodotDiagnosticsRuntimeOptions options,
        GodotDiagnosticsCoordinator? coordinator = null,
        ILoggerFactory? loggerFactory = null)
        : this(
            options,
            coordinator,
            loggerFactory,
            godotLogProviderOverride: null,
            configureLoggingOverride: null,
            overlayPresenterOverride: null)
    {
    }

    /// <summary>
    ///     供纯托管单元测试注入日志提供器、配置委托与覆盖层展示桩的内部构造函数。
    /// </summary>
    internal GodotDiagnosticsRuntime(
        GodotDiagnosticsRuntimeOptions options,
        GodotDiagnosticsCoordinator? coordinator,
        ILoggerFactory? loggerFactory,
        ILoggerProvider? godotLogProviderOverride,
        Action<Action<GodotLoggerOptions>>? configureLoggingOverride,
        Action<Exception, string>? overlayPresenterOverride,
        Action<Exception, string>? writeCrashReportOverride = null,
        Action? markCleanShutdownOverride = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _overlayPresenterOverride = overlayPresenterOverride;
        _writeCrashReportOverride = writeCrashReportOverride;
        _markCleanShutdownOverride = markCleanShutdownOverride;

        ApplyLoggingConfiguration(options, configureLoggingOverride);
        (Coordinator, _ownsCoordinator) = ResolveCoordinator(options, coordinator);

        try
        {
            (LoggerFactory, _ownsLoggerFactory) = ResolveLoggerFactory(options, loggerFactory, godotLogProviderOverride);
            var category = string.IsNullOrWhiteSpace(options.FailureLoggerCategory)
                ? "GFramework.Godot.Diagnostics"
                : options.FailureLoggerCategory.Trim();
            _failureLogger = LoggerFactory.CreateLogger(category);
            _crashHandlerSubscription = AttachCrashHandlersIfEnabled(options);
        }
        catch
        {
            if (_ownsLoggerFactory && LoggerFactory is not null)
            {
                LoggerFactory.Dispose();
            }

            if (_ownsCoordinator)
            {
                Coordinator?.Dispose();
            }

            throw;
        }
    }

    private static (GodotDiagnosticsCoordinator? Coordinator, bool OwnsCoordinator) ResolveCoordinator(
        GodotDiagnosticsRuntimeOptions options,
        GodotDiagnosticsCoordinator? supplied)
    {
        if (supplied is not null)
        {
            return (supplied, false);
        }

        if (string.IsNullOrWhiteSpace(options.RootDirectory))
        {
            return (null, false);
        }

        var created = new GodotDiagnosticsCoordinator(
            options.RootDirectory,
            options.AppVersion,
            options.SkipEngineLogCollection,
            options.MaxRetainedSessions,
            options.MaxExportedRecentSessions,
            options.MaxEventEntries,
            options.SessionId);
        return (created, true);
    }

    private static (ILoggerFactory Factory, bool OwnsFactory) ResolveLoggerFactory(
        GodotDiagnosticsRuntimeOptions options,
        ILoggerFactory? supplied,
        ILoggerProvider? godotLogProviderOverride) =>
        supplied is not null
            ? (supplied, false)
            : (CreateLoggerFactory(options, godotLogProviderOverride), true);

    private DirectGlobalCrashSubscription? AttachCrashHandlersIfEnabled(GodotDiagnosticsRuntimeOptions options) =>
        options.AttachGlobalCrashHandlers
            ? new DirectGlobalCrashSubscription(this, options.MarkUnobservedTaskObserved)
            : null;

    /// <summary>获取关联的跨会话诊断协调器；无磁盘纯内存模式下为 <see langword="null" />。</summary>
    public GodotDiagnosticsCoordinator? Coordinator
    {
        get;
    }

    /// <summary>获取已接线完成的标准 <see cref="ILoggerFactory" />。</summary>
    public ILoggerFactory LoggerFactory
    {
        get;
    }

    /// <summary>获取当前挂载的致命错误覆盖层；尚未挂载时为 <see langword="null" />。</summary>
    public GodotFailureOverlay? FailureOverlay
    {
        get;
        private set;
    }

    /// <summary>获取本次运行时是否已观测到至少一次致命故障。</summary>
    public bool HasObservedFailure => Volatile.Read(ref _hasObservedFailure) != 0;

    /// <summary>获取最近一次观测到的致命异常；未发生异常时为 <see langword="null" />。</summary>
    public Exception? LastObservedFailure => Volatile.Read(ref _lastObservedFailure);

    /// <summary>获取运行时是否已释放。</summary>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>创建与指定类型对应的日志器。</summary>
    /// <typeparam name="T">日志分类类型。</typeparam>
    /// <returns>标准日志器实例。</returns>
    public ILogger<T> CreateLogger<T>() => LoggerFactory.CreateLogger<T>();

    /// <summary>创建指定分类名的日志器。</summary>
    /// <param name="categoryName">日志分类名称。</param>
    /// <returns>标准日志器实例。</returns>
    public ILogger CreateLogger(string categoryName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryName);
        return LoggerFactory.CreateLogger(categoryName);
    }

    /// <summary>
    ///     订阅指定 <see cref="GodotHostLifecycle.FailureObserved" />，将宿主边界首次致命故障自动接入崩溃落盘、日志与覆盖层展示；
    ///     释放返回句柄或本运行时时自动解除订阅。
    /// </summary>
    /// <param name="lifecycle">待订阅的宿主生命周期协调器。</param>
    /// <returns>幂等解绑句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lifecycle" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">运行时已释放时抛出。</exception>
    public IDisposable AttachHostLifecycle(GodotHostLifecycle lifecycle)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ObjectDisposedException.ThrowIf(IsDisposed, this);

        var handle = new HostLifecycleFailureSubscription(this, lifecycle);
        lock (_lifecycleSync)
        {
            if (IsDisposed)
            {
                handle.Dispose();
                ObjectDisposedException.ThrowIf(condition: true, this);
            }

            _lifecycleHandles.Add(handle);
        }

        return handle;
    }

    /// <summary>
    ///     在目标宿主节点下创建或接管 Theme-aware <see cref="GodotFailureOverlay" /> 并自动绑定协调器、文案与主题选项；
    ///     若挂载前已观测到致命故障，则立即展示该故障。
    /// </summary>
    /// <param name="hostParent">用于挂载覆盖层的父节点。</param>
    /// <param name="overlay">可选预创建的覆盖层实例；为空时创建默认实例。</param>
    /// <returns>已完成接线的 <see cref="GodotFailureOverlay" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="hostParent" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">运行时已释放时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Mounts and configures live Godot CanvasLayer failure overlay.")]
    public GodotFailureOverlay AttachFailureOverlay(Node hostParent, GodotFailureOverlay? overlay = null)
    {
        ArgumentNullException.ThrowIfNull(hostParent);
        ObjectDisposedException.ThrowIf(IsDisposed, this);

        var target = overlay ?? new GodotFailureOverlay();
        target.Coordinator = Coordinator;
        if (_options.OverlayLabels is not null)
        {
            target.Labels = _options.OverlayLabels;
        }

        target.ThemeTokenType = _options.OverlayThemeTokenType;
        target.PanelThemeTypeVariation = _options.OverlayPanelThemeTypeVariation;
        target.ThemeTokens = _options.OverlayThemeTokens;
        if (_options.QuitHandler is not null)
        {
            target.QuitHandler = _options.QuitHandler;
        }

        if (!target.IsInsideTree() && target.GetParent() is null)
        {
            hostParent.AddChild(target);
        }

        FailureOverlay = target;
        if (LastObservedFailure is { } prior)
        {
            PresentFailureOverlay(prior, Volatile.Read(ref _lastObservedContext) ?? "HostFailure");
        }

        return target;
    }

    /// <summary>
    ///     手动向运行时诊断管道上报一条致命异常：写入崩溃报告、输出 Critical 日志、触发观察回调并驱动覆盖层展示。
    /// </summary>
    /// <param name="exception">异常对象。</param>
    /// <param name="contextSummary">可选来源上下文说明。</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ReportFailure(Exception exception, string? contextSummary = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var context = string.IsNullOrWhiteSpace(contextSummary) ? "RuntimeFailure" : contextSummary.Trim();

        lock (_sessionStateSync)
        {
            Volatile.Write(ref _lastObservedFailure, exception);
            Volatile.Write(ref _lastObservedContext, context);
            Volatile.Write(ref _hasObservedFailure, 1);

            if (!_sessionClosed)
            {
                WriteCrashReportCore(exception, context);
            }
        }

        NotifyObservedFailure(exception, context);
    }

    /// <summary>显式标记当前诊断会话为正常退出；若已观测到致命故障或运行时已释放则忽略。</summary>
    public void MarkCleanShutdown()
    {
        lock (_sessionStateSync)
        {
            if (!_sessionClosed && !IsDisposed && !HasObservedFailure)
            {
                MarkCleanShutdownCore();
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        DetachAllLifecycleSubscriptions();
        _crashHandlerSubscription?.Dispose();
        _crashHandlerSubscription = null;

        lock (_sessionStateSync)
        {
            if (!_sessionClosed)
            {
                _sessionClosed = true;
                if (_options.MarkCleanShutdownOnDispose && !HasObservedFailure)
                {
                    MarkCleanShutdownCore();
                }

                if (_ownsCoordinator)
                {
                    Coordinator?.Dispose();
                }
            }
        }

        if (_ownsLoggerFactory)
        {
            LoggerFactory.Dispose();
        }
    }

    private static void ApplyLoggingConfiguration(
        GodotDiagnosticsRuntimeOptions options,
        Action<Action<GodotLoggerOptions>>? configureOverride)
    {
        if (options.ConfigureLogging is null)
        {
            return;
        }

        var invoker = configureOverride ?? GodotLog.Configure;
        try
        {
            invoker(options.ConfigureLogging);
        }
        catch (InvalidOperationException) when (options.IgnoreAlreadyConfiguredLogging)
        {
            // 日志配置源已在当前进程初始化时允许按选项优雅忽略重复配置。
        }
    }

    private static ILoggerFactory CreateLoggerFactory(
        GodotDiagnosticsRuntimeOptions options,
        ILoggerProvider? godotLogProviderOverride)
    {
        return Microsoft.Extensions.Logging.LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(options.MinimumLogLevel);
            if (options.AttachGodotLogProvider)
            {
                var provider = godotLogProviderOverride ?? GodotLog.Provider;
                builder.AddProvider(WrapNonOwningProvider(provider));
            }

            if (options.AdditionalLoggerProviders is { Count: > 0 } extras)
            {
                for (var i = 0; i < extras.Count; i++)
                {
                    if (extras[i] is { } extraProvider)
                    {
                        builder.AddProvider(WrapNonOwningProvider(extraProvider));
                    }
                }
            }
        });
    }

    private void WriteCrashReportCore(Exception exception, string context)
    {
        if (_writeCrashReportOverride is not null)
        {
            _writeCrashReportOverride(exception, context);
            return;
        }

        _ = Coordinator?.WriteCrashReport(exception, context);
    }

    private void MarkCleanShutdownCore()
    {
        if (_markCleanShutdownOverride is not null)
        {
            _markCleanShutdownOverride();
            return;
        }

        Coordinator?.MarkCleanShutdown();
    }

    private void NotifyObservedFailure(Exception exception, string context)
    {
        try
        {
            if (_failureLogger.IsEnabled(LogLevel.Critical))
            {
                _failureLogger.LogCritical(exception, "Unhandled diagnostic failure in {Context}", context);
            }
        }
        catch (Exception)
        {
            // 日志提供器故障不得遮蔽原始崩溃。
        }

        if (_options.OnFailureObserved is { } callback)
        {
            try
            {
                callback(exception, context);
            }
            catch (Exception)
            {
                // 隔离外部观察回调异常。
            }
        }

        PresentFailureOverlay(exception, context);
    }

    private void PresentFailureOverlay(Exception exception, string context)
    {
        if (_overlayPresenterOverride is not null)
        {
            try
            {
                _overlayPresenterOverride(exception, context);
            }
            catch (Exception)
            {
                // 隔离覆盖层展示异常。
            }

            return;
        }

        PresentLiveFailureOverlay(exception, context);
    }

    [ExcludeFromCodeCoverage(Justification = "Marshals failure presentation onto live Godot main thread via Callable.CallDeferred.")]
    private void PresentLiveFailureOverlay(Exception exception, string context)
    {
        var overlay = FailureOverlay;
        if (overlay is null || !GodotObject.IsInstanceValid(overlay))
        {
            return;
        }

        Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(overlay))
            {
                overlay.ShowFailure(exception, context);
            }
        }).CallDeferred();
    }

    private void RemoveLifecycleSubscription(IDisposable handle)
    {
        lock (_lifecycleSync)
        {
            _lifecycleHandles.Remove(handle);
        }
    }

    private void DetachAllLifecycleSubscriptions()
    {
        IDisposable[] snapshot;
        lock (_lifecycleSync)
        {
            if (_lifecycleHandles.Count == 0)
            {
                return;
            }

            snapshot = [.. _lifecycleHandles];
            _lifecycleHandles.Clear();
        }

        for (var i = 0; i < snapshot.Length; i++)
        {
            snapshot[i].Dispose();
        }
    }

    private static ILoggerProvider WrapNonOwningProvider(ILoggerProvider inner) =>
        inner is ISupportExternalScope scopedInner
            ? new NonOwningScopedLoggerProvider(inner, scopedInner)
            : new NonOwningLoggerProvider(inner);

    private class NonOwningLoggerProvider(ILoggerProvider inner) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => inner.CreateLogger(categoryName);

        public void Dispose()
        {
            // 保护共享进程级 GodotLog.Provider 与调用方附加提供器不被工厂释放销毁。
        }
    }

    private sealed class NonOwningScopedLoggerProvider(
        ILoggerProvider inner,
        ISupportExternalScope scopedInner)
        : NonOwningLoggerProvider(inner), ISupportExternalScope
    {
        public void SetScopeProvider(IExternalScopeProvider scopeProvider) =>
            scopedInner.SetScopeProvider(scopeProvider);
    }

    /// <summary>内部崩溃分发入口（便于纯托管单元测试验证非异常对象包装与覆盖层联动，无需触发真实进程崩溃）。</summary>
    internal void DispatchGlobalCrashForTesting(object? exceptionObject, string contextSummary)
    {
        var exception = exceptionObject as Exception
            ?? new InvalidOperationException(
                string.IsNullOrWhiteSpace(exceptionObject?.ToString())
                    ? "Non-exception unhandled failure object."
                    : exceptionObject.ToString());
        ReportFailure(exception, contextSummary);
    }

    private sealed class DirectGlobalCrashSubscription : IDisposable
    {
        private readonly GodotDiagnosticsRuntime _owner;
        private readonly bool _markUnobservedTaskObserved;
        private int _disposed;

        public DirectGlobalCrashSubscription(GodotDiagnosticsRuntime owner, bool markUnobservedTaskObserved)
        {
            _owner = owner;
            _markUnobservedTaskObserved = markUnobservedTaskObserved;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var context = e.IsTerminating
                ? "AppDomain.UnhandledException (terminating)"
                : "AppDomain.UnhandledException";
            _owner.DispatchGlobalCrashForTesting(e.ExceptionObject, context);
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            if (_markUnobservedTaskObserved)
            {
                e.SetObserved();
            }

            _owner.ReportFailure(e.Exception, "TaskScheduler.UnobservedTaskException");
        }
    }

    private sealed class HostLifecycleFailureSubscription : IDisposable
    {
        private readonly GodotDiagnosticsRuntime _owner;
        private readonly GodotHostLifecycle _lifecycle;
        private int _disposed;

        public HostLifecycleFailureSubscription(GodotDiagnosticsRuntime owner, GodotHostLifecycle lifecycle)
        {
            _owner = owner;
            _lifecycle = lifecycle;
            _lifecycle.FailureObserved += OnFailureObserved;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _lifecycle.FailureObserved -= OnFailureObserved;
            _owner.RemoveLifecycleSubscription(this);
        }

        private void OnFailureObserved(object? sender, HostFailureEventArgs e)
        {
            _owner.ReportFailure(e.Exception, "GodotHostLifecycle.FailureObserved");
        }
    }
}
