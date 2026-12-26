// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.IO;
using GFramework.Core.Diagnostics;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     Godot 引擎日志文件采集器：
///     从日志目录读取当前活动日志（<c>godot.log</c>）与最近一次轮转日志（<c>godot*.log</c>），
///     以纯托管目录逻辑与引擎路径解析分离的方式实现，便于跨平台单元测试。
/// </summary>
public static class GodotEngineLogCollector
{
    private const int DefaultMaxBytesPerFile = 256 * 1024;
    private const int DefaultMaxSliceBytes = 64 * 1024;
    private const string CurrentLogFileName = "godot.log";
    private const string LogSearchPattern = "godot*.log";

    /// <summary>
    ///     从指定目录采集当前 Godot 日志（<c>godot.log</c>）及最近一次轮转日志的尾部内容。
    /// </summary>
    /// <param name="logsDirectory">包含 Godot 日志文件的目录路径。</param>
    /// <param name="maxBytesPerFile">单个日志文件的尾部最大读取字节数（默认 256 KiB）。</param>
    /// <param name="sanitize">是否对日志中的用户主目录路径执行脱敏（默认开启）。</param>
    /// <returns>包含当前日志与最近一次轮转日志快照的元组；对应文件不存在或不可读时为 <see langword="null" />。</returns>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="maxBytesPerFile" /> 小于或等于 0 时抛出。</exception>
    public static (DiagnosticLogFileSnapshot? CurrentLog, DiagnosticLogFileSnapshot? PreviousLog) CollectFromDirectory(
        string logsDirectory,
        int maxBytesPerFile = DefaultMaxBytesPerFile,
        bool sanitize = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytesPerFile);
        if (string.IsNullOrWhiteSpace(logsDirectory) || !Directory.Exists(logsDirectory))
        {
            return (null, null);
        }

        string[] files;
        try
        {
            files = Directory.GetFiles(logsDirectory, LogSearchPattern, SearchOption.TopDirectoryOnly);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (null, null);
        }

        string? currentPath = null;
        var rotatedCandidates = new List<(string Path, DateTime LastWriteUtc, string FileName)>();
        for (var i = 0; i < files.Length; i++)
        {
            var path = files[i];
            var fileName = Path.GetFileName(path);
            if (string.Equals(fileName, CurrentLogFileName, StringComparison.OrdinalIgnoreCase))
            {
                currentPath = path;
                continue;
            }

            rotatedCandidates.Add((path, GetLastWriteTimeUtcSafe(path), fileName));
        }

        string? previousPath = null;
        if (rotatedCandidates.Count > 0)
        {
            rotatedCandidates.Sort(static (left, right) =>
            {
                var timeCmp = right.LastWriteUtc.CompareTo(left.LastWriteUtc);
                return timeCmp != 0
                    ? timeCmp
                    : StringComparer.OrdinalIgnoreCase.Compare(right.FileName, left.FileName);
            });
            previousPath = rotatedCandidates[0].Path;
        }

