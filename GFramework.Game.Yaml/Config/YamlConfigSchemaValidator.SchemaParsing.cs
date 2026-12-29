// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Numerics;
using System.Text.RegularExpressions;
using GFramework.Game.Abstractions.Config;

namespace GFramework.Game.Yaml.Config;

/// <summary>
///     承载 JSON Schema 节点解析与不支持关键字预检逻辑。
/// </summary>
internal static partial class YamlConfigSchemaValidator
{
    /// <summary>
    ///     递归解析 schema 节点，使运行时只保留校验真正需要的最小结构信息。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">当前节点的逻辑属性路径。</param>
    /// <param name="element">Schema JSON 节点。</param>
    /// <param name="isRoot">是否为根节点。</param>
    /// <returns>可用于运行时校验的节点模型。</returns>
    private static YamlConfigSchemaNode ParseNode(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element,
        bool isRoot = false)
    {
        ValidateUnsupportedCombinatorKeywords(tableName, schemaPath, propertyPath, element);
        ValidateUnsupportedOpenObjectKeywords(tableName, schemaPath, propertyPath, element);
        ValidateUnsupportedArrayShapeKeywords(tableName, schemaPath, propertyPath, element);
        var typeName = ResolveNodeTypeName(tableName, schemaPath, propertyPath, element);
        var referenceTableName = TryGetReferenceTableName(tableName, schemaPath, propertyPath, element);
        ValidateObjectOnlyKeywords(tableName, schemaPath, propertyPath, element, typeName);

        var parsedNode = CreateParsedNodeForType(
            tableName,
            schemaPath,
            propertyPath,
            element,
            typeName,
            referenceTableName,
            isRoot);
        return parsedNode.WithNegatedSchemaNode(ParseNegatedSchemaNode(tableName, schemaPath, propertyPath, element));
    }

    /// <summary>
    ///     显式拒绝当前共享子集中尚未支持、且会改变生成类型形状的组合关键字。
    ///     这样 Runtime / Generator / Tooling 会对同一份 schema 给出一致失败，
    ///     而不是默默忽略 <c>oneOf</c> / <c>anyOf</c> 造成接受范围漂移。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">当前节点的逻辑属性路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    private static void ValidateUnsupportedCombinatorKeywords(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element)
    {
        if (TryGetUnsupportedCombinatorKeywordName(element) is not { } keywordName)
        {
            return;
        }

        throw ConfigLoadExceptionFactory.Create(
            ConfigLoadFailureKind.SchemaUnsupported,
            tableName,
            $"Property '{propertyPath}' in schema file '{schemaPath}' declares unsupported combinator keyword '{keywordName}'. " +
            "The current config schema subset does not support combinators that can change generated type shape.",
            schemaPath: schemaPath,
            displayPath: GetDiagnosticPath(propertyPath));
    }

    /// <summary>
    ///     显式拒绝当前共享子集中尚未支持的开放对象关键字形状。
    ///     当前配置系统默认采用闭合对象字段集；这里只接受显式重复该语义的
    ///     <c>additionalProperties: false</c>，并继续拒绝
    ///     <c>patternProperties</c>、<c>propertyNames</c> 与
    ///     <c>unevaluatedProperties</c> 这类会重新打开对象形状的关键字。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">当前节点的逻辑属性路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    private static void ValidateUnsupportedOpenObjectKeywords(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element)
    {
        if (TryGetUnsupportedOpenObjectKeywordName(element) is not { } keywordName)
        {
            return;
        }

        throw ConfigLoadExceptionFactory.Create(
            ConfigLoadFailureKind.SchemaUnsupported,
            tableName,
            $"Property '{propertyPath}' in schema file '{schemaPath}' uses unsupported '{keywordName}' metadata. " +
            "The current config schema subset only accepts 'additionalProperties: false' and rejects keywords that reopen object shapes so fields remain closed and strongly typed.",
            schemaPath: schemaPath,
            displayPath: GetDiagnosticPath(propertyPath));
    }

