// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     跨会话持久化诊断日志器：
///     在 <c>&lt;rootDir&gt;/sessions/&lt;SessionId&gt;/</c> 目录结构下原子管理会话元数据、
///     崩溃报告、滚动保留策略与上次异常退出检测，所有文件统一以无 BOM 的 UTF-8 编码落盘。
/// </summary>
/// <remarks>
///     线程安全与多实例契约：所有公开方法均可跨线程安全调用（内部通过互斥锁保护元数据更新与原子替换写入）；
///     每个活动会话在调用 <see cref="StartSession" /> 时持有专属锁文件（<c>.active.lock</c>），
///     因此共享同一诊断根目录的多个并发实例不会将彼此的活动会话误判为异常退出或提前清理。
///     正常退出前应调用 <see cref="MarkCleanShutdown" />，并在实例生命周期结束时调用 <see cref="Dispose" /> 释放活动锁；
///     <see cref="WriteCrashReport" /> 捕获格式化、脱敏、序列化与文件系统等非致命异常，保证永不向外抛出，适合在未处理异常处理器或退出钩子中直接调用。
/// </remarks>
public sealed class DiagnosticSessionJournal : IDisposable
{
    /// <summary>
    ///     默认保留的最近会话目录数量上限。
    /// </summary>
    public const int DefaultMaxRetainedSessions = 5;

    /// <summary>
    ///     会话元数据文件名。
    /// </summary>
    public const string MetadataFileName = "meta.json";

    /// <summary>
    ///     崩溃留痕报告文件名。
    /// </summary>
    public const string CrashReportFileName = "crash_report.json";

    private const string ActiveLockFileName = ".active.lock";
    private const int MaxCrashSummaryLength = 512;
    private const int DefaultArtifactReadLimitBytes = 256 * 1024;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif

    private DiagnosticSessionMetadata? _metadata;
    private DiagnosticSessionMetadata? _previousUncleanSession;
    private FileStream? _activeLockStream;

    /// <summary>
    ///     初始化跨会话诊断日志器。
    /// </summary>
    /// <param name="rootDirectory">诊断数据根目录；会话子目录位于其 <c>sessions/</c> 下。</param>
    /// <param name="maxRetainedSessions">最多保留的历史会话目录数量（范围 1..100，默认 5）。</param>
    /// <param name="sessionId">可选的显式会话标识符；为空时按 <c>yyyyMMdd_HHmmss_&lt;4hex&gt;</c> 格式自动生成。</param>
    /// <param name="startedUtc">可选的会话启动 UTC 时间；为空时取当前 UTC 时间。</param>
    /// <exception cref="ArgumentException">当 <paramref name="rootDirectory" /> 为空或显式 <paramref name="sessionId" /> 包含非法字符时抛出。</exception>
    public DiagnosticSessionJournal(
        string rootDirectory,
        int maxRetainedSessions = DefaultMaxRetainedSessions,
        string? sessionId = null,
        DateTime? startedUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        RootDirectory = Path.GetFullPath(rootDirectory);
        SessionsRootDirectory = Path.Combine(RootDirectory, "sessions");
        MaxRetainedSessions = Math.Clamp(maxRetainedSessions, 1, 100);
        StartedUtc = startedUtc.HasValue ? EnsureUtc(startedUtc.Value) : DateTime.UtcNow;
        SessionId = sessionId is null ? GenerateSessionId(StartedUtc) : ValidateSessionId(sessionId);
        SessionDirectory = Path.Combine(SessionsRootDirectory, SessionId);
    }

    /// <summary>
    ///     获取诊断根目录的完整规范路径。
    /// </summary>
    public string RootDirectory
    {
        get;
    }

    /// <summary>
    ///     获取所有会话目录所在的 <c>sessions</c> 目录完整路径。
    /// </summary>
    public string SessionsRootDirectory
    {
        get;
    }

    /// <summary>
    ///     获取当前会话标识符。
    /// </summary>
    public string SessionId
    {
        get;
    }

    /// <summary>
    ///     获取当前会话目录的完整路径。
    /// </summary>
    public string SessionDirectory
    {
        get;
    }

    /// <summary>
    ///     获取当前会话启动 UTC 时间。
    /// </summary>
    public DateTime StartedUtc
    {
        get;
    }

    /// <summary>
    ///     获取最多保留的会话目录数量上限。
    /// </summary>
    public int MaxRetainedSessions
    {
        get;
    }

