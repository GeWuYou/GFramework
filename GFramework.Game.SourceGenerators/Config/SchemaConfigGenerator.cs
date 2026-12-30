// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     根据 AdditionalFiles 中的 JSON schema 生成配置类型和配置表包装。
///     当前实现聚焦 AI-First 配置系统共享的最小 schema 子集，
///     支持嵌套对象、对象数组、标量数组，以及可映射的 default / enum / const / ref-table 元数据。
///     当前共享子集也会把 <c>multipleOf</c>、<c>uniqueItems</c>、
///     <c>contains</c> / <c>minContains</c> / <c>maxContains</c>、
///     <c>minProperties</c>、<c>maxProperties</c>、<c>dependentRequired</c>、
///     <c>dependentSchemas</c>、<c>allOf</c>、object-focused <see langword="if" /> / <c>then</c> / <see langword="else" />
///     与稳定字符串 <c>format</c> 子集写入生成代码文档，
///     让消费者能直接在强类型 API 上看到运行时生效且不改变生成类型形状的约束。
/// </summary>
[Generator]
public sealed partial class SchemaConfigGenerator : IIncrementalGenerator
{
    private const string ConfigPathMetadataKey = "x-gframework-config-path";
    private const string LookupIndexMetadataKey = "x-gframework-index";
    private const string GeneratedNamespace = "GFramework.Game.Config.Generated";

    private const string LookupIndexTopLevelScalarOnlyMessage =
        "Only top-level required non-key scalar properties can declare a generated lookup index.";

    private const string LookupIndexRequiresRequiredScalarMessage =
        "Generated lookup indexes currently require a required scalar property so dictionary keys remain non-null.";

    private const string LookupIndexPrimaryKeyMessage =
        "The primary key already has Get/TryGet lookup semantics and should not declare a generated lookup index.";

    private const string LookupIndexReferencePropertyMessage =
        "Reference properties are excluded from generated lookup indexes because they already carry cross-table semantics.";

    private const string SupportedStringFormatNames =
        "'date', 'date-time', 'duration', 'email', 'time', 'uri', and 'uuid'";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var schemaDirectory = context.AnalyzerConfigOptionsProvider
            .Select(static (options, _) => ResolveConfiguredSchemaDirectory(options.GlobalOptions));

        var schemaFiles = context.AdditionalTextsProvider
            .Where(static file => file.Path.EndsWith(".schema.json", StringComparison.OrdinalIgnoreCase))
            .Combine(schemaDirectory)
            .Select(static (pair, cancellationToken) => ParseSchema(pair.Left, pair.Right, cancellationToken));

        context.RegisterSourceOutput(schemaFiles, static (productionContext, result) =>
        {
            foreach (var diagnostic in result.Diagnostics)
            {
                productionContext.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        });

        var collectedSchemas = schemaFiles
            .Where(static result => result.Schema is not null)
            .Select(static (result, _) => result.Schema!)
            .Collect()
            .Select(static (items, _) => new EquatableArray<SchemaFileSpec>(items));
        context.RegisterSourceOutput(collectedSchemas, static (productionContext, results) =>
        {
            if (results.IsDefaultOrEmpty)
            {
                return;
            }

            var schemas = DisambiguateCollidingSchemas(results);

            foreach (var schema in schemas)
            {
                productionContext.AddSource(
                    $"{schema.HintNamePrefix}{schema.ClassName}.g.cs",
                    SourceText.From(GenerateConfigClass(schema), Encoding.UTF8));
                productionContext.AddSource(
                    $"{schema.HintNamePrefix}{schema.TableName}.g.cs",
                    SourceText.From(GenerateTableClass(schema), Encoding.UTF8));
                productionContext.AddSource(
                    $"{schema.HintNamePrefix}{schema.EntityName}ConfigBindings.g.cs",
                    SourceText.From(GenerateBindingsClass(schema), Encoding.UTF8));
            }

            productionContext.AddSource(
                "GeneratedConfigCatalog.g.cs",
                SourceText.From(GenerateCatalogClass(schemas), Encoding.UTF8));
        });
    }