    /// <summary>
    ///     显式拒绝当前共享子集中尚未支持的数组形状关键字。
    ///     当前配置系统只接受单个 object-valued <c>items</c> schema，
    ///     并继续拒绝 tuple / open-array 关键字，避免 Runtime / Generator / Tooling
    ///     对数组元素形状产生静默漂移。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">当前节点的逻辑属性路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    private static void ValidateUnsupportedArrayShapeKeywords(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element)
    {
        if (TryGetUnsupportedArrayShapeKeywordName(element) is not { } keywordName)
        {
            return;
        }

        throw ConfigLoadExceptionFactory.Create(
            ConfigLoadFailureKind.SchemaUnsupported,
            tableName,
            $"Property '{propertyPath}' in schema file '{schemaPath}' uses unsupported '{keywordName}' metadata. " +
            "The current config schema subset only accepts one object-valued 'items' schema and rejects tuple or open-array keywords that can change item shape across Runtime, Generator, and Tooling.",
            schemaPath: schemaPath,
            displayPath: GetDiagnosticPath(propertyPath));
    }

    /// <summary>
    ///     返回当前节点声明的首个未支持组合关键字。
    /// </summary>
    /// <param name="element">当前 schema 节点。</param>
    /// <returns>命中的关键字名称；未声明时返回空。</returns>
    private static string? TryGetUnsupportedCombinatorKeywordName(JsonElement element)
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
    private static string? TryGetUnsupportedOpenObjectKeywordName(JsonElement element)
    {
        if (element.TryGetProperty("additionalProperties", out var additionalPropertiesElement) &&
            additionalPropertiesElement.ValueKind != JsonValueKind.False)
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
    private static string? TryGetUnsupportedArrayShapeKeywordName(JsonElement element)
    {
        return element.TryGetProperty("prefixItems", out _) ? "prefixItems" :
            element.TryGetProperty("additionalItems", out _) ? "additionalItems" :
            element.TryGetProperty("unevaluatedItems", out _) ? "unevaluatedItems" :
            null;
    }

    /// <summary>
    ///     解析 schema 节点声明的类型名称，并在缺失或类型错误时立刻给出定位清晰的诊断。
    /// </summary>
    private static string ResolveNodeTypeName(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element)
    {
        if (!element.TryGetProperty("type", out var typeElement) ||
            typeElement.ValueKind != JsonValueKind.String)
        {
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.SchemaUnsupported,
                tableName,
                $"Property '{propertyPath}' in schema file '{schemaPath}' must declare a string 'type'.",
                schemaPath: schemaPath,
                displayPath: GetDiagnosticPath(propertyPath));
        }

        return typeElement.GetString() ?? string.Empty;
    }

    /// <summary>
    ///     限制只允许对象 schema 使用对象专属关键字，避免后续分支在运行时才发现语义不兼容。
    /// </summary>
    private static void ValidateObjectOnlyKeywords(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element,
        string typeName)
    {
        if (string.Equals(typeName, "object", StringComparison.Ordinal) ||
            TryGetObjectOnlyKeywordName(element) is not { } objectOnlyKeywordName)
        {
            return;
        }

        throw ConfigLoadExceptionFactory.Create(
            ConfigLoadFailureKind.SchemaUnsupported,
            tableName,
            $"Property '{propertyPath}' in schema file '{schemaPath}' can only declare '{objectOnlyKeywordName}' on object schemas.",
            schemaPath: schemaPath,
            displayPath: GetDiagnosticPath(propertyPath));
    }

