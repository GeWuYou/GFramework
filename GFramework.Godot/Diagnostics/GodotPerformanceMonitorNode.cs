// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     Godot 运行时性能监控适配节点：
///     驱动 <see cref="IRuntimePerformanceMonitor" /> 帧采样、周期拉取 <see cref="Performance" /> 引擎指标、
///     自动在窗口失焦时抑制告警，并将告警转发至 <see cref="GD.PushWarning(string)" /> 与可选轮转日志文件。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, Performance monitors, and DisplayServer.")]
public partial class GodotPerformanceMonitorNode : Node
{
    private const double DefaultGaugeIntervalSeconds = 0.5;
    private const int DefaultMaxAlertBuffer = 400;
    private const int DefaultMaxRetainedLogFiles = 10;
    private const int DefaultLogChannelCapacity = 512;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly Lock _logSync = new();
    private readonly List<string> _warningLines = new(64);
    private readonly AsyncSessionLogWriter _asyncLogWriter;
    private IRuntimePerformanceMonitor _monitor = new RuntimePerformanceMonitor();
    private string _sessionId;
    private int _startupWarmupFrames;
    private bool _hasPendingStartupWarmup;
    private bool _subscribed;
    private bool _suppressOnFocusLoss = true;
    private bool _applicationFocused = true;
    private bool _focusSuppressionActive;
    private long _lastProcessTimestamp;
    private double _gaugeAccumulator;
    private string? _sessionLogFilePath;
    private bool _sessionHeaderCaptured;
    private string? _capturedSessionHeader;
    private int _mainThreadId;

    /// <summary>
    ///     初始化 Godot 运行时性能监控节点，并生成默认的进程级会话标识符与启动时间戳。
    /// </summary>
    public GodotPerformanceMonitorNode()
    {
        ProcessStartUtc = DateTime.UtcNow;
        _sessionId = DiagnosticSessionJournal.GenerateSessionId(ProcessStartUtc);
        _asyncLogWriter = new AsyncSessionLogWriter(AppendSessionLogLine, DefaultLogChannelCapacity);
    }

    /// <summary>
    ///     获取当前性能监控节点的启动 UTC 时间戳。
    /// </summary>
    public DateTime ProcessStartUtc
    {
        get;
    }

