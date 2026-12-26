// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载条件对象 schema 与对象目标字段兼容性校验逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    /// <summary>
    ///     递归验证 schema 树中的 object-focused <see langword="if" /> / <c>then</c> / <see langword="else" /> 元数据。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树的条件元数据是否有效。</returns>
    private static bool TryValidateConditionalSchemasMetadataRecursively(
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
                return TryValidateConditionalSchemasDeclaration(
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
    ///     验证单个对象 schema 节点上的 object-focused 条件元数据。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前对象 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前对象上的条件元数据是否有效。</returns>
    private static bool TryValidateConditionalSchemasMetadata(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        var hasIf = element.TryGetProperty("if", out var ifElement);
        var hasThen = element.TryGetProperty("then", out var thenElement);
        var hasElse = element.TryGetProperty("else", out var elseElement);
        if (!TryValidateConditionalSchemaPresence(
                filePath,
                displayPath,
                hasIf,
                hasThen,
                hasElse,
                out diagnostic))
        {
            return false;
        }

        if (!hasIf)
        {
            return true;
        }

        if (!TryGetDeclaredProperties(
                filePath,
                displayPath,
                element,
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                "if/then/else",
                out var declaredProperties,
                out diagnostic))
        {
            return false;
        }

        return TryValidateConditionalSchemaBranches(
            filePath,
            displayPath,
            ifElement,
            hasThen,
            thenElement,
            hasElse,
            elseElement,
            declaredProperties,
            out diagnostic);
    }

    /// <summary>
    ///     验证 object-focused 条件分支集合。
    ///     <see langword="if" /> 分支始终必检，<c>then</c> / <see langword="else" /> 仅在声明时校验，
    ///     以保持生成器对分支缺失与分支内容错误的诊断顺序稳定。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="ifElement">if 分支 schema。</param>
    /// <param name="hasThen">是否声明 then。</param>
    /// <param name="thenElement">then 分支 schema。</param>
    /// <param name="hasElse">是否声明 else。</param>
    /// <param name="elseElement">else 分支 schema。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前条件分支集合是否有效。</returns>
    private static bool TryValidateConditionalSchemaBranches(
        string filePath,
        string displayPath,
        SimpleJsonElement ifElement,
        bool hasThen,
        SimpleJsonElement thenElement,
        bool hasElse,
        SimpleJsonElement elseElement,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        if (!TryValidateConditionalSchemaBranch(
                filePath,
                displayPath,
                ifElement,
                "if",
                declaredProperties,
                out diagnostic))
        {
            return false;
        }

        if (hasThen &&
            !TryValidateConditionalSchemaBranch(
                filePath,
                displayPath,
                thenElement,
                "then",
                declaredProperties,
                out diagnostic))
        {
            return false;
        }

        return !hasElse ||
               TryValidateConditionalSchemaBranch(
                   filePath,
                   displayPath,
                   elseElement,
                   "else",
                   declaredProperties,
                   out diagnostic);
    }

    /// <summary>
    ///     验证 object-focused <see langword="if" /> / <c>then</c> / <see langword="else" /> 的存在性组合是否合法。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="hasIf">是否声明 if。</param>
    /// <param name="hasThen">是否声明 then。</param>
    /// <param name="hasElse">是否声明 else。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前条件关键字组合是否有效。</returns>
    private static bool TryValidateConditionalSchemaPresence(
        string filePath,
        string displayPath,
        bool hasIf,
        bool hasThen,
        bool hasElse,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!hasIf && !hasThen && !hasElse)
        {
            return true;
        }

        if (!hasIf)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "Object schemas using 'then' or 'else' must also declare 'if'.");
            return false;
        }

        if (hasThen || hasElse)
        {
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            "Object schemas using 'if' must also declare at least one of 'then' or 'else'.");
        return false;
    }

    private static bool TryGetDeclaredProperties(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        DiagnosticDescriptor descriptor,
        string keywordName,
        out HashSet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        declaredProperties = new HashSet<string>(StringComparer.Ordinal);
        if (!element.TryGetProperty("properties", out var propertiesElement) ||
            propertiesElement.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                descriptor,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Object schemas using '{keywordName}' must also declare an object-valued 'properties' map.");
            return false;
        }

        declaredProperties = new HashSet<string>(
            propertiesElement
                .EnumerateObject()
                .Select(static property => property.Name),
            StringComparer.Ordinal);
        return true;
    }

    /// <summary>
    ///     验证单个 object-focused 条件分支的类型与父对象字段引用范围。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="schemaElement">当前条件分支 schema。</param>
    /// <param name="keywordName">条件关键字名称。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前条件分支是否有效。</returns>
    private static bool TryValidateConditionalSchemaBranch(
        string filePath,
        string displayPath,
        SimpleJsonElement schemaElement,
        string keywordName,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        var branchPath = BuildConditionalSchemaPath(displayPath, keywordName);
        if (schemaElement.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                branchPath,
                $"The '{keywordName}' value must be an object-valued schema.");
            return false;
        }

        if (!schemaElement.TryGetProperty("type", out var typeElement) ||
            typeElement.ValueKind != SimpleJsonValueKind.String ||
            !string.Equals(typeElement.GetString(), "object", StringComparison.Ordinal))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                branchPath,
                $"The '{keywordName}' schema must declare an object-typed schema.");
            return false;
        }

        return TryValidateObjectFocusedSchemaTargets(
            filePath,
            branchPath,
            keywordName,
            schemaElement,
            declaredProperties,
            out diagnostic);
    }

    /// <summary>
    ///     验证 object-focused 内联 schema 只引用父对象已声明的同级字段。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">当前内联 schema 路径。</param>
    /// <param name="entryLabel">用于诊断文本的条目标签。</param>
    /// <param name="schemaElement">当前内联 schema。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前内联 schema 是否有效。</returns>
    private static bool TryValidateObjectFocusedSchemaTargets(
        string filePath,
        string displayPath,
        string entryLabel,
        SimpleJsonElement schemaElement,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!TryValidateObjectFocusedSchemaProperties(
                filePath,
                displayPath,
                entryLabel,
                schemaElement,
                declaredProperties,
                out diagnostic))
        {
            return false;
        }

        return TryValidateObjectFocusedSchemaRequiredProperties(
            filePath,
            displayPath,
            entryLabel,
            schemaElement,
            declaredProperties,
            out diagnostic);
    }

    /// <summary>
    ///     验证 object-focused 条件 schema 的 <c>properties</c> 只引用父对象已声明字段。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">当前分支逻辑路径。</param>
    /// <param name="entryLabel">分支标签。</param>
    /// <param name="schemaElement">当前分支 schema。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前分支 properties 是否有效。</returns>
    private static bool TryValidateObjectFocusedSchemaProperties(
        string filePath,
        string displayPath,
        string entryLabel,
        SimpleJsonElement schemaElement,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!schemaElement.TryGetProperty("properties", out var propertiesElement))
        {
            return true;
        }

        if (propertiesElement.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"The '{entryLabel}' schema must declare 'properties' as an object-valued map.");
            return false;
        }

        foreach (var property in propertiesElement.EnumerateObject())
        {
            if (declaredProperties.Contains(property.Name))
            {
                continue;
            }

            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"The '{entryLabel}' schema declares property '{property.Name}', but that property is not declared in the parent object schema.");
            return false;
        }

        return true;
    }

    /// <summary>
    ///     验证 object-focused 条件 schema 的 <see langword="required" /> 约束只引用父对象已声明字段。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">当前分支逻辑路径。</param>
    /// <param name="entryLabel">分支标签。</param>
    /// <param name="schemaElement">当前分支 schema。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前分支 required 是否有效。</returns>
    private static bool TryValidateObjectFocusedSchemaRequiredProperties(
        string filePath,
        string displayPath,
        string entryLabel,
        SimpleJsonElement schemaElement,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!schemaElement.TryGetProperty("required", out var requiredElement))
        {
            return true;
        }

        if (requiredElement.ValueKind != SimpleJsonValueKind.Array)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"The '{entryLabel}' schema must declare 'required' as an array of parent property names.");
            return false;
        }

        foreach (var requiredProperty in requiredElement.EnumerateArray())
        {
            if (requiredProperty.ValueKind != SimpleJsonValueKind.String)
            {
                diagnostic = DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    displayPath,
                    $"The '{entryLabel}' schema must declare 'required' entries as parent property-name strings.");
                return false;
            }

            var requiredPropertyName = requiredProperty.GetString();
            if (string.IsNullOrWhiteSpace(requiredPropertyName))
            {
                diagnostic = DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    displayPath,
                    $"The '{entryLabel}' schema cannot declare blank property names in 'required'.");
                return false;
            }

            if (declaredProperties.Contains(requiredPropertyName!))
            {
                continue;
            }

            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"The '{entryLabel}' schema requires property '{requiredPropertyName}', but that property is not declared in the parent object schema.");
            return false;
        }

        return true;
    }

    /// <summary>
    ///     验证单个 <c>allOf</c> 条目只约束父对象已声明的同级字段。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="allOfSchema">当前 allOf 条目。</param>
    /// <param name="allOfIndex">从 0 开始的条目索引。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前 allOf 条目是否只引用父对象已声明字段。</returns>
    private static bool TryValidateAllOfEntryTargets(
        string filePath,
        string displayPath,
        SimpleJsonElement allOfSchema,
        int allOfIndex,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        var allOfEntryPath = BuildAllOfEntryPath(displayPath, allOfIndex);
        if (!TryValidateAllOfEntryProperties(
                filePath,
                allOfEntryPath,
                allOfSchema,
                allOfIndex,
                declaredProperties,
                out diagnostic))
        {
            return false;
        }

        return TryValidateAllOfEntryRequiredProperties(
            filePath,
            allOfEntryPath,
            allOfSchema,
            allOfIndex,
            declaredProperties,
            out diagnostic);
    }

    /// <summary>
    ///     验证单个 <c>allOf</c> 条目的 <c>properties</c> 映射不会引入父对象未声明字段。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="allOfEntryPath">当前 allOf 条目逻辑路径。</param>
    /// <param name="allOfSchema">当前 allOf 条目。</param>
    /// <param name="allOfIndex">从 0 开始的条目索引。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前 allOf 条目的 properties 映射是否有效。</returns>
    private static bool TryValidateAllOfEntryProperties(
        string filePath,
        string allOfEntryPath,
        SimpleJsonElement allOfSchema,
        int allOfIndex,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!allOfSchema.TryGetProperty("properties", out var allOfPropertiesElement))
        {
            return true;
        }

        if (allOfPropertiesElement.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                allOfEntryPath,
                global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' must declare 'properties' as an object-valued map."));
            return false;
        }

        foreach (var property in allOfPropertiesElement.EnumerateObject())
        {
            if (declaredProperties.Contains(property.Name))
            {
                continue;
            }

            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                allOfEntryPath,
                global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' declares property '{property.Name}', but that property is not declared in the parent object schema."));
            return false;
        }

        return true;
    }

    /// <summary>
    ///     验证单个 <c>allOf</c> 条目的 <see langword="required" /> 约束不会引用父对象未声明字段。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="allOfEntryPath">当前 allOf 条目逻辑路径。</param>
    /// <param name="allOfSchema">当前 allOf 条目。</param>
    /// <param name="allOfIndex">从 0 开始的条目索引。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前 allOf 条目的 required 约束是否有效。</returns>
    private static bool TryValidateAllOfEntryRequiredProperties(
        string filePath,
        string allOfEntryPath,
        SimpleJsonElement allOfSchema,
        int allOfIndex,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!allOfSchema.TryGetProperty("required", out var requiredElement))
        {
            return true;
        }

        if (requiredElement.ValueKind != SimpleJsonValueKind.Array)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                allOfEntryPath,
                global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' must declare 'required' as an array of parent property names."));
            return false;
        }

        foreach (var requiredProperty in requiredElement.EnumerateArray())
        {
            if (requiredProperty.ValueKind != SimpleJsonValueKind.String)
            {
                diagnostic = DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    allOfEntryPath,
                    global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' must declare 'required' entries as parent property-name strings."));
                return false;
            }

            var requiredPropertyName = requiredProperty.GetString();
            if (string.IsNullOrWhiteSpace(requiredPropertyName))
            {
                diagnostic = DiagnosticInfo.Create(
                    ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                    CreateFileLocationInfo(filePath),
                    Path.GetFileName(filePath),
                    allOfEntryPath,
                    global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' cannot declare blank property names in 'required'."));
                return false;
            }

            var normalizedRequiredPropertyName = requiredPropertyName!;
            if (declaredProperties.Contains(normalizedRequiredPropertyName))
            {
                continue;
            }

            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                allOfEntryPath,
                global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' requires property '{normalizedRequiredPropertyName}', but that property is not declared in the parent object schema."));
            return false;
        }

        return true;
    }

    /// <summary>
    ///     判断给定 format 名称是否属于当前共享支持子集。
    /// </summary>
    /// <param name="formatName">schema 中声明的 format 名称。</param>
    /// <returns>是否支持该格式。</returns>
    private static bool IsSupportedStringFormat(string formatName)
    {
        return formatName switch
        {
            "date" => true,
            "date-time" => true,
            "duration" => true,
            "email" => true,
            "time" => true,
            "uri" => true,
            "uuid" => true,
            _ => false,
        };
    }

    /// <summary>
    ///     使用 schema 关键字的大小写敏感语义比较类型名称。
    /// </summary>
    /// <param name="schemaType">从 JSON schema 读取或推导出的类型名称。</param>
    /// <param name="expectedType">期望匹配的 schema 类型关键字。</param>
    /// <returns>当两个类型名称按 schema 关键字语义完全一致时返回 <see langword="true" />。</returns>
    private static bool IsSchemaType(string schemaType, string expectedType)
    {
        return string.Equals(schemaType, expectedType, StringComparison.Ordinal);
    }

    /// <summary>
    ///     判断类型是否支持 JSON schema 数值范围和倍数约束。
    /// </summary>
    /// <param name="schemaType">从 JSON schema 读取或推导出的类型名称。</param>
    /// <returns>当类型为 <c>integer</c> 或 <c>number</c> 时返回 <see langword="true" />。</returns>
    private static bool IsNumericSchemaType(string schemaType)
    {
        return IsSchemaType(schemaType, "integer") || IsSchemaType(schemaType, "number");
    }
}
