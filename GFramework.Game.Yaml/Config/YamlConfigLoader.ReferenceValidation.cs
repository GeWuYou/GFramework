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
///     承载 YAML 配置跨表引用完整性校验实现。
/// </summary>
public sealed partial class YamlConfigLoader
{
    /// <summary>
    ///     负责在所有注册项加载完成后执行跨表引用校验。
    ///     该阶段在真正写入注册表之前运行，确保任何缺失目标表、主键类型不兼容或目标行不存在的情况都会整体回滚。
    /// </summary>
    private static class CrossTableReferenceValidator
    {
        private delegate bool IntegerTryParseDelegate<T>(
            string? value,
            NumberStyles style,
            IFormatProvider? provider,
            out T result);

        /// <summary>
        ///     使用本轮新加载结果与注册表中保留的旧表，一起验证跨表引用是否全部有效。
        /// </summary>
        /// <param name="registry">当前配置注册表。</param>
        /// <param name="loadedTables">本轮加载出的配置表集合。</param>
        public static void Validate(IConfigRegistry registry, IReadOnlyCollection<YamlTableLoadResult> loadedTables)
        {
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(loadedTables);

            var loadedTableLookup = loadedTables.ToDictionary(static table => table.Name, StringComparer.Ordinal);

            foreach (var loadedTable in loadedTables)
            {
                foreach (var referenceUsage in loadedTable.ReferenceUsages)
                {
                    if (!TryResolveTargetTable(registry, loadedTableLookup, referenceUsage.ReferencedTableName,
                            out var targetTable))
                    {
                        throw ConfigLoadExceptionFactory.Create(
                            ConfigLoadFailureKind.ReferencedTableNotFound,
                            loadedTable.Name,
                            $"Config file '{referenceUsage.YamlPath}' property '{referenceUsage.DisplayPath}' references table '{referenceUsage.ReferencedTableName}', but that table is not available in the current loader batch or registry.",
                            yamlPath: referenceUsage.YamlPath,
                            schemaPath: referenceUsage.SchemaPath,
                            displayPath: referenceUsage.DisplayPath,
                            referencedTableName: referenceUsage.ReferencedTableName,
                            rawValue: referenceUsage.RawValue);
                    }

                    if (!TryConvertReferenceKey(referenceUsage, targetTable.KeyType, out var convertedKey,
                            out var conversionError))
                    {
                        throw ConfigLoadExceptionFactory.Create(
                            ConfigLoadFailureKind.ReferenceKeyTypeMismatch,
                            loadedTable.Name,
                            $"Config file '{referenceUsage.YamlPath}' property '{referenceUsage.DisplayPath}' cannot target table '{referenceUsage.ReferencedTableName}' with key type '{targetTable.KeyType.Name}'. {conversionError}",
                            yamlPath: referenceUsage.YamlPath,
                            schemaPath: referenceUsage.SchemaPath,
                            displayPath: referenceUsage.DisplayPath,
                            referencedTableName: referenceUsage.ReferencedTableName,
                            rawValue: referenceUsage.RawValue,
                            detail: conversionError);
                    }

                    if (!ContainsKey(targetTable, convertedKey!))
                    {
                        throw ConfigLoadExceptionFactory.Create(
                            ConfigLoadFailureKind.ReferencedKeyNotFound,
                            loadedTable.Name,
                            $"Config file '{referenceUsage.YamlPath}' property '{referenceUsage.DisplayPath}' references missing key '{referenceUsage.RawValue}' in table '{referenceUsage.ReferencedTableName}'.",
                            yamlPath: referenceUsage.YamlPath,
                            schemaPath: referenceUsage.SchemaPath,
                            displayPath: referenceUsage.DisplayPath,
                            referencedTableName: referenceUsage.ReferencedTableName,
                            rawValue: referenceUsage.RawValue);
                    }
                }
            }
        }

        private static bool TryResolveTargetTable(
            IConfigRegistry registry,
            IReadOnlyDictionary<string, YamlTableLoadResult> loadedTableLookup,
            string tableName,
            out IConfigTable table)
        {
            if (loadedTableLookup.TryGetValue(tableName, out var loadedTable))
            {
                table = loadedTable.Table;
                return true;
            }

            if (registry.TryGetTable(tableName, out var registeredTable) && registeredTable != null)
            {
                table = registeredTable;
                return true;
            }

            table = null!;
            return false;
        }

        private static bool TryConvertReferenceKey(
            YamlConfigReferenceUsage referenceUsage,
            Type targetKeyType,
            out object? convertedKey,
            out string errorMessage)
        {
            convertedKey = null;
            errorMessage = string.Empty;

            if (referenceUsage.ValueType == YamlConfigSchemaPropertyType.String)
            {
                if (targetKeyType != typeof(string))
                {
                    errorMessage =
                        $"Reference values declared as schema type 'string' can currently only target string-key tables, but the target key type is '{targetKeyType.Name}'.";
                    return false;
                }

                convertedKey = referenceUsage.RawValue;
                return true;
            }

            if (referenceUsage.ValueType != YamlConfigSchemaPropertyType.Integer)
            {
                errorMessage =
                    $"Reference values currently only support schema scalar types 'string' and 'integer', but the actual type is '{referenceUsage.ValueType}'.";
                return false;
            }

            return TryConvertIntegerKey(referenceUsage.RawValue, targetKeyType, out convertedKey, out errorMessage);
        }

        private static bool TryConvertIntegerKey(
            string rawValue,
            Type targetKeyType,
            out object? convertedKey,
            out string errorMessage)
        {
            convertedKey = null;
            errorMessage = string.Empty;

            if (TryConvertIntegerKey<int>(rawValue, targetKeyType, typeof(int), int.TryParse, out convertedKey) ||
                TryConvertIntegerKey<long>(rawValue, targetKeyType, typeof(long), long.TryParse, out convertedKey) ||
                TryConvertIntegerKey<short>(rawValue, targetKeyType, typeof(short), short.TryParse, out convertedKey) ||
                TryConvertIntegerKey<byte>(rawValue, targetKeyType, typeof(byte), byte.TryParse, out convertedKey) ||
                TryConvertIntegerKey<uint>(rawValue, targetKeyType, typeof(uint), uint.TryParse, out convertedKey) ||
                TryConvertIntegerKey<ulong>(rawValue, targetKeyType, typeof(ulong), ulong.TryParse, out convertedKey) ||
                TryConvertIntegerKey<ushort>(rawValue, targetKeyType, typeof(ushort), ushort.TryParse, out convertedKey) ||
                TryConvertIntegerKey<sbyte>(rawValue, targetKeyType, typeof(sbyte), sbyte.TryParse, out convertedKey))
            {
                return true;
            }

            errorMessage =
                $"Reference value '{rawValue}' cannot be converted to supported target key type '{targetKeyType.Name}'. Integer references currently support the standard signed and unsigned integer CLR key types.";
            return false;
        }

        private static bool TryConvertIntegerKey<T>(
            string rawValue,
            Type targetKeyType,
            Type supportedType,
            IntegerTryParseDelegate<T> tryParse,
            out object? convertedKey)
            where T : struct
        {
            convertedKey = null;
            if (targetKeyType != supportedType ||
                !tryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedValue))
            {
                return false;
            }

            convertedKey = parsedValue;
            return true;
        }

        private static bool ContainsKey(IConfigTable table, object key) => table.ContainsKey(key);

    }
}
