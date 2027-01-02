// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Nodes;

namespace GFramework.Game.Data;

/// <summary>
///     配置 <see cref="VersionedDocumentStore{T}" /> 的读取版本兼容性、反序列化后增量迁移、
///     结构迁移图、后台序列化与侧车快照保护选项。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
public sealed class VersionedDocumentStoreOptions<T>
{
    private string _versionPropertyName = "version";
    private string _corruptSidecarSuffix = ".corrupt";
    private string _backupSidecarSuffix = ".bak";

    /// <summary>
    ///     获取或设置是否在后台线程池执行序列化委托，避免大体积存档阻塞宿主线程（默认 <see langword="false" />）。
    /// </summary>
    public bool OffloadSerialization
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的文档结构迁移有向图，用于在版本存在结构性变更时执行 JSON 块转换。
    /// </summary>
    public SaveMigrationGraph? MigrationGraph
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置目标架构版本号；为 <see langword="null" /> 时尝试从 <see cref="MigrationGraph" /> 推断最高目标版本。
    /// </summary>
    public int? TargetVersion
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否允许自动执行包含有损步骤或降级步骤的迁移路径（默认 <see langword="false" />）。
    /// </summary>
    public bool AllowLossyAutoMigration
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置读取 JSON 文档版本号时优先检查的根属性名（默认 <c>"version"</c>，并兼容回退至 <c>"schemaVersion"</c>）。
    /// </summary>
    /// <exception cref="ArgumentException">值为空或空白时抛出。</exception>
    public string VersionPropertyName
    {
        get => _versionPropertyName;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _versionPropertyName = value.Trim();
        }
    }

    /// <summary>
    ///     获取或设置是否在加载遇到损坏或不兼容字节时尽力保留原始字节至损坏侧车文件（默认 <see langword="false" />）。
    /// </summary>
    public bool PreserveCorruptSnapshot
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否在常规覆写前将上一份已知内容尽力保留至备份侧车文件（默认 <see langword="false" />）。
    /// </summary>
    public bool PreserveBackupSnapshot
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置损坏/被拒字节侧车后缀（默认 <c>".corrupt"</c>）。
    /// </summary>
    /// <exception cref="ArgumentException">后缀为空白时抛出。</exception>
    public string CorruptSidecarSuffix
    {
        get => _corruptSidecarSuffix;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _corruptSidecarSuffix = value.Trim();
        }
    }

    /// <summary>
    ///     获取或设置覆写前备份侧车后缀（默认 <c>".bak"</c>）。
    /// </summary>
    /// <exception cref="ArgumentException">后缀为空白时抛出。</exception>
    public string BackupSidecarSuffix
    {
        get => _backupSidecarSuffix;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _backupSidecarSuffix = value.Trim();
        }
    }

    /// <summary>
    ///     获取或设置可选的兼容读取版本判定谓词。
    ///     当磁盘文档的根版本号满足该谓词（例如纯增量字段版本升级）时，将跳过全量 <see cref="JsonNode" /> DOM 迁移往返，
    ///     直接反序列化为 <typeparamref name="T" /> 并交由 <see cref="PostDeserializeMigrate" /> 完成轻量内存态升级。
    /// </summary>
    public Func<int, bool>? IsCompatibleReadVersion
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的反序列化后增量迁移钩子（接收已反序列化的文档实例与原始磁盘版本号，返回升级后的文档实例）。
    ///     与 <see cref="IsCompatibleReadVersion" /> 配合使用时，可在零 <see cref="JsonNode" /> 分配的前提下补齐新增字段默认值。
    /// </summary>
    public Func<T, int, T>? PostDeserializeMigrate
    {
        get;
        set;
    }
}
