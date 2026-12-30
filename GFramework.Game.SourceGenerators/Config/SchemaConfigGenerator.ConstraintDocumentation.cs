// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载枚举与约束 XML 文档注释生成逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    /// <summary>
    ///     将 enum 值整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="schemaType">当前 schema 类型。</param>
    /// <returns>格式化后的枚举说明。</returns>
    private static string? TryBuildEnumDocumentation(SimpleJsonElement element, string schemaType)
    {
        if (!element.TryGetProperty("enum", out var enumElement) ||
            enumElement.ValueKind != SimpleJsonValueKind.Array)
        {
            return null;
        }

        var values = new List<string>();
        foreach (var item in enumElement.EnumerateArray())
        {
            var displayValue = schemaType switch
            {
                "integer" when item.ValueKind == SimpleJsonValueKind.Number && item.TryGetInt64(out var intValue) =>
                    intValue.ToString(CultureInfo.InvariantCulture),
                "number" when item.ValueKind == SimpleJsonValueKind.Number =>
                    item.GetDouble().ToString(CultureInfo.InvariantCulture),
                "boolean" when item.ValueKind == SimpleJsonValueKind.True => "true",
                "boolean" when item.ValueKind == SimpleJsonValueKind.False => "false",
                "string" when item.ValueKind == SimpleJsonValueKind.String => item.GetString(),
                "array" when item.ValueKind == SimpleJsonValueKind.Array => item.GetRawText(),
                "object" when item.ValueKind == SimpleJsonValueKind.Object => item.GetRawText(),
                _ => null,
            };

            if (!string.IsNullOrWhiteSpace(displayValue))
            {
                values.Add(displayValue!);
            }
        }

        return values.Count > 0 ? string.Join(", ", values) : null;
    }

    /// <summary>
    ///     将 shared schema 子集中的范围、步进、长度、数组数量 / 去重 / contains、
    ///     对象属性数量 / dependent* / allOf / if-then-else 约束整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="schemaType">标量类型。</param>
    /// <returns>格式化后的约束说明。</returns>
    private static string? TryBuildConstraintDocumentation(SimpleJsonElement element, string schemaType)
    {
        var parts = new List<string>();
        AddConstDocumentationPart(element, schemaType, parts);
        AddNumericConstraintDocumentationParts(element, schemaType, parts);
        AddStringConstraintDocumentationParts(element, schemaType, parts);
        AddArrayConstraintDocumentationParts(element, schemaType, parts);
        AddObjectConstraintDocumentationParts(element, schemaType, parts);

        return parts.Count > 0 ? string.Join(", ", parts) : null;
    }

    /// <summary>
    ///     Adds <see langword="const" /> documentation when the schema value matches the current type.
    /// </summary>
    /// <param name="element">Schema node.</param>
    /// <param name="schemaType">Current schema type.</param>
    /// <param name="parts">Mutable documentation parts.</param>
    private static void AddConstDocumentationPart(SimpleJsonElement element, string schemaType, List<string> parts)
    {
        var constDocumentation = TryBuildConstDocumentation(element, schemaType);
        if (constDocumentation is not null)
        {
            parts.Add($"const = {constDocumentation}");
        }
    }

    /// <summary>
    ///     Adds numeric range and step constraints to generated XML documentation.
    /// </summary>
    /// <param name="element">Schema node.</param>
    /// <param name="schemaType">Current schema type.</param>
    /// <param name="parts">Mutable documentation parts.</param>
    private static void AddNumericConstraintDocumentationParts(SimpleJsonElement element, string schemaType, List<string> parts)
    {
        if (IsNumericSchemaType(schemaType) &&
            TryGetFiniteNumber(element, "minimum", out var minimum))
        {
            parts.Add($"minimum = {minimum.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsNumericSchemaType(schemaType) &&
            TryGetFiniteNumber(element, "exclusiveMinimum", out var exclusiveMinimum))
        {
            parts.Add($"exclusiveMinimum = {exclusiveMinimum.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsNumericSchemaType(schemaType) &&
            TryGetFiniteNumber(element, "maximum", out var maximum))
        {
            parts.Add($"maximum = {maximum.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsNumericSchemaType(schemaType) &&
            TryGetFiniteNumber(element, "exclusiveMaximum", out var exclusiveMaximum))
        {
            parts.Add($"exclusiveMaximum = {exclusiveMaximum.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsNumericSchemaType(schemaType) &&
            TryGetFiniteNumber(element, "multipleOf", out var multipleOf) &&
            multipleOf > 0d)
        {
            parts.Add($"multipleOf = {multipleOf.ToString(CultureInfo.InvariantCulture)}");
        }
    }

    /// <summary>
    ///     Adds string length, pattern, and stable format constraints to generated XML documentation.
    /// </summary>
    /// <param name="element">Schema node.</param>
    /// <param name="schemaType">Current schema type.</param>
    /// <param name="parts">Mutable documentation parts.</param>
    private static void AddStringConstraintDocumentationParts(SimpleJsonElement element, string schemaType, List<string> parts)
    {
        if (IsSchemaType(schemaType, "string") &&
            TryGetNonNegativeInt32(element, "minLength", out var minLength))
        {
            parts.Add($"minLength = {minLength.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsSchemaType(schemaType, "string") &&
            TryGetNonNegativeInt32(element, "maxLength", out var maxLength))
        {
            parts.Add($"maxLength = {maxLength.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsSchemaType(schemaType, "string") &&
            element.TryGetProperty("pattern", out var patternElement) &&
            patternElement.ValueKind == SimpleJsonValueKind.String)
        {
            parts.Add($"pattern = '{patternElement.GetString() ?? string.Empty}'");
        }

        if (IsSchemaType(schemaType, "string") &&
            element.TryGetProperty("format", out var formatElement) &&
            formatElement.ValueKind == SimpleJsonValueKind.String)
        {
            var formatName = formatElement.GetString() ?? string.Empty;
            if (IsSupportedStringFormat(formatName))
            {
                parts.Add($"format = '{formatName}'");
            }
        }
    }

    /// <summary>
    ///     Adds array count, uniqueness, contains, and negation constraints to generated XML documentation.
    /// </summary>
    /// <param name="element">Schema node.</param>
    /// <param name="schemaType">Current schema type.</param>
    /// <param name="parts">Mutable documentation parts.</param>
    private static void AddArrayConstraintDocumentationParts(SimpleJsonElement element, string schemaType, List<string> parts)
    {
        if (IsSchemaType(schemaType, "array") &&
            TryGetNonNegativeInt32(element, "minItems", out var minItems))
        {
            parts.Add($"minItems = {minItems.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsSchemaType(schemaType, "array") &&
            TryGetNonNegativeInt32(element, "maxItems", out var maxItems))
        {
            parts.Add($"maxItems = {maxItems.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsSchemaType(schemaType, "array") &&
            element.TryGetProperty("uniqueItems", out var uniqueItemsElement) &&
            uniqueItemsElement.ValueKind == SimpleJsonValueKind.True)
        {
            parts.Add("uniqueItems = true");
        }

        if (IsSchemaType(schemaType, "array"))
        {
            var containsDocumentation = TryBuildContainsDocumentation(element);
            if (containsDocumentation is not null)
            {
                parts.Add($"contains = {containsDocumentation}");
            }
        }

        var notDocumentation = TryBuildNotDocumentation(element);
        if (notDocumentation is not null)
        {
            parts.Add($"not = {notDocumentation}");
        }

        if (IsSchemaType(schemaType, "array") &&
            TryGetNonNegativeInt32(element, "minContains", out var minContains))
        {
            parts.Add($"minContains = {minContains.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsSchemaType(schemaType, "array") &&
            TryGetNonNegativeInt32(element, "maxContains", out var maxContains))
        {
            parts.Add($"maxContains = {maxContains.ToString(CultureInfo.InvariantCulture)}");
        }
    }

    /// <summary>
    ///     Adds object cardinality and composition constraints to generated XML documentation.
    /// </summary>
    /// <param name="element">Schema node.</param>
    /// <param name="schemaType">Current schema type.</param>
    /// <param name="parts">Mutable documentation parts.</param>
    private static void AddObjectConstraintDocumentationParts(SimpleJsonElement element, string schemaType, List<string> parts)
    {
        if (IsSchemaType(schemaType, "object") &&
            TryGetNonNegativeInt32(element, "minProperties", out var minProperties))
        {
            parts.Add($"minProperties = {minProperties.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsSchemaType(schemaType, "object") &&
            TryGetNonNegativeInt32(element, "maxProperties", out var maxProperties))
        {
            parts.Add($"maxProperties = {maxProperties.ToString(CultureInfo.InvariantCulture)}");
        }

        if (IsSchemaType(schemaType, "object"))
        {
            var dependentRequiredDocumentation = TryBuildDependentRequiredDocumentation(element);
            if (dependentRequiredDocumentation is not null)
            {
                parts.Add($"dependentRequired = {dependentRequiredDocumentation}");
            }

            var dependentSchemasDocumentation = TryBuildDependentSchemasDocumentation(element);
            if (dependentSchemasDocumentation is not null)
            {
                parts.Add($"dependentSchemas = {dependentSchemasDocumentation}");
            }

            var allOfDocumentation = TryBuildAllOfDocumentation(element);
            if (allOfDocumentation is not null)
            {
                parts.Add($"allOf = {allOfDocumentation}");
            }

            var conditionalDocumentation = TryBuildConditionalDocumentation(element);
            if (conditionalDocumentation is not null)
            {
                parts.Add($"if/then/else = {conditionalDocumentation}");
            }
        }
    }

    /// <summary>
    ///     将对象 <c>dependentRequired</c> 依赖关系整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">对象 schema 节点。</param>
    /// <returns>格式化后的 dependentRequired 说明。</returns>
    private static string? TryBuildDependentRequiredDocumentation(SimpleJsonElement element)
    {
        if (!element.TryGetProperty("dependentRequired", out var dependentRequiredElement) ||
            dependentRequiredElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var dependency in dependentRequiredElement.EnumerateObject())
        {
            if (dependency.Value.ValueKind != SimpleJsonValueKind.Array)
            {
                continue;
            }

            var targets = dependency.Value
                .EnumerateArray()
                .Where(static item =>
                    item.ValueKind == SimpleJsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                .Select(static item => item.GetString()!)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (targets.Length == 0)
            {
                continue;
            }

            parts.Add($"{dependency.Name} => [{string.Join(", ", targets)}]");
        }

        return parts.Count > 0
            ? $"{{ {string.Join("; ", parts)} }}"
            : null;
    }

    /// <summary>
    ///     将对象 <c>dependentSchemas</c> 关系整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">对象 schema 节点。</param>
    /// <returns>格式化后的 dependentSchemas 说明。</returns>
    private static string? TryBuildDependentSchemasDocumentation(SimpleJsonElement element)
    {
        if (!element.TryGetProperty("dependentSchemas", out var dependentSchemasElement) ||
            dependentSchemasElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var dependency in dependentSchemasElement.EnumerateObject())
        {
            if (dependency.Value.ValueKind != SimpleJsonValueKind.Object)
            {
                continue;
            }

            var summary = TryBuildInlineSchemaSummary(dependency.Value, includeRequiredProperties: true);
            if (summary is null)
            {
                continue;
            }

            parts.Add($"{dependency.Name} => {summary}");
        }

        return parts.Count > 0
            ? $"{{ {string.Join("; ", parts)} }}"
            : null;
    }

    /// <summary>
    ///     将对象 <c>allOf</c> 组合约束整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">对象 schema 节点。</param>
    /// <returns>格式化后的 allOf 说明。</returns>
    private static string? TryBuildAllOfDocumentation(SimpleJsonElement element)
    {
        if (!element.TryGetProperty("allOf", out var allOfElement) ||
            allOfElement.ValueKind != SimpleJsonValueKind.Array)
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var allOfSchema in allOfElement.EnumerateArray())
        {
            if (allOfSchema.ValueKind != SimpleJsonValueKind.Object)
            {
                continue;
            }

            var summary = TryBuildInlineSchemaSummary(allOfSchema, includeRequiredProperties: true);
            if (summary is not null)
            {
                parts.Add(summary);
            }
        }

        return parts.Count > 0
            ? $"[ {string.Join("; ", parts)} ]"
            : null;
    }

    /// <summary>
    ///     将对象 <see langword="if" /> / <c>then</c> / <see langword="else" /> 条件约束整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">对象 schema 节点。</param>
    /// <returns>格式化后的条件约束说明。</returns>
    private static string? TryBuildConditionalDocumentation(SimpleJsonElement element)
    {
        if (!element.TryGetProperty("if", out var ifElement) ||
            ifElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return null;
        }

        var ifSummary = TryBuildConditionalBranchSummary(ifElement);
        if (ifSummary is null)
        {
            return null;
        }

        var parts = new List<string> { $"if {ifSummary}" };
        if (element.TryGetProperty("then", out var thenElement) &&
            thenElement.ValueKind == SimpleJsonValueKind.Object)
        {
            var thenSummary = TryBuildConditionalBranchSummary(thenElement);
            if (thenSummary is not null)
            {
                parts.Add($"then {thenSummary}");
            }
        }

        if (element.TryGetProperty("else", out var elseElement) &&
            elseElement.ValueKind == SimpleJsonValueKind.Object)
        {
            var elseSummary = TryBuildConditionalBranchSummary(elseElement);
            if (elseSummary is not null)
            {
                parts.Add($"else {elseSummary}");
            }
        }

        return parts.Count > 1
            ? string.Join("; ", parts)
            : null;
    }

    /// <summary>
    ///     汇总条件分支的对象级约束与子属性约束，避免生成文档只保留笼统的 object 描述。
    /// </summary>
    /// <param name="branchElement">条件分支 schema。</param>
    /// <returns>格式化后的条件分支摘要。</returns>
    private static string? TryBuildConditionalBranchSummary(SimpleJsonElement branchElement)
    {
        var branchSummary = TryBuildInlineSchemaSummary(branchElement, includeRequiredProperties: true);
        if (branchSummary is null)
        {
            return null;
        }

        var propertiesSummary = TryBuildInlineObjectPropertiesSummary(branchElement);
        return propertiesSummary is null
            ? branchSummary
            : $"{branchSummary}; properties = {propertiesSummary}";
    }

    /// <summary>
    ///     汇总对象 <c>properties</c> 内每个字段的紧凑约束，补足条件分支文档里的触发条件细节。
    /// </summary>
    /// <param name="schemaElement">对象 schema 节点。</param>
    /// <returns>格式化后的子属性约束摘要。</returns>
    private static string? TryBuildInlineObjectPropertiesSummary(SimpleJsonElement schemaElement)
    {
        if (!schemaElement.TryGetProperty("properties", out var propertiesElement) ||
            propertiesElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var property in propertiesElement.EnumerateObject())
        {
            if (property.Value.ValueKind != SimpleJsonValueKind.Object)
            {
                continue;
            }

            var propertySummary = TryBuildInlineSchemaSummary(property.Value);
            if (propertySummary is not null)
            {
                parts.Add($"{property.Name}: {propertySummary}");
            }
        }

        return parts.Count == 0
            ? null
            : $"{{ {string.Join("; ", parts)} }}";
    }

    /// <summary>
    ///     将数组 <c>contains</c> 子 schema 整理成 XML 文档可读字符串。
    ///     输出优先保持紧凑，只展示消费者在强类型 API 上最需要看到的匹配摘要。
    /// </summary>
    /// <param name="element">数组 schema 节点。</param>
    /// <returns>格式化后的 contains 说明。</returns>
    private static string? TryBuildContainsDocumentation(SimpleJsonElement element)
    {
        if (!element.TryGetProperty("contains", out var containsElement) ||
            containsElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return null;
        }

        return TryBuildInlineSchemaSummary(containsElement);
    }

    /// <summary>
    ///     将 <c>not</c> 子 schema 整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <returns>格式化后的 not 说明。</returns>
    private static string? TryBuildNotDocumentation(SimpleJsonElement element)
    {
        if (!element.TryGetProperty("not", out var notElement) ||
            notElement.ValueKind != SimpleJsonValueKind.Object)
        {
            return null;
        }

        return TryBuildInlineSchemaSummary(notElement);
    }

    /// <summary>
    ///     为内联子 schema 生成紧凑摘要。
    ///     该摘要复用现有 enum / const / 约束文档构造器，避免 contains / not 与主属性文档逐渐漂移。
    /// </summary>
    /// <param name="schemaElement">内联子 schema。</param>
    /// <param name="includeRequiredProperties">
    ///     为对象摘要额外输出 <see langword="required" /> 信息时返回 <see langword="true" />。
    /// </param>
    /// <returns>格式化后的摘要字符串。</returns>
    private static string? TryBuildInlineSchemaSummary(
        SimpleJsonElement schemaElement,
        bool includeRequiredProperties = false)
    {
        if (!schemaElement.TryGetProperty("type", out var typeElement) ||
            typeElement.ValueKind != SimpleJsonValueKind.String)
        {
            return null;
        }

        var schemaType = typeElement.GetString();
        if (schemaType is null || string.IsNullOrWhiteSpace(schemaType))
        {
            return null;
        }

        var details = new List<string>();
        if (includeRequiredProperties &&
            IsSchemaType(schemaType, "object"))
        {
            var requiredDocumentation = TryBuildRequiredPropertiesDocumentation(schemaElement);
            if (requiredDocumentation is not null)
            {
                details.Add(requiredDocumentation);
            }
        }

        var enumDocumentation = TryBuildEnumDocumentation(schemaElement, schemaType);
        if (enumDocumentation is not null)
        {
            details.Add($"enum = {enumDocumentation}");
        }

        var constraintDocumentation = TryBuildConstraintDocumentation(schemaElement, schemaType);
        if (constraintDocumentation is not null)
        {
            details.Add(constraintDocumentation);
        }

        var refTable = TryGetMetadataString(schemaElement, "x-gframework-ref-table");
        if (!string.IsNullOrWhiteSpace(refTable))
        {
            details.Add($"ref-table = {refTable}");
        }

        return details.Count == 0
            ? schemaType
            : $"{schemaType} ({string.Join(", ", details)})";
    }

    /// <summary>
    ///     将对象 schema 的 <see langword="required" /> 字段整理成紧凑说明。
    /// </summary>
    /// <param name="element">对象 schema 节点。</param>
    /// <returns>格式化后的 required 说明。</returns>
    private static string? TryBuildRequiredPropertiesDocumentation(SimpleJsonElement element)
    {
        if (!element.TryGetProperty("required", out var requiredElement) ||
            requiredElement.ValueKind != SimpleJsonValueKind.Array)
        {
            return null;
        }

        var requiredProperties = requiredElement
            .EnumerateArray()
            .Where(static item => item.ValueKind == SimpleJsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
            .Select(static item => item.GetString()!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return requiredProperties.Length == 0
            ? null
            : $"required = [{string.Join(", ", requiredProperties)}]";
    }

    /// <summary>
    ///     将 const 值整理成 XML 文档可读字符串。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="schemaType">当前 schema 类型。</param>
    /// <returns>格式化后的常量说明。</returns>
    private static string? TryBuildConstDocumentation(SimpleJsonElement element, string schemaType)
    {
        if (!element.TryGetProperty("const", out var constElement))
        {
            return null;
        }

        return schemaType switch
        {
            "integer" when constElement.ValueKind == SimpleJsonValueKind.Number &&
                           constElement.TryGetInt64(out var intValue) =>
                intValue.ToString(CultureInfo.InvariantCulture),
            "number" when constElement.ValueKind == SimpleJsonValueKind.Number =>
                constElement.GetDouble().ToString(CultureInfo.InvariantCulture),
            "boolean" when constElement.ValueKind == SimpleJsonValueKind.True => "true",
            "boolean" when constElement.ValueKind == SimpleJsonValueKind.False => "false",
            // Preserve the exact JSON literal so empty strings and other string-shaped constants
            // remain unambiguous in generated XML documentation.
            "string" when constElement.ValueKind == SimpleJsonValueKind.String => constElement.GetRawText(),
            "array" when constElement.ValueKind == SimpleJsonValueKind.Array => constElement.GetRawText(),
            "object" when constElement.ValueKind == SimpleJsonValueKind.Object => constElement.GetRawText(),
            _ => null,
        };
    }

    /// <summary>
    ///     读取有限数值元数据。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="propertyName">元数据名称。</param>
    /// <param name="value">读取到的数值。</param>
    /// <returns>是否读取成功。</returns>
    private static bool TryGetFiniteNumber(
        SimpleJsonElement element,
        string propertyName,
        out double value)
    {
        value = default;
        return element.TryGetProperty(propertyName, out var metadataElement) &&
               metadataElement.ValueKind == SimpleJsonValueKind.Number &&
               metadataElement.TryGetDouble(out value) &&
               !double.IsNaN(value) &&
               !double.IsInfinity(value);
    }

    /// <summary>
    ///     读取非负整数元数据。
    /// </summary>
    /// <param name="element">Schema 节点。</param>
    /// <param name="propertyName">元数据名称。</param>
    /// <param name="value">读取到的整数值。</param>
    /// <returns>是否读取成功。</returns>
    private static bool TryGetNonNegativeInt32(
        SimpleJsonElement element,
        string propertyName,
        out int value)
    {
        value = default;
        return element.TryGetProperty(propertyName, out var metadataElement) &&
               metadataElement.ValueKind == SimpleJsonValueKind.Number &&
               metadataElement.TryGetInt32(out value) &&
               value >= 0;
    }

    /// <summary>
    ///     组合逻辑字段路径。
    /// </summary>
    /// <param name="parentPath">父路径。</param>
    /// <param name="propertyName">当前属性名。</param>
    /// <returns>组合后的路径。</returns>
    private static string CombinePath(string parentPath, string propertyName)
    {
        return string.Equals(parentPath, "<root>", StringComparison.Ordinal)
            ? propertyName
            : $"{parentPath}.{propertyName}";
    }

    /// <summary>
    ///     转义 XML 文档文本，防止特殊符号或换行符破坏单行 <c>///</c> 文档注释结构。
    /// </summary>
    /// <param name="value">原始字符串。</param>
    /// <returns>已转义的字符串。</returns>
    private static string EscapeXmlDocumentation(string value)
    {
        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\r", "&#13;")
            .Replace("\n", "&#10;");
    }
}
