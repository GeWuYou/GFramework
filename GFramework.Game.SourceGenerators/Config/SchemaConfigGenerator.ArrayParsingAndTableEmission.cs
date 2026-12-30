// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载数组属性解析与配置表主类型源码发射逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    /// <summary>
    ///     解析数组属性，支持标量数组与对象数组。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="property">属性 JSON 节点。</param>
    /// <param name="context">属性解析共享上下文。</param>
    /// <returns>解析后的属性信息或诊断。</returns>
    private static ParsedPropertyResult ParseArrayProperty(
        string filePath,
        SimpleJsonProperty property,
        PropertyParseContext context)
    {
        if (context.IsIndexedLookup)
        {
            return ParsedPropertyResult.FromDiagnostic(
                CreateInvalidLookupIndexDiagnostic(filePath, context.DisplayPath, LookupIndexTopLevelScalarOnlyMessage));
        }

        if (!TryGetArrayItemSchema(filePath, property, context.DisplayPath, out var itemsElement, out var itemType, out var diagnostic))
        {
            return ParsedPropertyResult.FromDiagnostic(diagnostic!.Value);
        }

        if (!TryValidateStringFormatMetadata(filePath, $"{context.DisplayPath}[]", itemsElement, itemType,
                out var formatDiagnostic))
        {
            return ParsedPropertyResult.FromDiagnostic(formatDiagnostic!.Value);
        }

        return itemType switch
        {
            "integer" or "number" or "boolean" or "string" =>
                CreateScalarArrayPropertyResult(property, context, itemsElement, itemType),
            "object" => CreateObjectArrayPropertyResult(filePath, property, context, itemsElement),
            _ => ParsedPropertyResult.FromDiagnostic(CreateUnsupportedArrayItemDiagnostic(
                filePath,
                context.DisplayPath,
                $"array<{itemType}>")),
        };
    }

    /// <summary>
    ///     Reads the <c>items.type</c> declaration required by the supported array schema subset.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="property">Array property JSON node.</param>
    /// <param name="displayPath">Logical schema path.</param>
    /// <param name="itemsElement">Array item schema node when present.</param>
    /// <param name="itemType">Array item schema type when present.</param>
    /// <param name="diagnostic">Diagnostic explaining an invalid declaration.</param>
    /// <returns><see langword="true" /> when the array item schema is supported by the parser.</returns>
    private static bool TryGetArrayItemSchema(
        string filePath,
        SimpleJsonProperty property,
        string displayPath,
        out SimpleJsonElement itemsElement,
        out string itemType,
        out DiagnosticInfo? diagnostic)
    {
        if (property.Value.TryGetProperty("items", out itemsElement) &&
            itemsElement.ValueKind == SimpleJsonValueKind.Object &&
            itemsElement.TryGetProperty("type", out var itemTypeElement) &&
            itemTypeElement.ValueKind == SimpleJsonValueKind.String)
        {
            itemType = itemTypeElement.GetString() ?? string.Empty;
            diagnostic = null;
            return true;
        }

        itemType = string.Empty;
        var itemDescription = "array";
        if (itemsElement.ValueKind == SimpleJsonValueKind.Object &&
            itemsElement.TryGetProperty("type", out var unsupportedTypeElement) &&
            unsupportedTypeElement.ValueKind == SimpleJsonValueKind.String)
        {
            itemDescription = $"array<{unsupportedTypeElement.GetString() ?? string.Empty}>";
        }

        diagnostic = CreateUnsupportedArrayItemDiagnostic(filePath, displayPath, itemDescription);
        return false;
    }

    /// <summary>
    ///     Builds an array property whose items are scalar values.
    /// </summary>
    /// <param name="property">Array property JSON node.</param>
    /// <param name="context">Property parsing context.</param>
    /// <param name="itemsElement">Array item schema node.</param>
    /// <param name="itemType">Array item scalar schema type.</param>
    /// <returns>Parsed array property model.</returns>
    private static ParsedPropertyResult CreateScalarArrayPropertyResult(
        SimpleJsonProperty property,
        PropertyParseContext context,
        SimpleJsonElement itemsElement,
        string itemType)
    {
        var itemClrType = itemType switch
        {
            "integer" => "int",
            "number" => "double",
            "boolean" => "bool",
            _ => "string",
        };

        return ParsedPropertyResult.FromProperty(new SchemaPropertySpec(
            property.Name,
            context.DisplayPath,
            context.PropertyName,
            context.IsRequired,
            context.Title,
            context.Description,
IsIndexedLookup: false,
            new SchemaTypeSpec(
                SchemaNodeKind.Array,
                "array",
                $"global::System.Collections.Generic.IReadOnlyList<{itemClrType}>",
                TryBuildArrayInitializer(property.Value, itemType, itemClrType) ??
                $" = global::System.Array.Empty<{itemClrType}>();",
                TryBuildEnumDocumentation(property.Value, "array") ??
                TryBuildEnumDocumentation(itemsElement, itemType),
                TryBuildConstraintDocumentation(property.Value, "array"),
                context.RefTableName,
NestedObject: null,
                new SchemaTypeSpec(
                    SchemaNodeKind.Scalar,
                    itemType,
                    itemClrType,
Initializer: null,
                    TryBuildEnumDocumentation(itemsElement, itemType),
                    TryBuildConstraintDocumentation(itemsElement, itemType),
                    context.RefTableName,
NestedObject: null,
ItemTypeSpec: null))));
    }

    /// <summary>
    ///     Builds an array property whose items are nested object values.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="property">Array property JSON node.</param>
    /// <param name="context">Property parsing context.</param>
    /// <param name="itemsElement">Array item schema node.</param>
    /// <returns>Parsed array property model or an object-array diagnostic.</returns>
    private static ParsedPropertyResult CreateObjectArrayPropertyResult(
        string filePath,
        SimpleJsonProperty property,
        PropertyParseContext context,
        SimpleJsonElement itemsElement)
    {
        if (!string.IsNullOrWhiteSpace(context.RefTableName))
        {
            return ParsedPropertyResult.FromDiagnostic(
                CreateUnsupportedArrayItemDiagnostic(filePath, context.DisplayPath, "array<object>-ref"));
        }

        var objectResult = ParseObjectSpec(
            filePath,
            itemsElement,
            $"{context.DisplayPath}[]",
            $"{context.PropertyName}ItemConfig");
        if (objectResult.Diagnostic is not null)
        {
            return ParsedPropertyResult.FromDiagnostic(objectResult.Diagnostic.Value);
        }

        return ParsedPropertyResult.FromProperty(CreateObjectArrayPropertySpec(
            property,
            context,
            itemsElement,
            objectResult.Object!));
    }

    /// <summary>
    ///     Creates the nested object array property model after the item object has been parsed.
    /// </summary>
    /// <param name="property">Array property JSON node.</param>
    /// <param name="context">Property parsing context.</param>
    /// <param name="itemsElement">Array item schema node.</param>
    /// <param name="objectSpec">Parsed item object model.</param>
    /// <returns>Completed object array property model.</returns>
    private static SchemaPropertySpec CreateObjectArrayPropertySpec(
        SimpleJsonProperty property,
        PropertyParseContext context,
        SimpleJsonElement itemsElement,
        SchemaObjectSpec objectSpec)
    {
        return new SchemaPropertySpec(
            property.Name,
            context.DisplayPath,
            context.PropertyName,
            context.IsRequired,
            context.Title,
            context.Description,
IsIndexedLookup: false,
            new SchemaTypeSpec(
                SchemaNodeKind.Array,
                "array",
                $"global::System.Collections.Generic.IReadOnlyList<{objectSpec.ClassName}>",
                $" = global::System.Array.Empty<{objectSpec.ClassName}>();",
                TryBuildEnumDocumentation(property.Value, "array") ??
                TryBuildEnumDocumentation(itemsElement, "object"),
                TryBuildConstraintDocumentation(property.Value, "array"),
RefTableName: null,
NestedObject: null,
                new SchemaTypeSpec(
                    SchemaNodeKind.Object,
                    "object",
                    objectSpec.ClassName,
Initializer: null,
                    TryBuildEnumDocumentation(itemsElement, "object"),
ConstraintDocumentation: null,
RefTableName: null,
                    objectSpec,
ItemTypeSpec: null)));
    }

    /// <summary>
    ///     Creates a diagnostic for unsupported or malformed array item declarations.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="displayPath">Logical schema path.</param>
    /// <param name="itemDescription">Unsupported item declaration text.</param>
    /// <returns>Unsupported property type diagnostic.</returns>
    private static DiagnosticInfo CreateUnsupportedArrayItemDiagnostic(
        string filePath,
        string displayPath,
        string itemDescription)
    {
        return DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.UnsupportedPropertyType,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            itemDescription);
    }

    /// <summary>
    ///     生成配置类型源码。
    /// </summary>
    /// <param name="schema">已解析的 schema 模型。</param>
    /// <returns>配置类型源码。</returns>
    private static string GenerateConfigClass(SchemaFileSpec schema)
    {
        var builder = new StringBuilder();
        AppendGeneratedSourceHeader(builder, schema.Namespace);

        AppendObjectType(builder, schema.RootObject, schema.FileName, schema.Title, schema.Description, isRoot: true,
            indentationLevel: 0);
        return builder.ToString().TrimEnd();
    }

    /// <summary>
    ///     生成表包装源码。
    /// </summary>
    /// <param name="schema">已解析的 schema 模型。</param>
    /// <returns>配置表包装源码。</returns>
    private static string GenerateTableClass(SchemaFileSpec schema)
    {
        var builder = new StringBuilder();
        var queryableProperties = CollectQueryableProperties(schema).ToArray();
        var indexedQueryableProperties = queryableProperties
            .Where(static property => property.IsIndexedLookup)
            .ToArray();
        AppendGeneratedSourceHeader(builder, schema.Namespace);
        AppendGeneratedTableTypeHeader(builder, schema, indexedQueryableProperties);
        AppendGeneratedTableConstructor(builder, schema, indexedQueryableProperties);
        AppendGeneratedTableCoreMembers(builder, schema);
        AppendGeneratedTableLookupMembers(builder, schema, queryableProperties, indexedQueryableProperties);
        builder.AppendLine("}");
        return builder.ToString().TrimEnd();
    }

    /// <summary>
    ///     生成运行时注册与访问辅助源码。
    ///     该辅助类型把 schema 命名约定、配置目录和 schema 相对路径固化为生成代码，
    ///     让消费端无需重复手写字符串常量和主键提取逻辑。
    /// </summary>
    /// <param name="schema">已解析的 schema 模型。</param>
    /// <returns>辅助类型源码。</returns>
    private static string GenerateBindingsClass(SchemaFileSpec schema)
    {
        var registerMethodName = $"Register{schema.EntityName}Table";
        var getMethodName = $"Get{schema.EntityName}Table";
        var tryGetMethodName = $"TryGet{schema.EntityName}Table";
        var bindingsClassName = $"{schema.EntityName}ConfigBindings";
        var referenceSpecs = CollectReferenceSpecs(schema.RootObject).ToArray();

        var builder = new StringBuilder();
        AppendGeneratedSourceHeader(builder, schema.Namespace);
        AppendBindingsTypeHeader(builder, schema, bindingsClassName);
        AppendBindingsReferenceMetadataType(builder);
        AppendBindingsMetadataType(builder, schema);
        AppendBindingsMetadataAliases(builder);
        AppendYamlSerializationHelpers(builder, schema);
        AppendBindingsReferencesType(builder, referenceSpecs);
        AppendBindingsRegisterMethod(builder, schema, registerMethodName);
        AppendBindingsGetMethod(builder, schema, getMethodName);
        AppendBindingsTryGetMethod(builder, schema, tryGetMethodName);
        builder.AppendLine("}");
        return builder.ToString().TrimEnd();
    }

    /// <summary>
    ///     生成项目级聚合辅助源码。
    ///     该辅助把当前消费者项目内所有有效 schema 汇总为一个统一入口，
    ///     以便运行时快速完成批量注册并在需要时枚举已生成的配置域元数据。
    /// </summary>
    /// <param name="schemas">当前编译中成功解析的 schema 集合。</param>
    /// <returns>聚合辅助源码。</returns>
    private static string GenerateCatalogClass(IReadOnlyList<SchemaFileSpec> schemas)
    {
        var builder = new StringBuilder();
        AppendGeneratedSourceHeader(builder, GeneratedNamespace);
        AppendGeneratedConfigCatalogType(builder, schemas);
        builder.AppendLine();
        AppendGeneratedConfigRegistrationOptionsType(builder, schemas);
        builder.AppendLine();
        AppendGeneratedConfigRegistrationExtensionsType(builder, schemas);

        return builder.ToString().TrimEnd();
    }

    /// <summary>
    ///     Emits the generated catalog type that exposes schema metadata and filtering helpers.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    /// <param name="schemas">Successfully parsed schemas for the current compilation.</param>
    private static void AppendGeneratedConfigCatalogType(StringBuilder builder, IReadOnlyList<SchemaFileSpec> schemas)
    {
        AppendGeneratedConfigCatalogHeader(builder);
        AppendGeneratedConfigTableMetadataType(builder);
        AppendGeneratedConfigTablesProperty(builder, schemas);
        AppendGeneratedConfigResolveAbsolutePathMethod(builder);
        AppendGeneratedConfigTryGetByTableNameMethod(builder, schemas);
        AppendGeneratedConfigGetTablesInConfigDomainMethod(builder);
        AppendGeneratedConfigGetTablesForRegistrationMethod(builder);
        AppendGeneratedConfigMatchesRegistrationOptionsMethod(builder);
        AppendGeneratedConfigAllowListMethod(builder);
        builder.AppendLine("}");
    }

    private static void AppendGeneratedSourceHeader(StringBuilder builder, string namespaceName)
    {
        builder.AppendLine("// <auto-generated />");
        builder.AppendLine("#nullable enable");
        builder.AppendLine();
        builder.Append("namespace ").Append(namespaceName).Append(';').AppendLine();
        builder.AppendLine();
    }

    private static void AppendGeneratedTableTypeHeader(
        StringBuilder builder,
        SchemaFileSpec schema,
        IReadOnlyList<SchemaPropertySpec> indexedQueryableProperties)
    {
        builder.AppendLine("/// <summary>");
        builder.Append("///     Auto-generated table wrapper for schema file '").Append(EscapeXmlDocumentation(schema.FileName)).AppendLine("'.");
        builder.AppendLine(
            "///     The wrapper keeps generated call sites strongly typed while delegating actual storage to the runtime config table implementation.");
        builder.AppendLine("/// </summary>");
        builder.Append("public sealed partial class ").Append(schema.TableName).Append(" : global::GFramework.Game.Abstractions.Config.IConfigTable<").Append(schema.KeyClrType).Append(", ").Append(schema.ClassName).Append('>').AppendLine();
        builder.AppendLine("{");
        builder.Append("    private readonly global::GFramework.Game.Abstractions.Config.IConfigTable<").Append(schema.KeyClrType).Append(", ").Append(schema.ClassName).Append("> _inner;").AppendLine();
        foreach (var property in indexedQueryableProperties)
        {
            builder.Append("    private readonly global::System.Lazy<global::System.Collections.Generic.IReadOnlyDictionary<").Append(property.TypeSpec.ClrType).Append(", global::System.Collections.Generic.IReadOnlyList<").Append(schema.ClassName).Append(">>> _").Append(ToCamelCase(property.PropertyName)).Append("Index;").AppendLine();
        }
    }

    private static void AppendGeneratedTableConstructor(
        StringBuilder builder,
        SchemaFileSpec schema,
        IReadOnlyList<SchemaPropertySpec> indexedQueryableProperties)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     Creates a generated table wrapper around the runtime config table instance.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <param name=\"inner\">The runtime config table instance.</param>");
        builder.Append("    public ").Append(schema.TableName).Append("(global::GFramework.Game.Abstractions.Config.IConfigTable<").Append(schema.KeyClrType).Append(", ").Append(schema.ClassName).Append("> inner)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        _inner = inner ?? throw new global::System.ArgumentNullException(nameof(inner));");
        foreach (var property in indexedQueryableProperties)
        {
            builder.Append("        _").Append(ToCamelCase(property.PropertyName)).Append("Index = new global::System.Lazy<global::System.Collections.Generic.IReadOnlyDictionary<").Append(property.TypeSpec.ClrType).Append(", global::System.Collections.Generic.IReadOnlyList<").Append(schema.ClassName).Append(">>>(").AppendLine();
            builder.Append("            Build").Append(property.PropertyName).Append("Index,").AppendLine();
            builder.AppendLine("            global::System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);");
        }

        builder.AppendLine("    }");
    }

    private static void AppendGeneratedTableCoreMembers(StringBuilder builder, SchemaFileSpec schema)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.AppendLine("    public global::System.Type KeyType => _inner.KeyType;");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.AppendLine("    public global::System.Type ValueType => _inner.ValueType;");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.AppendLine("    public int Count => _inner.Count;");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public ").Append(schema.ClassName).Append(" Get(").Append(schema.KeyClrType).Append(" key)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        return _inner.Get(key);");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public bool TryGet(").Append(schema.KeyClrType).Append(" key, out ").Append(schema.ClassName).Append("? value)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        return _inner.TryGet(key, out value);");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public bool ContainsKey(").Append(schema.KeyClrType).Append(" key)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        return _inner.ContainsKey(key);");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.AppendLine("    bool global::GFramework.Game.Abstractions.Config.IConfigTable.ContainsKey(object? key) =>");
        builder.AppendLine("        ((global::GFramework.Game.Abstractions.Config.IConfigTable)_inner).ContainsKey(key);");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public global::System.Collections.Generic.IReadOnlyCollection<").Append(schema.ClassName).Append("> All()").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        return _inner.All();");
        builder.AppendLine("    }");
    }

    private static void AppendGeneratedTableLookupMembers(
        StringBuilder builder,
        SchemaFileSpec schema,
        IReadOnlyList<SchemaPropertySpec> queryableProperties,
        IReadOnlyList<SchemaPropertySpec> indexedQueryableProperties)
    {
        if (indexedQueryableProperties.Count > 0)
        {
            foreach (var property in indexedQueryableProperties)
            {
                builder.AppendLine();
                AppendIndexedLookupBuilderMethod(builder, schema, property);
            }

            builder.AppendLine();
            AppendSharedLookupIndexBuilderMethod(builder, schema);
        }

        foreach (var property in queryableProperties)
        {
            builder.AppendLine();
            AppendFindByPropertyMethod(builder, schema, property);
            builder.AppendLine();
            AppendTryFindFirstByPropertyMethod(builder, schema, property);
        }
    }
}