    /// <summary>
    ///     获取启动当前会话时检测到的最近一次异常退出会话元数据；若所有历史会话均正常退出则为 <see langword="null" />。
    /// </summary>
    public DiagnosticSessionMetadata? PreviousUncleanSession
    {
        get
        {
            lock (_sync)
            {
                return _previousUncleanSession;
            }
        }
    }

    /// <summary>
    ///     获取当前会话最新落盘的元数据快照；在调用 <see cref="StartSession" /> 之前可能为 <see langword="null" />。
    /// </summary>
    public DiagnosticSessionMetadata? CurrentMetadata
    {
        get
        {
            lock (_sync)
            {
                return _metadata;
            }
        }
    }

    /// <summary>
    ///     按 <c>yyyyMMdd_HHmmss_&lt;4hex&gt;</c> 约定生成新的会话标识符。
    /// </summary>
    /// <param name="utcNow">可选的 UTC 时间戳；为空时取当前 UTC 时间。</param>
    /// <returns>格式规范且文件系统安全的会话标识符。</returns>
    public static string GenerateSessionId(DateTime? utcNow = null)
    {
        var timestamp = utcNow.HasValue ? EnsureUtc(utcNow.Value) : DateTime.UtcNow;
        Span<byte> randomBytes = stackalloc byte[2];
        RandomNumberGenerator.Fill(randomBytes);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{timestamp:yyyyMMdd_HHmmss}_{randomBytes[0]:x2}{randomBytes[1]:x2}");
    }

    /// <summary>
    ///     启动当前诊断会话：创建会话目录并持有活动锁、按保留上限裁剪最旧非活动会话、原子写入初始 <c>meta.json</c>，
    ///     并返回最近一次未正常退出的历史非活动会话元数据。
    /// </summary>
    /// <param name="appVersion">当前应用版本号文本。</param>
    /// <returns>最近一次 <see cref="DiagnosticSessionMetadata.CleanShutdown" /> 为 <see langword="false" /> 且当前未处于活动状态的历史会话元数据；若无则返回 <see langword="null" />。</returns>
    public DiagnosticSessionMetadata? StartSession(string appVersion)
    {
        lock (_sync)
        {
            Directory.CreateDirectory(SessionsRootDirectory);
            Directory.CreateDirectory(SessionDirectory);
            AcquireActiveLockLocked();

            var priorSessions = ScanPriorSessionsLocked();
            var previousUnclean = FindMostRecentUncleanSession(priorSessions);
            PruneOldSessionsLocked(priorSessions);

            var safeVersion = SanitizeSingleLineVersion(appVersion);
            var candidate = new DiagnosticSessionMetadata(
                SessionId,
                safeVersion,
                StartedUtc,
                EndedUtc: null,
                CleanShutdown: false,
                CrashDetected: false,
                CrashSummary: null);

            WriteMetadataLocked(candidate);
            _metadata = candidate;
            _previousUncleanSession = previousUnclean;
            return _previousUncleanSession;
        }
    }

    /// <summary>
    ///     校验相对路径安全性后，将文本产物以无 BOM UTF-8 编码原子写入当前会话目录。
    /// </summary>
    /// <param name="relativeFileName">相对于当前会话目录的文件名或安全相对路径。</param>
    /// <param name="content">待写入的文本内容。</param>
    /// <returns>实际写入的目标文件完整路径。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="relativeFileName" /> 为空、绝对路径或包含目录穿越段时抛出。</exception>
    public string WriteArtifact(string relativeFileName, string content)
    {
        var targetPath = ResolveSafeArtifactPath(relativeFileName);
        lock (_sync)
        {
            Directory.CreateDirectory(SessionDirectory);
            WriteTextAtomically(targetPath, content ?? string.Empty);
            return targetPath;
        }
    }

