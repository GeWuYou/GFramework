// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载 Schema 索引资格、格式元数据与不支持关键字递归校验逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    /// <summary>
    ///     验证字段是否满足生成只读精确匹配索引的前提。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="schemaName">Schema 原始字段名。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="isDirectChildOfRoot">字段是否直接从属于 schema 根对象。</param>
    /// <param name="isRequired">字段是否必填。</param>
    /// <param name="refTableName">可选的引用表名。</param>
    /// <param name="diagnostic">不满足条件时输出的诊断。</param>
    /// <returns>当前字段是否允许声明只读索引。</returns>
    private static bool TryValidateIndexedLookupEligibility(
        string filePath,
        string schemaName,
        string displayPath,
        bool isDirectChildOfRoot,
        bool isRequired,
        string? refTableName,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!isDirectChildOfRoot)
        {
            diagnostic = CreateInvalidLookupIndexDiagnostic(
                filePath,
                displayPath,
                LookupIndexTopLevelScalarOnlyMessage);
            return false;
        }

        if (!isRequired)
        {
            diagnostic = CreateInvalidLookupIndexDiagnostic(
                filePath,
                displayPath,
                LookupIndexRequiresRequiredScalarMessage);
            return false;
        }

        if (string.Equals(schemaName, "id", StringComparison.OrdinalIgnoreCase))
        {
            diagnostic = CreateInvalidLookupIndexDiagnostic(
                filePath,
                displayPath,
                LookupIndexPrimaryKeyMessage);
            return false;
        }

        if (!string.IsNullOrWhiteSpace(refTableName))
        {
            diagnostic = CreateInvalidLookupIndexDiagnostic(
                filePath,
                displayPath,
                LookupIndexReferencePropertyMessage);
            return false;
        }

        return true;
    }

    /// <summary>
    ///     验证字符串 <c>format</c> 元数据是否属于当前共享支持子集。
    ///     生成器不尝试解释开放格式名，而是直接在编译阶段拒绝三端无法稳定对齐的 schema。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">属性 schema 节点。</param>
    /// <param name="schemaType">当前 schema type。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点的 format 元数据是否有效。</returns>
    private static bool TryValidateStringFormatMetadata(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        string schemaType,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("format", out var formatElement))
        {
            return true;
        }

        if (!string.Equals(schemaType, "string", StringComparison.Ordinal))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidStringFormatMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "Only 'string' properties can declare 'format'.");
            return false;
        }

        if (formatElement.ValueKind != SimpleJsonValueKind.String)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidStringFormatMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "The 'format' value must be a string.");
            return false;
        }

        var formatName = formatElement.GetString() ?? string.Empty;
        if (IsSupportedStringFormat(formatName))
        {
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.InvalidStringFormatMetadata,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            $"Unsupported string format '{formatName}'. Supported formats are {SupportedStringFormatNames}.");
        return false;
    }

    /// <summary>
    ///     递归验证 schema 树中的字符串 <c>format</c> 元数据。
    ///     该遍历专门补足根节点、<c>contains</c> 子 schema 等不会完全进入常规属性解析路径的片段，
    ///     避免生成器对同一份 schema 比运行时和工具链更宽松。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树的 format 元数据是否有效。</returns>
    private static bool TryValidateStringFormatMetadataRecursively(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        return TryTraverseSchemaRecursively(
            filePath,
            displayPath,
            element,
            static (currentFilePath, currentDisplayPath, currentElement, schemaType) =>
            {
                if (string.IsNullOrWhiteSpace(schemaType))
                {
                    return (true, (DiagnosticInfo?)null);
                }

                return TryValidateStringFormatMetadata(
                    currentFilePath,
                    currentDisplayPath,
                    currentElement,
                    schemaType,
                    out var currentDiagnostic)
                    ? (true, (DiagnosticInfo?)null)
                    : (false, currentDiagnostic);
            },
            out diagnostic);
    }

    /// <summary>
    ///     递归拒绝当前共享子集尚未支持的组合关键字。
    ///     这里显式拦截 <c>oneOf</c> / <c>anyOf</c>，避免生成器静默接受会改变生成类型形状的 schema。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树是否未声明不支持的组合关键字。</returns>
    private static bool TryValidateUnsupportedCombinatorKeywordsRecursively(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        return TryTraverseSchemaRecursively(
            filePath,
            displayPath,
            element,
            static (currentFilePath, currentDisplayPath, currentElement, _) =>
            {
                return TryValidateUnsupportedCombinatorKeywords(
                    currentFilePath,
                    currentDisplayPath,
                    currentElement,
                    out var currentDiagnostic)
                    ? (true, (DiagnosticInfo?)null)
                    : (false, currentDiagnostic);
            },
            out diagnostic);
    }

    /// <summary>
    ///     递归拒绝当前共享子集尚未支持的开放对象关键字形状。
    ///     当前对象字段集默认是闭合的，因此这里只接受显式重复该语义的
    ///     <c>additionalProperties: false</c>，并继续拒绝
    ///     <c>patternProperties</c>、<c>propertyNames</c> 与
    ///     <c>unevaluatedProperties</c> 这类会重新打开对象形状的关键字。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树是否未声明不支持的开放对象关键字形状。</returns>
    private static bool TryValidateUnsupportedOpenObjectKeywordsRecursively(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        return TryTraverseSchemaRecursively(
            filePath,
            displayPath,
            element,
            static (currentFilePath, currentDisplayPath, currentElement, _) =>
            {
                return TryValidateUnsupportedOpenObjectKeywords(
                    currentFilePath,
                    currentDisplayPath,
                    currentElement,
                    out var currentDiagnostic)
                    ? (true, (DiagnosticInfo?)null)
                    : (false, currentDiagnostic);
            },
            out diagnostic);
    }

    /// <summary>
    ///     递归拒绝当前共享子集尚未支持的数组形状关键字。
    ///     当前配置系统只接受单个 object-typed <c>items</c> schema，
    ///     并继续拒绝 tuple / open-array 关键字，避免生成器对数组元素形状
    ///     比运行时与工具链更宽松。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树是否未声明不支持的数组形状关键字。</returns>
    private static bool TryValidateUnsupportedArrayShapeKeywordsRecursively(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        return TryTraverseSchemaRecursively(
            filePath,
            displayPath,
            element,
            static (currentFilePath, currentDisplayPath, currentElement, _) =>
            {
                return TryValidateUnsupportedArrayShapeKeywords(
                    currentFilePath,
                    currentDisplayPath,
                    currentElement,
                    out var currentDiagnostic)
                    ? (true, (DiagnosticInfo?)null)
                    : (false, currentDiagnostic);
            },
            out diagnostic);
    }

    /// <summary>
    ///     验证当前节点是否声明了会改变生成类型形状的未支持组合关键字。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>未声明不支持关键字时返回 <see langword="true" />。</returns>
    private static bool TryValidateUnsupportedCombinatorKeywords(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (TryGetUnsupportedCombinatorKeywordName(element) is not { } keywordName)
        {
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.UnsupportedCombinatorKeyword,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            keywordName,
            "The current config schema subset does not support combinators that can change generated type shape.");
        return false;
    }

    /// <summary>
    ///     验证当前节点是否声明了当前共享子集尚未支持的开放对象关键字形状。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>未声明不支持关键字时返回 <see langword="true" />。</returns>
    private static bool TryValidateUnsupportedOpenObjectKeywords(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (TryGetUnsupportedOpenObjectKeywordName(element) is not { } keywordName)
        {
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.UnsupportedOpenObjectKeyword,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            keywordName,
            "The current config schema subset only accepts 'additionalProperties: false' and rejects keywords that reopen object shapes so fields remain closed and strongly typed.");
        return false;
    }

    /// <summary>
    ///     验证当前节点是否声明了当前共享子集尚未支持的数组形状关键字。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>未声明不支持关键字时返回 <see langword="true" />。</returns>
    private static bool TryValidateUnsupportedArrayShapeKeywords(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (TryGetUnsupportedArrayShapeKeywordName(element) is not { } keywordName)
        {
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.UnsupportedArrayShapeKeyword,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            keywordName,
            "The current config schema subset only accepts one object-valued 'items' schema and rejects tuple or open-array keywords that can change item shape across Runtime, Generator, and Tooling.");
        return false;
    }

    /// <summary>
    ///     返回当前节点声明的首个未支持组合关键字。
    /// </summary>
    /// <param name="element">当前 schema 节点。</param>
    /// <returns>命中的关键字名称；未声明时返回空。</returns>
    private static string? TryGetUnsupportedCombinatorKeywordName(SimpleJsonElement element)
    {
        return element.TryGetProperty("oneOf", out _) ? "oneOf" :
            element.TryGetProperty("anyOf", out _) ? "anyOf" :
            null;
    }

    /// <summary>
    ///     返回当前节点声明的首个未支持开放对象关键字。
    /// </summary>
    /// <param name="element">当前 schema 节点。</param>
    /// <returns>命中的关键字名称；未声明时返回空。</returns>
    private static string? TryGetUnsupportedOpenObjectKeywordName(SimpleJsonElement element)
    {
        if (element.TryGetProperty("additionalProperties", out var additionalPropertiesElement) &&
            additionalPropertiesElement.ValueKind != SimpleJsonValueKind.False)
        {
            return "additionalProperties";
        }

        return element.TryGetProperty("patternProperties", out _) ? "patternProperties" :
            element.TryGetProperty("propertyNames", out _) ? "propertyNames" :
            element.TryGetProperty("unevaluatedProperties", out _) ? "unevaluatedProperties" :
            null;
    }

    /// <summary>
    ///     返回当前节点声明的首个未支持数组形状关键字。
    /// </summary>
    /// <param name="element">当前 schema 节点。</param>
    /// <returns>命中的关键字名称；未声明时返回空。</returns>
    private static string? TryGetUnsupportedArrayShapeKeywordName(SimpleJsonElement element)
    {
        return element.TryGetProperty("prefixItems", out _) ? "prefixItems" :
            element.TryGetProperty("additionalItems", out _) ? "additionalItems" :
            element.TryGetProperty("unevaluatedItems", out _) ? "unevaluatedItems" :
            null;
    }

    /// <summary>
    ///     以统一顺序递归遍历 schema 树，并把每个节点交给调用方提供的校验逻辑。
    ///     该遍历覆盖对象属性、<c>dependentSchemas</c> / <c>allOf</c> /
    ///     <see langword="if" /> / <c>then</c> / <see langword="else" /> / <c>not</c> 子 schema、
    ///     数组 <c>items</c> 与 <c>contains</c>，
    ///     避免不同关键字验证器在同一棵 schema 树上各自维护一份容易漂移的递归流程。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="nodeValidator">当前节点的关键字校验回调。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树是否通过指定关键字的校验。</returns>
    private static bool TryTraverseSchemaRecursively(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (element.ValueKind != SimpleJsonValueKind.Object)
        {
            return true;
        }

        var schemaType = string.Empty;
        if (element.TryGetProperty("type", out var typeElement) &&
            typeElement.ValueKind == SimpleJsonValueKind.String)
        {
            schemaType = typeElement.GetString() ?? string.Empty;
        }

        var nodeValidationResult = nodeValidator(filePath, displayPath, element, schemaType);
        if (!nodeValidationResult.IsValid)
        {
            diagnostic = nodeValidationResult.Diagnostic;
            return false;
        }

        if (IsSchemaType(schemaType, "object") &&
            !TryTraverseObjectChildren(filePath, displayPath, element, nodeValidator, out diagnostic))
        {
            return false;
        }

        if (!TryTraverseSingleSchemaProperty(filePath, $"{displayPath}[not]", element, "not", nodeValidator, out diagnostic))
        {
            return false;
        }

        return !IsSchemaType(schemaType, "array") ||
            TryTraverseArrayChildren(filePath, displayPath, element, nodeValidator, out diagnostic);
    }

    /// <summary>
    ///     Traverses every object-only child schema keyword in the same order as the parser observes properties.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="displayPath">Logical object path.</param>
    /// <param name="element">Object schema node.</param>
    /// <param name="nodeValidator">Current validation callback.</param>
    /// <param name="diagnostic">First child validation diagnostic.</param>
    /// <returns><see langword="true" /> when all object child schemas pass validation.</returns>
    private static bool TryTraverseObjectChildren(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        if (!TryTraverseObjectProperties(filePath, displayPath, element, nodeValidator, out diagnostic))
        {
            return false;
        }

        if (!TryTraverseDependentSchemas(filePath, displayPath, element, nodeValidator, out diagnostic))
        {
            return false;
        }

        return TryTraverseAllOfEntries(filePath, displayPath, element, nodeValidator, out diagnostic) &&
            TryTraverseObjectSchemaBranches(filePath, displayPath, element, nodeValidator, out diagnostic);
    }

    /// <summary>
    ///     Traverses nested object properties in declaration order.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="displayPath">Logical object path.</param>
    /// <param name="element">Object schema node.</param>
    /// <param name="nodeValidator">Current validation callback.</param>
    /// <param name="diagnostic">First property validation diagnostic.</param>
    /// <returns><see langword="true" /> when every property subtree passes validation.</returns>
    private static bool TryTraverseObjectProperties(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("properties", out var propertiesElement) ||
            propertiesElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return true;
        }

        foreach (var property in propertiesElement.EnumerateObject())
        {
            if (!TryTraverseSchemaRecursively(
                    filePath,
                    CombinePath(displayPath, property.Name),
                    property.Value,
                    nodeValidator,
                    out diagnostic))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Traverses object <c>dependentSchemas</c> entries that are themselves schema objects.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="displayPath">Logical object path.</param>
    /// <param name="element">Object schema node.</param>
    /// <param name="nodeValidator">Current validation callback.</param>
    /// <param name="diagnostic">First dependent schema validation diagnostic.</param>
    /// <returns><see langword="true" /> when every dependent schema subtree passes validation.</returns>
    private static bool TryTraverseDependentSchemas(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("dependentSchemas", out var dependentSchemasElement) ||
            dependentSchemasElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return true;
        }

        foreach (var dependentSchema in dependentSchemasElement.EnumerateObject())
        {
            if (dependentSchema.Value.ValueKind != SimpleJsonValueKind.Object)
            {
                continue;
            }

            if (!TryTraverseSchemaRecursively(
                    filePath,
                    $"{displayPath}[dependentSchemas:{dependentSchema.Name}]",
                    dependentSchema.Value,
                    nodeValidator,
                    out diagnostic))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Traverses object <c>allOf</c> entries while preserving their numeric path segments.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="displayPath">Logical object path.</param>
    /// <param name="element">Object schema node.</param>
    /// <param name="nodeValidator">Current validation callback.</param>
    /// <param name="diagnostic">First allOf validation diagnostic.</param>
    /// <returns><see langword="true" /> when every object allOf entry passes validation.</returns>
    private static bool TryTraverseAllOfEntries(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("allOf", out var allOfElement) ||
            allOfElement.ValueKind != SimpleJsonValueKind.Array)
        {
            return true;
        }

        var allOfIndex = 0;
        foreach (var allOfSchema in allOfElement.EnumerateArray())
        {
            if (allOfSchema.ValueKind != SimpleJsonValueKind.Object)
            {
                allOfIndex++;
                continue;
            }

            if (!TryTraverseSchemaRecursively(
                    filePath,
                    BuildAllOfEntryPath(displayPath, allOfIndex),
                    allOfSchema,
                    nodeValidator,
                    out diagnostic))
            {
                return false;
            }

            allOfIndex++;
        }

        return true;
    }

    /// <summary>
    ///     Traverses the object-focused conditional schema branches.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="displayPath">Logical object path.</param>
    /// <param name="element">Object schema node.</param>
    /// <param name="nodeValidator">Current validation callback.</param>
    /// <param name="diagnostic">First branch validation diagnostic.</param>
    /// <returns><see langword="true" /> when all present conditional branches pass validation.</returns>
    private static bool TryTraverseObjectSchemaBranches(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        return TryTraverseSingleSchemaProperty(
                filePath,
                BuildConditionalSchemaPath(displayPath, "if"),
                element,
                "if",
                nodeValidator,
                out diagnostic) &&
            TryTraverseSingleSchemaProperty(
                filePath,
                BuildConditionalSchemaPath(displayPath, "then"),
                element,
                "then",
                nodeValidator,
                out diagnostic) &&
            TryTraverseSingleSchemaProperty(
                filePath,
                BuildConditionalSchemaPath(displayPath, "else"),
                element,
                "else",
                nodeValidator,
                out diagnostic);
    }

    /// <summary>
    ///     Traverses a single child schema property when it is present and object-shaped.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="childDisplayPath">Logical path assigned to the child schema.</param>
    /// <param name="element">Parent schema node.</param>
    /// <param name="propertyName">Child schema keyword.</param>
    /// <param name="nodeValidator">Current validation callback.</param>
    /// <param name="diagnostic">Child validation diagnostic.</param>
    /// <returns><see langword="true" /> when the child is absent or passes validation.</returns>
    private static bool TryTraverseSingleSchemaProperty(
        string filePath,
        string childDisplayPath,
        SimpleJsonElement element,
        string propertyName,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        return !element.TryGetProperty(propertyName, out var childElement) ||
            childElement.ValueKind != SimpleJsonValueKind.Object ||
            TryTraverseSchemaRecursively(filePath, childDisplayPath, childElement, nodeValidator, out diagnostic);
    }

    /// <summary>
    ///     Traverses array <c>items</c> and <c>contains</c> child schemas.
    /// </summary>
    /// <param name="filePath">Schema file path.</param>
    /// <param name="displayPath">Logical array path.</param>
    /// <param name="element">Array schema node.</param>
    /// <param name="nodeValidator">Current validation callback.</param>
    /// <param name="diagnostic">First array child validation diagnostic.</param>
    /// <returns><see langword="true" /> when all array child schemas pass validation.</returns>
    private static bool TryTraverseArrayChildren(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        Func<string, string, SimpleJsonElement, string, (bool IsValid, DiagnosticInfo? Diagnostic)> nodeValidator,
        out DiagnosticInfo? diagnostic)
    {
        return TryTraverseSingleSchemaProperty(filePath, $"{displayPath}[]", element, "items", nodeValidator, out diagnostic) &&
            TryTraverseSingleSchemaProperty(
                filePath,
                $"{displayPath}[contains]",
                element,
                "contains",
                nodeValidator,
                out diagnostic);
    }

    /// <summary>
    ///     为对象级 <c>allOf</c> 条目生成与运行时一致的逻辑路径。
    /// </summary>
    /// <param name="displayPath">父对象路径。</param>
    /// <param name="allOfIndex">从 0 开始的条目索引。</param>
    /// <returns>格式化后的 allOf 条目路径。</returns>
    private static string BuildAllOfEntryPath(string displayPath, int allOfIndex)
    {
        return global::System.FormattableString.Invariant($"{displayPath}[allOf[{allOfIndex}]]");
    }

    /// <summary>
    ///     为 object-focused 条件分支生成与运行时一致的逻辑路径。
    /// </summary>
    /// <param name="displayPath">父对象路径。</param>
    /// <param name="keywordName">条件关键字名称。</param>
    /// <returns>格式化后的条件分支路径。</returns>
    private static string BuildConditionalSchemaPath(string displayPath, string keywordName)
    {
        return $"{displayPath}[{keywordName}]";
    }
}
