// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     统一的 Godot 跨会话诊断生命周期协调器：
///     组合 <see cref="DiagnosticSessionJournal" />、<see cref="DiagnosticEventRingBuffer" />、
///     <see cref="DiagnosticExportWatermark" />、<see cref="GodotEngineLogCollector" /> 与
///     <see cref="ZipDiagnosticBundleWriter" />，统一管理会话留痕、异常退出检测、增量导出水位与后台打包写盘。
/// </summary>
/// <remarks>
///     线程安全契约：<see cref="RecordEvent" />、<see cref="Events" /> 与 <see cref="Watermark" /> 均为线程安全实现；
///     <see cref="ExportBundleAsync" /> 约定在 Godot 主线程调用以便安全采集场景/性能快照，随后将 ZIP 压缩与落盘移交后台线程池并通过
///     <c>Callable.CallDeferred</c> 切回主线程回调完成事件。
/// </remarks>
public sealed partial class GodotDiagnosticsCoordinator : IDisposable
{
    private const int DefaultMaxRetainedSessions = 5;
    private const int DefaultMaxExportedRecentSessions = 2;
    private const int DefaultMaxCurrentLogTailBytes = 256 * 1024;
    private const int DefaultMaxPreviousLogTailBytes = 128 * 1024;
    private const int DefaultMaxDeltaLogSliceBytes = 64 * 1024;
    private const int DefaultMaxEventEntries = 256;

    private readonly string _rootDirectory;
    private readonly bool _skipEngineLogCollection;
    private readonly int _maxExportedRecentSessions;
    private readonly DiagnosticSessionJournal _journal;
    private int _disposed;

    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>
    ///     初始化跨会话诊断协调器并开启当前会话记录。
    /// </summary>
    /// <param name="rootDirectory">用户数据根目录（将在其下创建 <c>diagnostics/</c> 与 <c>diagnostic_bundles/</c>）。</param>
    /// <param name="appVersion">当前应用版本号。</param>
    /// <param name="skipEngineLogCollection">无头或自动化冒烟模式下为 <see langword="true" /> 时跳过读取默认 <c>user://logs</c> 目录。</param>
    /// <param name="maxRetainedSessions">磁盘保留的最大历史会话目录数（默认 5）。</param>
    /// <param name="maxExportedRecentSessions">导出诊断包时附带的最多历史会话数（默认 2）。</param>
    /// <param name="maxEventEntries">内存结构化诊断事件环形缓冲上限（默认 256）。</param>
    /// <param name="sessionId">可选显式会话标识；为空时自动生成。</param>
    /// <param name="startedUtc">可选显式启动 UTC 时间；为空时取当前 UTC 时间。</param>
    /// <exception cref="ArgumentException"><paramref name="rootDirectory" /> 为空或空白时抛出。</exception>
    public GodotDiagnosticsCoordinator(
        string rootDirectory,
        string appVersion,
        bool skipEngineLogCollection = false,
        int maxRetainedSessions = DefaultMaxRetainedSessions,
        int maxExportedRecentSessions = DefaultMaxExportedRecentSessions,
        int maxEventEntries = DefaultMaxEventEntries,
        string? sessionId = null,
        DateTime? startedUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        _rootDirectory = Path.GetFullPath(rootDirectory);
        _skipEngineLogCollection = skipEngineLogCollection;
        _maxExportedRecentSessions = Math.Max(0, maxExportedRecentSessions);
        Events = new DiagnosticEventRingBuffer(Math.Max(1, maxEventEntries));
        Watermark = new DiagnosticExportWatermark();

        var journalRoot = Path.Combine(_rootDirectory, "diagnostics");
        _journal = new DiagnosticSessionJournal(journalRoot, Math.Max(1, maxRetainedSessions), sessionId, startedUtc);
        PreviousUncleanSession = _journal.StartSession(string.IsNullOrWhiteSpace(appVersion) ? "unknown" : appVersion);
    }

    /// <summary>获取诊断根目录的规范物理路径。</summary>
    public string RootDirectory => _rootDirectory;

    /// <summary>获取当前会话标识符。</summary>
    public string SessionId => _journal.SessionId;

    /// <summary>获取当前会话产物目录的物理路径。</summary>
    public string SessionDirectory => _journal.SessionDirectory;

    /// <summary>获取默认性能告警日志目录（<c>{RootDirectory}/perf_logs</c>）的物理路径。</summary>
    public string PerfLogsDirectory => Path.Combine(_rootDirectory, "perf_logs");

    /// <summary>获取检测到的最近一次异常退出会话元数据；上次正常退出或无历史会话时为 <see langword="null" />。</summary>
    public DiagnosticSessionMetadata? PreviousUncleanSession
    {
        get;
    }

    /// <summary>获取当前会话的结构化诊断事件环形缓冲区。</summary>
    public DiagnosticEventRingBuffer Events
    {
        get;
    }

    /// <summary>获取当前会话的单调导出水位游标管理器。</summary>
    public DiagnosticExportWatermark Watermark
    {
        get;
    }

    /// <summary>记录一条自动脱敏的结构化诊断事件。</summary>
    /// <param name="category">事件分类。</param>
    /// <param name="severity">事件严重级别。</param>
    /// <param name="message">原始消息文本。</param>
    /// <returns>入队后的事件条目；空白消息返回 <see langword="null" />。</returns>
    public DiagnosticEventEntry? RecordEvent(string category, string severity, string message)
    {
        return Events.Record(category, severity, message);
    }

    /// <summary>向当前会话目录安全写入相对文件名的文本产物。</summary>
    /// <param name="relativeFileName">产物相对文件名（如 <c>session_summary.json</c>）。</param>
    /// <param name="content">待写入的文本内容。</param>
    /// <returns>写入成功返回 <see langword="true" />；已释放或发生 I/O 异常返回 <see langword="false" />。</returns>
    public bool TryWriteArtifact(string relativeFileName, string content)
    {
        if (IsDisposed)
        {
            return false;
        }

        try
        {
            _ = _journal.WriteArtifact(relativeFileName, content);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or ObjectDisposedException)
        {
            return false;
        }
    }

