// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载 dependentRequired、dependentSchemas 与 allOf 声明校验逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    /// <summary>
    ///     递归验证 schema 树中的对象级 <c>dependentRequired</c> 元数据。
    ///     该遍历会覆盖根节点、<c>dependentSchemas</c> / <c>not</c> 子 schema、
    ///     数组元素与 <c>contains</c> 子 schema，
    ///     避免生成器在对象字段依赖规则上比运行时和工具侧更宽松。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树的 dependentRequired 元数据是否有效。</returns>
    private static bool TryValidateDependentRequiredMetadataRecursively(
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
                if (!string.Equals(schemaType, "object", StringComparison.Ordinal))
                {
                    return (true, (DiagnosticInfo?)null);
                }

                return TryValidateDependentRequiredMetadata(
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
    ///     验证单个对象 schema 节点上的 <c>dependentRequired</c> 元数据。
    ///     生成器只接受“当前对象已声明字段之间”的依赖关系，避免强类型文档描述出运行时无法解析的无效键名。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前对象 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前对象上的 dependentRequired 元数据是否有效。</returns>
    private static bool TryValidateDependentRequiredMetadata(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("dependentRequired", out var dependentRequiredElement))
        {
            return true;
        }

        if (dependentRequiredElement.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentRequiredMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "The 'dependentRequired' value must be an object.");
            return false;
        }

        if (!TryGetDeclaredProperties(
                filePath,
                displayPath,
                element,
                ConfigSchemaDiagnostics.InvalidDependentRequiredMetadata,
                "dependentRequired",
                out var declaredProperties,
                out diagnostic))
        {
            return false;
        }

        foreach (var dependency in dependentRequiredElement.EnumerateObject())
        {
            if (!TryValidateDependentRequiredEntry(
                    filePath,
                    displayPath,
                    dependency,
                    declaredProperties,
                    out diagnostic))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     验证单个 <c>dependentRequired</c> 触发项的声明形状。
    ///     该 helper 先锁定 trigger 字段本身是否属于当前对象，再把每个 target 交给更细粒度的 sibling 校验，
    ///     让诊断能够明确区分“触发字段不存在”和“依赖目标非法”两类失败语义。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="dependency">当前 dependentRequired 触发项。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前 dependentRequired 触发项是否有效。</returns>
    private static bool TryValidateDependentRequiredEntry(
        string filePath,
        string displayPath,
        SimpleJsonProperty dependency,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!declaredProperties.Contains(dependency.Name))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentRequiredMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Trigger property '{dependency.Name}' is not declared in the same object schema.");
            return false;
        }

        if (dependency.Value.ValueKind != SimpleJsonValueKind.Array)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentRequiredMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Property '{dependency.Name}' must declare 'dependentRequired' as an array of sibling property names.");
            return false;
        }

        foreach (var dependencyTarget in dependency.Value.EnumerateArray())
        {
            if (!TryValidateDependentRequiredTarget(
                    filePath,
                    displayPath,
                    dependency.Name,
                    dependencyTarget,
                    declaredProperties,
                    out diagnostic))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     验证单个 <c>dependentRequired</c> target 是否为已声明的 sibling 字段名。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="dependencyName">触发依赖的字段名。</param>
    /// <param name="dependencyTarget">当前 target 元素。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前 dependentRequired target 是否有效。</returns>
    private static bool TryValidateDependentRequiredTarget(
        string filePath,
        string displayPath,
        string dependencyName,
        SimpleJsonElement dependencyTarget,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (dependencyTarget.ValueKind != SimpleJsonValueKind.String)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentRequiredMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Property '{dependencyName}' must declare 'dependentRequired' entries as strings.");
            return false;
        }

        var dependencyTargetName = dependencyTarget.GetString();
        if (string.IsNullOrWhiteSpace(dependencyTargetName))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentRequiredMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Property '{dependencyName}' cannot declare blank 'dependentRequired' entries.");
            return false;
        }

        var normalizedDependencyTargetName = dependencyTargetName!;
        if (declaredProperties.Contains(normalizedDependencyTargetName))
        {
            return true;
        }

        diagnostic = DiagnosticInfo.Create(
            ConfigSchemaDiagnostics.InvalidDependentRequiredMetadata,
            CreateFileLocationInfo(filePath),
            Path.GetFileName(filePath),
            displayPath,
            $"Dependent target '{normalizedDependencyTargetName}' is not declared in the same object schema.");
        return false;
    }

    /// <summary>
    ///     验证当前 schema 节点是否以运行时支持的方式声明了 <c>dependentSchemas</c>。
    ///     只有 object 节点允许挂载该关键字；一旦关键字出现，就继续复用对象节点的形状校验，
    ///     保证发布到 XML 文档和运行时的约束解释范围保持一致。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="schemaType">当前节点声明的 schema 类型。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点上的 dependentSchemas 声明是否有效。</returns>
    private static bool TryValidateDependentSchemasDeclaration(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        string? schemaType,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("dependentSchemas", out _))
        {
            return true;
        }

        if (!string.Equals(schemaType, "object", StringComparison.Ordinal))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentSchemasMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "Only object schemas can declare 'dependentSchemas'.");
            return false;
        }

        return TryValidateDependentSchemasMetadata(filePath, displayPath, element, out diagnostic);
    }

    /// <summary>
    ///     递归验证 schema 树中的对象级 <c>dependentSchemas</c> 元数据。
    ///     该遍历会覆盖根节点、<c>not</c>、数组元素、<c>contains</c> 与嵌套 <c>dependentSchemas</c>，
    ///     确保生成器对条件对象子 schema 的接受范围不会比运行时更宽松。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树的 dependentSchemas 元数据是否有效。</returns>
    private static bool TryValidateDependentSchemasMetadataRecursively(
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
                return TryValidateDependentSchemasDeclaration(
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
    ///     验证单个对象 schema 节点上的 <c>dependentSchemas</c> 元数据。
    ///     生成器当前只接受“已声明 sibling 字段触发 object 子 schema”的形状，
    ///     避免 XML 文档描述出运行时无法识别的条件 schema。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前对象 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前对象上的 dependentSchemas 元数据是否有效。</returns>
    private static bool TryValidateDependentSchemasMetadata(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("dependentSchemas", out var dependentSchemasElement))
        {
            return true;
        }

        if (dependentSchemasElement.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentSchemasMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "The 'dependentSchemas' value must be an object.");
            return false;
        }

        if (!TryGetDeclaredProperties(
                filePath,
                displayPath,
                element,
                ConfigSchemaDiagnostics.InvalidDependentSchemasMetadata,
                "dependentSchemas",
                out var declaredProperties,
                out diagnostic))
        {
            return false;
        }

        foreach (var dependency in dependentSchemasElement.EnumerateObject())
        {
            if (!TryValidateDependentSchemaEntry(
                    filePath,
                    displayPath,
                    dependency,
                    declaredProperties,
                    out diagnostic))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     验证单个 <c>dependentSchemas</c> 触发项是否保持为当前运行时支持的 object 子 schema 形状。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="dependency">当前 dependentSchemas 触发项。</param>
    /// <param name="declaredProperties">父对象已声明属性集合。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前 dependentSchemas 触发项是否有效。</returns>
    private static bool TryValidateDependentSchemaEntry(
        string filePath,
        string displayPath,
        SimpleJsonProperty dependency,
        ISet<string> declaredProperties,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!declaredProperties.Contains(dependency.Name))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentSchemasMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Trigger property '{dependency.Name}' is not declared in the same object schema.");
            return false;
        }

        if (dependency.Value.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentSchemasMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Property '{dependency.Name}' must declare 'dependentSchemas' as an object-valued schema.");
            return false;
        }

        if (!dependency.Value.TryGetProperty("type", out var dependentSchemaTypeElement) ||
            dependentSchemaTypeElement.ValueKind != SimpleJsonValueKind.String ||
            !string.Equals(dependentSchemaTypeElement.GetString(), "object", StringComparison.Ordinal))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidDependentSchemasMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                $"Property '{dependency.Name}' must declare an object-typed 'dependentSchemas' schema.");
            return false;
        }

        return true;
    }

    /// <summary>
    ///     验证当前 schema 节点是否以运行时支持的方式声明了 <c>allOf</c>。
    ///     当前共享子集只接受 object 节点上的 object-typed inline schema 数组，
    ///     以便把它们解释成 focused constraint block，而不引入额外的类型合并语义。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="schemaType">当前节点声明的 schema 类型。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点上的 allOf 声明是否有效。</returns>
    private static bool TryValidateAllOfDeclaration(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        string? schemaType,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("allOf", out _))
        {
            return true;
        }

        if (!string.Equals(schemaType, "object", StringComparison.Ordinal))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "Only object schemas can declare 'allOf'.");
            return false;
        }

        return TryValidateAllOfMetadata(filePath, displayPath, element, out diagnostic);
    }

    /// <summary>
    ///     递归验证 schema 树中的对象级 <c>allOf</c> 元数据。
    ///     该遍历会覆盖根节点、<c>not</c>、数组元素、<c>contains</c>、<c>dependentSchemas</c>
    ///     与嵌套 <c>allOf</c>，确保生成器对组合约束的接受范围与运行时保持一致。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点树的 allOf 元数据是否有效。</returns>
    private static bool TryValidateAllOfMetadataRecursively(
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
                return TryValidateAllOfDeclaration(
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
    ///     验证单个对象 schema 节点上的 <c>allOf</c> 元数据。
    ///     生成器当前只接受 object-typed inline schema 数组，
    ///     避免 XML 文档描述出运行时不会按 focused constraint block 解释的组合形状。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前对象 schema 节点。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前对象上的 allOf 元数据是否有效。</returns>
    private static bool TryValidateAllOfMetadata(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (!element.TryGetProperty("allOf", out var allOfElement))
        {
            return true;
        }

        if (allOfElement.ValueKind != SimpleJsonValueKind.Array)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "The 'allOf' value must be an array.");
            return false;
        }

        if (!TryGetDeclaredProperties(
                filePath,
                displayPath,
                element,
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                "allOf",
                out var declaredProperties,
                out diagnostic))
        {
            return false;
        }

        var allOfIndex = 0;
        foreach (var allOfSchema in allOfElement.EnumerateArray())
        {
            if (!TryValidateAllOfEntryShape(
                    filePath,
                    displayPath,
                    allOfSchema,
                    allOfIndex,
                    out diagnostic))
            {
                return false;
            }

            if (!TryValidateAllOfEntryTargets(
                    filePath,
                    displayPath,
                    allOfSchema,
                    allOfIndex,
                    declaredProperties,
                    out diagnostic))
            {
                return false;
            }

            allOfIndex++;
        }

        return true;
    }

    /// <summary>
    ///     验证单个 <c>allOf</c> 条目是否维持 object-valued、object-typed 的 focused constraint 形状。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">父对象逻辑路径。</param>
    /// <param name="allOfSchema">当前 allOf 条目。</param>
    /// <param name="allOfIndex">从 0 开始的条目索引。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前 allOf 条目形状是否有效。</returns>
    private static bool TryValidateAllOfEntryShape(
        string filePath,
        string displayPath,
        SimpleJsonElement allOfSchema,
        int allOfIndex,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        if (allOfSchema.ValueKind != SimpleJsonValueKind.Object)
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' must be an object-valued schema."));
            return false;
        }

        if (!allOfSchema.TryGetProperty("type", out var allOfTypeElement) ||
            allOfTypeElement.ValueKind != SimpleJsonValueKind.String ||
            !string.Equals(allOfTypeElement.GetString(), "object", StringComparison.Ordinal))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidAllOfMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                global::System.FormattableString.Invariant($"Entry #{allOfIndex + 1} in 'allOf' must declare an object-typed schema."));
            return false;
        }

        return true;
    }

    /// <summary>
    ///     验证当前 schema 节点是否以运行时支持的方式声明了 object-focused <see langword="if" /> / <c>then</c> / <see langword="else" />。
    /// </summary>
    /// <param name="filePath">Schema 文件路径。</param>
    /// <param name="displayPath">逻辑字段路径。</param>
    /// <param name="element">当前 schema 节点。</param>
    /// <param name="schemaType">当前节点声明的 schema 类型。</param>
    /// <param name="diagnostic">失败时返回的诊断。</param>
    /// <returns>当前节点上的条件元数据是否有效。</returns>
    private static bool TryValidateConditionalSchemasDeclaration(
        string filePath,
        string displayPath,
        SimpleJsonElement element,
        string? schemaType,
        out DiagnosticInfo? diagnostic)
    {
        diagnostic = null;
        var hasIf = element.TryGetProperty("if", out _);
        var hasThen = element.TryGetProperty("then", out _);
        var hasElse = element.TryGetProperty("else", out _);
        if (!hasIf && !hasThen && !hasElse)
        {
            return true;
        }

        if (!string.Equals(schemaType, "object", StringComparison.Ordinal))
        {
            diagnostic = DiagnosticInfo.Create(
                ConfigSchemaDiagnostics.InvalidConditionalSchemaMetadata,
                CreateFileLocationInfo(filePath),
                Path.GetFileName(filePath),
                displayPath,
                "Only object schemas can declare 'if', 'then', or 'else'.");
            return false;
        }

        return TryValidateConditionalSchemasMetadata(filePath, displayPath, element, out diagnostic);
    }
}