    /// <summary>
    ///     根据声明的 schema 类型分派到对应的节点解析器。
    /// </summary>
    private static YamlConfigSchemaNode CreateParsedNodeForType(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element,
        string typeName,
        string? referenceTableName,
        bool isRoot)
    {
        return typeName switch
        {
            "object" => ParseObjectSchemaNode(
                tableName,
                schemaPath,
                propertyPath,
                element,
                referenceTableName,
                isRoot),
            "array" => ParseArrayNode(tableName, schemaPath, propertyPath, element, referenceTableName),
            "integer" => CreateScalarNode(
                tableName,
                schemaPath,
                propertyPath,
                YamlConfigSchemaPropertyType.Integer,
                element,
                referenceTableName),
            "number" => CreateScalarNode(
                tableName,
                schemaPath,
                propertyPath,
                YamlConfigSchemaPropertyType.Number,
                element,
                referenceTableName),
            "boolean" => CreateScalarNode(
                tableName,
                schemaPath,
                propertyPath,
                YamlConfigSchemaPropertyType.Boolean,
                element,
                referenceTableName),
            "string" => CreateScalarNode(
                tableName,
                schemaPath,
                propertyPath,
                YamlConfigSchemaPropertyType.String,
                element,
                referenceTableName),
            _ => throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.SchemaUnsupported,
                tableName,
                $"Property '{propertyPath}' in schema file '{schemaPath}' uses unsupported type '{typeName}'.",
                schemaPath: schemaPath,
                displayPath: GetDiagnosticPath(propertyPath),
                rawValue: typeName),
        };
    }

    /// <summary>
    ///     解析对象类型 schema，并在进入对象节点解析前先校验 ref-table 是否兼容。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">对象属性路径。</param>
    /// <param name="element">对象 schema 节点。</param>
    /// <param name="referenceTableName">声明在当前节点上的目标引用表。</param>
    /// <param name="isRoot">是否为根节点。</param>
    /// <returns>对象节点模型。</returns>
    private static YamlConfigSchemaNode ParseObjectSchemaNode(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element,
        string? referenceTableName,
        bool isRoot)
    {
        EnsureReferenceKeywordIsSupported(
            tableName,
            schemaPath,
            propertyPath,
            YamlConfigSchemaPropertyType.Object,
            referenceTableName);
        return ParseObjectNode(tableName, schemaPath, propertyPath, element, isRoot);
    }

    /// <summary>
    ///     解析对象节点，保留属性字典与必填集合，以便后续递归校验时逐层定位错误。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">对象属性路径。</param>
    /// <param name="element">对象 schema 节点。</param>
    /// <param name="isRoot">是否为根节点。</param>
    /// <returns>对象节点模型。</returns>
    private static YamlConfigSchemaNode ParseObjectNode(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element,
        bool isRoot)
    {
        if (!element.TryGetProperty("properties", out var propertiesElement) ||
            propertiesElement.ValueKind != JsonValueKind.Object)
        {
            var subject = isRoot ? "root schema" : $"object property '{propertyPath}'";
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.SchemaUnsupported,
                tableName,
                $"The {subject} in schema file '{schemaPath}' must declare an object-valued 'properties' section.",
                schemaPath: schemaPath,
                displayPath: GetDiagnosticPath(propertyPath));
        }

        var requiredProperties = new HashSet<string>(StringComparer.Ordinal);
        if (element.TryGetProperty("required", out var requiredElement) &&
            requiredElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in requiredElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var requiredPropertyName = item.GetString();
                if (!string.IsNullOrWhiteSpace(requiredPropertyName))
                {
                    requiredProperties.Add(requiredPropertyName);
                }
            }
        }

        var properties = new Dictionary<string, YamlConfigSchemaNode>(StringComparer.Ordinal);
        foreach (var property in propertiesElement.EnumerateObject())
        {
            properties[property.Name] = ParseNode(
                tableName,
                schemaPath,
                CombineSchemaPath(propertyPath, property.Name),
                property.Value);
        }

        var objectNode = YamlConfigSchemaNode.CreateObject(
            properties,
            requiredProperties,
            ParseObjectConstraints(tableName, schemaPath, propertyPath, element, properties),
            schemaPath);
        objectNode = objectNode.WithAllowedValues(
            ParseEnumValues(tableName, schemaPath, propertyPath, element, objectNode, "enum"));
        return objectNode.WithConstantValue(
            ParseConstantValue(tableName, schemaPath, propertyPath, element, objectNode));
    }

    /// <summary>
    ///     解析数组节点。
    ///     当前子集支持标量数组和对象数组，不支持数组嵌套数组。
    ///     当数组声明跨表引用时，会把引用语义挂到元素节点上，便于后续逐项校验。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">数组属性路径。</param>
    /// <param name="element">数组 schema 节点。</param>
    /// <param name="referenceTableName">声明在数组节点上的目标引用表。</param>
    /// <returns>数组节点模型。</returns>
    private static YamlConfigSchemaNode ParseArrayNode(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element,
        string? referenceTableName)
    {
        if (!element.TryGetProperty("items", out var itemsElement) ||
            itemsElement.ValueKind != JsonValueKind.Object)
        {
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.SchemaUnsupported,
                tableName,
                $"Array property '{propertyPath}' in schema file '{schemaPath}' must declare an object-valued 'items' schema.",
                schemaPath: schemaPath,
                displayPath: GetDiagnosticPath(propertyPath));
        }

        var itemNode = ParseNode(tableName, schemaPath, $"{propertyPath}[]", itemsElement);
        if (!string.IsNullOrWhiteSpace(referenceTableName))
        {
            if (itemNode.NodeType != YamlConfigSchemaPropertyType.String &&
                itemNode.NodeType != YamlConfigSchemaPropertyType.Integer)
            {
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.SchemaUnsupported,
                    tableName,
                    $"Property '{propertyPath}' in schema file '{schemaPath}' uses 'x-gframework-ref-table', but only string, integer, or arrays of those scalar types can declare cross-table references.",
                    schemaPath: schemaPath,
                    displayPath: GetDiagnosticPath(propertyPath),
                    referencedTableName: referenceTableName);
            }

            itemNode = itemNode.WithReferenceTable(referenceTableName);
        }

        if (itemNode.NodeType == YamlConfigSchemaPropertyType.Array)
        {
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.SchemaUnsupported,
                tableName,
                $"Array property '{propertyPath}' in schema file '{schemaPath}' uses unsupported nested array items.",
                schemaPath: schemaPath,
                displayPath: GetDiagnosticPath(propertyPath));
        }

        var arrayNode = YamlConfigSchemaNode.CreateArray(
            itemNode,
            allowedValues: null,
            ParseArrayConstraints(tableName, schemaPath, propertyPath, element),
            schemaPath);
        arrayNode = arrayNode.WithAllowedValues(
            ParseEnumValues(tableName, schemaPath, propertyPath, element, arrayNode, "enum"));
        return arrayNode.WithConstantValue(
            ParseConstantValue(tableName, schemaPath, propertyPath, element, arrayNode));
    }

    /// <summary>
    ///     创建标量节点，并在解析阶段就完成 enum 与引用约束的兼容性检查。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">标量属性路径。</param>
    /// <param name="nodeType">标量类型。</param>
    /// <param name="element">标量 schema 节点。</param>
    /// <param name="referenceTableName">目标引用表名称。</param>
    /// <returns>标量节点模型。</returns>
    private static YamlConfigSchemaNode CreateScalarNode(
        string tableName,
        string schemaPath,
        string propertyPath,
        YamlConfigSchemaPropertyType nodeType,
        JsonElement element,
        string? referenceTableName)
    {
        EnsureReferenceKeywordIsSupported(tableName, schemaPath, propertyPath, nodeType, referenceTableName);
        var scalarNode = YamlConfigSchemaNode.CreateScalar(
            nodeType,
            referenceTableName,
            allowedValues: null,
            ParseScalarConstraints(tableName, schemaPath, propertyPath, element, nodeType),
            schemaPath);
        scalarNode = scalarNode.WithAllowedValues(
            ParseEnumValues(tableName, schemaPath, propertyPath, element, scalarNode, "enum"));
        return scalarNode.WithConstantValue(
            ParseConstantValue(tableName, schemaPath, propertyPath, element, scalarNode));
    }

    /// <summary>
    ///     解析节点上的 <c>not</c> 约束。
    ///     该子 schema 继续复用同一套节点解析逻辑，保证 Runtime / Generator / Tooling
    ///     对深层结构与格式白名单的解释保持一致。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="schemaPath">Schema 文件路径。</param>
    /// <param name="propertyPath">当前节点路径。</param>
    /// <param name="element">Schema JSON 节点。</param>
    /// <returns>解析后的 negated schema；未声明时返回空。</returns>
    private static YamlConfigSchemaNode? ParseNegatedSchemaNode(
        string tableName,
        string schemaPath,
        string propertyPath,
        JsonElement element)
    {
        if (!element.TryGetProperty("not", out var notElement))
        {
            return null;
        }

        if (notElement.ValueKind != JsonValueKind.Object)
        {
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.SchemaUnsupported,
                tableName,
                $"Property '{propertyPath}' in schema file '{schemaPath}' must declare 'not' as an object-valued schema.",
                schemaPath: schemaPath,
                displayPath: GetDiagnosticPath(propertyPath));
        }

        return ParseNode(
            tableName,
            schemaPath,
            BuildNestedSchemaPath(propertyPath, "not"),
            notElement);
    }

    /// <summary>
    ///     为 <c>contains</c> / <c>not</c> / <c>dependentSchemas</c> 这类内联子 schema 构建稳定的诊断路径。
    /// </summary>
    /// <param name="propertyPath">当前节点路径。</param>
    /// <param name="suffix">内联子 schema 后缀。</param>
    /// <returns>带内联后缀的 schema 路径。</returns>
    private static string BuildNestedSchemaPath(string propertyPath, string suffix)
    {
        return string.IsNullOrWhiteSpace(propertyPath)
            ? $"[{suffix}]"
            : $"{propertyPath}[{suffix}]";
    }
}
