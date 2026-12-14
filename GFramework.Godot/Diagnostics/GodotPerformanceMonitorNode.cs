// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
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
        SetProcess(enable: true);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        ReleaseFocusSuppression();
        DetachAlertSubscription();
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
    ///     同步配置更新并重置帧计时基准。
    /// </summary>
    /// <param name="configure">配置修改回调。</param>
    public void ConfigureMonitor(Action<RuntimePerformanceOptions> configure)
    {
        _monitor.Configure(configure);
        _lastProcessTimestamp = _monitor.IsEnabled ? Stopwatch.GetTimestamp() : 0;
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
    ///     立即从 Godot <see cref="Performance" /> 拉取标准引擎指标。
    /// </summary>
    public void SampleEngineGauges()
    {
        _monitor.SetGauge("time.process_ms", Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0);
        _monitor.SetGauge("time.physics_ms", Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0);
        _monitor.SetGauge("render.draw_calls", Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
        _monitor.SetGauge("render.primitives", Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame));
        _monitor.SetGauge("godot.objects", Performance.GetMonitor(Performance.Monitor.ObjectCount));
        _monitor.SetGauge("godot.nodes", Performance.GetMonitor(Performance.Monitor.ObjectNodeCount));
        _monitor.SetGauge("memory.static_bytes", Performance.GetMonitor(Performance.Monitor.MemoryStatic));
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
        var snapshot = _monitor.CaptureSnapshot();
        var line = RuntimePerformanceMonitor.FormatAlertLine(alert, snapshot);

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
            AppendSessionLogLine(LogDirectoryPath!, line);
        }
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
