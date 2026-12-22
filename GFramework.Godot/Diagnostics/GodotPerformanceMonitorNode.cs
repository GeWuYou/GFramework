// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Channels;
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

    private readonly record struct LogWorkItem(string? Directory, string? Line, TaskCompletionSource? FlushBarrier);

    private readonly Lock _logSync = new();
    private readonly List<string> _warningLines = new(64);
    private IRuntimePerformanceMonitor _monitor = new RuntimePerformanceMonitor();
    private string _sessionId;
    private int _startupWarmupFrames;
    private bool _subscribed;
    private bool _suppressOnFocusLoss = true;
    private bool _applicationFocused = true;
    private bool _focusSuppressionActive;
    private long _lastProcessTimestamp;
    private double _gaugeAccumulator;
    private string? _sessionLogFilePath;
    private Channel<LogWorkItem>? _logChannel;
    private CancellationTokenSource? _logWriterCts;
    private Task? _logWriterTask;

    /// <summary>
    ///     初始化 Godot 运行时性能监控节点，并生成默认的进程级会话标识符与启动时间戳。
    /// </summary>
    public GodotPerformanceMonitorNode()
    {
        ProcessStartUtc = DateTime.UtcNow;
        _sessionId = DiagnosticSessionJournal.GenerateSessionId(ProcessStartUtc);
    }

    /// <summary>
    ///     获取当前性能监控节点的启动 UTC 时间戳。
    /// </summary>
    public DateTime ProcessStartUtc { get; }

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
        set => _startupWarmupFrames = Math.Clamp(value, 0, 600);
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
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ApplyStartupWarmupFramesIfConfigured();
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
        FlushAndStopLogWriter();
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
        _monitor.Configure(options =>
        {
            if (_startupWarmupFrames > 0 && options.StartupWarmupFrames == 0)
            {
                options.StartupWarmupFrames = _startupWarmupFrames;
            }

            configure(options);
        });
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
    ///     在指定超时时间内安全刷盘当前已入队的会话告警日志，且保持后台写入通道持续可用（后续告警仍可正常落盘）。
    /// </summary>
    /// <param name="timeoutMs">最多等待后台刷盘完成的毫秒数（默认 1000 毫秒）。</param>
    public void FlushLogWriter(int timeoutMs = 1000)
    {
        Channel<LogWorkItem>? channel;
        Task? writerTask;
        lock (_logSync)
        {
            channel = _logChannel;
            writerTask = _logWriterTask;
        }

        if (channel is null || writerTask is null || writerTask.IsCompleted)
        {
            return;
        }

        var boundedTimeout = Math.Max(0, timeoutMs);
        var barrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!channel.Writer.TryWrite(new LogWorkItem(Directory: null, Line: null, FlushBarrier: barrier)))
        {
            WaitQuietly(writerTask, boundedTimeout);
            return;
        }

        WaitQuietly(Task.WhenAny(barrier.Task, writerTask), boundedTimeout);
    }

    private void ApplyStartupWarmupFramesIfConfigured()
    {
        if (_startupWarmupFrames > 0)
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
        RecordManagedMemoryGauges(_monitor);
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

        if (EmitGodotWarnings)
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
        Channel<LogWorkItem> channel;
        lock (_logSync)
        {
            if (_logChannel is null)
            {
                _logChannel = Channel.CreateBounded<LogWorkItem>(
                    new BoundedChannelOptions(DefaultLogChannelCapacity)
                    {
                        SingleReader = true,
                        SingleWriter = false,
                        FullMode = BoundedChannelFullMode.DropOldest,
                    });
                _logWriterCts = new CancellationTokenSource();
                var reader = _logChannel.Reader;
                var token = _logWriterCts.Token;
                _logWriterTask = Task.Run(() => DrainLogChannelAsync(reader, token), CancellationToken.None);
            }

            channel = _logChannel;
        }

        _ = channel.Writer.TryWrite(new LogWorkItem(directory, line, FlushBarrier: null));
    }

    private async Task DrainLogChannelAsync(
        ChannelReader<LogWorkItem> reader,
        CancellationToken cancellationToken)
    {
        try
        {
            while (await reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                while (reader.TryRead(out var entry))
                {
                    if (entry.FlushBarrier is { } barrier)
                    {
                        barrier.TrySetResult();
                        continue;
                    }

                    if (!string.IsNullOrEmpty(entry.Directory) && entry.Line is not null)
                    {
                        AppendSessionLogLine(entry.Directory, entry.Line);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 节点退出时按预期中止后台写日志循环。
        }
        finally
        {
            // 释放通道中残留的刷盘屏障，避免退出竞态导致外部 FlushLogWriter 阻塞至超时。
            while (reader.TryRead(out var remaining))
            {
                remaining.FlushBarrier?.TrySetResult();
            }
        }
    }

    private void FlushAndStopLogWriter()
    {
        Channel<LogWorkItem>? channel;
        CancellationTokenSource? cts;
        Task? writerTask;
        lock (_logSync)
        {
            channel = _logChannel;
            cts = _logWriterCts;
            writerTask = _logWriterTask;
            _logChannel = null;
            _logWriterCts = null;
            _logWriterTask = null;
        }

        channel?.Writer.TryComplete();
        if (writerTask is not null)
        {
            try
            {
                if (!writerTask.Wait(500, cts?.Token ?? CancellationToken.None))
                {
                    cts?.Cancel();
                }
            }
            catch (AggregateException)
            {
                // 忽略退出刷盘阶段的非致命异常。
            }
            catch (OperationCanceledException)
            {
                // 忽略退出刷盘阶段的取消异常。
            }
        }

        cts?.Dispose();
    }

    private static void WaitQuietly(Task task, int timeoutMs)
    {
        try
        {
            _ = task.Wait(timeoutMs);
        }
        catch (AggregateException)
        {
            // 刷盘等待期间忽略非致命后台异常。
        }
        catch (OperationCanceledException)
        {
            // 刷盘等待期间忽略取消异常。
        }
    }

    private void AppendSessionLogLine(string directory, string line)
    {
        try
        {
            var currentPath = SessionLogFilePath;
            var updatedPath = AppendSessionLogLineToDirectory(
                directory,
                currentPath,
                SessionId,
                ProcessStartUtc,
                SessionLogHeaderProvider,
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
        var targetPath = existingFilePath;
        if (string.IsNullOrEmpty(targetPath))
        {
            Directory.CreateDirectory(directory);
            PruneOldLogs(directory, Math.Max(1, maxRetainedLogFiles));
            var safeSessionId = SanitizeSessionId(sessionId);
            targetPath = Path.Combine(
                directory,
                string.Create(CultureInfo.InvariantCulture, $"perf_session_{safeSessionId}.log"));

            var headerBuilder = new StringBuilder(256);
            headerBuilder.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"# SessionId={safeSessionId} StartedUtc={processStartUtc.ToUniversalTime():O}"));

            var customHeader = InvokeHeaderProviderSafely(headerProvider);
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

            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            var removeCount = files.Length - maxFiles + 1;
            for (var i = 0; i < removeCount; i++)
            {
                File.Delete(files[i]);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 忽略轮转清理与权限异常。
        }
    }
}
