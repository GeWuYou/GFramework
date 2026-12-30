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
///     承载 YAML 配置表注册项与单表加载结果实现。
/// </summary>
public sealed partial class YamlConfigLoader
{
    /// <summary>
    ///     YAML 配置表注册项。
    /// </summary>
    /// <typeparam name="TKey">配置主键类型。</typeparam>
    /// <typeparam name="TValue">配置项值类型。</typeparam>
    private sealed class YamlTableRegistration<TKey, TValue> : IYamlTableRegistration
        where TKey : notnull
    {
        private readonly IEqualityComparer<TKey>? _comparer;
        private readonly Func<TValue, TKey> _keySelector;
        private readonly IReadOnlyFileProvider _fileProvider;

        /// <summary>
        ///     初始化 YAML 配置表注册项。
        /// </summary>
        /// <param name="name">配置表名称。</param>
        /// <param name="relativePath">相对配置根目录的子目录。</param>
        /// <param name="schemaRelativePath">相对配置根目录的 schema 文件路径；未启用 schema 校验时为空。</param>
        /// <param name="keySelector">配置项主键提取器。</param>
        /// <param name="comparer">可选主键比较器。</param>
        /// <param name="fileProvider">只读文件提供器。</param>
        public YamlTableRegistration(
            string name,
            string relativePath,
            string? schemaRelativePath,
            Func<TValue, TKey> keySelector,
            IEqualityComparer<TKey>? comparer,
            IReadOnlyFileProvider fileProvider)
        {
            Debug.Assert(!string.IsNullOrWhiteSpace(name), "Table registrations should always have a non-empty name.");
            Debug.Assert(!string.IsNullOrWhiteSpace(relativePath),
                "Table registrations should always have a non-empty relative path.");

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(TableNameCannotBeNullOrWhiteSpaceMessage, nameof(name));
            }

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                throw new ArgumentException(RelativePathCannotBeNullOrWhiteSpaceMessage, nameof(relativePath));
            }

