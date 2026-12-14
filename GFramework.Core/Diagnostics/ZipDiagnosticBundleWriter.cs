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
