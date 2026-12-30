// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using GFramework.Game.Yaml.Config;
using GFramework.Godot.Extensions;

namespace GFramework.Godot.Yaml.Config;

/// <summary>
///     基于 Godot 原生 <see cref="DirAccess" /> 与 <see cref="global::Godot.FileAccess" /> 的只读文件提供器，
///     使 <see cref="YamlConfigLoader" /> 可在导出 <c>.pck</c> 环境中直接读取 <c>res://</c> YAML 与 JSON Schema 资产，
///     彻底消除每次启动向 <c>user://</c> 递归清空并复制整份配置目录的磁盘 I/O 开销。
/// </summary>
public sealed class GodotReadOnlyFileProvider : IReadOnlyFileProvider
{
    private readonly GodotYamlConfigEnvironment _environment;

    /// <summary>
    ///     使用默认 Godot 运行时环境创建只读文件提供器。
    /// </summary>
    public GodotReadOnlyFileProvider()
        : this(GodotYamlConfigEnvironment.Default)
    {
    }

    /// <summary>
    ///     使用可替换的宿主环境抽象创建只读文件提供器（供纯托管单元测试使用）。
    /// </summary>
    /// <param name="environment">封装目录枚举、存在性探测与字节读取的宿主环境抽象。</param>
    internal GodotReadOnlyFileProvider(GodotYamlConfigEnvironment environment)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
    }

    /// <inheritdoc />
    public bool SupportsFileSystemWatching => false;

    /// <inheritdoc />
    public string CombinePath(string rootPath, string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
        var normalizedRelativePath = NormalizeRelativePath(relativePath);
        if (rootPath.IsGodotPath())
        {
            return rootPath.EndsWith("://", StringComparison.Ordinal)
                ? $"{rootPath}{normalizedRelativePath}"
                : $"{rootPath.TrimEnd('/')}/{normalizedRelativePath}";
        }

        return Path.Combine(rootPath, normalizedRelativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <inheritdoc />
    public bool DirectoryExists(string directoryPath)
    {
        return !string.IsNullOrWhiteSpace(directoryPath) && _environment.EnumerateDirectory(directoryPath) is not null;
    }

    /// <inheritdoc />
    public IEnumerable<string> EnumerateFiles(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        return EnumerateFilesCore(directoryPath);

        IEnumerable<string> EnumerateFilesCore(string dir)
        {
            var entries = _environment.EnumerateDirectory(dir);
            if (entries is null)
            {
                yield break;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.IsDirectory || entry.Name is "." or ".." || entry.Name.StartsWith('.'))
                {
                    continue;
                }

                yield return CombineDirectChildPath(dir, entry.Name);
            }
        }
    }

    /// <inheritdoc />
    public bool FileExists(string filePath)
    {
        return !string.IsNullOrWhiteSpace(filePath) && _environment.FileExists(filePath);
    }

    /// <inheritdoc />
    public Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        cancellationToken.ThrowIfCancellationRequested();

        // 在调用线程直接通过 Godot FileAccess 读取原始字节（兼容主线程亲和性），再解码为 UTF-8 文本（自动处理 BOM）。
        var bytes = _environment.ReadAllBytes(filePath);
        return Task.FromResult(DecodeUtf8(bytes));
    }

    private static string CombineDirectChildPath(string directoryPath, string fileName)
    {
        if (directoryPath.IsGodotPath())
        {
            return directoryPath.EndsWith("://", StringComparison.Ordinal)
                ? $"{directoryPath}{fileName}"
                : $"{directoryPath.TrimEnd('/')}/{fileName}";
        }

        return Path.Combine(directoryPath, fileName);
    }

    private static string DecodeUtf8(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    internal static string NormalizeRelativePath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var normalizedPath = relativePath.Replace('\\', '/').Trim();
        if (normalizedPath.StartsWith('/') ||
            normalizedPath.StartsWith("res://", StringComparison.Ordinal) ||
            normalizedPath.StartsWith("user://", StringComparison.Ordinal) ||
            Path.IsPathRooted(normalizedPath) ||
            HasWindowsDrivePrefix(normalizedPath))
        {
            throw new ArgumentException("Relative path must be an unrooted path.", nameof(relativePath));
        }

        if (normalizedPath.Contains(':', StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Relative path must not contain ':' characters.",
                nameof(relativePath));
        }

        var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(static segment => segment is "." or ".."))
        {
            throw new ArgumentException(
                "Relative path must not contain '.' or '..' segments.",
                nameof(relativePath));
        }

        return string.Join('/', segments);
    }

    private static bool HasWindowsDrivePrefix(string path)
    {
        return path.Length >= 2 &&
               char.IsLetter(path[0]) &&
               path[1] == ':';
    }
}
