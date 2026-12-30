// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Threading;
using GFramework.Core.Abstractions.Events;
using GFramework.Game.Abstractions.Config;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization;

namespace GFramework.Game.Yaml.Config;

/// <summary>
///     基于文件目录的 YAML 配置加载器。
///     该实现用于 Runtime MVP 的文本配置接入阶段，通过显式注册表定义描述要加载的配置域，
///     再在一次加载流程中统一解析并写入配置注册表。
/// </summary>
public sealed partial class YamlConfigLoader : IConfigLoader
{
    private const string DefaultHotReloadUnavailableMessage =
        "Hot reload is not available for the current loader configuration.";

    private const string RootPathCannotBeNullOrWhiteSpaceMessage = "Root path cannot be null or whitespace.";
    private const string TableNameCannotBeNullOrWhiteSpaceMessage = "Table name cannot be null or whitespace.";
    private const string RelativePathCannotBeNullOrWhiteSpaceMessage = "Relative path cannot be null or whitespace.";

    private const string SchemaRelativePathCannotBeNullOrWhiteSpaceMessage =
        "Schema relative path cannot be null or whitespace.";

    private static readonly TimeSpan DefaultHotReloadDebounceDelay = TimeSpan.FromMilliseconds(200);

    private readonly Func<bool> _canEnableHotReload;
    private readonly IDeserializer _deserializer;
    private readonly IReadOnlyFileProvider _fileProvider;
    private readonly string _hotReloadUnavailableMessage;

    private readonly Dictionary<string, IReadOnlyCollection<string>> _lastSuccessfulDependencies =
        new(StringComparer.Ordinal);

    private readonly List<IYamlTableRegistration> _registrations = [];
    private readonly HashSet<string> _registeredTableNames = new(StringComparer.Ordinal);
    private readonly string _rootPath;

    /// <summary>
    ///     使用指定配置根目录创建 YAML 配置加载器（默认使用 <see cref="PhysicalFileProvider.Instance" />）。
    /// </summary>
    /// <param name="rootPath">配置根目录。</param>
    /// <exception cref="ArgumentException">当 <paramref name="rootPath" /> 为空时抛出。</exception>
    public YamlConfigLoader(string rootPath)
        : this(rootPath, canEnableHotReload: null, hotReloadUnavailableMessage: null, fileProvider: null)
    {
    }

    /// <summary>
    ///     使用指定配置根目录与自定义只读文件提供器创建 YAML 配置加载器，
    ///     支持直接从只读虚拟文件系统（如打包资源归档或内存测试替身）加载 YAML 与 JSON Schema 而无需磁盘缓存拷贝。
    /// </summary>
    /// <param name="rootPath">配置根目录（可为物理路径或提供器约定的虚拟路径如 <c>res://</c>）。</param>
    /// <param name="fileProvider">只读文件提供器实现。</param>
    /// <exception cref="ArgumentException">当 <paramref name="rootPath" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentNullException">当 <paramref name="fileProvider" /> 为 <see langword="null" /> 时抛出。</exception>
    public YamlConfigLoader(string rootPath, IReadOnlyFileProvider fileProvider)
        : this(
            rootPath,
            canEnableHotReload: null,
            hotReloadUnavailableMessage: null,
            fileProvider: fileProvider ?? throw new ArgumentNullException(nameof(fileProvider)))
    {
    }