    /// <summary>写入崩溃报告并同步向结构化诊断事件缓冲记录一条 Fatal 事件。</summary>
    /// <param name="exception">未捕获异常对象。</param>
    /// <param name="contextSummary">可选上下文描述。</param>
    /// <returns>成功落盘返回 <see langword="true" />；协调器已释放时返回 <see langword="false" />。</returns>
    public bool WriteCrashReport(Exception? exception, string? contextSummary = null)
    {
        if (IsDisposed)
        {
            return false;
        }

        if (exception is not null)
        {
            RecordEvent("Crash", "Fatal", $"{contextSummary ?? "unhandled"}: {exception.GetType().Name}: {exception.Message}");
        }

        return _journal.WriteCrashReport(exception, contextSummary);
    }

    /// <summary>标记当前会话为正常退出，避免下次启动误判为异常崩溃。</summary>
    public void MarkCleanShutdown()
    {
        if (IsDisposed)
        {
            return;
        }

        _journal.MarkCleanShutdown();
    }

    /// <summary>将检测到的上次异常退出会话格式化为单行摘要文本；无异常会话时返回 <see langword="null" />。</summary>
    /// <returns>脱敏后的单行异常退出说明或 <see langword="null" />。</returns>
    public string? FormatPreviousUncleanSummaryLine()
    {
        if (PreviousUncleanSession is not { } unclean)
        {
            return null;
        }

        var summary = string.IsNullOrWhiteSpace(unclean.CrashSummary)
            ? "unexpected_exit"
            : DiagnosticTextSanitizer.SanitizePathAndSecrets(unclean.CrashSummary);
        return $"PrevUnclean  : session={unclean.SessionId} started={unclean.StartedUtc:O} crash={unclean.CrashDetected} summary={summary}";
    }

    /// <summary>
    ///     采集当前与前一次 Godot 引擎日志尾部、自 <paramref name="previousLogByteOffset" /> 之后的增量引擎日志切片，
    ///     以及最近历史会话产物与对应性能告警日志，并追加至目标条目列表。
    ///     在 Godot 主线程中建议优先调用非阻塞的 <see cref="AppendEngineAndRecentSessionEntriesAsync" />。
    /// </summary>
    /// <param name="entries">待追加条目的列表。</param>
    /// <param name="monitorNode">可选性能监控节点；提供时按其 <see cref="GodotPerformanceMonitorNode.LogDirectoryPath" /> 对齐性能告警日志目录。</param>
    /// <param name="logsDirectoryOverride">可选 Godot 引擎日志目录覆盖路径（便于无引擎单元测试）。</param>
    /// <param name="previousLogByteOffset">上次导出记录的活动引擎日志字节偏移。</param>
    /// <param name="currentLogByteLength">输出本次读取后的活动引擎日志字节总长。</param>
    /// <param name="logDeltaSlice">输出本次新增的脱敏引擎日志切片。</param>
    /// <param name="maxCurrentLogTailBytes">当前活动日志最大尾部字节数（默认 256 KiB）。</param>
    /// <param name="maxPreviousLogTailBytes">前一次轮转日志及历史会话日志最大尾部字节数（默认 128 KiB）。</param>
    /// <param name="maxDeltaLogSliceBytes">本次增量引擎日志切片最大字节数（默认 64 KiB）。</param>
    /// <exception cref="ObjectDisposedException">协调器已释放时抛出。</exception>
    public void AppendEngineAndRecentSessionEntries(
        ICollection<DiagnosticBundleEntry> entries,
        GodotPerformanceMonitorNode? monitorNode,
        string? logsDirectoryOverride,
        long previousLogByteOffset,
        out long currentLogByteLength,
        out string logDeltaSlice,
        int maxCurrentLogTailBytes = DefaultMaxCurrentLogTailBytes,
        int maxPreviousLogTailBytes = DefaultMaxPreviousLogTailBytes,
        int maxDeltaLogSliceBytes = DefaultMaxDeltaLogSliceBytes)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ObjectDisposedException.ThrowIf(IsDisposed, this);

