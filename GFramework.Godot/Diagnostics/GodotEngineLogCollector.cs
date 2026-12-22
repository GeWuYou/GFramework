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