    /// <summary>
    ///     使用指定配置根目录、热重载可用性守卫与可选只读文件提供器创建 YAML 配置加载器。
    /// </summary>
    /// <param name="rootPath">配置根目录。</param>
    /// <param name="canEnableHotReload">
    ///     用于判断当前实例是否允许启用热重载的委托。
    ///     宿主适配层可借此把额外的文件系统前置条件下沉到底层加载器，避免公开实例被绕过时启用错误监听目标。
    /// </param>
    /// <param name="hotReloadUnavailableMessage">
    ///     当 <paramref name="canEnableHotReload" /> 返回 <see langword="false" /> 时抛出的异常消息；
    ///     为空时使用默认消息。
    /// </param>
    /// <param name="fileProvider">可选只读文件提供器；为空时默认使用 <see cref="PhysicalFileProvider.Instance" />。</param>
    /// <exception cref="ArgumentException">当 <paramref name="rootPath" /> 为空时抛出。</exception>
    internal YamlConfigLoader(
        string rootPath,
        Func<bool>? canEnableHotReload,
        string? hotReloadUnavailableMessage,
        IReadOnlyFileProvider? fileProvider = null)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException(RootPathCannotBeNullOrWhiteSpaceMessage, nameof(rootPath));
        }

        _rootPath = rootPath;
        _fileProvider = fileProvider ?? PhysicalFileProvider.Instance;
        _canEnableHotReload = canEnableHotReload is null
            ? () => _fileProvider.SupportsFileSystemWatching
            : () => _fileProvider.SupportsFileSystemWatching && canEnableHotReload();
        _hotReloadUnavailableMessage = string.IsNullOrWhiteSpace(hotReloadUnavailableMessage)
            ? DefaultHotReloadUnavailableMessage
            : hotReloadUnavailableMessage;
        _deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();
    }

    /// <summary>
    ///     获取配置根目录。
    /// </summary>
    public string RootPath => _rootPath;

    /// <summary>
    ///     获取当前加载器使用的只读文件提供器。
    /// </summary>
    public IReadOnlyFileProvider FileProvider => _fileProvider;

    /// <summary>
    ///     获取当前已注册的配置表定义数量。
    /// </summary>
    public int RegistrationCount => _registrations.Count;

    /// <inheritdoc />
    public async Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(registry);

        var loadedTables = new List<YamlTableLoadResult>(_registrations.Count);

        foreach (var registration in _registrations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            loadedTables.Add(
                await registration.LoadAsync(_rootPath, _deserializer, cancellationToken)
                    .ConfigureAwait(false));
        }

        CrossTableReferenceValidator.Validate(registry, loadedTables);

        // 仅当本轮所有配置表都成功加载后才写入注册表，避免暴露部分成功的中间状态。
        foreach (var loadedTable in loadedTables)
        {
            loadedTable.Register(registry);
        }

        UpdateLastSuccessfulDependencies(loadedTables);
    }

    /// <summary>
    ///     启用开发期热重载。
    ///     该能力会监听已注册配置表对应的配置目录和 schema 文件，并在检测到文件变更后按表粒度重新加载。
    ///     重载失败时会保留注册表中的旧表，避免开发期错误配置直接破坏当前运行时状态。
    /// </summary>
    /// <param name="registry">要被热重载更新的配置注册表。</param>
    /// <param name="onTableReloaded">单个配置表重载成功后的可选回调。</param>
    /// <param name="onTableReloadFailed">
    ///     单个配置表重载失败后的可选回调。
    ///     当失败来自加载器本身时，传入异常通常为 <see cref="ConfigLoadException" />，可从其诊断对象读取稳定字段。
    /// </param>
    /// <param name="debounceDelay">防抖延迟；为空时默认使用 200 毫秒。</param>
    /// <returns>用于停止热重载监听的注销句柄。</returns>
    /// <exception cref="ArgumentNullException">当 <paramref name="registry" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     当显式提供的 <paramref name="debounceDelay" /> 小于 <see cref="TimeSpan.Zero" /> 时抛出。
    /// </exception>
    public IDisposable EnableHotReload(
        IConfigRegistry registry,
        Action<string>? onTableReloaded = null,
        Action<string, Exception>? onTableReloadFailed = null,
        TimeSpan? debounceDelay = null)
    {
        return EnableHotReload(
            registry,
            new YamlConfigHotReloadOptions
            {
                OnTableReloaded = onTableReloaded,
                OnTableReloadFailed = onTableReloadFailed,
                DebounceDelay = debounceDelay ?? DefaultHotReloadDebounceDelay,
            });
    }

    /// <summary>
    ///     启用开发期热重载，并通过选项对象集中配置回调和防抖行为。
    ///     该入口用于减少继续堆叠位置参数重载的需要，
    ///     也为未来扩展过滤策略或日志钩子预留稳定形态。
    /// </summary>
    /// <param name="registry">要被热重载更新的配置注册表。</param>
    /// <param name="options">热重载配置选项；为空时使用默认选项。</param>
    /// <returns>用于停止热重载监听的注销句柄。</returns>
    /// <exception cref="ArgumentNullException">当 <paramref name="registry" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     当 <paramref name="options" /> 的 <see cref="YamlConfigHotReloadOptions.DebounceDelay" /> 小于
    ///     <see cref="TimeSpan.Zero" /> 时抛出。
    /// </exception>
    public IDisposable EnableHotReload(
        IConfigRegistry registry,
        YamlConfigHotReloadOptions? options)
    {
        ArgumentNullException.ThrowIfNull(registry);
        options ??= new YamlConfigHotReloadOptions();
        EnsureHotReloadCanBeEnabled();
        if (options.DebounceDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "DebounceDelay must be greater than or equal to zero.");
        }

        return new HotReloadSession(
            _rootPath,
            _fileProvider,
            _deserializer,
            registry,
            _registrations,
            _lastSuccessfulDependencies,
            options.OnTableReloaded,
            options.OnTableReloadFailed,
            options.DebounceDelay);
    }

    private void EnsureHotReloadCanBeEnabled()
    {
        if (_canEnableHotReload())
        {
            return;
        }

        // Host adapters can attach additional filesystem constraints to the loader instance.
        // Enforcing the guard here prevents callers from bypassing the adapter by invoking
        // EnableHotReload directly on the exposed loader reference.
        throw new InvalidOperationException(_hotReloadUnavailableMessage);
    }

    private void UpdateLastSuccessfulDependencies(IEnumerable<YamlTableLoadResult> loadedTables)
    {
        _lastSuccessfulDependencies.Clear();

        foreach (var loadedTable in loadedTables)
        {
            _lastSuccessfulDependencies[loadedTable.Name] = loadedTable.ReferencedTableNames;
        }
    }

    /// <summary>
    ///     注册一个 YAML 配置表定义。
    ///     主键提取逻辑由调用方显式提供，以避免在 Runtime MVP 阶段引入额外特性或约定推断。
    /// </summary>
    /// <typeparam name="TKey">配置主键类型。</typeparam>
    /// <typeparam name="TValue">配置值类型。</typeparam>
    /// <param name="tableName">配置表名称。</param>
    /// <param name="relativePath">相对配置根目录的子目录。</param>
    /// <param name="keySelector">配置项主键提取器。</param>
    /// <param name="comparer">可选主键比较器。</param>
    /// <returns>当前加载器实例，以便链式注册。</returns>
    /// <exception cref="ArgumentException">
    ///     当 <paramref name="tableName" /> 或 <paramref name="relativePath" /> 为 null、空字符串或空白字符串时抛出。
    /// </exception>
    /// <exception cref="ArgumentNullException">当 <paramref name="keySelector" /> 为 null 时抛出。</exception>
    /// <exception cref="InvalidOperationException">当同名配置表 <paramref name="tableName" /> 已注册时抛出。</exception>
    public YamlConfigLoader RegisterTable<TKey, TValue>(
        string tableName,
        string relativePath,
        Func<TValue, TKey> keySelector,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        return RegisterTable(
            new YamlConfigTableRegistrationOptions<TKey, TValue>(tableName, relativePath, keySelector)
            {
                Comparer = comparer,
            });
    }

    /// <summary>
    ///     注册一个带 schema 校验的 YAML 配置表定义。
    ///     该重载会在 YAML 反序列化之前使用指定 schema 拒绝未知字段、缺失必填字段和基础类型错误，
    ///     以避免错误配置以默认值形式悄悄进入运行时。
    /// </summary>
    /// <typeparam name="TKey">配置主键类型。</typeparam>
    /// <typeparam name="TValue">配置值类型。</typeparam>
    /// <param name="tableName">配置表名称。</param>
    /// <param name="relativePath">相对配置根目录的子目录。</param>
    /// <param name="schemaRelativePath">相对配置根目录的 schema 文件路径。</param>
    /// <param name="keySelector">配置项主键提取器。</param>
    /// <param name="comparer">可选主键比较器。</param>
    /// <returns>当前加载器实例，以便链式注册。</returns>
    /// <exception cref="ArgumentException">
    ///     当 <paramref name="tableName" />、<paramref name="relativePath" /> 或 <paramref name="schemaRelativePath" />
    ///     为 null、空字符串或空白字符串时抛出。
    /// </exception>
    /// <exception cref="ArgumentNullException">当 <paramref name="keySelector" /> 为 null 时抛出。</exception>
    /// <exception cref="InvalidOperationException">当同名配置表 <paramref name="tableName" /> 已注册时抛出。</exception>
    public YamlConfigLoader RegisterTable<TKey, TValue>(
        string tableName,
        string relativePath,
        string schemaRelativePath,
        Func<TValue, TKey> keySelector,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        return RegisterTable(
            new YamlConfigTableRegistrationOptions<TKey, TValue>(tableName, relativePath, keySelector)
            {
                SchemaRelativePath = schemaRelativePath,
                Comparer = comparer,
            });
    }

    /// <summary>
    ///     使用选项对象注册一个 YAML 配置表定义。
    ///     该入口集中承载配置目录、schema 路径、主键提取器和比较器，
    ///     以避免未来继续为新增开关叠加更多重载。
    /// </summary>
    /// <typeparam name="TKey">配置主键类型。</typeparam>
    /// <typeparam name="TValue">配置值类型。</typeparam>
    /// <param name="options">配置表注册选项。</param>
    /// <returns>当前加载器实例，以便链式注册。</returns>
    /// <exception cref="ArgumentNullException">当 <paramref name="options" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentException">
    ///     当 <paramref name="options" /> 内的 <see cref="YamlConfigTableRegistrationOptions{TKey, TValue}.TableName" />、
    ///     <see cref="YamlConfigTableRegistrationOptions{TKey, TValue}.RelativePath" /> 或
    ///     <see cref="YamlConfigTableRegistrationOptions{TKey, TValue}.SchemaRelativePath" /> 为 null、空字符串或空白字符串时抛出。
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     当 <paramref name="options" /> 指定的 <see cref="YamlConfigTableRegistrationOptions{TKey, TValue}.TableName" /> 已注册时抛出。
    /// </exception>
    public YamlConfigLoader RegisterTable<TKey, TValue>(YamlConfigTableRegistrationOptions<TKey, TValue> options)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(options);

        return RegisterTableCore(
            options.TableName,
            options.RelativePath,
            options.SchemaRelativePath,
            options.KeySelector,
            options.Comparer);
    }

    private YamlConfigLoader RegisterTableCore<TKey, TValue>(
        string tableName,
        string relativePath,
        string? schemaRelativePath,
        Func<TValue, TKey> keySelector,
        IEqualityComparer<TKey>? comparer)
        where TKey : notnull
    {
        if (string.IsNullOrWhiteSpace(tableName))
        {
            throw new ArgumentException(TableNameCannotBeNullOrWhiteSpaceMessage, nameof(tableName));
        }

        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException(RelativePathCannotBeNullOrWhiteSpaceMessage, nameof(relativePath));
        }

        ArgumentNullException.ThrowIfNull(keySelector);

        if (schemaRelativePath != null && string.IsNullOrWhiteSpace(schemaRelativePath))
        {
            throw new ArgumentException(
                SchemaRelativePathCannotBeNullOrWhiteSpaceMessage,
                nameof(schemaRelativePath));
        }

        if (!_registeredTableNames.Add(tableName))
        {
            throw new InvalidOperationException($"Config table '{tableName}' is already registered.");
        }

        _registrations.Add(
            new YamlTableRegistration<TKey, TValue>(
                tableName,
                relativePath,
                schemaRelativePath,
                keySelector,
                comparer,
                _fileProvider));
        return this;
    }

    /// <summary>
    ///     定义 YAML 配置表注册项的统一内部契约。
    /// </summary>
    private interface IYamlTableRegistration
    {
        /// <summary>
        ///     获取配置表名称。
        /// </summary>
        string Name
        {
            get;
        }

        /// <summary>
        ///     获取相对配置根目录的子目录。
        /// </summary>
        string RelativePath
        {
            get;
        }

        /// <summary>
        ///     获取相对配置根目录的 schema 文件路径；未启用 schema 校验时返回空。
        /// </summary>
        string? SchemaRelativePath
        {
            get;
        }

        /// <summary>
        ///     从指定根目录加载配置表。
        /// </summary>
        /// <param name="rootPath">配置根目录。</param>
        /// <param name="deserializer">YAML 反序列化器。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>已加载的配置表结果。</returns>
        Task<YamlTableLoadResult> LoadAsync(
            string rootPath,
            IDeserializer deserializer,
            CancellationToken cancellationToken);
    }
}