        var currentSnapshot = currentPath is null
            ? null
            : TryReadSnapshot(currentPath, maxBytesPerFile, sanitize);
        var previousSnapshot = previousPath is null
            ? null
            : TryReadSnapshot(previousPath, maxBytesPerFile, sanitize);
        return (currentSnapshot, previousSnapshot);
    }

    /// <summary>
    ///     从指定目录中的活动日志文件（<c>godot.log</c>）读取自 <paramref name="previousByteOffset" /> 之后新增的增量切片，
    ///     并输出当前文件总字节长度；若文件发生截断或轮转（<paramref name="previousByteOffset" /> 大于当前长度），则自动从头截取尾部预算。
    /// </summary>
    /// <param name="logsDirectory">包含 Godot 日志文件的目录路径。</param>
    /// <param name="previousByteOffset">上一次导出或采集记录的字节偏移量。</param>
    /// <param name="currentByteLength">输出当前活动日志文件的总字节数；文件不存在或不可读时保留 <paramref name="previousByteOffset" />。</param>
    /// <param name="maxSliceBytes">单次增量切片读取的最大字节数（默认 64 KiB）。</param>
    /// <param name="sanitize">是否通过 <see cref="DiagnosticTextSanitizer.SanitizePathAndSecrets" /> 对增量文本执行 BOM 与用户主目录路径脱敏（默认开启）。</param>
    /// <returns>新增日志切片文本；无新增内容或文件不可读时返回空字符串。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxSliceBytes" /> 小于或等于 0 时抛出。</exception>
    public static string ReadSliceSince(
        string logsDirectory,
        long previousByteOffset,
        out long currentByteLength,
        int maxSliceBytes = DefaultMaxSliceBytes,
        bool sanitize = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSliceBytes);
        currentByteLength = Math.Max(0L, previousByteOffset);
        if (string.IsNullOrWhiteSpace(logsDirectory))
        {
            return string.Empty;
        }

        var logPath = Path.Combine(logsDirectory, CurrentLogFileName);
        if (!File.Exists(logPath))
        {
            return string.Empty;
        }

        try
        {
            var raw = ReadRawSliceFromFile(logPath, previousByteOffset, maxSliceBytes, out var consumedByteOffset);
            currentByteLength = consumedByteOffset;
            if (raw.Length == 0)
            {
                return string.Empty;
            }

            return sanitize ? DiagnosticTextSanitizer.SanitizePathAndSecrets(raw) : raw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return string.Empty;
        }
    }

    private static string ReadRawSliceFromFile(
        string logPath,
        long previousByteOffset,
        int maxSliceBytes,
        out long consumedByteOffset)
    {
        using var fs = new FileStream(logPath, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite);
        var fileLength = fs.Length;
        var start = previousByteOffset >= 0 && previousByteOffset <= fileLength ? previousByteOffset : 0L;
        var unread = fileLength - start;
        if (unread <= 0)
        {
            consumedByteOffset = fileLength;
            return string.Empty;
        }

        if (unread > maxSliceBytes)
        {
            start = fileLength - maxSliceBytes;
            unread = maxSliceBytes;
        }

        fs.Seek(start, SeekOrigin.Begin);
        var buffer = new byte[(int)unread];
        var totalRead = 0;
        while (totalRead < buffer.Length)
        {
            var read = fs.Read(buffer, totalRead, buffer.Length - totalRead);
            if (read <= 0)
            {
                break;
            }

            totalRead += read;
        }

        if (totalRead <= 0)
        {
            consumedByteOffset = start;
            return string.Empty;
        }

        // 若从文件中间截断，跳过开头的 UTF-8 续字节（10xxxxxx）避免首字符乱码。
        var offset = 0;
        if (start > 0)
        {
            while (offset < totalRead && (buffer[offset] & 0xC0) == 0x80)
            {
                offset++;
            }
        }

        // 并发追加写入时，若末尾恰好落入未写完的多字节 UTF-8 字符中间，保留这些尾部字节留待下次完整读取。
        var incompleteTailBytes = CountTrailingIncompleteUtf8Bytes(buffer, offset, totalRead);
        var end = totalRead - incompleteTailBytes;
        consumedByteOffset = start + end;
        return offset >= end
            ? string.Empty
            : System.Text.Encoding.UTF8.GetString(buffer, offset, end - offset);
    }

    private static int CountTrailingIncompleteUtf8Bytes(byte[] buffer, int offset, int length)
    {
        var available = length - offset;
        if (available <= 0)
        {
            return 0;
        }

        var scanLimit = Math.Min(available, 4);
        var tailIndex = length - 1;
        var continuations = 0;
        while (continuations < scanLimit - 1 && (buffer[tailIndex] & 0xC0) == 0x80)
        {
            continuations++;
            tailIndex--;
        }

        var lead = buffer[tailIndex];
        var expectedBytes = lead switch
        {
            < 0x80 => 1,
            >= 0xC2 and <= 0xDF => 2,
            >= 0xE0 and <= 0xEF => 3,
            >= 0xF0 and <= 0xF4 => 4,
            _ => 1,
        };

        var presentBytes = continuations + 1;
        return presentBytes < expectedBytes ? presentBytes : 0;
    }

    /// <summary>
    ///     解析当前 Godot 运行时的 <c>user://logs</c> 目录并采集当前与最近一次轮转的引擎日志。
    /// </summary>
    /// <param name="maxBytesPerFile">单个日志文件的尾部最大读取字节数（默认 256 KiB）。</param>
    /// <param name="sanitize">是否对日志中的用户主目录路径执行脱敏（默认开启）。</param>
    /// <returns>包含当前日志与最近一次轮转日志快照的元组。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot ProjectSettings runtime.")]
    public static (DiagnosticLogFileSnapshot? CurrentLog, DiagnosticLogFileSnapshot? PreviousLog) CollectCurrent(
        int maxBytesPerFile = DefaultMaxBytesPerFile,
        bool sanitize = true)
    {
        var logsDirectory = ProjectSettings.GlobalizePath("user://logs");
        return CollectFromDirectory(logsDirectory, maxBytesPerFile, sanitize);
    }

    private static DiagnosticLogFileSnapshot? TryReadSnapshot(string filePath, int maxBytesPerFile, bool sanitize)
    {
        try
        {
            var content = DiagnosticTextSanitizer.ReadUtf8Tail(filePath, maxBytesPerFile, sanitize);
            var lastWriteUtc = GetLastWriteTimeUtcSafe(filePath);
            return new DiagnosticLogFileSnapshot(Path.GetFileName(filePath), content, lastWriteUtc);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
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
