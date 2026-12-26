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
public sealed class GodotDiagnosticsCoordinator : IDisposable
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
    private readonly ZipDiagnosticBundleWriter _zipWriter = new();
    private bool _disposed;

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
        if (_disposed)
        {
            return false;
        }

        try
        {
            _ = _journal.WriteArtifact(relativeFileName, content);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>写入崩溃报告并同步向结构化诊断事件缓冲记录一条 Fatal 事件。</summary>
    /// <param name="exception">未捕获异常对象。</param>
    /// <param name="contextSummary">可选上下文描述。</param>
    /// <returns>成功落盘返回 <see langword="true" />。</returns>
    public bool WriteCrashReport(Exception? exception, string? contextSummary = null)
    {
        if (exception is not null)
        {
            RecordEvent("Crash", "Fatal", $"{contextSummary ?? "unhandled"}: {exception.GetType().Name}: {exception.Message}");
        }

        return _journal.WriteCrashReport(exception, contextSummary);
    }

    /// <summary>标记当前会话为正常退出，避免下次启动误判为异常崩溃。</summary>
    public void MarkCleanShutdown() => _journal.MarkCleanShutdown();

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
    /// </summary>
    /// <param name="entries">待追加条目的列表。</param>
    /// <param name="monitorNode">可选性能监控节点；提供时在采集前先刷盘会话告警日志。</param>
    /// <param name="logsDirectoryOverride">可选 Godot 引擎日志目录覆盖路径（便于无引擎单元测试）。</param>
    /// <param name="previousLogByteOffset">上次导出记录的活动引擎日志字节偏移。</param>
    /// <param name="currentLogByteLength">输出本次读取后的活动引擎日志字节总长。</param>
    /// <param name="logDeltaSlice">输出本次新增的脱敏引擎日志切片。</param>
    /// <param name="maxCurrentLogTailBytes">当前活动日志最大尾部字节数（默认 256 KiB）。</param>
    /// <param name="maxPreviousLogTailBytes">前一次轮转日志及历史会话日志最大尾部字节数（默认 128 KiB）。</param>
    /// <param name="maxDeltaLogSliceBytes">本次增量引擎日志切片最大字节数（默认 64 KiB）。</param>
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
        monitorNode?.FlushLogWriter();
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
        AppendRecentSessions(entries, maxPreviousLogTailBytes);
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
            var bytes = _zipWriter.WriteZipWithBudget(zipPath, entries, budgetOptions);
            return new GodotDiagnosticExportResult(Succeeded: true, zipPath, fileName, bytes, exportIndex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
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

        IReadOnlyList<DiagnosticBundleEntry> captured;
        try
        {
            captured = captureEntries();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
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

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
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
        currentByteLength = Math.Max(0L, previousByteOffset);
        deltaSlice = string.Empty;

        var resolvedLogsDir = ResolveLogsDirectory(logsDirectoryOverride, skipDefaultEngineLogs);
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
            deltaSlice = GodotEngineLogCollector.ReadSliceSince(
                resolvedLogsDir,
                previousByteOffset,
                out currentByteLength,
                Math.Max(1024, maxDeltaLogSliceBytes),
                sanitize: true);
        }

        if (previousLog is not null && !string.IsNullOrEmpty(previousLog.Content))
        {
            var trimmedPrevious = TrimUtf8Tail(previousLog.Content, Math.Max(1024, maxPreviousLogTailBytes));
            entries.Add(new DiagnosticBundleEntry("recent_sessions/godot_previous.log", trimmedPrevious));
        }
    }

    private void AppendRecentSessions(ICollection<DiagnosticBundleEntry> entries, int maxPreviousLogTailBytes)
    {
        if (_maxExportedRecentSessions <= 0)
        {
            return;
        }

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

            var perfLog = TryReadSessionPerfWarnings(sid, maxPreviousLogTailBytes);
            if (!string.IsNullOrEmpty(perfLog))
            {
                entries.Add(new DiagnosticBundleEntry($"recent_sessions/{sid}/perf_warnings.log", perfLog));
            }
        }
    }

    private string? TryReadSessionPerfWarnings(string sessionId, int maxBytes)
    {
        var path = Path.Combine(_rootDirectory, "perf_logs", $"perf_session_{sessionId}.log");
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

    private static string? ResolveLogsDirectory(string? logsDirectoryOverride, bool skipDefaultEngineLogs)
    {
        if (!string.IsNullOrWhiteSpace(logsDirectoryOverride))
        {
            return logsDirectoryOverride;
        }

        if (skipDefaultEngineLogs)
        {
            return null;
        }

        return GlobalizeDefaultLogsDirectory();
    }

    [ExcludeFromCodeCoverage(Justification = "Calls live Godot ProjectSettings.GlobalizePath.")]
    private static string GlobalizeDefaultLogsDirectory() => ProjectSettings.GlobalizePath("user://logs");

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
