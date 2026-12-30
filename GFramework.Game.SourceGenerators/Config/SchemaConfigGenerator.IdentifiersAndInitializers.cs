// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载生成标识符规范化、路径处理与默认初始化表达式构建逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    /// <summary>
    ///     将 schema 字段名转换并验证为生成代码可直接使用的属性标识符。
    ///     生成器会在这里拒绝无法映射为合法 C# 标识符的外部输入，避免生成源码后才在编译阶段失败。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="schemaName">Schema 原始字段名。</param>
    /// <param name="propertyName">生成后的属性名。</param>
    /// <param name="diagnostic">字段名非法时生成的诊断。</param>
    /// <returns>是否成功生成合法属性标识符。</returns>
    private static bool TryBuildPropertyIdentifier(
        string filePath,
        string displayPath,
        string schemaName,
        out string propertyName,
        out DiagnosticInfo? diagnostic)
    {
        propertyName = ToPascalCase(schemaName);
        if (SyntaxFacts.IsValidIdentifier(propertyName))
        {
            diagnostic = null;
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.InvalidGeneratedIdentifier,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            schemaName,
            propertyName);
        return false;
    }

    /// <summary>
    ///     记录同一对象节点内已分配的生成属性名，并在 schema key 归一化后发生冲突时返回明确诊断。
    ///     该校验会在生成器进入源码发射前阻止重复属性、查询方法与索引成员名落入后续编译阶段。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">当前字段的逻辑路径。</param>
    /// <param name="schemaName">当前字段的原始 schema key。</param>
    /// <param name="propertyName">当前字段归一化后的 CLR 属性名。</param>
    /// <param name="schemaKeyByGeneratedPropertyName">同一对象内已分配的属性名与原始 schema key 对照表。</param>
    /// <param name="diagnostic">检测到冲突时返回的诊断。</param>
    /// <returns>当生成属性名在当前对象作用域内唯一时返回 <see langword="true" />。</returns>
    private static bool TryRegisterGeneratedPropertyName(
        string filePath,
        string displayPath,
        string schemaName,
        string propertyName,
        IDictionary<string, string> schemaKeyByGeneratedPropertyName,
        out DiagnosticInfo? diagnostic)
    {
        if (!schemaKeyByGeneratedPropertyName.TryGetValue(propertyName, out var existingSchemaName))
        {
            schemaKeyByGeneratedPropertyName.Add(propertyName, schemaName);
            diagnostic = null;
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.DuplicateGeneratedIdentifier,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            schemaName,
            propertyName,
            existingSchemaName);
        return false;
    }

    /// <summary>
    ///     将 schema 文件名派生的根实体名验证为生成代码可直接使用的根类型标识符。
    ///     这里与属性名验证保持一致，避免文件名中的前导数字或其他非法字符把根配置类型/表类型生成为无效 C# 标识符。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="schemaBaseName">去除扩展名后的 schema 基础名。</param>
    /// <param name="entityName">验证后的实体名。</param>
    /// <param name="rootClassName">验证后的根配置类型名。</param>
    /// <param name="diagnostic">根类型名非法时生成的诊断。</param>
    /// <returns>是否成功生成合法的根类型标识符。</returns>
    private static bool TryBuildRootTypeIdentifiers(
        string filePath,
        string schemaBaseName,
        out string entityName,
        out string rootClassName,
        out DiagnosticInfo? diagnostic)
    {
        entityName = ToPascalCase(schemaBaseName);
        rootClassName = $"{entityName}Config";
        if (SyntaxFacts.IsValidIdentifier(rootClassName))
        {
            diagnostic = null;
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.InvalidGeneratedIdentifier,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            "<root>",
            schemaBaseName,
            rootClassName);
        return false;
    }

    /// <summary>
    ///     从 schema 文件路径提取实体基础名。
    /// </summary>
    /// <param name="path">Schema 文件路径。</param>
    /// <returns>去掉扩展名和 <c>.schema</c> 后缀的实体基础名。</returns>
    private static string GetSchemaBaseName(string path)
    {
        var fileName = Path.GetFileName(path);
        if (fileName.EndsWith(".schema.json", StringComparison.OrdinalIgnoreCase))
        {
            return fileName.Substring(0, fileName.Length - ".schema.json".Length);
        }

        return Path.GetFileNameWithoutExtension(fileName);
    }

    private const string DefaultSchemaDirectory = "schemas";
    private const string SchemaDirectoryBuildPropertyKey = "build_property.GFrameworkConfigSchemaDirectory";

    /// <summary>
    ///     从 MSBuild <c>GFrameworkConfigSchemaDirectory</c> 属性解析并规范化 schema 根目录相对路径。
    ///     未显式配置或包含非法路径段时回退到默认 <c>schemas</c>。
    /// </summary>
    /// <param name="globalOptions">Roslyn 提供的全局分析器配置选项。</param>
    /// <returns>规范化后的 schema 根目录相对路径。</returns>
    private static string ResolveConfiguredSchemaDirectory(
        global::Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions globalOptions)
    {
        if (!globalOptions.TryGetValue(SchemaDirectoryBuildPropertyKey, out var configuredDirectory) ||
            string.IsNullOrWhiteSpace(configuredDirectory))
        {
            return DefaultSchemaDirectory;
        }

        return NormalizeConfigRelativePath(configuredDirectory) ?? DefaultSchemaDirectory;
    }

    /// <summary>
    ///     解析生成注册辅助时要使用的 schema 相对路径。
    ///     生成器优先保留 <paramref name="schemaDirectory" /> 目录以下的相对路径，
    ///     以便消费端通过 <c>GFrameworkConfigSchemaDirectory</c> 自定义目录时运行时注册路径保持一致。
    /// </summary>
    /// <param name="path">Schema 文件路径。</param>
    /// <param name="schemaDirectory">规范化后的 schema 根目录相对路径。</param>
    /// <returns>用于运行时注册的 schema 相对路径。</returns>
    private static string GetSchemaRelativePath(string path, string schemaDirectory)
    {
        var normalizedPath = path.Replace('\\', '/');
        var rootMarker = $"{schemaDirectory}/";
        var nestedMarker = $"/{schemaDirectory}/";

        if (normalizedPath.StartsWith(rootMarker, StringComparison.OrdinalIgnoreCase))
        {
            return normalizedPath;
        }

        var nestedMarkerIndex = normalizedPath.LastIndexOf(nestedMarker, StringComparison.OrdinalIgnoreCase);
        if (nestedMarkerIndex >= 0)
        {
            return normalizedPath.Substring(nestedMarkerIndex + 1);
        }

        return $"{schemaDirectory}/{Path.GetFileName(path)}";
    }

    /// <summary>
    ///     根据 schema 文件相对于配置根目录的子目录路径构建 HintName 前缀，
    ///     防止不同子目录下的同名 schema 在 <c>AddSource</c> 时发生 HintName 冲突。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="schemaDirectory">规范化后的 schema 根目录相对路径。</param>
    /// <returns>顶层 schema 返回空字符串；子目录 schema 返回带尾部点号的安全前缀。</returns>
    private static string GetHintNamePrefix(string filePath, string schemaDirectory)
    {
        var normalizedPath = filePath.Replace('\\', '/');
        var rootMarker = $"{schemaDirectory}/";
        var nestedMarker = $"/{schemaDirectory}/";

        string? relativeUnderRoot = null;
        if (normalizedPath.StartsWith(rootMarker, StringComparison.OrdinalIgnoreCase))
        {
            relativeUnderRoot = normalizedPath.Substring(rootMarker.Length);
        }
        else
        {
            var nestedMarkerIndex = normalizedPath.LastIndexOf(nestedMarker, StringComparison.OrdinalIgnoreCase);
            if (nestedMarkerIndex >= 0)
            {
                relativeUnderRoot = normalizedPath.Substring(nestedMarkerIndex + nestedMarker.Length);
            }
            else if (!Path.IsPathRooted(normalizedPath))
            {
                relativeUnderRoot = normalizedPath;
            }
        }

        if (string.IsNullOrEmpty(relativeUnderRoot))
        {
            return string.Empty;
        }

        var lastSlash = relativeUnderRoot!.LastIndexOf('/');
        if (lastSlash <= 0)
        {
            return string.Empty;
        }

        var relativeDir = relativeUnderRoot.Substring(0, lastSlash);
        var sanitizedSegments = relativeDir
            .Split(['/'], StringSplitOptions.RemoveEmptyEntries)
            .Where(static segment => !string.Equals(segment, ".", StringComparison.Ordinal))
            .Select(SanitizeHintNameSegment)
            .Where(static segment => segment.Length > 0)
            .ToArray();

        return sanitizedSegments.Length == 0
            ? string.Empty
            : $"{string.Join(".", sanitizedSegments)}.";
    }

    private static string SanitizeHintNameSegment(string segment)
    {
        var builder = new StringBuilder(segment.Length);
        foreach (var ch in segment)
        {
            builder.Append(char.IsLetterOrDigit(ch) || ch is '_' or '-' ? ch : '_');
        }

        return builder.ToString();
    }

    /// <summary>
    ///     当同一编译中存在多个同名 schema（例如不同子目录下的 <c>monster.schema.json</c>）时，
    ///     利用相对子目录路径消歧生成的实体类型名、表类型名、绑定类型名及表注册名，
    ///     同时对无冲突的单个 schema 保持完全向后兼容的命名输出。
    /// </summary>
    /// <param name="rawSchemas">当前编译中成功解析的全部 schema 集合。</param>
    /// <returns>按确定性顺序排列且无类型名冲突的 schema 列表。</returns>
    private static SchemaFileSpec[] DisambiguateCollidingSchemas(EquatableArray<SchemaFileSpec> rawSchemas)
    {
        var ordered = rawSchemas
            .OrderBy(static schema => schema.TableRegistrationName, StringComparer.Ordinal)
            .ThenBy(static schema => schema.SchemaRelativePath, StringComparer.Ordinal)
            .ToArray();

        var entityNameCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var schema in ordered)
        {
            entityNameCounts[schema.EntityName] =
                entityNameCounts.TryGetValue(schema.EntityName, out var count) ? count + 1 : 1;
        }

        if (!entityNameCounts.Values.Any(static count => count > 1))
        {
            return ordered;
        }

        var allocatedEntityNames = new HashSet<string>(StringComparer.Ordinal);
        var allocatedTableNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var schema in ordered)
        {
            if (entityNameCounts[schema.EntityName] == 1)
            {
                allocatedEntityNames.Add(schema.EntityName);
                allocatedTableNames.Add(schema.TableRegistrationName);
            }
        }

        var resolved = new SchemaFileSpec[ordered.Length];
        for (var index = 0; index < ordered.Length; index++)
        {
            var schema = ordered[index];
            if (entityNameCounts[schema.EntityName] == 1)
            {
                resolved[index] = schema;
                continue;
            }

            resolved[index] = DisambiguateSingleSchema(schema, allocatedEntityNames, allocatedTableNames);
        }

        return [.. resolved
            .OrderBy(static schema => schema.TableRegistrationName, StringComparer.Ordinal)
            .ThenBy(static schema => schema.SchemaRelativePath, StringComparer.Ordinal)];
    }

    private static SchemaFileSpec DisambiguateSingleSchema(
        SchemaFileSpec schema,
        ISet<string> allocatedEntityNames,
        ISet<string> allocatedTableNames)
    {
        var dirPrefix = BuildDirectoryIdentifierPrefix(schema.HintNamePrefix);
        var candidateEntity = string.IsNullOrEmpty(dirPrefix)
            ? schema.EntityName
            : $"{dirPrefix}{schema.EntityName}";
        if (!SyntaxFacts.IsValidIdentifier($"{candidateEntity}Config"))
        {
            candidateEntity = schema.EntityName;
        }

        var uniqueEntity = AllocateUniqueName(candidateEntity, allocatedEntityNames);
        var relativeSubdir = schema.HintNamePrefix.TrimEnd('.').Replace('.', '/');
        var candidateTableName = string.IsNullOrEmpty(relativeSubdir)
            ? schema.TableRegistrationName
            : $"{relativeSubdir}/{schema.TableRegistrationName}";
        var uniqueTableName = AllocateUniqueName(candidateTableName, allocatedTableNames);

        var disambiguatedClassName = $"{uniqueEntity}Config";
        var disambiguatedTableName = $"{uniqueEntity}Table";
        var disambiguatedConfigPath =
            !schema.HasExplicitConfigRelativePath &&
            !string.IsNullOrEmpty(relativeSubdir)
                ? uniqueTableName
                : schema.ConfigRelativePath;

        return schema with
        {
            EntityName = uniqueEntity,
            ClassName = disambiguatedClassName,
            TableName = disambiguatedTableName,
            TableRegistrationName = uniqueTableName,
            ConfigRelativePath = disambiguatedConfigPath,
            RootObject = schema.RootObject with
            {
                ClassName = disambiguatedClassName,
            },
        };
    }

    private static string BuildDirectoryIdentifierPrefix(string hintNamePrefix)
    {
        if (string.IsNullOrEmpty(hintNamePrefix))
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        foreach (var rawSegment in hintNamePrefix.Split(['.'], StringSplitOptions.RemoveEmptyEntries))
        {
            var token = ToPascalCase(rawSegment);
            if (!string.IsNullOrEmpty(token))
            {
                builder.Append(token);
            }
        }

        return builder.ToString();
    }

    private static string AllocateUniqueName(string baseName, ISet<string> allocated)
    {
        if (allocated.Add(baseName))
        {
            return baseName;
        }

        var suffix = 2;
        while (true)
        {
            var candidate = $"{baseName}{suffix.ToString(CultureInfo.InvariantCulture)}";
            if (allocated.Add(candidate))
            {
                return candidate;
            }

            suffix++;
        }
    }

    /// <summary>
    ///     将 schema 名称转换为 PascalCase 标识符。
    /// </summary>
    /// <param name="value">原始名称。</param>
    /// <returns>PascalCase 标识符。</returns>
    private static string ToPascalCase(string value)
    {
        var tokens = value
            .Split(['-', '_', '.', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(static token =>
                char.ToUpperInvariant(token[0]) + token.Substring(1))
            .ToArray();

        return tokens.Length == 0 ? "Config" : string.Concat(tokens);
    }

    /// <summary>
    ///     将 PascalCase 标识符转换为 camelCase 字段名。
    /// </summary>
    /// <param name="value">PascalCase 标识符。</param>
    /// <returns>适合作为私有字段名的 camelCase 标识符。</returns>
    private static string ToCamelCase(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        if (value.Length == 1)
        {
            return char.ToLowerInvariant(value[0]).ToString();
        }

        return char.ToLowerInvariant(value[0]) + value.Substring(1);
    }

    /// <summary>
    ///     将 schema 字段路径转换为可用于生成引用元数据成员的 PascalCase 标识符。
    /// </summary>
    /// <param name="displayPath">Schema 字段路径。</param>
    /// <returns>稳定的成员名。</returns>
    private static string BuildReferenceMemberName(string displayPath)
    {
        var segments = displayPath.Split(['.'], StringSplitOptions.RemoveEmptyEntries);
        var builder = new StringBuilder();

        foreach (var segment in segments)
        {
            var normalizedSegment = segment
                .Replace("[]", "Items")
                .Replace('[', ' ')
                .Replace(']', ' ');
            builder.Append(ToPascalCase(normalizedSegment));
        }

        return builder.Length == 0 ? "Reference" : builder.ToString();
    }

    /// <summary>
    ///     为 AdditionalFiles 诊断创建值相等文件位置。
    /// </summary>
    /// <param name="path">文件路径。</param>
    /// <returns>指向文件开头的值相等位置。</returns>
    private static LocationInfo CreateFileLocationInfo(string path)
    {
        return new LocationInfo(
            path,
            TextSpan.FromBounds(0, 0),
            new LinePositionSpan(new LinePosition(0, 0), new LinePosition(0, 0)));
    }

    /// <summary>
    ///     读取字符串元数据。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="propertyName">元数据字段名。</param>
    /// <returns>非空字符串值；不存在时返回空。</returns>
    private static string? TryGetMetadataString(SimpleJsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var metadataElement) ||
            metadataElement.ValueKind != SimpleJsonValueKind.String)
        {
            return null;
        }

        var value = metadataElement.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>
    ///     创建统一格式的无效查询索引元数据诊断。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="reason">具体失败原因。</param>
    /// <returns>稳定的查询索引诊断。</returns>
    private static DiagnosticInfo CreateInvalidLookupIndexDiagnostic(
        string filePath,
        string displayPath,
        string reason)
    {
        return DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.InvalidLookupIndexMetadata,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            LookupIndexMetadataKey,
            reason);
    }

    /// <summary>
    ///     读取布尔元数据。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="propertyName">元数据字段名。</param>
    /// <returns>布尔元数据值；不存在时返回空。</returns>
    private static (bool? Value, string? Diagnostic) TryGetMetadataBoolean(SimpleJsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var metadataElement))
        {
            return (null, null);
        }

        if (metadataElement.ValueKind != SimpleJsonValueKind.True &&
            metadataElement.ValueKind != SimpleJsonValueKind.False)
        {
            return (null, $"Expected a JSON boolean but found '{metadataElement.ValueKind}'.");
        }

        return (metadataElement.GetBoolean(), null);
    }

    /// <summary>
    ///     判断某个已支持的索引标量映射是否需要在查询辅助中生成空值守卫。
    ///     这里必须显式枚举所有已支持的 schema 标量类型，避免未来新增引用类型标量时静默漏掉空检查。
    /// </summary>
    /// <param name="typeSpec">生成字段的标量类型模型。</param>
    /// <returns>需要在生成的索引查询辅助中保护 <see langword="null" /> 参数时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="InvalidOperationException">当前受支持的标量映射未被完整分类时抛出。</exception>
    private static bool RequiresIndexedLookupNullGuard(SchemaTypeSpec typeSpec)
    {
        return typeSpec.SchemaType switch
        {
            "integer" => false,
            "number" => false,
            "boolean" => false,
            "string" => true,
            _ => throw new InvalidOperationException(
                $"Indexed lookup null-guard classification does not cover schema scalar type '{typeSpec.SchemaType}' mapped to '{typeSpec.ClrType}'."),
        };
    }

    /// <summary>
    ///     解析 schema 顶层配置目录元数据。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="element">Schema 顶层节点。</param>
    /// <param name="defaultRelativePath">默认配置目录。</param>
    /// <returns>最终使用的配置目录、是否由 <c>x-gframework-config-path</c> 显式指定以及可能的诊断。</returns>
    private static (string? Path, bool IsExplicit, DiagnosticInfo? Diagnostic) ResolveConfigRelativePath(
        string filePath,
        SimpleJsonElement element,
        string defaultRelativePath)
    {
        if (!element.TryGetProperty(ConfigPathMetadataKey, out var configPathElement))
        {
            return (defaultRelativePath, false, null);
        }

        if (configPathElement.ValueKind != SimpleJsonValueKind.String)
        {
            return (
                null,
                false,
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidConfigRelativePathMetadata,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    ConfigPathMetadataKey,
                    $"Expected a JSON string but found '{configPathElement.ValueKind}'."));
        }

        var configuredPath = configPathElement.GetString();
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return (
                null,
                false,
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidConfigRelativePathMetadata,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    ConfigPathMetadataKey,
                    "Path cannot be null, empty, or whitespace."));
        }

        var normalizedPath = NormalizeConfigRelativePath(configuredPath!);
        if (normalizedPath is null)
        {
            return (
                null,
                false,
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidConfigRelativePathMetadata,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    ConfigPathMetadataKey,
                    "Path must be relative and cannot contain '..' segments."));
        }

        return (normalizedPath, true, null);
    }

    /// <summary>
    ///     标准化配置目录元数据，统一斜杠并拒绝逃逸配置根目录的写法。
    /// </summary>
    /// <param name="configuredPath">Schema 中声明的相对目录。</param>
    /// <returns>标准化后的相对目录；无效时返回空。</returns>
    private static string? NormalizeConfigRelativePath(string configuredPath)
    {
        var normalizedPath = configuredPath.Replace('\\', '/').Trim();
        if (string.IsNullOrWhiteSpace(normalizedPath) ||
            normalizedPath.StartsWith("/", StringComparison.Ordinal) ||
            Path.IsPathRooted(normalizedPath))
        {
            return null;
        }

        var normalizedSegments = new List<string>();
        foreach (var segment in normalizedPath.Split(['/'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (string.Equals(segment, ".", StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(segment, "..", StringComparison.Ordinal))
            {
                return null;
            }

            normalizedSegments.Add(segment);
        }

        return normalizedSegments.Count == 0 ? null : string.Join("/", normalizedSegments);
    }

    /// <summary>
    ///     为标量字段构建可直接生成到属性上的默认值初始化器。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="schemaType">标量类型。</param>
    /// <returns>初始化器源码；不兼容时返回空。</returns>
    private static string? TryBuildScalarInitializer(SimpleJsonElement element, string schemaType)
    {
        if (!element.TryGetProperty("default", out var defaultElement))
        {
            return null;
        }

        return schemaType switch
        {
            "integer" when defaultElement.ValueKind == SimpleJsonValueKind.Number &&
                           defaultElement.TryGetInt32(out var intValue) =>
                $" = {intValue.ToString(CultureInfo.InvariantCulture)};",
            "number" when defaultElement.ValueKind == SimpleJsonValueKind.Number =>
                $" = {defaultElement.GetDouble().ToString(CultureInfo.InvariantCulture)};",
            "boolean" when defaultElement.ValueKind == SimpleJsonValueKind.True => " = true;",
            "boolean" when defaultElement.ValueKind == SimpleJsonValueKind.False => " = false;",
            "string" when defaultElement.ValueKind == SimpleJsonValueKind.String =>
                $" = {SymbolDisplay.FormatLiteral(defaultElement.GetString() ?? string.Empty, quote: true)};",
            _ => null,
        };
    }

    /// <summary>
    ///     为标量数组构建默认值初始化器。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="itemType">元素类型。</param>
    /// <param name="itemClrType">元素 CLR 类型。</param>
    /// <returns>初始化器源码；不兼容时返回空。</returns>
    private static string? TryBuildArrayInitializer(SimpleJsonElement element, string itemType, string itemClrType)
    {
        if (!element.TryGetProperty("default", out var defaultElement) ||
            defaultElement.ValueKind != SimpleJsonValueKind.Array)
        {
            return null;
        }

        var items = new List<string>();
        foreach (var item in defaultElement.EnumerateArray())
        {
            var literal = itemType switch
            {
                "integer" when item.ValueKind == SimpleJsonValueKind.Number && item.TryGetInt32(out var intValue) =>
                    intValue.ToString(CultureInfo.InvariantCulture),
                "number" when item.ValueKind == SimpleJsonValueKind.Number =>
                    item.GetDouble().ToString(CultureInfo.InvariantCulture),
                "boolean" when item.ValueKind == SimpleJsonValueKind.True => "true",
                "boolean" when item.ValueKind == SimpleJsonValueKind.False => "false",
                "string" when item.ValueKind == SimpleJsonValueKind.String =>
                    SymbolDisplay.FormatLiteral(item.GetString() ?? string.Empty, quote: true),
                _ => string.Empty,
            };

            if (string.IsNullOrEmpty(literal))
            {
                return null;
            }

            items.Add(literal);
        }

        return $" = new {itemClrType}[] {{ {string.Join(", ", items)} }};";
    }
}
