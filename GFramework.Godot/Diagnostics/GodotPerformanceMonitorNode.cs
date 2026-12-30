// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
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
    private const int DefaultHitchBufferCapacity = 64;
    private const int DefaultPostResumeHitchSuppressionFrames = 2;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly Lock _logSync = new();
    private readonly List<string> _warningLines = new(64);
    private readonly AsyncSessionLogWriter _asyncLogWriter;
    private readonly EngineGaugePeakTracker _enginePeaks = new();
    private readonly HitchRingBuffer<GodotHitchRecord> _hitches = new(DefaultHitchBufferCapacity);
    // 由 GodotPerformanceMonitorNode 统一管理恢复后的宽限帧数，禁用检测器内置自动 2 帧以支持 0/1 等精确配置。
    private readonly EmaHitchDetector _hitchDetector = new(new EmaHitchDetectorOptions
    {
        PostResumeSuppressionFrames = 0,
    });
    private IRuntimePerformanceMonitor _monitor = new RuntimePerformanceMonitor();
    private string _sessionId;
    private int _startupWarmupFrames;
    private bool _hasPendingStartupWarmup;
    private bool _subscribed;
    private bool _suppressOnFocusLoss = true;
    private bool _suppressOnPause = true;
    private bool _applicationFocused = true;
    private bool _sceneTreePaused;
    private bool _focusSuppressionActive;
    private bool _pauseSuppressionActive;
    private int _postResumeHitchSuppressionFrames = DefaultPostResumeHitchSuppressionFrames;
    private int _lastGc0Count;
    private int _lastGc1Count;
    private int _lastGc2Count;
    private bool _gcDeltaBaselineInitialized;
    private int _lastGcGen0Delta;
    private int _lastGcGen1Delta;
    private int _lastGcGen2Delta;
    private long _totalGcGen0;
    private long _totalGcGen1;
    private long _totalGcGen2;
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

            var previousMonitor = _monitor;
            DetachAlertSubscription();
            _monitor = value;
            TransferMonitorSuppressions(
                previousMonitor,
                _monitor,
                _suppressOnFocusLoss,
                _applicationFocused,
                _suppressOnPause,
                _sceneTreePaused,
                IsInsideTree(),
                ref _focusSuppressionActive,
                ref _pauseSuppressionActive);
            ApplyStartupWarmupFramesIfConfigured();
            _lastProcessTimestamp = 0;
            if (IsInsideTree())
            {
                AttachAlertSubscription();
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
    ///     获取或设置在场景树暂停及恢复后宽限帧期间是否自动抑制卡顿与告警（默认开启）。
    /// </summary>
    public bool SuppressOnPause
    {
        get => _suppressOnPause;
        set
        {
            _suppressOnPause = value;
            if (!value)
            {
                ReleasePauseSuppression();
            }
            else if (IsInsideTree() && _sceneTreePaused)
            {
                ApplyPauseSuppression();
            }
        }
    }

    /// <summary>
    ///     获取或设置窗口重新聚焦或场景取消暂停后抑制卡顿误报的宽限帧数（默认 <c>2</c> 帧，范围 <c>0..60</c>）。
    /// </summary>
    public int PostResumeHitchSuppressionFrames
    {
        get => _postResumeHitchSuppressionFrames;
        set => _postResumeHitchSuppressionFrames = Math.Clamp(value, 0, 60);
    }

    /// <summary>获取内置 EMA 自适应帧卡顿检测器。</summary>
    public EmaHitchDetector HitchDetector => _hitchDetector;

    /// <summary>获取记录检测到的帧卡顿样本的有界环形缓冲区。</summary>
    public HitchRingBuffer<GodotHitchRecord> Hitches => _hitches;

    /// <summary>获取最新一条记录的帧卡顿单调递增序列号（可直接透传给 <see cref="GodotDiagnosticsCoordinator.ExportBundleWithWatermark(string, IEnumerable{DiagnosticBundleEntry}?, GodotPerformanceMonitorNode?, string?, DiagnosticBundleBudgetOptions?, string?, DateTime?, Func{long}?)" />）。</summary>
    public long LatestHitchSequence => _hitches.LatestSequence;

    /// <summary>获取底层 0.5 秒周期引擎峰值追踪器。</summary>
    public EngineGaugePeakTracker EnginePeaks => _enginePeaks;

    /// <summary>获取上一帧观测到的常驻 Gen0 GC 次数增量。</summary>
    public int LastGcGen0Delta => Volatile.Read(ref _lastGcGen0Delta);

    /// <summary>获取上一帧观测到的常驻 Gen1 GC 次数增量。</summary>
    public int LastGcGen1Delta => Volatile.Read(ref _lastGcGen1Delta);

    /// <summary>获取上一帧观测到的常驻 Gen2 GC 次数增量。</summary>
    public int LastGcGen2Delta => Volatile.Read(ref _lastGcGen2Delta);

    /// <summary>获取当前会话累计的常驻 Gen0 GC 次数。</summary>
    public long TotalGcGen0 => Interlocked.Read(ref _totalGcGen0);

    /// <summary>获取当前会话累计的常驻 Gen1 GC 次数。</summary>
    public long TotalGcGen1 => Interlocked.Read(ref _totalGcGen1);

    /// <summary>获取当前会话累计的常驻 Gen2 GC 次数。</summary>
    public long TotalGcGen2 => Interlocked.Read(ref _totalGcGen2);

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

        if (_suppressOnPause && _sceneTreePaused)
        {
            ApplyPauseSuppression();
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

        if (_suppressOnPause && _sceneTreePaused)
        {
            ApplyPauseSuppression();
        }

        _lastProcessTimestamp = _monitor.IsEnabled ? Stopwatch.GetTimestamp() : 0;
        SetProcess(_monitor.IsEnabled);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        ReleaseFocusSuppression();
        ReleasePauseSuppression();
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
            // 重置帧计时基准并挂接 2 帧恢复宽限抑制，避免切回窗口后的首帧把失焦期间的墙钟时长误计为卡顿尖刺。
            _lastProcessTimestamp = 0;
            ReleaseFocusSuppression();
        }
        else if (what == (int)NotificationPaused)
        {
            NotifyPauseStateChanged(isPaused: true);
        }
        else if (what == (int)NotificationUnpaused)
        {
            NotifyPauseStateChanged(isPaused: false);
        }
    }

    /// <summary>
    ///     显式同步暂停状态变化（同时支持由宿主暂停服务直接调用或由 <c>SceneTree.Paused</c> 变化自动触发），
    ///     暂停期间抑制卡顿，恢复后自动重置帧计时基线并触发 2 帧（可配置）卡顿抑制窗口。
    /// </summary>
    /// <param name="isPaused">当前是否处于暂停状态。</param>
    public void NotifyPauseStateChanged(bool isPaused)
    {
        if (_sceneTreePaused == isPaused)
        {
            return;
        }

        _sceneTreePaused = isPaused;
        if (isPaused)
        {
            if (_suppressOnPause)
            {
                ApplyPauseSuppression();
            }
        }
        else
        {
            _lastProcessTimestamp = 0;
            ReleasePauseSuppression();
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var tree = GetTree();
        if (tree is not null && tree.Paused != _sceneTreePaused)
        {
            NotifyPauseStateChanged(tree.Paused);
        }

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

        var (gc0Delta, gc1Delta, gc2Delta) = SampleAlwaysOnGcDeltas();
        _monitor.RecordFrame(realDeltaSeconds);
        EvaluateFrameHitch(realDeltaSeconds * 1000.0, gc0Delta, gc1Delta, gc2Delta);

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
    ///     重置底层性能监控器统计、内存告警缓冲、卡顿缓冲、引擎峰值、常驻 GC 增量计数与本地采样计时状态。
    /// </summary>
    public void Reset()
    {
        _monitor.Reset();
        _enginePeaks.Reset();
        _hitchDetector.Reset();
        _hitches.Clear();
        _gcDeltaBaselineInitialized = false;
        Volatile.Write(ref _lastGcGen0Delta, 0);
        Volatile.Write(ref _lastGcGen1Delta, 0);
        Volatile.Write(ref _lastGcGen2Delta, 0);
        Interlocked.Exchange(ref _totalGcGen0, 0L);
        Interlocked.Exchange(ref _totalGcGen1, 0L);
        Interlocked.Exchange(ref _totalGcGen2, 0L);
        ClearBufferedWarningLines();
        _lastProcessTimestamp = _monitor.IsEnabled ? Stopwatch.GetTimestamp() : 0;
        _gaugeAccumulator = 0.0;
    }

    /// <summary>获取当前累计的 0.5 秒周期引擎峰值指标快照。</summary>
    /// <returns>引擎峰值快照。</returns>
    public GodotEngineGaugePeaksSnapshot CaptureEnginePeaksSnapshot() => _enginePeaks.CaptureSnapshot();

    /// <summary>清空当前 0.5 秒周期引擎峰值高水位计数。</summary>
    public void ResetEnginePeaks() => _enginePeaks.Reset();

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
        _hitchDetector.Suppress("focus_loss");
        _focusSuppressionActive = true;
    }

    private void ReleaseFocusSuppression()
    {
        if (!_focusSuppressionActive)
        {
            return;
        }

        _monitor.Resume("focus_loss");
        ReleaseHitchDetectorSuppression(_hitchDetector, "focus_loss", _postResumeHitchSuppressionFrames);
        _focusSuppressionActive = false;
    }

    private void ApplyPauseSuppression()
    {
        if (_pauseSuppressionActive)
        {
            return;
        }

        _monitor.Suppress("pause");
        _hitchDetector.Suppress("pause");
        _pauseSuppressionActive = true;
    }

    private void ReleasePauseSuppression()
    {
        if (!_pauseSuppressionActive)
        {
            return;
        }

        _monitor.Resume("pause");
        ReleaseHitchDetectorSuppression(_hitchDetector, "pause", _postResumeHitchSuppressionFrames);
        _pauseSuppressionActive = false;
    }

    /// <summary>
    ///     在替换底层 <see cref="IRuntimePerformanceMonitor" /> 时同步迁移活跃的失焦与暂停抑制状态（纯托管可测试辅助），
    ///     防止旧监控器永久保留抑制原因或新监控器在暂停/失焦期间产生误告警。
    /// </summary>
    /// <param name="previousMonitor">被替换的旧监控器。</param>
    /// <param name="nextMonitor">新绑定的监控器。</param>
    /// <param name="suppressOnFocusLoss">是否启用失焦抑制。</param>
    /// <param name="isApplicationFocused">应用窗口当前是否持有焦点。</param>
    /// <param name="suppressOnPause">是否启用暂停抑制。</param>
    /// <param name="isSceneTreePaused">场景树当前是否处于暂停状态。</param>
    /// <param name="isInsideTree">节点当前是否位于场景树中。</param>
    /// <param name="focusSuppressionActive">失焦抑制激活状态标志引用。</param>
    /// <param name="pauseSuppressionActive">暂停抑制激活状态标志引用。</param>
    internal static void TransferMonitorSuppressions(
        IRuntimePerformanceMonitor previousMonitor,
        IRuntimePerformanceMonitor nextMonitor,
        bool suppressOnFocusLoss,
        bool isApplicationFocused,
        bool suppressOnPause,
        bool isSceneTreePaused,
        bool isInsideTree,
        ref bool focusSuppressionActive,
        ref bool pauseSuppressionActive)
    {
        ArgumentNullException.ThrowIfNull(previousMonitor);
        ArgumentNullException.ThrowIfNull(nextMonitor);

        if (focusSuppressionActive)
        {
            previousMonitor.Resume("focus_loss");
            focusSuppressionActive = false;
        }

        if (pauseSuppressionActive)
        {
            previousMonitor.Resume("pause");
            pauseSuppressionActive = false;
        }

        if (!isInsideTree)
        {
            return;
        }

        if (suppressOnFocusLoss && !isApplicationFocused)
        {
            nextMonitor.Suppress("focus_loss");
            focusSuppressionActive = true;
        }

        if (suppressOnPause && isSceneTreePaused)
        {
            nextMonitor.Suppress("pause");
            pauseSuppressionActive = true;
        }
    }

    /// <summary>
    ///     从 <see cref="EmaHitchDetector" /> 解除指定抑制原因并在全部抑制清除后按精确帧数挂接恢复宽限（纯托管可测试辅助）。
    /// </summary>
    /// <param name="detector">目标 EMA 卡顿检测器（应配置 <c>PostResumeSuppressionFrames = 0</c> 由节点统一控制）。</param>
    /// <param name="reason">抑制来源标识。</param>
    /// <param name="postResumeHitchSuppressionFrames">节点配置的精确宽限帧数（支持 0、1 或更大值）。</param>
    internal static void ReleaseHitchDetectorSuppression(
        EmaHitchDetector detector,
        string reason,
        int postResumeHitchSuppressionFrames)
    {
        ArgumentNullException.ThrowIfNull(detector);
        detector.Resume(reason);
        if (!detector.IsSuppressed && postResumeHitchSuppressionFrames > 0)
        {
            detector.TriggerGraceFrames(postResumeHitchSuppressionFrames);
        }
    }

    private (int Gen0, int Gen1, int Gen2) SampleAlwaysOnGcDeltas()
    {
        var g0 = GC.CollectionCount(0);
        var g1 = GC.CollectionCount(1);
        var g2 = GC.CollectionCount(2);
        var deltas = ComputeGcDeltas(
            g0,
            g1,
            g2,
            ref _lastGc0Count,
            ref _lastGc1Count,
            ref _lastGc2Count,
            ref _gcDeltaBaselineInitialized);
        Volatile.Write(ref _lastGcGen0Delta, deltas.Gen0);
        Volatile.Write(ref _lastGcGen1Delta, deltas.Gen1);
        Volatile.Write(ref _lastGcGen2Delta, deltas.Gen2);
        Interlocked.Add(ref _totalGcGen0, deltas.Gen0);
        Interlocked.Add(ref _totalGcGen1, deltas.Gen1);
        Interlocked.Add(ref _totalGcGen2, deltas.Gen2);
        return deltas;
    }

    private void EvaluateFrameHitch(double frameMs, int gc0Delta, int gc1Delta, int gc2Delta)
    {
        _ = EvaluateAndRecordHitch(_hitchDetector, _hitches, frameMs, gc0Delta, gc1Delta, gc2Delta);
    }

    /// <summary>
    ///     无分配计算单帧常驻 Gen0/Gen1/Gen2 GC 次数增量并更新基线（纯托管可测试辅助）。
    /// </summary>
    /// <param name="currentGen0">当前 Gen0 累计回收次数。</param>
    /// <param name="currentGen1">当前 Gen1 累计回收次数。</param>
    /// <param name="currentGen2">当前 Gen2 累计回收次数。</param>
    /// <param name="lastGen0">上一帧 Gen0 基线引用。</param>
    /// <param name="lastGen1">上一帧 Gen1 基线引用。</param>
    /// <param name="lastGen2">上一帧 Gen2 基线引用。</param>
    /// <param name="baselineInitialized">是否已完成首帧基线初始化。</param>
    /// <returns>本帧非负 Gen0/Gen1/Gen2 次数增量。</returns>
    internal static (int Gen0, int Gen1, int Gen2) ComputeGcDeltas(
        int currentGen0,
        int currentGen1,
        int currentGen2,
        ref int lastGen0,
        ref int lastGen1,
        ref int lastGen2,
        ref bool baselineInitialized)
    {
        if (!baselineInitialized)
        {
            lastGen0 = currentGen0;
            lastGen1 = currentGen1;
            lastGen2 = currentGen2;
            baselineInitialized = true;
            return (0, 0, 0);
        }

        var d0 = Math.Max(0, currentGen0 - lastGen0);
        var d1 = Math.Max(0, currentGen1 - lastGen1);
        var d2 = Math.Max(0, currentGen2 - lastGen2);
        lastGen0 = currentGen0;
        lastGen1 = currentGen1;
        lastGen2 = currentGen2;
        return (d0, d1, d2);
    }

    /// <summary>
    ///     评估单帧是否命中 EMA 卡顿并在命中时写入 <see cref="HitchRingBuffer{TSample}" />（非卡顿热路径严格零托管堆分配）。
    /// </summary>
    /// <param name="detector">EMA 卡顿检测器。</param>
    /// <param name="hitches">目标卡顿环形缓冲区。</param>
    /// <param name="frameMs">当前帧耗时（毫秒）。</param>
    /// <param name="gc0Delta">本帧 Gen0 增量。</param>
    /// <param name="gc1Delta">本帧 Gen1 增量。</param>
    /// <param name="gc2Delta">本帧 Gen2 增量。</param>
    /// <param name="timestampUtc">可选记录 UTC 时间；为空时仅在真正检测到卡顿时读取 <see cref="DateTime.UtcNow" />。</param>
    /// <returns>记录到新卡顿样本时返回 <see langword="true" />。</returns>
    internal static bool EvaluateAndRecordHitch(
        EmaHitchDetector detector,
        HitchRingBuffer<GodotHitchRecord> hitches,
        double frameMs,
        int gc0Delta,
        int gc1Delta,
        int gc2Delta,
        DateTime? timestampUtc = null)
    {
        ArgumentNullException.ThrowIfNull(detector);
        ArgumentNullException.ThrowIfNull(hitches);
        if (!detector.EvaluateFrame(frameMs, out var evaluation))
        {
            return false;
        }

        RecordDetectedHitch(hitches, in evaluation, gc0Delta, gc1Delta, gc2Delta, timestampUtc ?? DateTime.UtcNow);
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RecordDetectedHitch(
        HitchRingBuffer<GodotHitchRecord> hitches,
        in EmaHitchEvaluation evaluation,
        int gc0Delta,
        int gc1Delta,
        int gc2Delta,
        DateTime timestampUtc)
    {
        var frameMs = evaluation.FrameMs;
        var baselineMs = evaluation.EmaBaselineMs;
        var thresholdMs = evaluation.EffectiveThresholdMs;
        var isSevere = evaluation.IsSevere;
        _ = hitches.Record(seq => new GodotHitchRecord(
            seq,
            timestampUtc,
            frameMs,
            baselineMs,
            thresholdMs,
            isSevere,
            gc0Delta,
            gc1Delta,
            gc2Delta));
    }

    /// <summary>
    ///     立即从 Godot <see cref="Performance" /> 与 .NET 运行时拉取标准引擎、对象、内存及 0.5 秒周期峰值指标。
    /// </summary>
    /// <remarks>
    ///     <c>memory.static_bytes</c> 仅在 Godot 调试构建下返回有效值（Release 导出中引擎返回 <c>0</c>）；
    ///     跨构建内存观测请结合 <c>memory.managed_bytes</c>、<c>memory.working_set_bytes</c> 与
    ///     <c>render.video_mem_bytes</c> 使用。
    /// </remarks>
    public void SampleEngineGauges()
    {
        var managedBytes = (double)GC.GetTotalMemory(forceFullCollection: false);
        var workingSetBytes = (double)System.Environment.WorkingSet;

        if (IsOnMainThread())
        {
            var processMs = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0;
            var physicsMs = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0;
            var drawCalls = Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
            var primitives = Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
            var videoMem = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed);
            var objects = Performance.GetMonitor(Performance.Monitor.ObjectCount);
            var nodes = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
            var resources = Performance.GetMonitor(Performance.Monitor.ObjectResourceCount);
            var orphanNodes = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
            var staticMem = Performance.GetMonitor(Performance.Monitor.MemoryStatic);

            _monitor.SetGauge("time.process_ms", processMs);
            _monitor.SetGauge("time.physics_ms", physicsMs);
            _monitor.SetGauge("render.draw_calls", drawCalls);
            _monitor.SetGauge("render.primitives", primitives);
            _monitor.SetGauge("render.video_mem_bytes", videoMem);
            _monitor.SetGauge("godot.objects", objects);
            _monitor.SetGauge("godot.nodes", nodes);
            _monitor.SetGauge("godot.resources", resources);
            _monitor.SetGauge("godot.orphan_nodes", orphanNodes);
            _monitor.SetGauge("memory.static_bytes", staticMem);

            _enginePeaks.RecordSample(
                processMs,
                physicsMs,
                drawCalls,
                primitives,
                videoMem,
                objects,
                nodes,
                resources,
                orphanNodes,
                managedBytes,
                workingSetBytes);
        }
        else
        {
            _enginePeaks.RecordManagedMemoryOnly(managedBytes, workingSetBytes);
        }

        _monitor.SetGauge("memory.managed_bytes", managedBytes);
        _monitor.SetGauge("memory.working_set_bytes", workingSetBytes);
        _enginePeaks.PublishToMonitor(_monitor);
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