    /// <summary>
    ///     线程安全地将异常详情脱敏后原子写入 <c>crash_report.json</c>，并同步更新 <c>meta.json</c> 的崩溃标记；
    ///     该方法捕获格式化、脱敏、序列化与 I/O 等所有非致命异常，永不向外抛出。
    /// </summary>
    /// <param name="exception">捕获到的异常实例。</param>
    /// <param name="contextSummary">可选的上下文摘要文本，落盘前会自动脱敏。</param>
    /// <returns>成功落盘返回 <see langword="true" />；发生错误或参数为空时返回 <see langword="false" />。</returns>
    public bool WriteCrashReport(Exception? exception, string? contextSummary = null)
    {
        if (exception is null)
        {
            return false;
        }

        try
        {
            lock (_sync)
            {
                var occurredUtc = DateTime.UtcNow;
                var exceptionType = DiagnosticTextSanitizer.SanitizePathAndSecrets(
                    exception.GetType().FullName ?? exception.GetType().Name);
                var message = DiagnosticTextSanitizer.SanitizePathAndSecrets(exception.Message);
                var stackTrace = DiagnosticTextSanitizer.SanitizePathAndSecrets(exception.ToString());
                var sanitizedContext = contextSummary is null
                    ? null
                    : DiagnosticTextSanitizer.SanitizePathAndSecrets(contextSummary);
                var crashSummary = BuildCrashSummary(exceptionType, message);

                var report = new DiagnosticCrashReport(
                    occurredUtc,
                    SessionId,
                    exceptionType,
                    message,
                    stackTrace,
                    sanitizedContext);

                Directory.CreateDirectory(SessionDirectory);
                var reportJson = JsonSerializer.Serialize(
                    report,
                    DiagnosticSessionJournalJsonContext.Default.DiagnosticCrashReport);
                WriteTextAtomically(Path.Combine(SessionDirectory, CrashReportFileName), reportJson);

                var nextMetadata = _metadata is null
                    ? new DiagnosticSessionMetadata(
                        SessionId,
                        "unknown",
                        StartedUtc,
                        EndedUtc: null,
                        CleanShutdown: false,
                        CrashDetected: true,
                        CrashSummary: crashSummary)
                    : _metadata with
                    {
                        CrashDetected = true,
                        CrashSummary = crashSummary,
                    };

                WriteMetadataLocked(nextMetadata);
                _metadata = nextMetadata;
                return true;
            }
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    ///     线程安全地将当前会话标记为正常退出，原子更新 <c>meta.json</c> 的退出时间与状态，并释放当前会话活动锁。
    /// </summary>
    public void MarkCleanShutdown()
    {
        try
        {
            lock (_sync)
            {
                var endedUtc = DateTime.UtcNow;
                var nextMetadata = _metadata is null
                    ? new DiagnosticSessionMetadata(
                        SessionId,
                        "unknown",
                        StartedUtc,
                        endedUtc,
                        CleanShutdown: true,
                        CrashDetected: false,
                        CrashSummary: null)
                    : _metadata with
                    {
                        CleanShutdown = true,
                        EndedUtc = endedUtc,
                    };

                Directory.CreateDirectory(SessionDirectory);
                WriteMetadataLocked(nextMetadata);
                _metadata = nextMetadata;
                ReleaseActiveLockLocked();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 退出落盘阶段忽略非致命文件系统异常，避免阻断进程优雅关闭。
        }
    }

    /// <summary>
    ///     释放当前会话持有的活动锁文件句柄（幂等）。不会主动将未调用 <see cref="MarkCleanShutdown" /> 的会话标记为正常退出。
    /// </summary>
    public void Dispose()
    {
        lock (_sync)
        {
            ReleaseActiveLockLocked();
        }
    }

    /// <summary>
    ///     按时间从新到旧枚举最近的诊断会话快照，并自动剥离产物文本中的 UTF-8 BOM。
    /// </summary>
    /// <param name="maxCount">最多返回的会话快照数量（默认 2）。</param>
    /// <param name="excludeCurrent">是否排除当前正在运行的会话（默认 <see langword="true" />）。</param>
    /// <returns>按启动时间降序排列的只读会话快照列表。</returns>
    public IReadOnlyList<DiagnosticSessionSnapshot> EnumerateRecentSessions(int maxCount = 2, bool excludeCurrent = true)
    {
        if (maxCount <= 0)
        {
            return [];
        }

        lock (_sync)
        {
            if (!Directory.Exists(SessionsRootDirectory))
            {
                return [];
            }

            var candidates = new List<(DiagnosticSessionMetadata Metadata, string Directory)>();
            foreach (var dir in Directory.GetDirectories(SessionsRootDirectory))
            {
                var dirName = Path.GetFileName(dir);
                if (excludeCurrent && string.Equals(dirName, SessionId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var metadata = TryReadMetadata(dir);
                if (metadata is not null)
                {
                    candidates.Add((metadata, dir));
                }
            }

            candidates.Sort(static (left, right) => CompareSessionsNewestFirst(left.Metadata, right.Metadata));

            var take = Math.Min(maxCount, candidates.Count);
            var snapshots = new List<DiagnosticSessionSnapshot>(take);
            for (var i = 0; i < take; i++)
            {
                var (metadata, dir) = candidates[i];
                snapshots.Add(new DiagnosticSessionSnapshot(metadata, dir, ReadSessionArtifacts(dir)));
            }

            return snapshots;
        }
    }

    private List<(string Directory, DiagnosticSessionMetadata? Metadata, DateTime SortUtc, bool IsActive)> ScanPriorSessionsLocked()
    {
        var prior = new List<(string Directory, DiagnosticSessionMetadata? Metadata, DateTime SortUtc, bool IsActive)>();
        if (!Directory.Exists(SessionsRootDirectory))
        {
            return prior;
        }

        foreach (var dir in Directory.GetDirectories(SessionsRootDirectory))
        {
            var dirName = Path.GetFileName(dir);
            if (string.Equals(dirName, SessionId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var isActive = IsSessionActive(dir);
            var metadata = TryReadMetadata(dir);
            var sortUtc = metadata?.StartedUtc ?? GetDirectoryTimestampUtc(dir);
            prior.Add((dir, metadata, sortUtc, isActive));
        }

        return prior;
    }

    private static DiagnosticSessionMetadata? FindMostRecentUncleanSession(
        List<(string Directory, DiagnosticSessionMetadata? Metadata, DateTime SortUtc, bool IsActive)> priorSessions)
    {
        DiagnosticSessionMetadata? latestUnclean = null;
        for (var i = 0; i < priorSessions.Count; i++)
        {
            if (priorSessions[i].IsActive)
            {
                continue;
            }

            var metadata = priorSessions[i].Metadata;
            if (metadata is null || metadata.CleanShutdown)
            {
                continue;
            }

            if (latestUnclean is null || CompareSessionsNewestFirst(metadata, latestUnclean) < 0)
            {
                latestUnclean = metadata;
            }
        }

        return latestUnclean;
    }

    private void PruneOldSessionsLocked(
        List<(string Directory, DiagnosticSessionMetadata? Metadata, DateTime SortUtc, bool IsActive)> priorSessions)
    {
        var maxPriorToKeep = Math.Max(0, MaxRetainedSessions - 1);
        if (priorSessions.Count <= maxPriorToKeep)
        {
            return;
        }

        // 按时间从旧到新排序，优先淘汰最早的非活动历史会话目录，绝不删除其他并发实例持有的活动会话。
        priorSessions.Sort(static (left, right) =>
        {
            var timeCmp = left.SortUtc.CompareTo(right.SortUtc);
            return timeCmp != 0
                ? timeCmp
                : StringComparer.Ordinal.Compare(Path.GetFileName(left.Directory), Path.GetFileName(right.Directory));
        });

        var remainingToRemove = priorSessions.Count - maxPriorToKeep;
        for (var i = 0; i < priorSessions.Count && remainingToRemove > 0; i++)
        {
            if (priorSessions[i].IsActive)
            {
                continue;
            }

            try
            {
                Directory.Delete(priorSessions[i].Directory, recursive: true);
                remainingToRemove--;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 忽略个别被占用历史目录的清理失败，避免阻断新会话启动。
            }
        }
    }

    private void AcquireActiveLockLocked()
    {
        if (_activeLockStream is not null)
        {
            return;
        }

        var lockPath = Path.Combine(SessionDirectory, ActiveLockFileName);
        try
        {
            _activeLockStream = new FileStream(
                lockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 极端权限受限场景下回退为无锁模式，不阻断主会话创建。
        }
    }

    private void ReleaseActiveLockLocked()
    {
        if (_activeLockStream is null)
        {
            return;
        }

        var lockPath = _activeLockStream.Name;
        try
        {
            _activeLockStream.Dispose();
        }
        catch (IOException)
        {
            // 忽略关闭锁文件句柄时的非致命异常。
        }
        finally
        {
            _activeLockStream = null;
        }

        try
        {
            if (File.Exists(lockPath))
            {
                File.Delete(lockPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 忽略锁文件清理异常，后续启动仍可通过独占探测识别已释放锁。
        }
    }

    private static bool IsSessionActive(string sessionDirectory)
    {
        var lockPath = Path.Combine(sessionDirectory, ActiveLockFileName);
        if (!File.Exists(lockPath))
        {
            return false;
        }

        try
        {
            using var probe = new FileStream(
                lockPath,
                FileMode.Open,
                FileAccess.ReadWrite,
                FileShare.None);
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private void WriteMetadataLocked(DiagnosticSessionMetadata metadata)
    {
        var json = JsonSerializer.Serialize(
            metadata,
            DiagnosticSessionJournalJsonContext.Default.DiagnosticSessionMetadata);
        WriteTextAtomically(Path.Combine(SessionDirectory, MetadataFileName), json);
    }

    private string ResolveSafeArtifactPath(string relativeFileName)
    {
        var normalized = ZipDiagnosticBundleWriter.NormalizeEntryPath(relativeFileName);
        var fullSessionRoot = Path.GetFullPath(SessionDirectory);
        var combined = Path.GetFullPath(Path.Combine(fullSessionRoot, normalized.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = fullSessionRoot.EndsWith(Path.DirectorySeparatorChar)
            ? fullSessionRoot
            : fullSessionRoot + Path.DirectorySeparatorChar;
        if (!combined.StartsWith(rootPrefix, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Diagnostic artifact path escapes session directory: '{relativeFileName}'.", nameof(relativeFileName));
        }

        return combined;
    }

    private static void WriteTextAtomically(string targetPath, string content)
    {
        var parentDir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(parentDir))
        {
            Directory.CreateDirectory(parentDir);
        }

        var tempPath = targetPath + ".tmp_" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(tempPath, content, Utf8NoBom);
            File.Move(tempPath, targetPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (IOException)
                {
                    // 忽略临时文件清理异常，避免掩盖主错误。
                }
            }
        }
    }

    private static DiagnosticSessionMetadata? TryReadMetadata(string sessionDirectory)
    {
        var metaPath = Path.Combine(sessionDirectory, MetadataFileName);
        if (!File.Exists(metaPath))
        {
            return null;
        }

        try
        {
            var raw = DiagnosticTextSanitizer.ReadUtf8Tail(metaPath, DefaultArtifactReadLimitBytes, sanitize: false);
            return JsonSerializer.Deserialize(raw, DiagnosticSessionJournalJsonContext.Default.DiagnosticSessionMetadata);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static Dictionary<string, string> ReadSessionArtifacts(string sessionDirectory)
    {
        var artifacts = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            var files = Directory.GetFiles(sessionDirectory, "*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                if (fileName.Contains(".tmp_", StringComparison.Ordinal) ||
                    string.Equals(fileName, ActiveLockFileName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var relative = Path.GetRelativePath(sessionDirectory, file).Replace('\\', '/');
                try
                {
                    artifacts[relative] = DiagnosticTextSanitizer.ReadUtf8Tail(
                        file,
                        DefaultArtifactReadLimitBytes,
                        sanitize: false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // 跳过读取瞬间不可访问的单个产物文件。
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 忽略目录枚举异常并返回已收集到的产物。
        }

        return artifacts;
    }

    private static int CompareSessionsNewestFirst(DiagnosticSessionMetadata left, DiagnosticSessionMetadata right)
    {
        var timeCmp = right.StartedUtc.CompareTo(left.StartedUtc);
        return timeCmp != 0
            ? timeCmp
            : StringComparer.Ordinal.Compare(right.SessionId, left.SessionId);
    }

    private static DateTime GetDirectoryTimestampUtc(string dir)
    {
        try
        {
            return Directory.GetCreationTimeUtc(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return DateTime.MinValue;
        }
    }

    private static string ValidateSessionId(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new ArgumentException("Session ID cannot be empty or whitespace.", nameof(sessionId));
        }

        var trimmed = sessionId.Trim();
        if (trimmed is "." or "..")
        {
            throw new ArgumentException($"Session ID cannot be a relative directory segment: '{sessionId}'.", nameof(sessionId));
        }

        for (var i = 0; i < trimmed.Length; i++)
        {
            var ch = trimmed[i];
            var allowed = char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' or '.';
            if (!allowed)
            {
                throw new ArgumentException(
                    $"Session ID contains invalid character '{ch}': '{sessionId}'.",
                    nameof(sessionId));
            }
        }

        return trimmed;
    }

    private static string SanitizeSingleLineVersion(string? appVersion)
    {
        if (string.IsNullOrWhiteSpace(appVersion))
        {
            return "unknown";
        }

        return DiagnosticTextSanitizer.SanitizePathAndSecrets(appVersion)
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
    }

    private static string BuildCrashSummary(string exceptionType, string message)
    {
        var raw = string.IsNullOrWhiteSpace(message)
            ? exceptionType
            : $"{exceptionType}: {message}";
        var singleLine = raw.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return singleLine.Length <= MaxCrashSummaryLength
            ? singleLine
            : singleLine[..MaxCrashSummaryLength];
    }

    private static DateTime EnsureUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
    }
}
