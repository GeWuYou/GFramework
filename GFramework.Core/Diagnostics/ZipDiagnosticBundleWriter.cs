// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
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
    ///     按给定体积硬预算写入诊断压缩包：先在内存中压缩评估体积，超出预算时依次按配置移除低优先级前缀条目、
    ///     截断可裁剪条目尾部（必要时继续减半或移除可裁剪条目）；仅当最终体积严格不超过
    ///     <see cref="DiagnosticBundleBudgetOptions.MaxBundleBytes" /> 时才原子落盘，避免发布超限文件。
    /// </summary>
    /// <param name="outputPath">目标 ZIP 文件路径。</param>
    /// <param name="entries">待写入的诊断条目集合。</param>
    /// <param name="budgetOptions">可选体积预算与裁剪策略；为 <see langword="null" /> 时使用默认 512 KiB 预算策略。</param>
    /// <returns>最终生成的压缩包字节数。</returns>
    /// <exception cref="ArgumentException"><paramref name="outputPath" /> 为空或条目路径非法/重复时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="entries" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">预算上限不大于 0 或尾部字符上限小于 0 时抛出。</exception>
    /// <exception cref="InvalidOperationException">在执行全部裁剪与丢弃策略后仍无法满足体积硬预算时抛出。</exception>
    public static long WriteZipWithBudget(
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

        if (options.FallbackTailMaxChars < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(budgetOptions),
                options.FallbackTailMaxChars,
                "FallbackTailMaxChars cannot be negative.");
        }

        var workingEntries = new List<DiagnosticBundleEntry>(entries);
        var zipBytes = BuildZipBytes(workingEntries);
        if (zipBytes.Length > options.MaxBundleBytes)
        {
            zipBytes = ShrinkToBudget(workingEntries, zipBytes, options);
        }

        if (zipBytes.Length > options.MaxBundleBytes)
        {
            throw new InvalidOperationException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Diagnostic bundle size ({zipBytes.Length} bytes) exceeds hard MaxBundleBytes budget ({options.MaxBundleBytes} bytes)."));
        }

        WriteAtomicBytes(outputPath, zipBytes);
        return zipBytes.Length;
    }

    private static byte[] ShrinkToBudget(
        List<DiagnosticBundleEntry> workingEntries,
        byte[] currentZipBytes,
        DiagnosticBundleBudgetOptions options)
    {
        var zipBytes = currentZipBytes;
        if (options.DroppablePrefixes is { Count: > 0 } prefixes)
        {
            for (var p = 0; p < prefixes.Count && zipBytes.Length > options.MaxBundleBytes; p++)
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
                    zipBytes = BuildZipBytes(workingEntries);
                }
            }
        }

        if (zipBytes.Length <= options.MaxBundleBytes || options.TrimmableEntryPaths is not { Count: > 0 } trimmable)
        {
            return zipBytes;
        }

        var maxTailChars = options.FallbackTailMaxChars;
        while (zipBytes.Length > options.MaxBundleBytes)
        {
            if (TrimTrimmableEntries(workingEntries, trimmable, maxTailChars))
            {
                zipBytes = BuildZipBytes(workingEntries);
                if (zipBytes.Length <= options.MaxBundleBytes)
                {
                    return zipBytes;
                }
            }

            if (maxTailChars == 0)
            {
                var removedTrimmable = workingEntries.RemoveAll(entry =>
                    MatchesAnyPath(NormalizeEntryPath(entry.EntryPath), trimmable));
                return removedTrimmable > 0 ? BuildZipBytes(workingEntries) : zipBytes;
            }

            maxTailChars /= 2;
        }

        return zipBytes;
    }

    private static byte[] BuildZipBytes(List<DiagnosticBundleEntry> entries)
    {
        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8))
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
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

        return ms.ToArray();
    }

    private static void WriteAtomicBytes(string outputPath, byte[] bytes)
    {
        var fullOutput = Path.GetFullPath(outputPath);
        var dir = Path.GetDirectoryName(fullOutput);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempPath = fullOutput + ".tmp_" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(tempPath, bytes);
            File.Move(tempPath, fullOutput, overwrite: true);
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
                var trimmed = maxTailChars == 0 ? string.Empty : content[^maxTailChars..];
                workingEntries[i] = new DiagnosticBundleEntry(workingEntries[i].EntryPath, trimmed);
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
