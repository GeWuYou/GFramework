// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     为 <see cref="GodotDiagnosticsCoordinator" /> 提供全局崩溃处理器挂接、导出目录打开与自定义水印计数器能力。
/// </summary>
public sealed partial class GodotDiagnosticsCoordinator
{
    private readonly Lock _crashHandlerSync = new();
    private readonly List<GlobalCrashHandlerSubscription> _crashHandlerSubscriptions = [];
    private readonly Lock _watermarkCounterSync = new();
    private readonly Dictionary<string, WatermarkCounterRegistration> _watermarkCounters = new(StringComparer.Ordinal);
    private readonly List<string> _watermarkCounterOrder = [];

    /// <summary>获取默认诊断压缩包导出目录（<c>{RootDirectory}/diagnostic_bundles</c>）的物理路径。</summary>
    public string ExportBundlesDirectory => Path.Combine(_rootDirectory, "diagnostic_bundles");

    /// <summary>
    ///     挂载进程级未捕获异常与未观察任务异常处理器：
    ///     自动将异常写入当前会话崩溃报告与结构化事件缓冲，并可在返回的句柄或协调器释放时幂等解绑。
    /// </summary>
    /// <param name="onUnhandledException">可选异常观察回调（接收异常对象与上下文来源标签），其内部异常会被安全吞并。</param>
    /// <param name="markUnobservedTaskObserved">
    ///     是否在记录 <see cref="TaskScheduler.UnobservedTaskException" /> 后调用 <see cref="UnobservedTaskExceptionEventArgs.SetObserved" />（默认 <see langword="false" />）。
    /// </param>
    /// <returns>用于主动解除订阅的幂等 <see cref="IDisposable" /> 句柄。</returns>
    /// <exception cref="ObjectDisposedException">协调器已释放时抛出。</exception>
    public IDisposable AttachGlobalCrashHandlers(
        Action<Exception, string>? onUnhandledException = null,
        bool markUnobservedTaskObserved = false)
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);

        var subscription = new GlobalCrashHandlerSubscription(
            this,
            onUnhandledException,
            markUnobservedTaskObserved);
        lock (_crashHandlerSync)
        {
            if (IsDisposed)
            {
                subscription.Dispose();
                ObjectDisposedException.ThrowIf(condition: true, this);
            }

            _crashHandlerSubscriptions.Add(subscription);
        }

        subscription.Attach();
        return subscription;
    }

    /// <summary>
    ///     使用系统文件管理器安全打开诊断导出目录；目标目录不存在时自动创建，协调器已释放或路径无效时返回 <see langword="false" />。
    /// </summary>
    /// <param name="outputDirectoryOverride">可选自定义导出目录覆盖路径；为空时默认打开 <see cref="ExportBundlesDirectory" />。</param>
    /// <returns>成功请求系统打开目录返回 <see langword="true" />；失败或路径非法返回 <see langword="false" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot OS.ShellOpen platform shell.")]
    public bool OpenExportFolder(string? outputDirectoryOverride = null)
    {
        return OpenExportFolderCore(outputDirectoryOverride, static path => OS.ShellOpen(path));
    }

    /// <summary>
    ///     纯托管可测试的导出目录打开核心：校验并准备目录后委托调用方提供的 shell 打开器。
    /// </summary>
    /// <param name="outputDirectoryOverride">可选自定义导出目录覆盖路径。</param>
    /// <param name="shellOpenInvoker">打开目录的系统调用委托。</param>
    /// <returns>打开成功返回 <see langword="true" />。</returns>
    internal bool OpenExportFolderCore(string? outputDirectoryOverride, Func<string, Error> shellOpenInvoker)
    {
        ArgumentNullException.ThrowIfNull(shellOpenInvoker);
        if (IsDisposed)
        {
            return false;
        }

        if (!TryPrepareExportFolder(ExportBundlesDirectory, outputDirectoryOverride, out var resolvedPath))
        {
            return false;
        }

        try
        {
            return shellOpenInvoker(resolvedPath) == Error.Ok;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>
    ///     校验、规范化并按需创建诊断导出目录（纯托管可测试辅助）。
    /// </summary>
    /// <param name="defaultDirectory">默认导出目录。</param>
    /// <param name="overrideDirectory">可选覆盖目录。</param>
    /// <param name="resolvedPath">成功时输出规范化且已存在的目录完整物理路径。</param>
    /// <returns>路径安全且目录准备就绪返回 <see langword="true" />。</returns>
    internal static bool TryPrepareExportFolder(
        string defaultDirectory,
        string? overrideDirectory,
        out string resolvedPath)
    {
        resolvedPath = string.Empty;
        var candidate = string.IsNullOrWhiteSpace(overrideDirectory) ? defaultDirectory : overrideDirectory.Trim();
        if (string.IsNullOrWhiteSpace(candidate) || ContainsControlOrNullChar(candidate))
        {
            return false;
        }

        if (HasUriSchemePrefix(candidate))
        {
            return false;
        }

        try
        {
            var fullPath = Path.GetFullPath(candidate);
            if (!Path.IsPathFullyQualified(fullPath))
            {
                return false;
            }

            Directory.CreateDirectory(fullPath);
            if (!Directory.Exists(fullPath))
            {
                return false;
            }

            resolvedPath = fullPath;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>
    ///     注册一个动态自定义诊断水印计数器（按需在捕获快照或格式化水印覆盖层时求值）；
    ///     同名键会覆盖既有注册，返回可用于注销该计数器的幂等 <see cref="IDisposable" /> 句柄。
    /// </summary>
    /// <param name="key">非空计数器名称（自动清洗为单行键）。</param>
    /// <param name="valueProvider">返回当前计数值文本的回调委托。</param>
    /// <returns>释放时仅注销本次注册（不误删后续同名覆盖注册）的句柄。</returns>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="valueProvider" /> 为 <see langword="null" /> 时抛出。</exception>
    public IDisposable RegisterWatermarkCounter(string key, Func<string?> valueProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(valueProvider);

        var normalizedKey = NormalizeCounterKey(key);
        var registration = new WatermarkCounterRegistration(valueProvider);
        lock (_watermarkCounterSync)
        {
            if (!_watermarkCounters.ContainsKey(normalizedKey))
            {
                _watermarkCounterOrder.Add(normalizedKey);
            }

            _watermarkCounters[normalizedKey] = registration;
        }

        return new WatermarkCounterHandle(this, normalizedKey, registration);
    }

    /// <summary>
    ///     设置一个静态字符串值的自定义诊断水印计数器；同名键会覆盖既有值或动态提供器。
    /// </summary>
    /// <param name="key">非空计数器名称。</param>
    /// <param name="value">计数器展示文本（<see langword="null" /> 视为空字符串）。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    public void SetWatermarkCounter(string key, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var normalizedKey = NormalizeCounterKey(key);
        var sanitizedValue = GodotDiagnosticEnvironmentCollector.SanitizeSingleLine(value, string.Empty);
        var registration = new WatermarkCounterRegistration(() => sanitizedValue);

        lock (_watermarkCounterSync)
        {
            if (!_watermarkCounters.ContainsKey(normalizedKey))
            {
                _watermarkCounterOrder.Add(normalizedKey);
            }

            _watermarkCounters[normalizedKey] = registration;
        }
    }

    /// <summary>
    ///     设置一个整数值的自定义诊断水印计数器（按 <see cref="CultureInfo.InvariantCulture" /> 格式化）。
    /// </summary>
    /// <param name="key">非空计数器名称。</param>
    /// <param name="value">计数整数值。</param>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    public void SetWatermarkCounter(string key, long value)
    {
        SetWatermarkCounter(key, value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    ///     移除指定名称的自定义诊断水印计数器。
    /// </summary>
    /// <param name="key">计数器名称。</param>
    /// <returns>成功移除返回 <see langword="true" />；未注册或键为空白返回 <see langword="false" />。</returns>
    public bool RemoveWatermarkCounter(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var normalizedKey = NormalizeCounterKey(key);
        lock (_watermarkCounterSync)
        {
            if (!_watermarkCounters.Remove(normalizedKey))
            {
                return false;
            }

            _watermarkCounterOrder.Remove(normalizedKey);
            return true;
        }
    }

    /// <summary>清空全部已注册的自定义诊断水印计数器。</summary>
    public void ClearWatermarkCounters()
    {
        lock (_watermarkCounterSync)
        {
            _watermarkCounters.Clear();
            _watermarkCounterOrder.Clear();
        }
    }

    /// <summary>
    ///     捕获所有自定义诊断水印计数器的有序只读快照；动态回调在锁外求值，避免死锁并隔离单个回调异常。
    /// </summary>
    /// <returns>按注册顺序排列的键值快照字典。</returns>
    public IReadOnlyDictionary<string, string> CaptureWatermarkCountersSnapshot()
    {
        List<(string Key, Func<string?> Provider)> snapshotEntries;
        lock (_watermarkCounterSync)
        {
            if (_watermarkCounterOrder.Count == 0)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            snapshotEntries = new List<(string, Func<string?>)>(_watermarkCounterOrder.Count);
            for (var i = 0; i < _watermarkCounterOrder.Count; i++)
            {
                var key = _watermarkCounterOrder[i];
                if (_watermarkCounters.TryGetValue(key, out var registration))
                {
                    snapshotEntries.Add((key, registration.Provider));
                }
            }
        }

        var result = new Dictionary<string, string>(snapshotEntries.Count, StringComparer.Ordinal);
        for (var i = 0; i < snapshotEntries.Count; i++)
        {
            var (key, provider) = snapshotEntries[i];
            result[key] = EvaluateCounterProviderSafely(provider);
        }

        return result;
    }

    /// <summary>
    ///     将当前全部自定义诊断水印计数器格式化为适合诊断水印浮层（如 <c>GodotFpsOverlay.ExtraLinesProvider</c>）展示的文本。
    /// </summary>
    /// <param name="separator">条目间分隔符（默认换行符 <c>"\n"</c>）。</param>
    /// <param name="keyValueSeparator">键与值间的分隔符（默认 <c>": "</c>）。</param>
    /// <returns>格式化后的文本；无计数器时返回空字符串。</returns>
    public string FormatWatermarkCounters(string separator = "\n", string keyValueSeparator = ": ")
    {
        var snapshot = CaptureWatermarkCountersSnapshot();
        if (snapshot.Count == 0)
        {
            return string.Empty;
        }

        var entrySep = separator ?? "\n";
        var kvSep = keyValueSeparator ?? ": ";
        var sb = new StringBuilder(snapshot.Count * 24);
        var first = true;
        foreach (var pair in snapshot)
        {
            if (!first)
            {
                sb.Append(entrySep);
            }

            first = false;
            sb.Append(pair.Key).Append(kvSep).Append(pair.Value);
        }

        return sb.ToString();
    }

    /// <summary>
    ///     使用当前协调器会话标识、异常退出记录、已注册水印计数器与可选性能监控节点峰值/卡顿状态，
    ///     构建标准化的脱敏诊断包 <c>summary.txt</c> 正文。
    /// </summary>
    /// <param name="environment">脱敏运行环境信息。</param>
    /// <param name="snapshot">运行时性能快照。</param>
    /// <param name="options">可选调用方扩展摘要选项（显式指定字段优先于协调器自动填充值）。</param>
    /// <param name="monitorNode">可选性能监控节点（提供时自动补充引擎峰值与卡顿计数）。</param>
    /// <returns>标准脱敏 <c>summary.txt</c> 文本。</returns>
    public string BuildStandardSummaryText(
        GodotEnvironmentSummary environment,
        RuntimePerformanceSnapshot snapshot,
        DiagnosticSummaryOptions? options = null,
        GodotPerformanceMonitorNode? monitorNode = null)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(snapshot);

        var counters = options?.WatermarkCounters ?? CaptureWatermarkCountersSnapshot();
        var merged = new DiagnosticSummaryOptions
        {
            SessionId = options?.SessionId ?? SessionId,
            ExportIndex = options?.ExportIndex ?? Watermark.Capture().ExportIndex,
            PreviousUncleanSummaryLine = options?.PreviousUncleanSummaryLine ?? FormatPreviousUncleanSummaryLine(),
            EnginePeaks = options?.EnginePeaks ?? monitorNode?.CaptureEnginePeaksSnapshot(),
            TotalHitchCount = options?.TotalHitchCount ?? monitorNode?.HitchDetector.TotalHitchCount,
            LatestHitchSequence = options?.LatestHitchSequence ?? monitorNode?.LatestHitchSequence,
            WatermarkCounters = counters.Count > 0 ? counters : null,
            ExtraMetadata = options?.ExtraMetadata,
            ExtraSections = options?.ExtraSections,
        };
        return GodotDiagnosticEnvironmentCollector.BuildStandardSummaryDocument(environment, snapshot, merged);
    }

    /// <summary>
    ///     构建可直接写入诊断压缩包的标准 <c>summary.txt</c> 条目。
    /// </summary>
    /// <param name="environment">脱敏运行环境信息。</param>
    /// <param name="snapshot">运行时性能快照。</param>
    /// <param name="options">可选调用方扩展摘要选项。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <returns>路径为 <c>summary.txt</c> 的诊断包条目。</returns>
    public DiagnosticBundleEntry CreateStandardSummaryEntry(
        GodotEnvironmentSummary environment,
        RuntimePerformanceSnapshot snapshot,
        DiagnosticSummaryOptions? options = null,
        GodotPerformanceMonitorNode? monitorNode = null)
    {
        return new DiagnosticBundleEntry("summary.txt", BuildStandardSummaryText(environment, snapshot, options, monitorNode));
    }

    /// <summary>
    ///     内部崩溃分发入口（便于无进程退出的单元测试验证异常记录与回调隔离语义）。
    /// </summary>
    /// <param name="exceptionObject">未捕获异常对象或非异常抛出对象。</param>
    /// <param name="contextSummary">异常来源上下文说明。</param>
    /// <param name="onUnhandledException">可选外部回调。</param>
    internal void DispatchGlobalCrash(
        object? exceptionObject,
        string contextSummary,
        Action<Exception, string>? onUnhandledException)
    {
        var exception = exceptionObject as Exception
            ?? new InvalidOperationException(
                string.IsNullOrWhiteSpace(exceptionObject?.ToString())
                    ? "Non-exception unhandled failure object."
                    : exceptionObject.ToString());

        _ = WriteCrashReport(exception, contextSummary);
        if (onUnhandledException is not null)
        {
            try
            {
                onUnhandledException(exception, contextSummary);
            }
            catch (Exception)
            {
                // 吞并观察回调异常，确保不会遮蔽原始崩溃。
            }
        }
    }

    private void RemoveCrashHandlerSubscription(GlobalCrashHandlerSubscription subscription)
    {
        lock (_crashHandlerSync)
        {
            _crashHandlerSubscriptions.Remove(subscription);
        }
    }

    private void DetachAllCrashHandlers()
    {
        GlobalCrashHandlerSubscription[] active;
        lock (_crashHandlerSync)
        {
            if (_crashHandlerSubscriptions.Count == 0)
            {
                return;
            }

            active = [.. _crashHandlerSubscriptions];
            _crashHandlerSubscriptions.Clear();
        }

        for (var i = 0; i < active.Length; i++)
        {
            active[i].Dispose();
        }
    }

    private void RemoveWatermarkCounterIfSame(string key, WatermarkCounterRegistration registration)
    {
        lock (_watermarkCounterSync)
        {
            if (_watermarkCounters.TryGetValue(key, out var existing) && ReferenceEquals(existing, registration))
            {
                _watermarkCounters.Remove(key);
                _watermarkCounterOrder.Remove(key);
            }
        }
    }

    private static string NormalizeCounterKey(string key)
    {
        return GodotDiagnosticEnvironmentCollector.SanitizeSingleLine(key, "counter");
    }

    private static string EvaluateCounterProviderSafely(Func<string?> provider)
    {
        try
        {
            var raw = provider();
            var singleLine = GodotDiagnosticEnvironmentCollector.SanitizeSingleLine(raw, string.Empty);
            return DiagnosticTextSanitizer.SanitizePathAndSecrets(singleLine);
        }
        catch (Exception)
        {
            return "<error>";
        }
    }

    private static bool ContainsControlOrNullChar(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsControl(value[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasUriSchemePrefix(string value)
    {
        var schemeSeparator = value.IndexOf("://", StringComparison.Ordinal);
        return schemeSeparator > 0;
    }

    private sealed class WatermarkCounterRegistration(Func<string?> provider)
    {
        public Func<string?> Provider { get; } = provider;
    }

    private sealed class WatermarkCounterHandle(
        GodotDiagnosticsCoordinator owner,
        string key,
        WatermarkCounterRegistration registration) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            owner.RemoveWatermarkCounterIfSame(key, registration);
        }
    }

    private sealed class GlobalCrashHandlerSubscription(
        GodotDiagnosticsCoordinator owner,
        Action<Exception, string>? onUnhandledException,
        bool markUnobservedTaskObserved) : IDisposable
    {
        private readonly System.Threading.Lock _sync = new();
        private bool _attached;
        private bool _disposed;

        /// <summary>挂接进程级未处理异常与未观测任务异常事件（与 <see cref="Dispose" /> 串行互斥以防止竞态泄漏）。</summary>
        public void Attach()
        {
            lock (_sync)
            {
                if (_disposed || _attached)
                {
                    return;
                }

                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
                _attached = true;
            }
        }

        /// <summary>安全摘除已挂接的进程级异常事件并从协调器注销该订阅。</summary>
        public void Dispose()
        {
            bool shouldRemoveFromOwner;
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                shouldRemoveFromOwner = true;
                if (_attached)
                {
                    _attached = false;
                    AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
                    TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
                }
            }

            if (shouldRemoveFromOwner)
            {
                owner.RemoveCrashHandlerSubscription(this);
            }
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var context = e.IsTerminating
                ? "AppDomain.UnhandledException (terminating)"
                : "AppDomain.UnhandledException";
            owner.DispatchGlobalCrash(e.ExceptionObject, context, onUnhandledException);
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            if (markUnobservedTaskObserved)
            {
                e.SetObserved();
            }

            owner.DispatchGlobalCrash(e.Exception, "TaskScheduler.UnobservedTaskException", onUnhandledException);
        }
    }
}