            Name = name;
            RelativePath = relativePath;
            SchemaRelativePath = schemaRelativePath;
            _keySelector = keySelector;
            _comparer = comparer;
            _fileProvider = fileProvider ?? throw new ArgumentNullException(nameof(fileProvider));
        }

        /// <summary>
        ///     获取配置表名称。
        /// </summary>
        public string Name
        {
            get;
        }

        /// <summary>
        ///     获取相对配置根目录的子目录。
        /// </summary>
        public string RelativePath
        {
            get;
        }

        /// <summary>
        ///     获取相对配置根目录的 schema 文件路径；未启用 schema 校验时返回空。
        /// </summary>
        public string? SchemaRelativePath
        {
            get;
        }

        /// <inheritdoc />
        public async Task<YamlTableLoadResult> LoadAsync(
            string rootPath,
            IDeserializer deserializer,
            CancellationToken cancellationToken)
        {
            var directoryPath = GetValidatedDirectoryPath(rootPath);
            var schema = await LoadSchemaAsync(rootPath, cancellationToken).ConfigureAwait(false);
            var referenceUsages = new List<YamlConfigReferenceUsage>();
            var values = await LoadValuesAsync(
                    directoryPath,
                    deserializer,
                    schema,
                    referenceUsages,
                    cancellationToken)
                .ConfigureAwait(false);
            return BuildLoadResult(directoryPath, schema, values, referenceUsages, cancellationToken);
        }

        private string GetValidatedDirectoryPath(string rootPath)
        {
            var directoryPath = _fileProvider.CombinePath(rootPath, RelativePath);
            if (_fileProvider.DirectoryExists(directoryPath))
            {
                return directoryPath;
            }

            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.ConfigDirectoryNotFound,
                Name,
                $"Config directory '{directoryPath}' was not found for table '{Name}'.",
                configDirectoryPath: directoryPath);
        }

        private async Task<YamlConfigSchema?> LoadSchemaAsync(
            string rootPath,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(SchemaRelativePath))
            {
                return null;
            }

            var schemaPath = _fileProvider.CombinePath(rootPath, SchemaRelativePath);
            return await YamlConfigSchemaValidator.LoadAsync(Name, schemaPath, _fileProvider, cancellationToken)
                .ConfigureAwait(false);
        }

        private async Task<List<TValue>> LoadValuesAsync(
            string directoryPath,
            IDeserializer deserializer,
            YamlConfigSchema? schema,
            List<YamlConfigReferenceUsage> referenceUsages,
            CancellationToken cancellationToken)
        {
            var values = new List<TValue>();
            foreach (var file in GetYamlFiles(directoryPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var yaml = await ReadYamlAsync(directoryPath, file, schema, cancellationToken)
                    .ConfigureAwait(false);
                CollectReferenceUsages(referenceUsages, schema, file, yaml);
                values.Add(DeserializeValue(deserializer, directoryPath, file, schema, yaml, cancellationToken));
            }

            return values;
        }

        private string[] GetYamlFiles(string directoryPath)
        {
            return [.. _fileProvider
                .EnumerateFiles(directoryPath)
                .Where(static path =>
                    path.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".yml", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)];
        }

        private async Task<string> ReadYamlAsync(
            string directoryPath,
            string file,
            YamlConfigSchema? schema,
            CancellationToken cancellationToken)
        {
            try
            {
                return await _fileProvider.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // 保留原始取消语义，避免热重载把会话级取消误报为配置读取失败。
                throw;
            }
            catch (Exception exception)
            {
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.ConfigFileReadFailed,
                    Name,
                    $"Failed to read config file '{file}' for table '{Name}'.",
                    configDirectoryPath: directoryPath,
                    yamlPath: file,
                    schemaPath: schema?.SchemaPath,
                    innerException: exception);
            }
        }

        private void CollectReferenceUsages(
            List<YamlConfigReferenceUsage> referenceUsages,
            YamlConfigSchema? schema,
            string file,
            string yaml)
        {
            if (schema == null)
            {
                return;
            }

            // 先按 schema 拒绝结构问题并提取跨表引用，避免被 IgnoreUnmatchedProperties 或默认值掩盖配置错误。
            referenceUsages.AddRange(
                YamlConfigSchemaValidator.ValidateAndCollectReferences(Name, schema, file, yaml));
        }

        private TValue DeserializeValue(
            IDeserializer deserializer,
            string directoryPath,
            string file,
            YamlConfigSchema? schema,
            string yaml,
            CancellationToken cancellationToken)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var value = deserializer.Deserialize<TValue>(yaml);
                if (value != null)
                {
                    return value;
                }

                throw new InvalidOperationException("YAML content was deserialized to null.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // 同步反序列化阶段也要透传会话级取消，避免把停止加载误报为 YAML 解析失败。
                throw;
            }
            catch (Exception exception)
            {
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.DeserializationFailed,
                    Name,
                    $"Failed to deserialize config file '{file}' for table '{Name}' as '{typeof(TValue).Name}'.",
                    configDirectoryPath: directoryPath,
                    yamlPath: file,
                    schemaPath: schema?.SchemaPath,
                    detail: $"Target CLR type: {typeof(TValue).FullName}.",
                    innerException: exception);
            }
        }

        private YamlTableLoadResult BuildLoadResult(
            string directoryPath,
            YamlConfigSchema? schema,
            List<TValue> values,
            List<YamlConfigReferenceUsage> referenceUsages,
            CancellationToken cancellationToken)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var table = new InMemoryConfigTable<TKey, TValue>(values, _keySelector, _comparer);
                return new YamlTableLoadResult(
                    Name,
                    table,
                    schema?.ReferencedTableNames ?? [],
                    referenceUsages,
                    registry => registry.RegisterTable(Name, table));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // 构建最终配置表时继续保留原始取消语义，避免热重载把提交前取消记录成构表失败。
                throw;
            }
            catch (Exception exception)
            {
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.TableBuildFailed,
                    Name,
                    $"Failed to build config table '{Name}' from directory '{directoryPath}'.",
                    configDirectoryPath: directoryPath,
                    schemaPath: schema?.SchemaPath,
                    innerException: exception);
            }
        }
    }

    /// <summary>
    ///     表示单个注册项加载完成后的中间结果。
    ///     该结果同时携带配置表实例、schema 声明的依赖关系和 YAML 中提取出的实际引用，以便在批量提交前完成跨表一致性校验。
    /// </summary>
    private sealed class YamlTableLoadResult
    {
        /// <summary>
        ///     初始化一个表加载结果。
        /// </summary>
        /// <param name="name">配置表名称。</param>
        /// <param name="table">已构建好的配置表。</param>
        /// <param name="referencedTableNames">schema 声明的依赖表名称集合。</param>
        /// <param name="referenceUsages">YAML 中提取出的实际引用集合。</param>
        /// <param name="register">The typed commit captured while key/value types are still known.</param>
        public YamlTableLoadResult(
            string name,
            IConfigTable table,
            IReadOnlyCollection<string> referencedTableNames,
            IReadOnlyCollection<YamlConfigReferenceUsage> referenceUsages,
            Action<IConfigRegistry> register)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(table);
            ArgumentNullException.ThrowIfNull(referencedTableNames);
            ArgumentNullException.ThrowIfNull(referenceUsages);

            Name = name;
            Table = table;
            ReferencedTableNames = referencedTableNames;
            ReferenceUsages = referenceUsages;
            _register = register;
        }

        private readonly Action<IConfigRegistry> _register;

        /// <summary>Commits the typed table only after the complete load batch has passed validation.</summary>
        /// <param name="registry">The destination registry.</param>
        public void Register(IConfigRegistry registry) => _register(registry);

        /// <summary>
        ///     获取配置表名称。
        /// </summary>
        public string Name
        {
            get;
        }

        /// <summary>
        ///     获取已构建好的配置表。
        /// </summary>
        public IConfigTable Table
        {
            get;
        }

        /// <summary>
        ///     获取 schema 声明的依赖表名称集合。
        /// </summary>
        public IReadOnlyCollection<string> ReferencedTableNames
        {
            get;
        }

        /// <summary>
        ///     获取 YAML 中提取出的实际引用集合。
        /// </summary>
        public IReadOnlyCollection<YamlConfigReferenceUsage> ReferenceUsages
        {
            get;
        }
    }
}
