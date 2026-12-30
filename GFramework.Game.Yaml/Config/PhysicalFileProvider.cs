// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Yaml.Config;

/// <summary>
///     基于托管物理文件系统（<see cref="Directory" /> / <see cref="File" />）的默认 <see cref="IReadOnlyFileProvider" /> 实现。
/// </summary>
public sealed class PhysicalFileProvider : IReadOnlyFileProvider
{
    /// <summary>
    ///     获取无状态的默认物理文件提供器共享实例。
    /// </summary>
    public static PhysicalFileProvider Instance { get; } = new();

    /// <inheritdoc />
    public bool SupportsFileSystemWatching => true;

    /// <inheritdoc />
    public string CombinePath(string rootPath, string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        return Path.Combine(rootPath, relativePath);
    }

    /// <inheritdoc />
    public bool DirectoryExists(string directoryPath)
    {
        return !string.IsNullOrWhiteSpace(directoryPath) && Directory.Exists(directoryPath);
    }

    /// <inheritdoc />
    public IEnumerable<string> EnumerateFiles(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        return Directory.EnumerateFiles(directoryPath, "*.*", SearchOption.TopDirectoryOnly);
    }

    /// <inheritdoc />
    public bool FileExists(string filePath)
    {
        return !string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath);
    }

    /// <inheritdoc />
    public Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        return File.ReadAllTextAsync(filePath, cancellationToken);
    }
}