    /// <summary>
    ///     解析单个 schema 文件。
    /// </summary>
    /// <param name="file">AdditionalFiles 中的 schema 文件。</param>
    /// <param name="schemaDirectory">已规范化的 MSBuild schema 根目录相对路径。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>解析结果，包含 schema 模型或诊断。</returns>
    private static SchemaParseResult ParseSchema(
        AdditionalText file,
        string schemaDirectory,
        CancellationToken cancellationToken)
    {
        if (!TryReadSchemaText(file, cancellationToken, out var text, out var diagnostic))
        {
            return SchemaParseResult.FromDiagnostic(diagnostic!.Value);
        }

        try
        {
            var root = SimpleJsonParser.Parse(text!.ToString());
            return ParseSchemaRoot(file.Path, root, schemaDirectory);
        }
        catch (SimpleJsonException exception)
        {
            return SchemaParseResult.FromDiagnostic(
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidSchemaJson,
                    CreateFileLocationInfo(file.Path),
                    Path.GetFileName(file.Path),
                    exception.Message));
        }
    }

    /// <summary>
    ///     Reads an AdditionalFiles schema text while converting all IO failures into generator diagnostics.
    /// </summary>
    /// <param name="file">AdditionalFiles entry supplied by Roslyn.</param>
    /// <param name="cancellationToken">Cancellation token forwarded by the incremental generator pipeline.</param>
    /// <param name="text">Read source text when the file can be loaded.</param>
    /// <param name="diagnostic">Diagnostic describing the read failure.</param>
    /// <returns><see langword="true" /> when schema text was read successfully; otherwise <see langword="false" />.</returns>
    private static bool TryReadSchemaText(
        AdditionalText file,
        CancellationToken cancellationToken,
        out SourceText? text,
        out DiagnosticInfo? diagnostic)
    {
        try
        {
            text = file.GetText(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            text = null;
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidSchemaJson,
                CreateFileLocationInfo(file.Path),
                Path.GetFileName(file.Path),
                exception.Message);
            return false;
        }

        if (text is null)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidSchemaJson,
                CreateFileLocationInfo(file.Path),
                Path.GetFileName(file.Path),
                "File content could not be read.");
            return false;
        }

        diagnostic = null;
        return true;
    }

    /// <summary>
    ///     Parses a JSON schema root after JSON syntax has already been validated.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics and generated metadata.</param>
    /// <param name="root">Parsed root JSON element.</param>
    /// <param name="schemaDirectory">Normalized MSBuild schema root directory.</param>
    /// <returns>Parsed schema model or the first schema diagnostic encountered.</returns>
    private static SchemaParseResult ParseSchemaRoot(
        string filePath,
        SimpleJsonElement root,
        string schemaDirectory)
    {
        if (!TryValidateSchemaRoot(filePath, root, out var diagnostic))
        {
            return SchemaParseResult.FromDiagnostic(diagnostic!.Value);
        }

        var schemaBaseName = GetSchemaBaseName(filePath);
        if (!TryBuildRootTypeIdentifiers(filePath, schemaBaseName, out var entityName, out var rootClassName, out diagnostic))
        {
            return SchemaParseResult.FromDiagnostic(diagnostic!.Value);
        }

        var rootObject = ParseObjectSpec(filePath, root, "<root>", rootClassName, isRoot: true);
        if (rootObject.Diagnostic is not null)
        {
            return SchemaParseResult.FromDiagnostic(rootObject.Diagnostic.Value);
        }

        var schemaObject = rootObject.Object!;
        var idProperty = FindValidIdProperty(filePath, schemaObject, out diagnostic);
        if (diagnostic is not null)
        {
            return SchemaParseResult.FromDiagnostic(diagnostic.Value);
        }

        var configRelativePath = ResolveConfigRelativePath(filePath, root, schemaBaseName);
        if (configRelativePath.Diagnostic is not null)
        {
            return SchemaParseResult.FromDiagnostic(configRelativePath.Diagnostic.Value);
        }

        return SchemaParseResult.FromSchema(CreateSchemaFileSpec(
            filePath,
            root,
            entityName,
            schemaObject,
            idProperty!,
            schemaBaseName,
            configRelativePath.Path!,
            configRelativePath.IsExplicit,
            schemaDirectory));
    }

    /// <summary>
    ///     Validates schema-level contracts that must hold before object and property models are built.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="root">Root JSON schema element.</param>
    /// <param name="diagnostic">First validation diagnostic, if any.</param>
    /// <returns><see langword="true" /> when the root can be parsed as a config schema.</returns>
    private static bool TryValidateSchemaRoot(string filePath, SimpleJsonElement root, out DiagnosticInfo? diagnostic)
    {
        if (!root.TryGetProperty("type", out var rootTypeElement) ||
            rootTypeElement.ValueKind != SimpleJsonValueKind.String ||
            !IsSchemaType(rootTypeElement.GetString() ?? string.Empty, "object"))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.RootObjectSchemaRequired,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath));
            return false;
        }

        return TryValidateStringFormatMetadataRecursively(filePath, "<root>", root, out diagnostic) &&
            TryValidateUnsupportedCombinatorKeywordsRecursively(filePath, "<root>", root, out diagnostic) &&
            TryValidateUnsupportedOpenObjectKeywordsRecursively(filePath, "<root>", root, out diagnostic) &&
            TryValidateUnsupportedArrayShapeKeywordsRecursively(filePath, "<root>", root, out diagnostic) &&
            TryValidateDependentRequiredMetadataRecursively(filePath, "<root>", root, out diagnostic) &&
            TryValidateDependentSchemasMetadataRecursively(filePath, "<root>", root, out diagnostic) &&
            TryValidateAllOfMetadataRecursively(filePath, "<root>", root, out diagnostic) &&
            TryValidateConditionalSchemasMetadataRecursively(filePath, "<root>", root, out diagnostic);
    }

    /// <summary>
    ///     Finds and validates the required root <c>id</c> property that becomes the generated table key.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="schemaObject">Parsed root object model.</param>
    /// <param name="diagnostic">Diagnostic explaining why the key is invalid.</param>
    /// <returns>The key property when it satisfies the generator contract; otherwise null.</returns>
    private static SchemaPropertySpec? FindValidIdProperty(
        string filePath,
        SchemaObjectSpec schemaObject,
        out DiagnosticInfo? diagnostic)
    {
        var idProperty = schemaObject.Properties.FirstOrDefault(static property =>
            string.Equals(property.SchemaName, "id", StringComparison.OrdinalIgnoreCase));
        if (idProperty is null || !idProperty.IsRequired)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.IdPropertyRequired,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath));
            return null;
        }

        if (!IsSchemaType(idProperty.TypeSpec.SchemaType, "integer") &&
            !IsSchemaType(idProperty.TypeSpec.SchemaType, "string"))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.UnsupportedKeyType,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                idProperty.TypeSpec.SchemaType);
            return null;
        }

        diagnostic = null;
        return idProperty;
    }

    /// <summary>
    ///     Creates the generator-level schema model from validated root metadata and the parsed object tree.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="root">Root JSON element used for optional title and description metadata.</param>
    /// <param name="entityName">Generated entity name derived from the schema file name.</param>
    /// <param name="schemaObject">Parsed root object model.</param>
    /// <param name="idProperty">Validated required key property.</param>
    /// <param name="schemaBaseName">Normalized schema base name.</param>
    /// <param name="configRelativePath">Resolved config-relative directory path.</param>
    /// <param name="hasExplicitConfigRelativePath">Whether <c>x-gframework-config-path</c> was explicitly declared.</param>
    /// <param name="schemaDirectory">Normalized MSBuild schema root directory.</param>
    /// <returns>Completed schema file model used by source emission.</returns>
    private static SchemaFileSpec CreateSchemaFileSpec(
        string filePath,
        SimpleJsonElement root,
        string entityName,
        SchemaObjectSpec schemaObject,
        SchemaPropertySpec idProperty,
        string schemaBaseName,
        string configRelativePath,
        bool hasExplicitConfigRelativePath,
        string schemaDirectory)
    {
        return new SchemaFileSpec(
            Path.GetFileName(filePath),
            GetHintNamePrefix(filePath, schemaDirectory),
            entityName,
            schemaObject.ClassName,
            $"{entityName}Table",
            GeneratedNamespace,
            idProperty.TypeSpec.ClrType.TrimEnd('?'),
            idProperty.PropertyName,
            schemaBaseName,
            configRelativePath,
            hasExplicitConfigRelativePath,
            GetSchemaRelativePath(filePath, schemaDirectory),
            TryGetMetadataString(root, "title"),
            TryGetMetadataString(root, "description"),
            schemaObject);
    }

    /// <summary>
    ///     解析对象 schema，并递归构建子属性模型。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="element">对象 schema 节点。</param>
    /// <param name="displayPath">当前对象的逻辑字段路径。</param>
    /// <param name="className">要生成的 CLR 类型名。</param>
    /// <param name="isRoot">是否为根对象。</param>
    /// <returns>对象模型或诊断。</returns>
    private static ParsedObjectResult ParseObjectSpec(
        string filePath,
        SimpleJsonElement element,
        string displayPath,
        string className,
        bool isRoot = false)
    {
        if (!element.TryGetProperty("properties", out var propertiesElement) ||
            propertiesElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return ParsedObjectResult.FromDiagnostic(
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.RootObjectSchemaRequired,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath)));
        }

        var requiredProperties = new HashSet<string>(StringComparer.Ordinal);
        if (element.TryGetProperty("required", out var requiredElement) &&
            requiredElement.ValueKind == SimpleJsonValueKind.Array)
        {
            foreach (var item in requiredElement.EnumerateArray())
            {
                if (item.ValueKind == SimpleJsonValueKind.String)
                {
                    var value = item.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        requiredProperties.Add(value!);
                    }
                }
            }
        }

        var properties = ImmutableArray.CreateBuilder<SchemaPropertySpec>();
        if (!TryParseObjectProperties(
                filePath,
                displayPath,
                isRoot,
                propertiesElement,
                requiredProperties,
                properties,
                out var propertyDiagnostic))
        {
            return ParsedObjectResult.FromDiagnostic(propertyDiagnostic!.Value);
        }

        return ParsedObjectResult.FromObject(new SchemaObjectSpec(
            displayPath,
            className,
            TryGetMetadataString(element, "title"),
            TryGetMetadataString(element, "description"),
            TryBuildConstraintDocumentation(element, "object"),
            new EquatableArray<SchemaPropertySpec>(properties.ToImmutable())));
    }

    /// <summary>
    ///     解析对象 schema 的直接子属性，并在进入代码发射前阻止归一化后的属性名冲突落入生成输出。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">当前对象的逻辑路径。</param>
    /// <param name="isRoot">当前对象是否为根对象。</param>
    /// <param name="propertiesElement">对象的 <c>properties</c> JSON 节点。</param>
    /// <param name="requiredProperties">当前对象声明的必填字段集合。</param>
    /// <param name="properties">成功时返回的已解析属性列表。</param>
    /// <param name="diagnostic">解析失败时返回的首个诊断。</param>
    /// <returns>当所有属性都可安全生成时返回 <see langword="true" />。</returns>
    private static bool TryParseObjectProperties(
        string filePath,
        string displayPath,
        bool isRoot,
        SimpleJsonElement propertiesElement,
        ISet<string> requiredProperties,
        ICollection<SchemaPropertySpec> properties,
        out DiagnosticInfo? diagnostic)
    {
        var schemaKeyByGeneratedPropertyName = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in propertiesElement.EnumerateObject())
        {
            var propertyDisplayPath = CombinePath(displayPath, property.Name);
            var parsedProperty = ParseProperty(
                filePath,
                property,
                requiredProperties.Contains(property.Name),
                propertyDisplayPath,
                isDirectChildOfRoot: isRoot);
            if (parsedProperty.Diagnostic is not null)
            {
                diagnostic = parsedProperty.Diagnostic;
                return false;
            }

            if (!TryRegisterGeneratedPropertyName(
                    filePath,
                    propertyDisplayPath,
                    property.Name,
                    parsedProperty.Property!.PropertyName,
                    schemaKeyByGeneratedPropertyName,
                    out diagnostic))
            {
                return false;
            }

            properties.Add(parsedProperty.Property!);
        }

        diagnostic = null;
        return true;
    }

    /// <summary>
    ///     解析单个 schema 属性定义。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="property">属性 JSON 节点。</param>
    /// <param name="isRequired">属性是否必填。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="isDirectChildOfRoot">属性是否为根对象下的直接子属性。</param>
    /// <returns>解析后的属性信息或诊断。</returns>
    private static ParsedPropertyResult ParseProperty(
        string filePath,
        SimpleJsonProperty property,
        bool isRequired,
        string displayPath,
        bool isDirectChildOfRoot)
    {
        if (!property.Value.TryGetProperty("type", out var typeElement) ||
            typeElement.ValueKind != SimpleJsonValueKind.String)
        {
            return ParsedPropertyResult.FromDiagnostic(
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.UnsupportedPropertyType,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    displayPath,
                    "<missing>"));
        }

        var schemaType = typeElement.GetString() ?? string.Empty;
        if (!TryCreatePropertyParseContext(
                filePath,
                property,
                isRequired,
                displayPath,
                isDirectChildOfRoot,
                schemaType,
                out var context,
                out var diagnostic))
        {
            return ParsedPropertyResult.FromDiagnostic(diagnostic!.Value);
        }

        return CreatePropertyBySchemaType(filePath, property, schemaType, context!);
    }

    /// <summary>
    ///     Collects shared property metadata and validates cross-cutting metadata before type-specific parsing begins.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="property">Schema property JSON node.</param>
    /// <param name="isRequired">Whether the property is required.</param>
    /// <param name="displayPath">Logical schema path.</param>
    /// <param name="isDirectChildOfRoot">Whether the property is a direct child of the schema root.</param>
    /// <param name="schemaType">Validated schema type keyword.</param>
    /// <param name="context">Shared parsing metadata when validation succeeds.</param>
    /// <param name="diagnostic">First metadata validation diagnostic.</param>
    /// <returns><see langword="true" /> when the property can continue to type-specific parsing.</returns>
    private static bool TryCreatePropertyParseContext(
        string filePath,
        SimpleJsonProperty property,
        bool isRequired,
        string displayPath,
        bool isDirectChildOfRoot,
        string schemaType,
        out PropertyParseContext? context,
        out DiagnosticInfo? diagnostic)
    {
        context = null;
        var title = TryGetMetadataString(property.Value, "title");
        var description = TryGetMetadataString(property.Value, "description");
        var refTableName = TryGetMetadataString(property.Value, "x-gframework-ref-table");
        if (!TryValidateStringFormatMetadata(
                filePath,
                displayPath,
                property.Value,
                schemaType,
                out var formatDiagnostic))
        {
            diagnostic = formatDiagnostic;
            return false;
        }

        var indexedLookupMetadata = TryGetMetadataBoolean(property.Value, LookupIndexMetadataKey);
        if (indexedLookupMetadata.Diagnostic is not null)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidLookupIndexMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                LookupIndexMetadataKey,
                indexedLookupMetadata.Diagnostic!);
            return false;
        }

        var isIndexedLookup = indexedLookupMetadata.Value ?? false;
        if (!TryBuildPropertyIdentifier(filePath, displayPath, property.Name, out var propertyName, out diagnostic))
        {
            return false;
        }

        if (isIndexedLookup &&
            !TryValidateIndexedLookupEligibility(
                filePath,
                property.Name,
                displayPath,
                isDirectChildOfRoot,
                isRequired,
                refTableName,
                out diagnostic))
        {
            return false;
        }

        context = new PropertyParseContext(
            displayPath,
            propertyName,
            isRequired,
            title,
            description,
            refTableName,
            isIndexedLookup);
        diagnostic = null;
        return true;
    }

    /// <summary>
    ///     Dispatches schema property parsing by JSON schema type after shared validation and metadata extraction.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="property">Schema property JSON node.</param>
    /// <param name="schemaType">Validated schema type keyword.</param>
    /// <param name="context">Shared parsing metadata collected from the property node.</param>
    /// <returns>Parsed property model or an unsupported-type diagnostic.</returns>
    private static ParsedPropertyResult CreatePropertyBySchemaType(
        string filePath,
        SimpleJsonProperty property,
        string schemaType,
        PropertyParseContext context)
    {
        return schemaType switch
        {
            "integer" => CreateScalarPropertyResult(property, context, schemaType, context.IsRequired ? "int" : "int?"),
            "number" => CreateScalarPropertyResult(property, context, schemaType, context.IsRequired ? "double" : "double?"),
            "boolean" => CreateScalarPropertyResult(property, context, schemaType, context.IsRequired ? "bool" : "bool?"),
            "string" => CreateScalarPropertyResult(property, context, schemaType, context.IsRequired ? "string" : "string?"),
            "object" => CreateObjectPropertyResult(filePath, property, context),
            "array" => ParseArrayProperty(filePath, property, context),
            _ => ParsedPropertyResult.FromDiagnostic(
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.UnsupportedPropertyType,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    context.DisplayPath,
                    schemaType)),
        };
    }

    /// <summary>
    ///     Builds a parsed scalar property model while preserving schema metadata used by generated XML docs.
    /// </summary>
    /// <param name="property">Schema property JSON node.</param>
    /// <param name="context">Shared parsing metadata collected from the property node.</param>
    /// <param name="schemaType">Scalar schema type.</param>
    /// <param name="clrType">Generated CLR property type.</param>
    /// <returns>Parsed property result for a scalar schema node.</returns>
    private static ParsedPropertyResult CreateScalarPropertyResult(
        SimpleJsonProperty property,
        PropertyParseContext context,
        string schemaType,
        string clrType)
    {
        var initializer = TryBuildScalarInitializer(property.Value, schemaType);
        if (IsSchemaType(schemaType, "string") && initializer is null && context.IsRequired)
        {
            initializer = " = string.Empty;";
        }

        return ParsedPropertyResult.FromProperty(new SchemaPropertySpec(
            property.Name,
            context.DisplayPath,
            context.PropertyName,
            context.IsRequired,
            context.Title,
            context.Description,
            context.IsIndexedLookup,
            new SchemaTypeSpec(
                SchemaNodeKind.Scalar,
                schemaType,
                clrType,
                initializer,
                TryBuildEnumDocumentation(property.Value, schemaType),
                TryBuildConstraintDocumentation(property.Value, schemaType),
                context.RefTableName,
NestedObject: null,
ItemTypeSpec: null)));
    }

    /// <summary>
    ///     Builds a parsed object property model and reports unsupported object reference/index combinations.
    /// </summary>
    /// <param name="filePath">Schema file path used for diagnostics.</param>
    /// <param name="property">Schema property JSON node.</param>
    /// <param name="context">Shared parsing metadata collected from the property node.</param>
    /// <returns>Parsed property result for an object schema node.</returns>
    private static ParsedPropertyResult CreateObjectPropertyResult(
        string filePath,
        SimpleJsonProperty property,
        PropertyParseContext context)
    {
        if (context.IsIndexedLookup)
        {
            return ParsedPropertyResult.FromDiagnostic(
                CreateInvalidLookupIndexDiagnostic(filePath, context.DisplayPath, LookupIndexTopLevelScalarOnlyMessage));
        }

        if (!string.IsNullOrWhiteSpace(context.RefTableName))
        {
            return ParsedPropertyResult.FromDiagnostic(
                DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.UnsupportedPropertyType,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    context.DisplayPath,
                    "object-ref"));
        }

        var objectResult = ParseObjectSpec(filePath, property.Value, context.DisplayPath, $"{context.PropertyName}Config");
        if (objectResult.Diagnostic is not null)
        {
            return ParsedPropertyResult.FromDiagnostic(objectResult.Diagnostic.Value);
        }

        var objectSpec = objectResult.Object!;
        return ParsedPropertyResult.FromProperty(new SchemaPropertySpec(
            property.Name,
            context.DisplayPath,
            context.PropertyName,
            context.IsRequired,
            context.Title,
            context.Description,
IsIndexedLookup: false,
            new SchemaTypeSpec(
                SchemaNodeKind.Object,
                "object",
                context.IsRequired ? objectSpec.ClassName : $"{objectSpec.ClassName}?",
                context.IsRequired ? " = new();" : null,
                TryBuildEnumDocumentation(property.Value, "object"),
ConstraintDocumentation: null,
RefTableName: null,
                objectSpec,
ItemTypeSpec: null)));
    }
}
