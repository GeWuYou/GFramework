// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     提供 Steam UGC 内容目录访问的共享路径规范化、路径穿越防御与符号链接越界校验辅助方法。
/// </summary>
internal static class SteamUgcPathValidator
{
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase
        : StringComparer.Ordinal;

    /// <summary>
    ///     规范化并解析位于 <paramref name="installRoot" /> 内部的目标相对路径，拒绝根路径、盘符、空字节、
    ///     <c>.</c>/<c>..</c> 穿越片段以及指向根目录外部的符号链接。
    /// </summary>
    /// <param name="installRoot">已安装的工坊条目根目录。</param>
    /// <param name="relativePath">待校验的条目内相对路径。</param>
    /// <param name="normalizedRelativePath">校验通过时输出的正斜杠规范化相对路径。</param>
    /// <param name="resolvedFullPath">校验通过时输出的完整磁盘绝对路径。</param>
    /// <returns>路径合法且严格受限于 <paramref name="installRoot" /> 内部时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    internal static bool TryResolveContainedPath(
        string installRoot,
        string? relativePath,
        out string normalizedRelativePath,
        out string resolvedFullPath)
    {
        normalizedRelativePath = string.Empty;
        resolvedFullPath = string.Empty;

        if (string.IsNullOrWhiteSpace(installRoot) || !TryNormalizeRelativePath(relativePath, out var normalized))
        {
            return false;
        }

        var rootFull = NormalizeRootDirectory(installRoot);
        var platformRelative = normalized.Replace('/', Path.DirectorySeparatorChar);
        var candidateFull = Path.GetFullPath(Path.Combine(rootFull, platformRelative));
        if (!IsPathWithinRoot(rootFull, candidateFull))
        {
            return false;
        }

        if (!AreExistingAncestorsWithinRoot(rootFull, candidateFull))
        {
            return false;
        }

        normalizedRelativePath = normalized;
        resolvedFullPath = candidateFull;
        return true;
    }

    /// <summary>
    ///     校验并解析用于目录枚举的可选相对子目录；当 <paramref name="relativeSubdirectory" /> 为空时直接返回条目根目录。
    /// </summary>
    /// <param name="installRoot">已安装的工坊条目根目录。</param>
    /// <param name="relativeSubdirectory">可选的条目内相对子目录。</param>
    /// <param name="resolvedDirectory">校验通过时输出的目标目录绝对路径。</param>
    /// <returns>目录路径合法且受限于根目录内部时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    internal static bool TryResolveContainedDirectory(
        string installRoot,
        string? relativeSubdirectory,
        out string resolvedDirectory)
    {
        resolvedDirectory = string.Empty;
        if (string.IsNullOrWhiteSpace(installRoot))
        {
            return false;
        }

        var rootFull = NormalizeRootDirectory(installRoot);
        if (string.IsNullOrWhiteSpace(relativeSubdirectory))
        {
            resolvedDirectory = rootFull;
            return true;
        }

        return TryResolveContainedPath(installRoot, relativeSubdirectory, out _, out resolvedDirectory);
    }

    /// <summary>
    ///     安全枚举位于 <paramref name="installRoot" /> 下的全部文件并输出正斜杠规范化相对路径，跳过任何越界符号链接。
    /// </summary>
    /// <param name="installRoot">已安装的工坊条目根目录。</param>
    /// <param name="relativeSubdirectory">可选相对子目录。</param>
    /// <returns>按字典序排列的条目内相对文件路径列表。</returns>
    internal static IReadOnlyList<string> ListContainedFiles(string installRoot, string? relativeSubdirectory)
    {
        if (!TryResolveContainedDirectory(installRoot, relativeSubdirectory, out var targetDirectory) ||
            !Directory.Exists(targetDirectory))
        {
            return [];
        }

        var rootFull = NormalizeRootDirectory(installRoot);
        var results = new List<string>();
        var visitedDirectories = new HashSet<string>(PathComparer);
        CollectFilesRecursively(rootFull, targetDirectory, visitedDirectories, results);
        results.Sort(StringComparer.Ordinal);
        return results;
    }

    /// <summary>
    ///     从已安装条目目录中安全读取单个文件的原始字节内容。
    /// </summary>
    /// <param name="publishedFileId">目标条目 ID。</param>
    /// <param name="installRoot">已安装的工坊条目根目录。</param>
    /// <param name="relativePath">条目内相对文件路径。</param>
    /// <returns>结构化读取结果。</returns>
    internal static SteamUgcContentReadResult ReadContainedFile(
        ulong publishedFileId,
        string installRoot,
        string relativePath)
    {
        if (!TryResolveContainedPath(installRoot, relativePath, out var normalized, out var fullPath))
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                relativePath ?? string.Empty,
                Content: null,
                SteamUgcFailureKind.InvalidRequest,
                "Relative content path is invalid or escapes the UGC install directory.");
        }

        if (!File.Exists(fullPath))
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                normalized,
                Content: null,
                SteamUgcFailureKind.NotFound,
                "UGC content file was not found.");
        }

        try
        {
            var bytes = File.ReadAllBytes(fullPath);
            return new SteamUgcContentReadResult(
                Success: true,
                publishedFileId,
                normalized,
                bytes,
                SteamUgcFailureKind.None,
                ErrorMessage: null);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                normalized,
                Content: null,
                SteamUgcFailureKind.AccessDenied,
                ex.Message);
        }
        catch (IOException ex)
        {
            return new SteamUgcContentReadResult(
                Success: false,
                publishedFileId,
                normalized,
                Content: null,
                SteamUgcFailureKind.IoFailure,
                ex.Message);
        }
    }

    private static bool TryNormalizeRelativePath(string? relativePath, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(relativePath) ||
            relativePath.Contains('\0', StringComparison.Ordinal) ||
            relativePath.Contains(':', StringComparison.Ordinal) ||
            Path.IsPathRooted(relativePath))
        {
            return false;
        }

        var unified = relativePath.Replace('\\', '/');
        if (unified.StartsWith('/') || unified.EndsWith('/'))
        {
            return false;
        }

        var segments = unified.Split('/');
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            if (string.IsNullOrWhiteSpace(segment) ||
                string.Equals(segment, ".", StringComparison.Ordinal) ||
                string.Equals(segment, "..", StringComparison.Ordinal))
            {
                return false;
            }
        }

        normalized = string.Join('/', segments);
        return true;
    }

    private static string NormalizeRootDirectory(string rootDirectory)
    {
        var full = Path.GetFullPath(rootDirectory);
        var trimmed = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return trimmed.Length == 0 ? full : trimmed;
    }

    private static bool IsPathWithinRoot(string rootFull, string candidateFull)
    {
        if (string.Equals(candidateFull, rootFull, PathComparison))
        {
            return true;
        }

        var prefix = rootFull.EndsWith(Path.DirectorySeparatorChar)
            ? rootFull
            : rootFull + Path.DirectorySeparatorChar;
        return candidateFull.StartsWith(prefix, PathComparison);
    }

    private static bool AreExistingAncestorsWithinRoot(string rootFull, string candidateFull)
    {
        var current = candidateFull;
        while (!string.IsNullOrEmpty(current) && IsPathWithinRoot(rootFull, current))
        {
            if (string.Equals(current, rootFull, PathComparison))
            {
                break;
            }

            var fileInfo = new FileInfo(current);
            if (fileInfo.LinkTarget is not null && !IsTargetContainedIfLink(rootFull, fileInfo))
            {
                return false;
            }

            var dirInfo = new DirectoryInfo(current);
            if (dirInfo.LinkTarget is not null && !IsTargetContainedIfLink(rootFull, dirInfo))
            {
                return false;
            }

            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) || string.Equals(parent, current, PathComparison))
            {
                break;
            }

            current = parent;
        }

        return true;
    }

    private static bool IsTargetContainedIfLink(string rootFull, FileSystemInfo info)
    {
        if (info.LinkTarget is null)
        {
            return true;
        }

        try
        {
            var resolved = info.ResolveLinkTarget(returnFinalTarget: true);
            if (resolved is null)
            {
                return false;
            }

            var resolvedFull = Path.GetFullPath(resolved.FullName);
            if (IsPathWithinRoot(rootFull, resolvedFull))
            {
                return true;
            }

            var canonicalRoot = ResolveCanonicalDirectory(rootFull);
            return canonicalRoot is not null && IsPathWithinRoot(canonicalRoot, resolvedFull);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string? ResolveCanonicalDirectory(string directoryPath)
    {
        var dirInfo = new DirectoryInfo(directoryPath);
        if (!dirInfo.Exists)
        {
            return null;
        }

        var resolved = dirInfo.ResolveLinkTarget(returnFinalTarget: true);
        return resolved is null ? null : NormalizeRootDirectory(resolved.FullName);
    }

    private static void CollectFilesRecursively(
        string rootFull,
        string currentDirectory,
        HashSet<string> visitedDirectories,
        List<string> results)
    {
        var canonicalCurrent = ResolveCanonicalDirectory(currentDirectory) ?? NormalizeRootDirectory(currentDirectory);
        if (!visitedDirectories.Add(canonicalCurrent))
        {
            return;
        }

        foreach (var filePath in Directory.EnumerateFiles(currentDirectory))
        {
            var fileInfo = new FileInfo(filePath);
            if (!IsTargetContainedIfLink(rootFull, fileInfo))
            {
                continue;
            }

            var relative = Path.GetRelativePath(rootFull, fileInfo.FullName).Replace('\\', '/');
            results.Add(relative);
        }

        foreach (var subDirectory in Directory.EnumerateDirectories(currentDirectory))
        {
            var dirInfo = new DirectoryInfo(subDirectory);
            // 跳过目录符号链接与重解析点，防止条目内部指向父目录或根目录的循环链接引发无限递归。
            if (dirInfo.LinkTarget is not null || dirInfo.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                continue;
            }

            CollectFilesRecursively(rootFull, dirInfo.FullName, visitedDirectories, results);
        }
    }
}
