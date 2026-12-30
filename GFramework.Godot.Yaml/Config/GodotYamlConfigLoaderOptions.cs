// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Yaml.Config;

namespace GFramework.Godot.Yaml.Config;

/// <summary>
///     描述 Godot YAML 配置加载器的初始化约定。
/// </summary>
public sealed class GodotYamlConfigLoaderOptions
{
    /// <summary>
    ///     获取或设置配置源根目录。
    ///     默认值为 <c>res://</c>，表示从项目资源路径读取 YAML 与 schema 文本。
    /// </summary>
    public string SourceRootPath { get; init; } = "res://";

    /// <summary>
    ///     获取或设置运行时缓存根目录。
    ///     仅当显式启用 <see cref="UseRuntimeCache" /> 且 <see cref="SourceRootPath" /> 无法直接作为普通文件系统目录访问时，
    ///     加载器才会将所需文本资产同步复制到此目录后再读取。
    /// </summary>
    public string RuntimeCacheRootPath { get; init; } = "user://config_cache";

    /// <summary>
    ///     获取或设置导出态（非编辑器 <c>res://</c>）是否回退到旧版运行时磁盘缓存复制模式（默认 <see langword="false" />）。
    ///     为 <see langword="false" /> 时，加载器通过 <see cref="GodotReadOnlyFileProvider" /> 直接从 <c>res://</c>
    ///     读取 YAML 与 JSON Schema，零 <c>user://</c> 磁盘拷贝开销；仅在需要兼容依赖物理磁盘副本的旧工具链时设为 <see langword="true" />。
    /// </summary>
    public bool UseRuntimeCache
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置本次启动会访问到的配置表来源描述。
    ///     Godot 导出态无法假设任意文本目录都可被枚举，因此调用方应显式提供参与本轮加载的配置目录与 schema 文件。
    /// </summary>
    public IReadOnlyCollection<GodotYamlConfigTableSource> TableSources
    {
        get; init;
    } = [];

    /// <summary>
    ///     获取或设置用于配置底层 <see cref="YamlConfigLoader" /> 的回调。
    ///     调用方通常应在这里调用生成器产出的 <c>RegisterAllGeneratedConfigTables()</c>，
    ///     或显式注册当前场景所需的手写表定义。
    /// </summary>
    public Action<YamlConfigLoader>? ConfigureLoader
    {
        get; init;
    }
}