        AppendEngineLogs(
            entries,
            logsDirectoryOverride,
            _skipEngineLogCollection,
            previousLogByteOffset,
            out currentLogByteLength,
            out logDeltaSlice,
            maxCurrentLogTailBytes,
            maxPreviousLogTailBytes,
            maxDeltaLogSliceBytes);
        AppendRecentSessions(entries, maxPreviousLogTailBytes, monitorNode?.LogDirectoryPath);
    }

    /// <summary>
    ///     非阻塞异步刷盘性能监控节点日志后，采集当前与前一次 Godot 引擎日志及最近历史会话产物。
    /// </summary>
    /// <param name="entries">待追加条目的列表。</param>
    /// <param name="monitorNode">可选性能监控节点；提供时在采集前异步刷盘并复用其日志目录配置。</param>
    /// <param name="logsDirectoryOverride">可选 Godot 引擎日志目录覆盖路径。</param>
    /// <param name="previousLogByteOffset">上次导出记录的活动引擎日志字节偏移。</param>
    /// <param name="maxCurrentLogTailBytes">当前活动日志最大尾部字节数（默认 256 KiB）。</param>
    /// <param name="maxPreviousLogTailBytes">前一次轮转日志及历史会话日志最大尾部字节数（默认 128 KiB）。</param>
    /// <param name="maxDeltaLogSliceBytes">本次增量引擎日志切片最大字节数（默认 64 KiB）。</param>
    /// <param name="flushTimeoutMs">等待性能日志异步刷盘的最大毫秒数（默认 1000 毫秒）。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含本次读取后的活动引擎日志字节总长与增量切片的结果元组。</returns>
    /// <exception cref="ObjectDisposedException">协调器已释放时抛出。</exception>
    public async Task<(long CurrentLogByteLength, string LogDeltaSlice)> AppendEngineAndRecentSessionEntriesAsync(
        ICollection<DiagnosticBundleEntry> entries,
        GodotPerformanceMonitorNode? monitorNode,
        string? logsDirectoryOverride,
        long previousLogByteOffset,
        int maxCurrentLogTailBytes = DefaultMaxCurrentLogTailBytes,
        int maxPreviousLogTailBytes = DefaultMaxPreviousLogTailBytes,
        int maxDeltaLogSliceBytes = DefaultMaxDeltaLogSliceBytes,
        int flushTimeoutMs = 1000,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ObjectDisposedException.ThrowIf(IsDisposed, this);

        // 在进入 ConfigureAwait(false) 之前于调用线程（Godot 主线程）完成 ProjectSettings 路径解析，避免后台线程访问引擎设置单例。
        var resolvedLogsDir = ResolveLogsDirectory(logsDirectoryOverride, _skipEngineLogCollection);
        var monitorLogDir = monitorNode?.LogDirectoryPath;

        if (monitorNode is not null)
        {
            _ = await monitorNode.FlushLogWriterAsync(flushTimeoutMs, cancellationToken).ConfigureAwait(false);
        }

        ObjectDisposedException.ThrowIf(IsDisposed, this);
        AppendEngineLogsResolved(
            entries,
            resolvedLogsDir,
            previousLogByteOffset,
            out var currentLogByteLength,
            out var logDeltaSlice,
            maxCurrentLogTailBytes,
            maxPreviousLogTailBytes,
            maxDeltaLogSliceBytes);
        AppendRecentSessions(entries, maxPreviousLogTailBytes, monitorLogDir);
        return (currentLogByteLength, logDeltaSlice);
    }

    /// <summary>
    ///     同步将给定诊断条目按体积预算打包写出至 <c>diagnostic_bundles/</c>（或自定义输出目录）。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀（如 <c>"diag"</c>）。</param>
    /// <param name="entries">待写入的诊断条目集合。</param>
    /// <param name="exportIndex">本次导出分配的导出序号。</param>
    /// <param name="generatedUtc">本次导出时间戳（用于生成文件名）。</param>
    /// <param name="budgetOptions">可选体积预算策略；为空时默认 512 KiB 预算。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径；为空时默认写入 <c>{RootDirectory}/diagnostic_bundles</c>。</param>
    /// <returns>结构化导出结果。</returns>
    public GodotDiagnosticExportResult ExportBundle(
        string fileNamePrefix,
        IEnumerable<DiagnosticBundleEntry> entries,
        int exportIndex,
        DateTime generatedUtc,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (IsDisposed)
        {
            return new GodotDiagnosticExportResult(Succeeded: false, string.Empty, "Coordinator has been disposed.", 0L, exportIndex);
        }

        try
        {
            var safePrefix = SanitizeFileNamePrefix(fileNamePrefix);
            var targetDir = string.IsNullOrWhiteSpace(outputDirectoryOverride)
                ? Path.Combine(_rootDirectory, "diagnostic_bundles")
                : Path.GetFullPath(outputDirectoryOverride);
            Directory.CreateDirectory(targetDir);

            var stamp = generatedUtc.ToUniversalTime().ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var fileName = string.Create(CultureInfo.InvariantCulture, $"{safePrefix}_{stamp}_e{exportIndex}.zip");
            var zipPath = Path.Combine(targetDir, fileName);
            var bytes = ZipDiagnosticBundleWriter.WriteZipWithBudget(zipPath, entries, budgetOptions);
            return new GodotDiagnosticExportResult(Succeeded: true, zipPath, fileName, bytes, exportIndex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            return new GodotDiagnosticExportResult(Succeeded: false, string.Empty, ex.Message, 0L, exportIndex);
        }
    }

    /// <summary>
    ///     在调用线程（通常为 Godot 主线程）执行只读快照条目构造，随后将 ZIP 压缩落盘移交后台线程池，
    ///     并在完成后通过 <c>Callable.CallDeferred</c> 回到主线程通知 <paramref name="onCompleted" />。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="captureEntries">在调用线程执行的条目采集委托。</param>
    /// <param name="onCompleted">导出完成后在 Godot 主线程执行的回调。</param>
    /// <param name="exportIndex">本次导出分配的导出序号。</param>
    /// <param name="generatedUtc">本次导出时间戳。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    [ExcludeFromCodeCoverage(Justification = "Dispatches completion callback through live Godot Callable.CallDeferred.")]
    public void ExportBundleAsync(
        string fileNamePrefix,
        Func<IReadOnlyList<DiagnosticBundleEntry>> captureEntries,
        Action<GodotDiagnosticExportResult> onCompleted,
        int exportIndex,
        DateTime generatedUtc,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null)
    {
        ArgumentNullException.ThrowIfNull(captureEntries);
        ArgumentNullException.ThrowIfNull(onCompleted);

        if (IsDisposed)
        {
            onCompleted(new GodotDiagnosticExportResult(Succeeded: false, string.Empty, "Coordinator has been disposed.", 0L, exportIndex));
            return;
        }

        IReadOnlyList<DiagnosticBundleEntry> captured;
        try
        {
            captured = captureEntries();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or ObjectDisposedException)
        {
            onCompleted(new GodotDiagnosticExportResult(Succeeded: false, string.Empty, ex.Message, 0L, exportIndex));
            return;
        }

        _ = Task.Run(() =>
        {
            var result = ExportBundle(
                fileNamePrefix,
                captured,
                exportIndex,
                generatedUtc,
                budgetOptions,
                outputDirectoryOverride);
            Callable.From(() => onCompleted(result)).CallDeferred();
        });
    }

    /// <summary>
    ///     一站式同步导出诊断压缩包：自动预留单调导出水位、采集引擎日志增量与历史会话、
    ///     按体积预算写出压缩包并在成功后内部提交水位游标（无需调用方手动维护序号与偏移量）。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀（如 <c>"diag"</c>）。</param>
    /// <param name="extraEntries">可选调用方附加诊断条目。</param>
    /// <param name="monitorNode">可选性能监控节点；提供时同步告警水位与性能日志目录。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径（便于无头测试）。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="generatedUtc">可选导出时间戳；为空时使用当前 UTC 时间。</param>
    /// <returns>结构化导出结果。</returns>
    public GodotDiagnosticExportResult ExportBundleWithWatermark(
        string fileNamePrefix,
        IEnumerable<DiagnosticBundleEntry>? extraEntries = null,
        GodotPerformanceMonitorNode? monitorNode = null,
        string? logsDirectoryOverride = null,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null,
        DateTime? generatedUtc = null)
    {
        return ExportBundleWithWatermark(
            fileNamePrefix,
            _ => extraEntries ?? [],
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            generatedUtc,
            hitchSequenceProvider: null);
    }

    /// <summary>
    ///     一站式同步导出诊断压缩包（支持外部自定义卡顿单调序列号提供器）：
    ///     自动预留水位、采集引擎日志增量与历史会话，并在写出成功后连同自定义卡顿水位一起原子提交。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="extraEntries">可选调用方附加诊断条目。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="generatedUtc">可选导出时间戳；为空时使用当前 UTC 时间。</param>
    /// <param name="hitchSequenceProvider">可选自定义卡顿单调序列号提供器（例如来自独立 <see cref="HitchRingBuffer{TSample}.LatestSequence" />）。</param>
    /// <returns>结构化导出结果。</returns>
    public GodotDiagnosticExportResult ExportBundleWithWatermark(
        string fileNamePrefix,
        IEnumerable<DiagnosticBundleEntry>? extraEntries,
        GodotPerformanceMonitorNode? monitorNode,
        string? logsDirectoryOverride,
        DiagnosticBundleBudgetOptions? budgetOptions,
        string? outputDirectoryOverride,
        DateTime? generatedUtc,
        Func<long>? hitchSequenceProvider)
    {
        return ExportBundleWithWatermark(
            fileNamePrefix,
            _ => extraEntries ?? [],
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            generatedUtc,
            hitchSequenceProvider);
    }

    /// <summary>
    ///     一站式同步导出诊断压缩包（便捷具名参数重载，接受必填外部卡顿单调序列号提供器）。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="hitchSequenceProvider">外部卡顿单调序列号提供器。</param>
    /// <param name="extraEntries">可选调用方附加诊断条目。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="generatedUtc">可选导出时间戳；为空时使用当前 UTC 时间。</param>
    /// <returns>结构化导出结果。</returns>
    public GodotDiagnosticExportResult ExportBundleWithWatermark(
        string fileNamePrefix,
        Func<long> hitchSequenceProvider,
        IEnumerable<DiagnosticBundleEntry>? extraEntries = null,
        GodotPerformanceMonitorNode? monitorNode = null,
        string? logsDirectoryOverride = null,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null,
        DateTime? generatedUtc = null)
    {
        ArgumentNullException.ThrowIfNull(hitchSequenceProvider);
        return ExportBundleWithWatermark(
            fileNamePrefix,
            _ => extraEntries ?? [],
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            generatedUtc,
            hitchSequenceProvider);
    }

    /// <summary>
    ///     一站式同步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目）：
    ///     自动预留水位、采集引擎日志增量与历史会话、按体积预算写出压缩包并在成功后提交水位游标。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="entryFactory">根据上一次已提交水位快照构建附加条目的委托。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="generatedUtc">可选导出时间戳；为空时使用当前 UTC 时间。</param>
    /// <returns>结构化导出结果。</returns>
    public GodotDiagnosticExportResult ExportBundleWithWatermark(
        string fileNamePrefix,
        Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory,
        GodotPerformanceMonitorNode? monitorNode = null,
        string? logsDirectoryOverride = null,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null,
        DateTime? generatedUtc = null)
    {
        return ExportBundleWithWatermark(
            fileNamePrefix,
            entryFactory,
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            generatedUtc,
            hitchSequenceProvider: null);
    }

    /// <summary>
    ///     一站式同步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目与外部卡顿单调序列号提供器）：
    ///     自动预留水位、采集引擎日志增量与历史会话、按体积预算写出压缩包并在成功后提交水位游标。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="entryFactory">根据上一次已提交水位快照构建附加条目的委托。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="generatedUtc">可选导出时间戳；为空时使用当前 UTC 时间。</param>
    /// <param name="hitchSequenceProvider">可选自定义卡顿单调序列号提供器；为空时自动从性能节点读取。</param>
    /// <returns>结构化导出结果。</returns>
    public GodotDiagnosticExportResult ExportBundleWithWatermark(
        string fileNamePrefix,
        Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory,
        GodotPerformanceMonitorNode? monitorNode,
        string? logsDirectoryOverride,
        DiagnosticBundleBudgetOptions? budgetOptions,
        string? outputDirectoryOverride,
        DateTime? generatedUtc,
        Func<long>? hitchSequenceProvider)
    {
        ArgumentNullException.ThrowIfNull(entryFactory);
        if (IsDisposed)
        {
            return new GodotDiagnosticExportResult(Succeeded: false, string.Empty, "Coordinator has been disposed.", 0L, 0);
        }

        var (exportIndex, previousWatermark) = Watermark.ReserveNextExport();
        var stampUtc = (generatedUtc ?? DateTime.UtcNow).ToUniversalTime();
        var deltaEvents = Events.GetSince(previousWatermark.LastExportedEventSequence);
        var (alertSequence, hitchSequence, eventSequence) = CaptureWatermarkSequences(
            previousWatermark,
            monitorNode,
            deltaEvents,
            hitchSequenceProvider);

        List<DiagnosticBundleEntry> entries;
        try
        {
            entries = [.. entryFactory(previousWatermark) ?? []];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or ObjectDisposedException)
        {
            return new GodotDiagnosticExportResult(Succeeded: false, string.Empty, ex.Message, 0L, exportIndex);
        }

        AppendEngineAndRecentSessionEntries(
            entries,
            monitorNode,
            logsDirectoryOverride,
            previousWatermark.LastEngineLogByteOffset,
            out var currentLogByteLength,
            out var logDeltaSlice);
        AppendLogDeltaEntryIfMissing(entries, logDeltaSlice);
        AppendDeltaEventsEntryIfMissing(entries, deltaEvents);
        AppendPerfWarningsEntryIfMissing(entries, monitorNode);

        var result = ExportBundle(fileNamePrefix, entries, exportIndex, stampUtc, budgetOptions, outputDirectoryOverride);
        if (result.Succeeded)
        {
            CommitWatermarkForExportedEntries(
                exportIndex,
                stampUtc,
                previousWatermark,
                alertSequence,
                hitchSequence,
                eventSequence,
                currentLogByteLength,
                entries,
                budgetOptions,
                result.FilePath);
        }

        return result;
    }

    /// <summary>
    ///     一站式异步导出诊断压缩包：自动预留水位、非阻塞刷盘性能日志并采集引擎日志增量、
    ///     在后台线程按体积预算写出压缩包，并在成功后自动提交水位游标。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="extraEntries">可选调用方附加诊断条目。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>结构化导出结果任务。</returns>
    public Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(
        string fileNamePrefix,
        IEnumerable<DiagnosticBundleEntry>? extraEntries = null,
        GodotPerformanceMonitorNode? monitorNode = null,
        string? logsDirectoryOverride = null,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null,
        CancellationToken cancellationToken = default)
    {
        return ExportBundleWithWatermarkAsync(
            fileNamePrefix,
            _ => extraEntries ?? [],
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            hitchSequenceProvider: null,
            cancellationToken);
    }

    /// <summary>
    ///     一站式异步导出诊断压缩包（支持外部自定义卡顿单调序列号提供器）。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="extraEntries">可选调用方附加诊断条目。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="hitchSequenceProvider">可选自定义卡顿单调序列号提供器。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>结构化导出结果任务。</returns>
    public Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(
        string fileNamePrefix,
        IEnumerable<DiagnosticBundleEntry>? extraEntries,
        GodotPerformanceMonitorNode? monitorNode,
        string? logsDirectoryOverride,
        DiagnosticBundleBudgetOptions? budgetOptions,
        string? outputDirectoryOverride,
        Func<long>? hitchSequenceProvider,
        CancellationToken cancellationToken = default)
    {
        return ExportBundleWithWatermarkAsync(
            fileNamePrefix,
            _ => extraEntries ?? [],
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            hitchSequenceProvider,
            cancellationToken);
    }

    /// <summary>
    ///     一站式异步导出诊断压缩包（便捷具名参数重载，接受必填外部卡顿单调序列号提供器）。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="hitchSequenceProvider">外部卡顿单调序列号提供器。</param>
    /// <param name="extraEntries">可选调用方附加诊断条目。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>结构化导出结果任务。</returns>
    public Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(
        string fileNamePrefix,
        Func<long> hitchSequenceProvider,
        IEnumerable<DiagnosticBundleEntry>? extraEntries = null,
        GodotPerformanceMonitorNode? monitorNode = null,
        string? logsDirectoryOverride = null,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hitchSequenceProvider);
        return ExportBundleWithWatermarkAsync(
            fileNamePrefix,
            _ => extraEntries ?? [],
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            hitchSequenceProvider,
            cancellationToken);
    }

    /// <summary>
    ///     一站式异步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目）：
    ///     自动预留水位、非阻塞采集引擎日志增量并在后台线程写出预算压缩包，成功后内部提交水位游标。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="entryFactory">根据上一次已提交水位快照构建附加条目的委托。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>结构化导出结果任务。</returns>
    public Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(
        string fileNamePrefix,
        Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory,
        GodotPerformanceMonitorNode? monitorNode = null,
        string? logsDirectoryOverride = null,
        DiagnosticBundleBudgetOptions? budgetOptions = null,
        string? outputDirectoryOverride = null,
        CancellationToken cancellationToken = default)
    {
        return ExportBundleWithWatermarkAsync(
            fileNamePrefix,
            entryFactory,
            monitorNode,
            logsDirectoryOverride,
            budgetOptions,
            outputDirectoryOverride,
            hitchSequenceProvider: null,
            cancellationToken);
    }

    /// <summary>
    ///     一站式异步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目与外部卡顿单调序列号提供器）：
    ///     自动预留水位、非阻塞采集引擎日志增量并在后台线程写出预算压缩包，成功后内部提交水位游标。
    /// </summary>
    /// <param name="fileNamePrefix">压缩包文件名前缀。</param>
    /// <param name="entryFactory">根据上一次已提交水位快照构建附加条目的委托。</param>
    /// <param name="monitorNode">可选性能监控节点。</param>
    /// <param name="logsDirectoryOverride">可选引擎日志目录覆盖路径。</param>
    /// <param name="budgetOptions">可选体积预算策略。</param>
    /// <param name="outputDirectoryOverride">可选输出目录覆盖路径。</param>
    /// <param name="hitchSequenceProvider">可选自定义卡顿单调序列号提供器。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>结构化导出结果任务。</returns>
    public async Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(
        string fileNamePrefix,
        Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory,
        GodotPerformanceMonitorNode? monitorNode,
        string? logsDirectoryOverride,
        DiagnosticBundleBudgetOptions? budgetOptions,
        string? outputDirectoryOverride,
        Func<long>? hitchSequenceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entryFactory);
        cancellationToken.ThrowIfCancellationRequested();
        if (IsDisposed)
        {
            return new GodotDiagnosticExportResult(Succeeded: false, string.Empty, "Coordinator has been disposed.", 0L, 0);
        }

        var (exportIndex, previousWatermark) = Watermark.ReserveNextExport();
        var stampUtc = DateTime.UtcNow;
        var deltaEvents = Events.GetSince(previousWatermark.LastExportedEventSequence);
        var (alertSequence, hitchSequence, eventSequence) = CaptureWatermarkSequences(
            previousWatermark,
            monitorNode,
            deltaEvents,
            hitchSequenceProvider);

        List<DiagnosticBundleEntry> entries;
        try
        {
            entries = [.. entryFactory(previousWatermark) ?? []];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or ObjectDisposedException)
        {
            return new GodotDiagnosticExportResult(Succeeded: false, string.Empty, ex.Message, 0L, exportIndex);
        }

        var (currentLogByteLength, logDeltaSlice) = await AppendEngineAndRecentSessionEntriesAsync(
            entries,
            monitorNode,
            logsDirectoryOverride,
            previousWatermark.LastEngineLogByteOffset,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        AppendLogDeltaEntryIfMissing(entries, logDeltaSlice);
        AppendDeltaEventsEntryIfMissing(entries, deltaEvents);
        AppendPerfWarningsEntryIfMissing(entries, monitorNode);

        var result = await Task.Run(
            () => ExportBundle(fileNamePrefix, entries, exportIndex, stampUtc, budgetOptions, outputDirectoryOverride),
            cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            CommitWatermarkForExportedEntries(
                exportIndex,
                stampUtc,
                previousWatermark,
                alertSequence,
                hitchSequence,
                eventSequence,
                currentLogByteLength,
                entries,
                budgetOptions,
                result.FilePath);
        }

        return result;
    }

    internal static (long AlertSequence, long HitchSequence, long EventSequence) CaptureWatermarkSequences(
        DiagnosticExportWatermarkSnapshot previousWatermark,
        GodotPerformanceMonitorNode? monitorNode,
        DiagnosticEventEntry[] deltaEvents,
        Func<long>? hitchSequenceProvider = null)
    {
        var alertSequence = previousWatermark.LastExportedAlertSequence;
        var monitorHitchSequence = 0L;
        if (monitorNode is not null)
        {
            var snapshot = monitorNode.Monitor.CaptureSnapshot();
            alertSequence = Math.Max(alertSequence, snapshot.TotalAlertCount);
            if (hitchSequenceProvider is null)
            {
                monitorHitchSequence = Math.Max(ComputeHitchSequence(snapshot), monitorNode.LatestHitchSequence);
            }
        }

        var hitchSequence = ResolveEffectiveHitchSequence(
            previousWatermark.LastExportedHitchSequence,
            monitorHitchSequence,
            hitchSequenceProvider);

        var eventSequence = deltaEvents.Length > 0
            ? Math.Max(previousWatermark.LastExportedEventSequence, deltaEvents[^1].Sequence)
            : previousWatermark.LastExportedEventSequence;
        return (alertSequence, hitchSequence, eventSequence);
    }

    /// <summary>
    ///     解析最终提交到导出水位的卡顿序列号（纯托管可测试辅助）：
    ///     当显式提供 <paramref name="hitchSequenceProvider" /> 时仅采用其返回的序列号（并与历史水位取较大值保持单调），
    ///     绝不与无关的监控告警计数混合，防止跳过外部卡顿环形缓冲区的增量记录。
    /// </summary>
    /// <param name="previousHitchSequence">上次已提交的卡顿序列号水位。</param>
    /// <param name="fallbackMonitorHitchSequence">未提供外部回调时由监控节点推导的卡顿序列号。</param>
    /// <param name="hitchSequenceProvider">可选外部卡顿序列号提供器。</param>
    /// <returns>单调非减的有效卡顿序列号。</returns>
    internal static long ResolveEffectiveHitchSequence(
        long previousHitchSequence,
        long fallbackMonitorHitchSequence,
        Func<long>? hitchSequenceProvider)
    {
        if (hitchSequenceProvider is null)
        {
            return Math.Max(previousHitchSequence, fallbackMonitorHitchSequence);
        }

        try
        {
            return Math.Max(previousHitchSequence, hitchSequenceProvider());
        }
        catch (Exception)
        {
            // 隔离外部卡顿序列号回调异常，避免中断诊断包导出。
            return previousHitchSequence;
        }
    }

    /// <summary>
    ///     从性能快照的帧尖刺与严重卡顿计数指标计算单调递增的卡顿序列号（纯托管可测试辅助）。
    /// </summary>
    /// <param name="snapshot">运行时性能监控快照。</param>
    /// <returns>累计帧卡顿序列号。</returns>
    internal static long ComputeHitchSequence(RuntimePerformanceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var frameSpikes = ReadNonNegativeGaugeCount(snapshot.Gauges, "alerts.frame_spike");
        var severeSpikes = ReadNonNegativeGaugeCount(snapshot.Gauges, "alerts.severe_frame_spike");
        return frameSpikes + severeSpikes;
    }

    private static long ReadNonNegativeGaugeCount(IReadOnlyDictionary<string, double> gauges, string key)
    {
        if (gauges.TryGetValue(key, out var raw) && double.IsFinite(raw) && raw > 0.0)
        {
            return (long)raw;
        }

        return 0L;
    }

    private static void AppendLogDeltaEntryIfMissing(List<DiagnosticBundleEntry> entries, string logDeltaSlice)
    {
        if (string.IsNullOrEmpty(logDeltaSlice) || HasEntryPath(entries, "godot_engine_delta.log"))
        {
            return;
        }

        entries.Add(new DiagnosticBundleEntry("godot_engine_delta.log", logDeltaSlice));
    }

    private static void AppendDeltaEventsEntryIfMissing(
        List<DiagnosticBundleEntry> entries,
        DiagnosticEventEntry[] deltaEvents)
    {
        if (deltaEvents.Length == 0 || HasEntryPath(entries, "diagnostic_events.log"))
        {
            return;
        }

        var sb = new StringBuilder(deltaEvents.Length * 64);
        for (var i = 0; i < deltaEvents.Length; i++)
        {
            var ev = deltaEvents[i];
            sb.Append(CultureInfo.InvariantCulture, $"#{ev.Sequence} [{ev.TimestampUtc:O}] [{ev.Severity}] [{ev.Category}] {ev.Message}\n");
        }

        entries.Add(new DiagnosticBundleEntry("diagnostic_events.log", sb.ToString()));
    }

    private static void AppendPerfWarningsEntryIfMissing(
        List<DiagnosticBundleEntry> entries,
        GodotPerformanceMonitorNode? monitorNode)
    {
        if (monitorNode is null || HasEntryPath(entries, "perf_warnings.log"))
        {
            return;
        }

        var lines = monitorNode.GetBufferedWarningLines();
        if (lines.Count == 0)
        {
            return;
        }

        entries.Add(new DiagnosticBundleEntry("perf_warnings.log", string.Join('\n', lines)));
    }

    private void CommitWatermarkForExportedEntries(
        int exportIndex,
        DateTime stampUtc,
        DiagnosticExportWatermarkSnapshot previousWatermark,
        long alertSequence,
        long hitchSequence,
        long eventSequence,
        long currentLogByteLength,
        List<DiagnosticBundleEntry> plannedEntries,
        DiagnosticBundleBudgetOptions? budgetOptions,
        string archivePath)
    {
        var committedAlertSequence = alertSequence;
        var committedHitchSequence = hitchSequence;
        var committedEventSequence = eventSequence;
        var committedLogOffset = currentLogByteLength;

        // 即使未显式传入 budgetOptions，ZipDiagnosticBundleWriter 仍会应用默认 512 KiB 体积预算，
        // 因此始终校验最终归档中的条目长度，在条目被裁剪或丢弃时精确回退对应水位。
        _ = budgetOptions;
        if (!string.IsNullOrWhiteSpace(archivePath) && File.Exists(archivePath))
        {
            var exportedLengths = ReadArchiveEntryLengths(archivePath);
            var engineLogPreserved =
                WasEntryPreservedUntrimmed(plannedEntries, exportedLengths, "godot_engine_delta.log") &&
                WasEntryPreservedUntrimmed(plannedEntries, exportedLengths, "godot_engine.log");
            if (committedLogOffset > previousWatermark.LastEngineLogByteOffset && !engineLogPreserved)
            {
                committedLogOffset = previousWatermark.LastEngineLogByteOffset;
            }

            if (committedEventSequence > previousWatermark.LastExportedEventSequence &&
                !WasEntryPreservedUntrimmed(plannedEntries, exportedLengths, "diagnostic_events.log"))
            {
                committedEventSequence = previousWatermark.LastExportedEventSequence;
            }

            if ((committedAlertSequence > previousWatermark.LastExportedAlertSequence ||
                 committedHitchSequence > previousWatermark.LastExportedHitchSequence) &&
                HasEntryPath(plannedEntries, "perf_warnings.log") &&
                !WasEntryPreservedUntrimmed(plannedEntries, exportedLengths, "perf_warnings.log"))
            {
                committedAlertSequence = previousWatermark.LastExportedAlertSequence;
                committedHitchSequence = previousWatermark.LastExportedHitchSequence;
            }
        }

        _ = Watermark.Commit(
            exportIndex,
            stampUtc,
            committedAlertSequence,
            committedHitchSequence,
            committedEventSequence,
            committedLogOffset);
    }

    private static Dictionary<string, long> ReadArchiveEntryLengths(string archivePath)
    {
        var lengths = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var entry in archive.Entries)
        {
            lengths[entry.FullName] = entry.Length;
        }

        return lengths;
    }

    private static bool WasEntryPreservedUntrimmed(
        List<DiagnosticBundleEntry> plannedEntries,
        Dictionary<string, long> exportedLengths,
        string targetPath)
    {
        var normalizedTarget = ZipDiagnosticBundleWriter.NormalizeEntryPath(targetPath);
        for (var i = 0; i < plannedEntries.Count; i++)
        {
            if (TryNormalizeEntryPath(plannedEntries[i].EntryPath, out var normalized) &&
                string.Equals(normalized, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                var expectedBytes = Encoding.UTF8.GetByteCount(plannedEntries[i].Content ?? string.Empty);
                return exportedLengths.TryGetValue(normalizedTarget, out var actualBytes) &&
                       actualBytes >= expectedBytes;
            }
        }

        return true;
    }

    private static bool HasEntryPath(List<DiagnosticBundleEntry> entries, string targetPath)
    {
        var normalizedTarget = ZipDiagnosticBundleWriter.NormalizeEntryPath(targetPath);
        foreach (var entry in entries)
        {
            if (TryNormalizeEntryPath(entry.EntryPath, out var normalized) &&
                string.Equals(normalized, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryNormalizeEntryPath(string? entryPath, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(entryPath))
        {
            normalized = string.Empty;
            return false;
        }

        try
        {
            normalized = ZipDiagnosticBundleWriter.NormalizeEntryPath(entryPath);
            return true;
        }
        catch (ArgumentException)
        {
            normalized = string.Empty;
            return false;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        DetachAllCrashHandlers();
        _journal.Dispose();
    }

    private static void AppendEngineLogs(
        ICollection<DiagnosticBundleEntry> entries,
        string? logsDirectoryOverride,
        bool skipDefaultEngineLogs,
        long previousByteOffset,
        out long currentByteLength,
        out string deltaSlice,
        int maxCurrentLogTailBytes,
        int maxPreviousLogTailBytes,
        int maxDeltaLogSliceBytes)
    {
        var resolvedLogsDir = ResolveLogsDirectory(logsDirectoryOverride, skipDefaultEngineLogs);
        AppendEngineLogsResolved(
            entries,
            resolvedLogsDir,
            previousByteOffset,
            out currentByteLength,
            out deltaSlice,
            maxCurrentLogTailBytes,
            maxPreviousLogTailBytes,
            maxDeltaLogSliceBytes);
    }

    private static void AppendEngineLogsResolved(
        ICollection<DiagnosticBundleEntry> entries,
        string? resolvedLogsDir,
        long previousByteOffset,
        out long currentByteLength,
        out string deltaSlice,
        int maxCurrentLogTailBytes,
        int maxPreviousLogTailBytes,
        int maxDeltaLogSliceBytes)
    {
        currentByteLength = Math.Max(0L, previousByteOffset);
        deltaSlice = string.Empty;

        if (string.IsNullOrWhiteSpace(resolvedLogsDir))
        {
            return;
        }

        var (currentLog, previousLog) = GodotEngineLogCollector.CollectFromDirectory(
            resolvedLogsDir,
            Math.Max(1024, maxCurrentLogTailBytes),
            sanitize: true);

        if (currentLog is not null && !string.IsNullOrEmpty(currentLog.Content))
        {
            entries.Add(new DiagnosticBundleEntry("godot_engine.log", currentLog.Content));
        }

        deltaSlice = GodotEngineLogCollector.ReadSliceSince(
            resolvedLogsDir,
            previousByteOffset,
            out currentByteLength,
            Math.Max(1024, maxDeltaLogSliceBytes),
            sanitize: true);

        if (previousLog is not null && !string.IsNullOrEmpty(previousLog.Content))
        {
            var trimmedPrevious = TrimUtf8Tail(previousLog.Content, Math.Max(1024, maxPreviousLogTailBytes));
            entries.Add(new DiagnosticBundleEntry("recent_sessions/godot_previous.log", trimmedPrevious));
        }
    }

    private void AppendRecentSessions(
        ICollection<DiagnosticBundleEntry> entries,
        int maxPreviousLogTailBytes,
        string? perfLogsDirectoryOverride)
    {
        if (_maxExportedRecentSessions <= 0)
        {
            return;
        }

        var perfLogsDirectory = ResolvePerfLogsDirectory(perfLogsDirectoryOverride);
        var recentSessions = _journal.EnumerateRecentSessions(_maxExportedRecentSessions, excludeCurrent: true);
        for (var i = 0; i < recentSessions.Count; i++)
        {
            var session = recentSessions[i];
            var sid = session.Metadata.SessionId;
            foreach (var (artifactName, artifactContent) in session.Artifacts)
            {
                var sanitized = DiagnosticTextSanitizer.SanitizePathAndSecrets(artifactContent);
                entries.Add(new DiagnosticBundleEntry($"recent_sessions/{sid}/{artifactName}", sanitized));
            }

            var perfLog = TryReadSessionPerfWarnings(perfLogsDirectory, sid, maxPreviousLogTailBytes);
            if (!string.IsNullOrEmpty(perfLog))
            {
                entries.Add(new DiagnosticBundleEntry($"recent_sessions/{sid}/perf_warnings.log", perfLog));
            }
        }
    }

    /// <summary>
    ///     将监控节点配置的性能告警日志目录与协调器默认目录统一规范化。
    /// </summary>
    /// <param name="perfLogsDirectoryOverride">监控节点可选自定义日志目录。</param>
    /// <returns>规范化后的性能告警日志目录物理路径。</returns>
    internal string ResolvePerfLogsDirectory(string? perfLogsDirectoryOverride)
    {
        return string.IsNullOrWhiteSpace(perfLogsDirectoryOverride)
            ? PerfLogsDirectory
            : Path.GetFullPath(perfLogsDirectoryOverride);
    }

    private static string? TryReadSessionPerfWarnings(string perfLogsDirectory, string sessionId, int maxBytes)
    {
        var safeSessionId = GodotPerformanceMonitorNode.SanitizeSessionId(sessionId);
        var path = Path.Combine(perfLogsDirectory, $"perf_session_{safeSessionId}.log");
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return DiagnosticTextSanitizer.ReadUtf8Tail(path, Math.Max(1024, maxBytes), sanitize: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    ///     解析本次采集应使用的引擎日志目录；优先使用显式覆盖路径，其次在未跳过采集时解析 Godot 文件日志配置目录或默认 <c>user://logs</c>。
    /// </summary>
    /// <param name="logsDirectoryOverride">显式覆盖的引擎日志目录。</param>
    /// <param name="skipDefaultEngineLogs">是否跳过默认引擎日志目录采集。</param>
    /// <returns>解析后的日志目录物理路径；跳过采集时返回 <see langword="null" />。</returns>
    internal static string? ResolveLogsDirectory(string? logsDirectoryOverride, bool skipDefaultEngineLogs)
    {
        if (!string.IsNullOrWhiteSpace(logsDirectoryOverride))
        {
            return Path.GetFullPath(logsDirectoryOverride);
        }

        if (skipDefaultEngineLogs)
        {
            return null;
        }

        return GlobalizeDefaultLogsDirectory();
    }

    [ExcludeFromCodeCoverage(Justification = "Calls live Godot ProjectSettings.GlobalizePath.")]
    private static string GlobalizeDefaultLogsDirectory()
    {
        const string logPathSetting = "debug/file_logging/log_path";
        if (ProjectSettings.HasSetting(logPathSetting))
        {
            var configured = ProjectSettings.GetSetting(logPathSetting).AsString();
            if (!string.IsNullOrWhiteSpace(configured))
            {
                var globalizedLogFile = ProjectSettings.GlobalizePath(configured);
                var configuredDir = Path.GetDirectoryName(globalizedLogFile);
                if (!string.IsNullOrWhiteSpace(configuredDir))
                {
                    return configuredDir;
                }
            }
        }

        return ProjectSettings.GlobalizePath("user://logs");
    }

    private static string TrimUtf8Tail(string text, int maxBytes)
    {
        if (Encoding.UTF8.GetByteCount(text) <= maxBytes)
        {
            return text;
        }

        var bytes = Encoding.UTF8.GetBytes(text);
        var start = Math.Max(0, bytes.Length - maxBytes);
        while (start < bytes.Length && (bytes[start] & 0xC0) == 0x80)
        {
            start++;
        }

        return Encoding.UTF8.GetString(bytes, start, bytes.Length - start);
    }

    private static string SanitizeFileNamePrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return "diag";
        }

        var trimmed = prefix.Trim();
        var sb = new StringBuilder(trimmed.Length);
        for (var i = 0; i < trimmed.Length; i++)
        {
            var ch = trimmed[i];
            sb.Append(char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' ? ch : '_');
        }

        var sanitized = sb.ToString().Trim('_');
        return string.IsNullOrEmpty(sanitized) ? "diag" : sanitized;
    }
}
