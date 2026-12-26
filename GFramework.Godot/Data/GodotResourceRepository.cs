// Copyright (c) 2026 GeWuYou
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using GFramework.Core.Abstractions.Bases;
using Godot;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Godot.Data;

/// <summary>
/// Godot资源仓储实现类，用于管理Godot资源的存储和加载。
/// 实现了IResourceRepository接口，提供基于键的资源存取功能。
/// </summary>
/// <typeparam name="TKey">资源键的类型</typeparam>
/// <typeparam name="TResource">资源类型，必须继承自Godot.Resource并实现IHasKey接口</typeparam>
/// <remarks>
/// 创建资源仓储实例。
/// </remarks>
/// <param name="logger">标准日志记录器；依赖注入容器会自动提供，手动创建时可省略。</param>
public class GodotResourceRepository<TKey, TResource>(ILogger<GodotResourceRepository<TKey, TResource>>? logger = null)
    : IResourceRepository<TKey, TResource>
    where TResource : Resource, IHasKey<TKey>
    where TKey : notnull
{
    /// <summary>
    /// 标准日志记录器，通过构造注入获取；未注入时退化为空记录器。
    /// </summary>
    private readonly ILogger<GodotResourceRepository<TKey, TResource>> _logger = logger ?? NullLogger<GodotResourceRepository<TKey, TResource>>.Instance;

    /// <summary>
    /// 内部存储字典，用于保存键值对形式的资源
    /// </summary>
    private readonly Dictionary<TKey, TResource> _storage = [];

    /// <summary>
    /// 向仓储中添加资源
    /// </summary>
    /// <param name="key">资源的键</param>
    /// <param name="value">要添加的资源对象</param>
    /// <exception cref="InvalidOperationException">当键已存在时抛出异常</exception>
    public void Add(TKey key, TResource value)
    {
        if (!_storage.TryAdd(key, value))
            throw new InvalidOperationException($"Duplicate key detected: {key}");
    }

    /// <summary>
    /// 根据键获取资源
    /// </summary>
    /// <param name="key">资源的键</param>
    /// <returns>对应的资源对象</returns>
    /// <exception cref="KeyNotFoundException">当键不存在时抛出异常</exception>
    public TResource Get(TKey key)
    {
        if (!_storage.TryGetValue(key, out var value))
            throw new KeyNotFoundException($"Resource with key '{key}' not found.");

        return value;
    }

    /// <summary>
    /// 尝试根据键获取资源
    /// </summary>
    /// <param name="key">资源的键</param>
    /// <param name="value">输出参数，返回找到的资源对象</param>
    /// <returns>如果找到资源返回true，否则返回false</returns>
    public bool TryGet(TKey key, out TResource value)
        => _storage.TryGetValue(key, out value!);

    /// <summary>
    /// 获取所有资源的只读集合
    /// </summary>
    /// <returns>包含所有资源的只读集合</returns>
    public IReadOnlyCollection<TResource> GetAll()
        => [.. _storage.Values];

    /// <summary>
    /// 检查是否包含指定键的资源
    /// </summary>
    /// <param name="key">要检查的键</param>
    /// <returns>如果包含该键返回true，否则返回false</returns>
    public bool Contains(TKey key)
        => _storage.ContainsKey(key);

    /// <summary>
    /// 从仓储中移除指定键的资源
    /// </summary>
    /// <param name="key">要移除的资源键</param>
    /// <exception cref="KeyNotFoundException">当键不存在时抛出异常</exception>
    public void Remove(TKey key)
    {
        if (!_storage.Remove(key))
            throw new KeyNotFoundException($"Resource with key '{key}' not found.");
    }

    /// <summary>
    /// 清空仓储中的所有资源
    /// </summary>
    public void Clear()
        => _storage.Clear();

    /// <summary>
    /// 从指定路径集合加载资源（非递归）
    /// </summary>
    /// <param name="paths">资源文件路径集合</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes Godot DirAccess and GD.Load in live Godot runtime.")]
    public void LoadFromPath(IEnumerable<string> paths)
    {
        LoadFromPathInternal(paths, recursive: false);
    }

    /// <summary>
    /// 从指定路径数组加载资源（非递归）
    /// </summary>
    /// <param name="paths">资源文件路径数组</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes Godot DirAccess and GD.Load in live Godot runtime.")]
    public void LoadFromPath(params string[] paths)
    {
        LoadFromPathInternal(paths, recursive: false);
    }

    /// <summary>
    /// 递归从指定路径集合加载资源
    /// </summary>
    /// <param name="paths">资源文件路径集合</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes Godot DirAccess and GD.Load in live Godot runtime.")]
    public void LoadFromPathRecursive(IEnumerable<string> paths)
    {
        LoadFromPathInternal(paths, recursive: true);
    }

    /// <summary>
    /// 递归从指定路径数组加载资源
    /// </summary>
    /// <param name="paths">资源文件路径数组</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes Godot DirAccess and GD.Load in live Godot runtime.")]
    public void LoadFromPathRecursive(params string[] paths)
    {
        LoadFromPathInternal(paths, recursive: true);
    }

    /// <summary>
    /// 内部方法，根据路径集合和递归标志加载资源
    /// </summary>
    /// <param name="paths">资源文件路径集合</param>
    /// <param name="recursive">是否递归加载子目录中的资源</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes Godot DirAccess and GD.Load in live Godot runtime.")]
    private void LoadFromPathInternal(IEnumerable<string> paths, bool recursive)
    {
        foreach (var path in paths)
        {
            LoadSinglePath(path, recursive);
        }
    }

    /// <summary>
    ///     尝试将目录条目名规范化为可加载的资源文件名，自动剥离 Godot 导出产物附加的 <c>.remap</c> 后缀。
    /// </summary>
    /// <param name="entry">目录枚举得到的原始条目名称。</param>
    /// <param name="normalizedEntry">规范化后的资源文件名；不受支持时返回 <see cref="string.Empty" />。</param>
    /// <returns>条目为受支持的 <c>.tres</c> 或 <c>.res</c> 资源（含 <c>.remap</c> 导出形式）时返回 <see langword="true" />。</returns>
    internal static bool TryNormalizeResourceEntryName(string entry, out string normalizedEntry)
    {
        if (string.IsNullOrWhiteSpace(entry))
        {
            normalizedEntry = string.Empty;
            return false;
        }

        const string remapSuffix = ".remap";
        var candidate = entry.EndsWith(remapSuffix, StringComparison.OrdinalIgnoreCase)
            ? entry[..^remapSuffix.Length]
            : entry;

        if (candidate.EndsWith(".tres", StringComparison.OrdinalIgnoreCase) ||
            candidate.EndsWith(".res", StringComparison.OrdinalIgnoreCase))
        {
            normalizedEntry = candidate;
            return true;
        }

        normalizedEntry = string.Empty;
        return false;
    }

    /// <summary>
    /// 从单个路径加载资源
    /// 遍历目录中的所有.tres和.res文件（含导出后的 .remap 文件）并加载为资源
    /// </summary>
    /// <param name="path">要加载资源的目录路径</param>
    /// <param name="recursive">是否递归加载子目录中的资源</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes Godot DirAccess and GD.Load in live Godot runtime.")]
    private void LoadSinglePath(string path, bool recursive)
    {
        // 尝试打开指定路径的目录，并确保原生 DirAccess 句柄在离开作用域时释放
        using var dir = DirAccess.Open(path);
        if (dir == null)
        {
            _logger.LogWarning("Path not found: {Path}", path);
            return;
        }

        var loadedPaths = new HashSet<string>(StringComparer.Ordinal);
        dir.ListDirBegin();
        try
        {
            // 循环读取目录中的每个条目
            while (true)
            {
                var entry = dir.GetNext();
                if (string.IsNullOrEmpty(entry))
                    break;
                // 跳过当前目录和父目录的特殊条目
                if (entry is not ("." or ".."))
                    ProcessEntry(path, entry, dir.CurrentIsDir(), recursive, loadedPaths);
            }
        }
        finally
        {
            // 无论中途是否抛出异常，均成对结束目录遍历
            dir.ListDirEnd();
        }
    }

    /// <summary>
    /// 处理目录中的单个条目
    /// 如果是目录且启用递归则继续深入处理，如果是资源文件则加载到存储中
    /// </summary>
    /// <param name="basePath">基础路径</param>
    /// <param name="entry">当前处理的条目名称</param>
    /// <param name="isDir">当前条目是否为目录</param>
    /// <param name="recursive">是否递归处理子目录</param>
    /// <param name="loadedPaths">当前目录内已去重的规范化资源路径集合</param>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes Godot DirAccess and GD.Load in live Godot runtime.")]
    private void ProcessEntry(
        string basePath,
        string entry,
        bool isDir,
        bool recursive,
        HashSet<string> loadedPaths)
    {
        // 处理目录条目
        if (isDir)
        {
            if (recursive)
            {
                var childDir = CombineGodotPath(basePath, entry);
                LoadSinglePath(childDir, recursive: true);
            }

            return;
        }

        // 只处理 .tres 和 .res（含导出构建中的 .remap 映射后缀）
        if (!TryNormalizeResourceEntryName(entry, out var normalizedEntry))
            return;

        var fullPath = CombineGodotPath(basePath, normalizedEntry);
        if (!loadedPaths.Add(fullPath))
            return;

        // 加载资源文件
        var resource = GD.Load<TResource>(fullPath);
        if (resource == null)
        {
            _logger.LogWarning("Failed to load resource: {FullPath}", fullPath);
            return;
        }

        // 将资源添加到存储中，如果键已存在则记录警告
        if (!_storage.TryAdd(resource.Key, resource))
            _logger.LogWarning("Duplicate key detected: {ResourceKey}", resource.Key);
    }

    private static string CombineGodotPath(string basePath, string entry)
    {
        return basePath.EndsWith('/') ? string.Concat(basePath, entry) : $"{basePath}/{entry}";
    }
}
