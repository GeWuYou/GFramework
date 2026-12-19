// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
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

    private readonly Lock _logSync = new();
    private readonly List<string> _warningLines = new(64);
    private IRuntimePerformanceMonitor _monitor = new RuntimePerformanceMonitor();
    private bool _subscribed;
    private bool _suppressOnFocusLoss = true;
    private bool _applicationFocused = true;
    private bool _focusSuppressionActive;
    private long _lastProcessTimestamp;
    private double _gaugeAccumulator;
    private string? _sessionLogFilePath;
    private Channel<(string Directory, string Line)>? _logChannel;
    private CancellationTokenSource? _logWriterCts;
    private Task? _logWriterTask;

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
        _monitor.Configure(configure);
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
        Channel<(string Directory, string Line)> channel;
        lock (_logSync)
        {
            if (_logChannel is null)
            {
                _logChannel = Channel.CreateBounded<(string Directory, string Line)>(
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

        _ = channel.Writer.TryWrite((directory, line));
    }

    private async Task DrainLogChannelAsync(
        ChannelReader<(string Directory, string Line)> reader,
        CancellationToken cancellationToken)
    {
        try
        {
            while (await reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                while (reader.TryRead(out var entry))
                {
                    AppendSessionLogLine(entry.Directory, entry.Line);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 节点退出时按预期中止后台写日志循环。
        }
    }

    private void FlushAndStopLogWriter()
    {
        Channel<(string Directory, string Line)>? channel;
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

    private void AppendSessionLogLine(string directory, string line)
    {
        try
        {
            if (string.IsNullOrEmpty(_sessionLogFilePath))
            {
                Directory.CreateDirectory(directory);
                PruneOldLogs(directory, Math.Max(1, MaxRetainedLogFiles));
                _sessionLogFilePath = Path.Combine(
                    directory,
                    string.Create(CultureInfo.InvariantCulture, $"perf_session_{DateTime.UtcNow:yyyyMMdd_HHmmss}.log"));
            }

            File.AppendAllText(_sessionLogFilePath, line + System.Environment.NewLine, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 文件落盘或目录权限异常不中断游戏主循环。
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