    /// <summary>
    ///     获取或设置当前会话标识符（默认按 <c>yyyyMMdd_HHmmss_&lt;4hex&gt;</c> 自动生成）；
    ///     建议在首次写入告警日志前设置为与 <see cref="DiagnosticSessionJournal.SessionId" /> 一致的值。
    /// </summary>
    public string SessionId
    {
        get => Volatile.Read(ref _sessionId);
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            Volatile.Write(ref _sessionId, SanitizeSessionId(value));
            lock (_logSync)
            {
                if (SessionLogFilePath is null)
                {
                    _sessionHeaderCaptured = false;
                    _capturedSessionHeader = null;
                }
            }
        }
    }

    /// <summary>
    ///     获取当前会话告警日志文件的完整物理路径；在首次成功落盘前为 <see langword="null" />。
    /// </summary>
    public string? SessionLogFilePath
    {
        get => Volatile.Read(ref _sessionLogFilePath);
        private set => Volatile.Write(ref _sessionLogFilePath, value);
    }

    /// <summary>
    ///     获取或设置可选的会话日志头信息提供器；首次创建会话日志文件时追加写入于标准会话头之后。
    /// </summary>
    /// <remarks>
    ///     线程安全契约：该回调在首次入队会话告警日志时于触发告警的调用线程（通常为 Godot 主线程）上至多求值一次，
    ///     求值结果会被缓存后再交由后台日志线程落盘，因此可安全读取主线程上下文信息；若回调抛出异常会被静默忽略以保障日志正文继续写入，
    ///     建议保持实现轻量、无副作用且不执行阻塞 I/O。
    /// </remarks>
    public Func<string>? SessionLogHeaderProvider
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置节点挂载与配置监控器时自动应用的启动预热帧数（默认 0，范围 0..600）。
    /// </summary>
    public int StartupWarmupFrames
    {
        get => _startupWarmupFrames;
        set
        {
            var clamped = Math.Clamp(value, 0, 600);
            _startupWarmupFrames = clamped;
            _hasPendingStartupWarmup = clamped > 0;
            _monitor.Configure(options => options.StartupWarmupFrames = clamped);
        }
    }

    /// <summary>
    ///     获取或设置底层运行时性能监控器。
    /// </summary>
    public IRuntimePerformanceMonitor Monitor
    {
        get => _monitor;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_monitor, value))
            {
                return;
            }

            ReleaseFocusSuppression();
            DetachAlertSubscription();
            _monitor = value;
            ApplyStartupWarmupFramesIfConfigured();
            _lastProcessTimestamp = 0;
            if (IsInsideTree())
            {
                AttachAlertSubscription();
                if (_suppressOnFocusLoss && !_applicationFocused)
                {
                    ApplyFocusSuppression();
                }

                SetProcess(_monitor.IsEnabled);
            }
        }
    }

    /// <summary>
    ///     获取或设置 Godot 引擎指标轮询周期（秒），默认 <c>0.5</c> 秒。
    /// </summary>
    public double GaugeSampleIntervalSeconds { get; set; } = DefaultGaugeIntervalSeconds;

    /// <summary>
    ///     获取或设置可选的告警日志输出目录（物理路径）；为空时仅写入内存缓冲与引擎警告输出。
    /// </summary>
    public string? LogDirectoryPath
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置是否将告警转发至 <see cref="GD.PushWarning(string)" />（默认开启）。
    /// </summary>
    public bool EmitGodotWarnings { get; set; } = true;

    /// <summary>
    ///     获取或设置是否在窗口失焦期间自动抑制告警（默认开启）。
    /// </summary>
    public bool SuppressOnFocusLoss
    {
        get => _suppressOnFocusLoss;
        set
        {
            _suppressOnFocusLoss = value;
            if (!value)
            {
                ReleaseFocusSuppression();
            }
            else if (IsInsideTree() && !_applicationFocused)
            {
                ApplyFocusSuppression();
            }
        }
    }

    /// <summary>
    ///     获取或设置内存保留告警行上限（默认 400）。
    /// </summary>
    public int MaxBufferedWarningLines { get; set; } = DefaultMaxAlertBuffer;

    /// <summary>
    ///     获取或设置目录内最多保留的会话日志文件数量（默认 10）。
    /// </summary>
    public int MaxRetainedLogFiles { get; set; } = DefaultMaxRetainedLogFiles;

    /// <summary>
    ///     获取或设置可选的自定义告警行格式化器；为空时使用 <see cref="RuntimePerformanceMonitor.FormatAlertLine" />。
    /// </summary>
    public Func<PerformanceAlert, RuntimePerformanceSnapshot, string>? AlertFormatter
    {
        get;
        set;
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        _mainThreadId = System.Environment.CurrentManagedThreadId;
        AttachAlertSubscription();
        if (_suppressOnFocusLoss && !_applicationFocused)
        {
            ApplyFocusSuppression();
        }

        _lastProcessTimestamp = _monitor.IsEnabled ? Stopwatch.GetTimestamp() : 0;
        SetProcess(_monitor.IsEnabled);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        _mainThreadId = System.Environment.CurrentManagedThreadId;
        ProcessMode = ProcessModeEnum.Always;
        AttachAlertSubscription();
        if (_suppressOnFocusLoss && !_applicationFocused)
        {
            ApplyFocusSuppression();
        }

        _lastProcessTimestamp = _monitor.IsEnabled ? Stopwatch.GetTimestamp() : 0;
        SetProcess(_monitor.IsEnabled);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        ReleaseFocusSuppression();
        DetachAlertSubscription();
        // 使用非阻塞后台停止与排空，避免场景卸载或退出树时阻塞 Godot 主线程。
        _asyncLogWriter.RequestStop();
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        if (what == (int)MainLoop.NotificationApplicationFocusOut)
        {
            _applicationFocused = false;
            if (_suppressOnFocusLoss)
            {
                ApplyFocusSuppression();
            }
        }
        else if (what == (int)MainLoop.NotificationApplicationFocusIn)
        {
            _applicationFocused = true;
            // 重置帧计时基准，避免切回窗口后的首帧把失焦期间的墙钟时长误计为卡顿尖刺。
            _lastProcessTimestamp = 0;
            ReleaseFocusSuppression();
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!_monitor.IsEnabled)
        {
            _lastProcessTimestamp = 0;
            return;
        }

        var now = Stopwatch.GetTimestamp();
        var realDeltaSeconds = _lastProcessTimestamp > 0
            ? (double)(now - _lastProcessTimestamp) / Stopwatch.Frequency
            : Math.Max(0.0, delta);
        _lastProcessTimestamp = now;

        _monitor.RecordFrame(realDeltaSeconds);
        _gaugeAccumulator += realDeltaSeconds;
        var interval = double.IsFinite(GaugeSampleIntervalSeconds) && GaugeSampleIntervalSeconds > 0.0
            ? GaugeSampleIntervalSeconds
            : DefaultGaugeIntervalSeconds;
        if (_gaugeAccumulator >= interval)
        {
            _gaugeAccumulator = 0.0;
            SampleEngineGauges();
        }
    }

    /// <summary>
    ///     同步配置更新、重置帧计时基准并联动每帧轮询开关。
    /// </summary>
    /// <param name="configure">配置修改回调。</param>
    public void ConfigureMonitor(Action<RuntimePerformanceOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var beforeWarmup = _monitor.Options.StartupWarmupFrames;
        _monitor.Configure(configure);
        var afterWarmup = _monitor.Options.StartupWarmupFrames;
        if (afterWarmup != beforeWarmup)
        {
            _startupWarmupFrames = afterWarmup;
            _hasPendingStartupWarmup = afterWarmup > 0;
        }

        _lastProcessTimestamp = _monitor.IsEnabled ? Stopwatch.GetTimestamp() : 0;
        if (IsInsideTree())
        {
            SetProcess(_monitor.IsEnabled);
        }
    }

    /// <summary>
    ///     快捷切换底层性能监控器的启用状态，并在关闭时立即停止 <c>_Process</c> 帧轮询。
    /// </summary>
    /// <param name="enabled">是否启用性能采样与告警监控。</param>
    public void SetMonitoringEnabled(bool enabled)
    {
        ConfigureMonitor(options => options.Enabled = enabled);
    }

    /// <summary>
    ///     清空当前会话的内存告警缓冲行。
    /// </summary>
    public void ClearBufferedWarningLines()
    {
        lock (_logSync)
        {
            _warningLines.Clear();
        }
    }

    /// <summary>
    ///     重置底层性能监控器统计、内存告警缓冲与本地采样计时状态。
    /// </summary>
    public void Reset()
    {
        _monitor.Reset();
        ClearBufferedWarningLines();
        _lastProcessTimestamp = _monitor.IsEnabled ? Stopwatch.GetTimestamp() : 0;
        _gaugeAccumulator = 0.0;
    }

    /// <summary>
    ///     立即采样 Godot 引擎指标并返回最新性能快照。
    /// </summary>
    /// <returns>最新性能快照。</returns>
    public RuntimePerformanceSnapshot CaptureSnapshotWithEngineGauges()
    {
        SampleEngineGauges();
        return _monitor.CaptureSnapshot();
    }

    /// <summary>
    ///     获取当前会话缓冲的告警日志行副本。
    /// </summary>
    /// <returns>告警日志行只读列表。</returns>
    public IReadOnlyList<string> GetBufferedWarningLines()
    {
        lock (_logSync)
        {
            return [.. _warningLines];
        }
    }

    /// <summary>
    ///     在指定超时时间内安全刷盘当前已入队的会话告警日志，且保持后台写入通道持续可用（后续告警仍可正常落盘，且不会淘汰队列中的告警日志）。
    ///     若在 Godot 主线程调用，请优先使用非阻塞的 <see cref="FlushLogWriterAsync" />。
    /// </summary>
    /// <param name="timeoutMs">最多等待后台刷盘完成的毫秒数（默认 1000 毫秒）。</param>
    public void FlushLogWriter(int timeoutMs = 1000)
    {
        _ = _asyncLogWriter.Flush(timeoutMs);
    }

    /// <summary>
    ///     非阻塞异步刷盘当前已入队的会话告警日志，避免在 Godot 主线程上同步等待磁盘 I/O。
    /// </summary>
    /// <param name="timeoutMs">最多等待后台刷盘完成的毫秒数（默认 1000 毫秒）。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>在超时前完成刷盘或队列空闲返回 <see langword="true" />；超时或取消返回 <see langword="false" />。</returns>
    public Task<bool> FlushLogWriterAsync(int timeoutMs = 1000, CancellationToken cancellationToken = default)
    {
        return _asyncLogWriter.FlushAsync(timeoutMs, cancellationToken);
    }

    private void ApplyStartupWarmupFramesIfConfigured()
    {
        if (_hasPendingStartupWarmup)
        {
            var warmupFrames = _startupWarmupFrames;
            _monitor.Configure(options => options.StartupWarmupFrames = warmupFrames);
        }
    }

    private void ApplyFocusSuppression()
    {
        if (_focusSuppressionActive)
        {
            return;
        }

        _monitor.Suppress("focus_loss");
        _focusSuppressionActive = true;
    }

    private void ReleaseFocusSuppression()
    {
        if (!_focusSuppressionActive)
        {
            return;
        }

        _monitor.Resume("focus_loss");
        _focusSuppressionActive = false;
    }

    /// <summary>
    ///     立即从 Godot <see cref="Performance" /> 与 .NET 运行时拉取标准引擎、对象及内存指标。
    /// </summary>
    /// <remarks>
    ///     <c>memory.static_bytes</c> 仅在 Godot 调试构建下返回有效值（Release 导出中引擎返回 <c>0</c>）；
    ///     跨构建内存观测请结合 <c>memory.managed_bytes</c>、<c>memory.working_set_bytes</c> 与
    ///     <c>render.video_mem_bytes</c> 使用。
    /// </remarks>
    public void SampleEngineGauges()
    {
        if (IsOnMainThread())
        {
            _monitor.SetGauge("time.process_ms", Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0);
            _monitor.SetGauge("time.physics_ms", Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0);
            _monitor.SetGauge("render.draw_calls", Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
            _monitor.SetGauge("render.primitives", Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame));
            _monitor.SetGauge("render.video_mem_bytes", Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed));
            _monitor.SetGauge("godot.objects", Performance.GetMonitor(Performance.Monitor.ObjectCount));
            _monitor.SetGauge("godot.nodes", Performance.GetMonitor(Performance.Monitor.ObjectNodeCount));
            _monitor.SetGauge("godot.resources", Performance.GetMonitor(Performance.Monitor.ObjectResourceCount));
            _monitor.SetGauge("godot.orphan_nodes", Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount));
            _monitor.SetGauge("memory.static_bytes", Performance.GetMonitor(Performance.Monitor.MemoryStatic));
        }

        RecordManagedMemoryGauges(_monitor);
    }

    private bool IsOnMainThread()
    {
        var mainId = Volatile.Read(ref _mainThreadId);
        return mainId == 0 || mainId == System.Environment.CurrentManagedThreadId;
    }

    /// <summary>
    ///     记录在 Debug 与 Release 构建下均始终有效的 .NET 托管堆与进程工作集内存指标。
    /// </summary>
    /// <param name="monitor">目标性能监控器。</param>
    internal static void RecordManagedMemoryGauges(IRuntimePerformanceMonitor monitor)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        monitor.SetGauge("memory.managed_bytes", GC.GetTotalMemory(forceFullCollection: false));
        monitor.SetGauge("memory.working_set_bytes", System.Environment.WorkingSet);
    }

    private void AttachAlertSubscription()
    {
        if (_subscribed)
        {
            return;
        }

        _monitor.AlertRaised += OnAlertRaised;
        _subscribed = true;
    }

    private void DetachAlertSubscription()
    {
        if (!_subscribed)
        {
            return;
        }

        _monitor.AlertRaised -= OnAlertRaised;
        _subscribed = false;
    }

    private void OnAlertRaised(object? sender, PerformanceAlertEventArgs e)
    {
        var alert = e.Alert;
        // 告警按冷却间隔低频触发，在此先拉取一次引擎指标，确保 draw_calls 与内存计数与告警帧对齐而非滞后 0.5 秒。
        SampleEngineGauges();
        var snapshot = _monitor.CaptureSnapshot();
        var line = (AlertFormatter ?? RuntimePerformanceMonitor.FormatAlertLine)(alert, snapshot);

        lock (_logSync)
        {
            var limit = Math.Max(16, MaxBufferedWarningLines);
            if (_warningLines.Count >= limit)
            {
                _warningLines.RemoveRange(0, _warningLines.Count - limit + 1);
            }

            _warningLines.Add(line);
        }

        if (!_monitor.Options.AutoLogWarnings)
        {
            return;
        }

        if (EmitGodotWarnings && IsOnMainThread())
        {
            GD.PushWarning(line);
        }

        if (!string.IsNullOrWhiteSpace(LogDirectoryPath))
        {
            EnqueueSessionLogLine(LogDirectoryPath!, line);
        }
    }

    private void EnqueueSessionLogLine(string directory, string line)
    {
        EnsureSessionHeaderCapturedOnCallerThread();
        _asyncLogWriter.Enqueue(directory, line);
    }

    private void EnsureSessionHeaderCapturedOnCallerThread()
    {
        bool needsCapture;
        lock (_logSync)
        {
            needsCapture = !_sessionHeaderCaptured;
        }

        if (!needsCapture)
        {
            return;
        }

        // 在触发告警的调用线程（通常为 Godot 主线程）上求值一次日志头提供器，避免后台线程访问主线程专属 API。
        var captured = InvokeHeaderProviderSafely(SessionLogHeaderProvider);
        lock (_logSync)
        {
            if (!_sessionHeaderCaptured)
            {
                _capturedSessionHeader = captured;
                _sessionHeaderCaptured = true;
            }
        }
    }

    private void AppendSessionLogLine(string directory, string line)
    {
        try
        {
            var currentPath = SessionLogFilePath;
            string? capturedHeader;
            lock (_logSync)
            {
                capturedHeader = _capturedSessionHeader;
            }

            var updatedPath = AppendSessionLogLineWithHeader(
                directory,
                currentPath,
                SessionId,
                ProcessStartUtc,
                capturedHeader,
                Math.Max(1, MaxRetainedLogFiles),
                line);
            if (!string.Equals(currentPath, updatedPath, StringComparison.Ordinal))
            {
                SessionLogFilePath = updatedPath;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 文件落盘或目录权限异常不中断游戏主循环。
        }
    }

    /// <summary>
    ///     将单条告警行以无 BOM 的 UTF-8 编码写入会话日志文件，并在首次创建文件时写入标准会话头与可选自定义头信息。
    /// </summary>
    /// <param name="directory">日志输出目录。</param>
    /// <param name="existingFilePath">当前会话已创建的日志文件路径；首次写入时为空。</param>
    /// <param name="sessionId">会话标识符。</param>
    /// <param name="processStartUtc">进程/节点启动 UTC 时间。</param>
    /// <param name="headerProvider">可选的附加头信息提供器。</param>
    /// <param name="maxRetainedLogFiles">目录内最多保留的会话日志文件数量。</param>
    /// <param name="line">要追加写入的告警日志行。</param>
    /// <returns>本次写入对应的会话日志完整路径。</returns>
    internal static string AppendSessionLogLineToDirectory(
        string directory,
        string? existingFilePath,
        string sessionId,
        DateTime processStartUtc,
        Func<string>? headerProvider,
        int maxRetainedLogFiles,
        string line)
    {
        var customHeader = string.IsNullOrEmpty(existingFilePath)
            ? InvokeHeaderProviderSafely(headerProvider)
            : null;
        return AppendSessionLogLineWithHeader(
            directory,
            existingFilePath,
            sessionId,
            processStartUtc,
            customHeader,
            maxRetainedLogFiles,
            line);
    }

    private static string AppendSessionLogLineWithHeader(
        string directory,
        string? existingFilePath,
        string sessionId,
        DateTime processStartUtc,
        string? customHeader,
        int maxRetainedLogFiles,
        string line)
    {
        var targetPath = existingFilePath;
        if (string.IsNullOrEmpty(targetPath))
        {
            Directory.CreateDirectory(directory);
            PruneOldLogs(directory, Math.Max(1, maxRetainedLogFiles));
            var safeSessionId = SanitizeSessionId(sessionId);
            targetPath = Path.Combine(directory, $"perf_session_{safeSessionId}.log");

            var headerBuilder = new StringBuilder(256);
            headerBuilder.AppendLine($"# SessionId={safeSessionId} StartedUtc={processStartUtc.ToUniversalTime():O}");

            if (!string.IsNullOrWhiteSpace(customHeader))
            {
                var cleanedHeader = DiagnosticTextSanitizer.StripUtf8Bom(customHeader).TrimEnd('\r', '\n');
                headerBuilder.AppendLine(cleanedHeader);
            }

            File.AppendAllText(targetPath, headerBuilder.ToString(), Utf8NoBom);
        }

        File.AppendAllText(targetPath, line + System.Environment.NewLine, Utf8NoBom);
        return targetPath;
    }

    /// <summary>
    ///     清洗会话标识符中的非安全文件名字符，保证生成的日志文件名始终安全有效。
    /// </summary>
    /// <param name="sessionId">原始会话标识符。</param>
    /// <returns>仅包含字母、数字与 <c>_</c>、<c>-</c>、<c>.</c> 的安全标识符。</returns>
    internal static string SanitizeSessionId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return DiagnosticSessionJournal.GenerateSessionId();
        }

        var trimmed = sessionId.Trim();
        var sb = new StringBuilder(trimmed.Length);
        for (var i = 0; i < trimmed.Length; i++)
        {
            var ch = trimmed[i];
            sb.Append(char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' or '.' ? ch : '_');
        }

        var sanitized = sb.ToString().Trim('.');
        return string.IsNullOrEmpty(sanitized)
            ? DiagnosticSessionJournal.GenerateSessionId()
            : sanitized;
    }

    private static string? InvokeHeaderProviderSafely(Func<string>? headerProvider)
    {
        if (headerProvider is null)
        {
            return null;
        }

        try
        {
            return headerProvider();
        }
        catch (Exception)
        {
            // 忽略自定义日志头回调异常，确保告警正文依然落盘。
            return null;
        }
    }

    private static void PruneOldLogs(string directory, int maxFiles)
    {
        try
        {
            var files = Directory.GetFiles(directory, "perf_session_*.log");
            if (files.Length < maxFiles)
            {
                return;
            }

            var datedFiles = new (string Path, DateTime LastWriteUtc, string FileName)[files.Length];
            for (var i = 0; i < files.Length; i++)
            {
                datedFiles[i] = (files[i], GetLastWriteTimeUtcSafe(files[i]), Path.GetFileName(files[i]));
            }

            // 按文件最后写入时间从旧到新排序（并保留确定性文件名次级序），避免自定义 SessionId 字典序与时间顺序不一致导致误删新日志。
            Array.Sort(datedFiles, static (left, right) =>
            {
                var timeCmp = left.LastWriteUtc.CompareTo(right.LastWriteUtc);
                return timeCmp != 0
                    ? timeCmp
                    : StringComparer.OrdinalIgnoreCase.Compare(left.FileName, right.FileName);
            });

            var removeCount = datedFiles.Length - maxFiles + 1;
            for (var i = 0; i < removeCount; i++)
            {
                File.Delete(datedFiles[i].Path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 忽略轮转清理与权限异常。
        }
    }

    private static DateTime GetLastWriteTimeUtcSafe(string filePath)
    {
        try
        {
            return File.GetLastWriteTimeUtc(filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return DateTime.MinValue;
        }
    }
}
