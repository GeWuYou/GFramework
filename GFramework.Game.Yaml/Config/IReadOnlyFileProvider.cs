// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Yaml.Config;

/// <summary>
///     抽象只读配置目录与文本文件访问边界，使 <see cref="YamlConfigLoader" /> 既可读取常规物理文件系统，
///     也可直接读取打包资源容器（如 Godot 导出 <c>.pck</c> 内的 <c>res://</c> 虚拟文件系统）而无需先复制到磁盘缓存。
/// </summary>
public interface IReadOnlyFileProvider
{
    /// <summary>
    ///     获取一个值，指示底层文件源是否对应可由 <see cref="FileSystemWatcher" /> 直接监听的常规物理文件系统。
    /// </summary>
    bool SupportsFileSystemWatching
    {
        get;
    }

    /// <summary>
    ///     将配置根目录与相对路径组合为当前文件提供器可识别的完整路径。
    /// </summary>
    /// <param name="rootPath">配置根目录。</param>
    /// <param name="relativePath">相对根目录的子目录或文件路径。</param>
    /// <returns>组合后的完整路径。</returns>
    string CombinePath(string rootPath, string relativePath);

    /// <summary>
    ///     检查指定目录是否存在且可访问。
    /// </summary>
    /// <param name="directoryPath">待检查的目录路径。</param>
    /// <returns>存在返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool DirectoryExists(string directoryPath);

    /// <summary>
    ///     枚举指定目录顶层的全部文件路径（不含子目录）。
    /// </summary>
    /// <param name="directoryPath">目标目录路径。</param>
    /// <returns>目录顶层文件路径序列。</returns>
    IEnumerable<string> EnumerateFiles(string directoryPath);

    /// <summary>
    ///     检查指定文件是否存在。
    /// </summary>
    /// <param name="filePath">待检查的文件路径。</param>
    /// <returns>存在返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool FileExists(string filePath);

    /// <summary>
    ///     异步读取指定文件的完整 UTF-8 文本内容。
    /// </summary>
    /// <param name="filePath">目标文件路径。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>文件完整文本内容。</returns>
    Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken = default);
}
