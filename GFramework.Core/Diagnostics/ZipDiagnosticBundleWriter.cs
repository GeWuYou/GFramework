// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.IO.Compression;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     基于标准 <see cref="ZipArchive" /> 的通用诊断包写入器：
///     校验相对路径防止目录穿越，并通过临时文件原子替换落盘。
/// </summary>
public sealed class ZipDiagnosticBundleWriter : IDiagnosticBundleWriter
{
    /// <inheritdoc />
    public long WriteZip(string outputPath, IEnumerable<DiagnosticBundleEntry> entries)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentNullException.ThrowIfNull(entries);

        var fullOutput = Path.GetFullPath(outputPath);
        var dir = Path.GetDirectoryName(fullOutput);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempPath = fullOutput + ".tmp_" + Guid.NewGuid().ToString("N");
        try
        {
            using (var fs = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Create, leaveOpen: false, Encoding.UTF8))
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in entries)
                {
                    var normalized = NormalizeEntryPath(entry.EntryPath);
                    if (!seen.Add(normalized))
                    {
                        throw new ArgumentException($"Duplicate diagnostic bundle entry: '{normalized}'.", nameof(entries));
                    }

                    var zipEntry = archive.CreateEntry(normalized, CompressionLevel.Optimal);
                    using var writer = new StreamWriter(zipEntry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                    writer.Write(entry.Content ?? string.Empty);
                }
            }

            File.Move(tempPath, fullOutput, overwrite: true);
            return new FileInfo(fullOutput).Length;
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

    /// <summary>
    ///     按给定体积预算写入诊断压缩包；当首次压缩体积超出预算时，依次按配置移除低优先级前缀条目并截断大日志条目尾部，
    ///     保障核心快照与卡顿数据优先保留。
    /// </summary>
    /// <param name="outputPath">目标 ZIP 文件路径。</param>
    /// <param name="entries">待写入的诊断条目集合。</param>
    /// <param name="budgetOptions">可选体积预算与裁剪策略；为 <see langword="null" /> 时使用默认 512 KiB 预算策略。</param>
    /// <returns>最终生成的压缩包字节数。</returns>
    /// <exception cref="ArgumentException"><paramref name="outputPath" /> 为空或条目路径非法/重复时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="entries" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">预算上限不大于 0 时抛出。</exception>
    public long WriteZipWithBudget(
        string outputPath,
        IEnumerable<DiagnosticBundleEntry> entries,
        DiagnosticBundleBudgetOptions? budgetOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentNullException.ThrowIfNull(entries);

        var options = budgetOptions ?? new DiagnosticBundleBudgetOptions();
        if (options.MaxBundleBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(budgetOptions),
                options.MaxBundleBytes,
                "MaxBundleBytes must be greater than zero.");
        }

        var workingEntries = new List<DiagnosticBundleEntry>(entries);
        var bytes = WriteZip(outputPath, workingEntries);
        if (bytes <= options.MaxBundleBytes)
        {
            return bytes;
        }

        if (options.DroppablePrefixes is { Count: > 0 } prefixes)
        {
            for (var p = 0; p < prefixes.Count && bytes > options.MaxBundleBytes; p++)
            {
                var prefix = prefixes[p];
                if (string.IsNullOrWhiteSpace(prefix))
                {
                    continue;
                }

                var removed = workingEntries.RemoveAll(entry =>
                    NormalizeEntryPath(entry.EntryPath).StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
                if (removed > 0)
                {
                    bytes = WriteZip(outputPath, workingEntries);
                }
            }
        }

        if (bytes <= options.MaxBundleBytes || options.TrimmableEntryPaths is not { Count: > 0 } trimmable)
        {
            return bytes;
        }

        var maxTailChars = Math.Max(1024, options.FallbackTailMaxChars);
        return TrimTrimmableEntries(workingEntries, trimmable, maxTailChars)
            ? WriteZip(outputPath, workingEntries)
            : bytes;
    }

    private static bool TrimTrimmableEntries(
        List<DiagnosticBundleEntry> workingEntries,
        IReadOnlyList<string> trimmable,
        int maxTailChars)
    {
        var modified = false;
        for (var i = 0; i < workingEntries.Count; i++)
        {
            var normalized = NormalizeEntryPath(workingEntries[i].EntryPath);
            if (!MatchesAnyPath(normalized, trimmable))
            {
                continue;
            }

            var content = workingEntries[i].Content ?? string.Empty;
            if (content.Length > maxTailChars)
            {
                workingEntries[i] = new DiagnosticBundleEntry(workingEntries[i].EntryPath, content[^maxTailChars..]);
                modified = true;
            }
        }

        return modified;
    }

    private static bool MatchesAnyPath(string normalizedPath, IReadOnlyList<string> candidates)
    {
        for (var i = 0; i < candidates.Count; i++)
        {
            if (string.Equals(normalizedPath, candidates[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     校验并规范化压缩包内相对路径，拒绝空路径、绝对路径与目录穿越段。
    /// </summary>
    /// <param name="entryPath">原始条目路径。</param>
    /// <returns>以正斜杠分隔的安全相对路径。</returns>
    public static string NormalizeEntryPath(string entryPath)
    {
        if (string.IsNullOrWhiteSpace(entryPath))
        {
            throw new ArgumentException("Diagnostic bundle entry path cannot be empty.", nameof(entryPath));
        }

        var normalized = entryPath.Replace('\\', '/').Trim();
        if (normalized.StartsWith('/') || normalized.Contains(':', StringComparison.Ordinal))
        {
            throw new ArgumentException($"Diagnostic bundle entry path must be relative: '{entryPath}'.", nameof(entryPath));
        }

        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            throw new ArgumentException($"Diagnostic bundle entry path is invalid: '{entryPath}'.", nameof(entryPath));
        }

        for (var i = 0; i < segments.Length; i++)
        {
            if (segments[i] is "." or "..")
            {
                throw new ArgumentException($"Diagnostic bundle entry path cannot traverse directories: '{entryPath}'.", nameof(entryPath));
            }
        }

        return string.Join('/', segments);
    }
}
