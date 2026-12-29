// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Numerics;
using System.Text.RegularExpressions;
using GFramework.Game.Abstractions.Config;

namespace GFramework.Game.Yaml.Config;

/// <summary>
///     承载 YAML 节点与对象结构关键字运行时校验逻辑。
/// </summary>
internal static partial class YamlConfigSchemaValidator
{
    /// <summary>
    ///     递归校验 YAML 节点。
    ///     每层都带上逻辑字段路径，这样深层对象与数组元素的错误也能直接定位。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="yamlPath">YAML 文件路径。</param>
    /// <param name="displayPath">当前字段路径；根节点时为空。</param>
    /// <param name="node">实际 YAML 节点。</param>
    /// <param name="schemaNode">对应的 schema 节点。</param>
    /// <param name="references">已收集的跨表引用。</param>
    /// <param name="allowUnknownObjectProperties">
    ///     是否允许对象节点出现当前 schema 子树未声明的额外字段。
    ///     该开关仅用于 <c>contains</c> 试匹配，让对象子 schema 可以按“声明属性子集匹配”工作；
    ///     正常加载主链路仍保持未知字段即失败的严格语义。
    /// </param>
    private static void ValidateNode(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlNode node,
        YamlConfigSchemaNode schemaNode,
        ICollection<YamlConfigReferenceUsage>? references,
        bool allowUnknownObjectProperties = false)
    {
        switch (schemaNode.NodeType)
        {
            case YamlConfigSchemaPropertyType.Object:
                ValidateObjectNode(
                    tableName,
                    yamlPath,
                    displayPath,
                    node,
                    schemaNode,
                    references,
                    allowUnknownObjectProperties);
                return;

            case YamlConfigSchemaPropertyType.Array:
                ValidateArrayNode(
                    tableName,
                    yamlPath,
                    displayPath,
                    node,
                    schemaNode,
                    references,
                    allowUnknownObjectProperties);
                return;

            case YamlConfigSchemaPropertyType.Integer:
            case YamlConfigSchemaPropertyType.Number:
            case YamlConfigSchemaPropertyType.Boolean:
            case YamlConfigSchemaPropertyType.String:
                ValidateScalarNode(tableName, yamlPath, displayPath, node, schemaNode, references);
                return;

            default:
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.UnexpectedFailure,
                    tableName,
                    $"Schema node '{displayPath}' uses unsupported runtime node type '{schemaNode.NodeType}'.",
                    yamlPath: yamlPath,
                    schemaPath: schemaNode.SchemaPathHint,
                    displayPath: GetDiagnosticPath(displayPath),
                    rawValue: schemaNode.NodeType.ToString());
        }
    }

    /// <summary>
    ///     校验对象节点，同时处理重复字段、未知字段和深层必填字段。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="yamlPath">YAML 文件路径。</param>
    /// <param name="displayPath">当前对象的逻辑字段路径。</param>
    /// <param name="node">实际 YAML 节点。</param>
    /// <param name="schemaNode">对象 schema 节点。</param>
    /// <param name="references">已收集的跨表引用。</param>
    /// <param name="allowUnknownObjectProperties">
    ///     是否允许当前对象包含 schema 子树未声明的额外字段。
    /// </param>
    private static void ValidateObjectNode(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlNode node,
        YamlConfigSchemaNode schemaNode,
        ICollection<YamlConfigReferenceUsage>? references,
        bool allowUnknownObjectProperties)
    {
        var mappingNode = GetObjectMappingNode(tableName, yamlPath, displayPath, node, schemaNode);
        var seenProperties = ValidateObjectPropertyEntries(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            schemaNode,
            references,
            allowUnknownObjectProperties);
        ValidateRequiredObjectProperties(tableName, yamlPath, displayPath, schemaNode, seenProperties);

        ValidateObjectConstraints(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            seenProperties,
            schemaNode,
            references);

        ValidateAllowedValues(tableName, yamlPath, displayPath, mappingNode, schemaNode);
        ValidateConstantValue(tableName, yamlPath, displayPath, mappingNode, schemaNode);
        ValidateNegatedSchemaConstraint(tableName, yamlPath, displayPath, mappingNode, schemaNode);
    }

    /// <summary>
    ///     确认当前 YAML 节点确实是对象节点，避免后续属性枚举阶段再做重复判空与类型判断。
    /// </summary>
    private static YamlMappingNode GetObjectMappingNode(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlNode node,
        YamlConfigSchemaNode schemaNode)
    {
        if (node is YamlMappingNode mappingNode)
        {
            return mappingNode;
        }

        var subject = displayPath.Length == 0 ? "Root object" : $"Property '{displayPath}'";
        throw ConfigLoadExceptionFactory.Create(
            ConfigLoadFailureKind.PropertyTypeMismatch,
            tableName,
            $"{subject} in config file '{yamlPath}' must be an object.",
            yamlPath: yamlPath,
            schemaPath: schemaNode.SchemaPathHint,
            displayPath: GetDiagnosticPath(displayPath));
    }

    /// <summary>
    ///     遍历对象属性并递归校验每个已声明字段，同时记录用于后续 required 与 dependency 判断的 sibling 集合。
    /// </summary>
    private static HashSet<string> ValidateObjectPropertyEntries(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlMappingNode mappingNode,
        YamlConfigSchemaNode schemaNode,
        ICollection<YamlConfigReferenceUsage>? references,
        bool allowUnknownObjectProperties)
    {
        var seenProperties = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in mappingNode.Children)
        {
            if (entry.Key is not YamlScalarNode keyNode ||
                string.IsNullOrWhiteSpace(keyNode.Value))
            {
                var subject = displayPath.Length == 0 ? "root object" : $"object property '{displayPath}'";
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.InvalidYamlDocument,
                    tableName,
                    $"Config file '{yamlPath}' contains a non-scalar or empty property name inside {subject}.",
                    yamlPath: yamlPath,
                    schemaPath: schemaNode.SchemaPathHint,
                    displayPath: GetDiagnosticPath(displayPath));
            }

            var propertyName = keyNode.Value;
            var propertyPath = CombineDisplayPath(displayPath, propertyName);
            if (!seenProperties.Add(propertyName))
            {
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.DuplicateProperty,
                    tableName,
                    $"Config file '{yamlPath}' contains duplicate property '{propertyPath}'.",
                    yamlPath: yamlPath,
                    schemaPath: schemaNode.SchemaPathHint,
                    displayPath: propertyPath);
            }

            if (schemaNode.Properties is null ||
                !schemaNode.Properties.TryGetValue(propertyName, out var propertySchema))
            {
                if (allowUnknownObjectProperties)
                {
                    continue;
                }

                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.UnknownProperty,
                    tableName,
                    $"Config file '{yamlPath}' contains unknown property '{propertyPath}' that is not declared in schema '{schemaNode.SchemaPathHint}'.",
                    yamlPath: yamlPath,
                    schemaPath: schemaNode.SchemaPathHint,
                    displayPath: propertyPath);
            }

            ValidateNode(
                tableName,
                yamlPath,
                propertyPath,
                entry.Value,
                propertySchema,
                references,
                allowUnknownObjectProperties);
        }

        return seenProperties;
    }

    /// <summary>
    ///     在对象主体字段遍历结束后统一检查缺失的 required 字段，保证错误消息使用稳定的完整路径。
    /// </summary>
    private static void ValidateRequiredObjectProperties(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlConfigSchemaNode schemaNode,
        HashSet<string> seenProperties)
    {
        if (schemaNode.RequiredProperties is null)
        {
            return;
        }

        foreach (var requiredProperty in schemaNode.RequiredProperties)
        {
            if (seenProperties.Contains(requiredProperty))
            {
                continue;
            }

            var requiredPath = CombineDisplayPath(displayPath, requiredProperty);
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.MissingRequiredProperty,
                tableName,
                $"Config file '{yamlPath}' is missing required property '{requiredPath}' defined by schema '{schemaNode.SchemaPathHint}'.",
                yamlPath: yamlPath,
                schemaPath: schemaNode.SchemaPathHint,
                displayPath: requiredPath);
        }
    }

    /// <summary>
    ///     校验对象节点声明的数量约束与条件对象约束。
    ///     该阶段除了检查 <c>minProperties</c> / <c>maxProperties</c>，还会复用同一份 sibling 集合处理
    ///     <c>dependentRequired</c>，并在 <c>dependentSchemas</c> 命中时以 focused constraint block 语义
    ///     对整个 <paramref name="mappingNode" /> 做额外试匹配；若声明了 object-focused
    ///     <c language="json">if</c> / <c>then</c> / <c language="json">else</c>，则先按同样的 focused matcher 判断条件分支，再只对命中的分支追加约束。
    /// </summary>
    /// <param name="tableName">所属配置表名称。</param>
    /// <param name="yamlPath">YAML 文件路径。</param>
    /// <param name="displayPath">对象字段路径；根对象时为空。</param>
    /// <param name="mappingNode">当前 YAML 对象节点；用于让条件子 schema 在完整对象视图上做匹配。</param>
    /// <param name="seenProperties">当前对象已出现的属性集合。</param>
    /// <param name="schemaNode">对象 schema 节点。</param>
    /// <param name="references">
    ///     可选的跨表引用收集器；当 <c>dependentSchemas</c>、<c>allOf</c> 或条件分支命中且匹配成功时，
    ///     只会回写对应内联分支新增的引用。
    /// </param>
    private static void ValidateObjectConstraints(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlMappingNode mappingNode,
        HashSet<string> seenProperties,
        YamlConfigSchemaNode schemaNode,
        ICollection<YamlConfigReferenceUsage>? references)
    {
        var constraints = schemaNode.ObjectConstraints;
        if (constraints is null)
        {
            return;
        }

        var propertyCount = seenProperties.Count;
        var subject = GetObjectConstraintSubject(displayPath);

        ValidateObjectPropertyCountConstraints(
            tableName,
            yamlPath,
            displayPath,
            schemaNode,
            constraints,
            subject,
            propertyCount);
        ValidateDependentRequiredConstraints(
            tableName,
            yamlPath,
            displayPath,
            schemaNode,
            constraints,
            seenProperties);
        ValidateDependentSchemas(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            schemaNode,
            constraints,
            references,
            seenProperties,
            subject);
        ValidateAllOfSchemas(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            schemaNode,
            constraints,
            references,
            subject);
        ValidateConditionalObjectSchemas(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            schemaNode,
            constraints,
            references,
            subject);
    }

    /// <summary>
    ///     为对象约束构造统一的诊断主语，保证根对象与嵌套对象的错误消息格式一致。
    /// </summary>
    private static string GetObjectConstraintSubject(string displayPath)
    {
        return string.IsNullOrWhiteSpace(displayPath)
            ? "Root object"
            : $"Property '{displayPath}'";
    }

    /// <summary>
    ///     校验对象属性数量上下限。
    /// </summary>
    private static void ValidateObjectPropertyCountConstraints(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlConfigSchemaNode schemaNode,
        YamlConfigObjectConstraints constraints,
        string subject,
        int propertyCount)
    {
        var rawValue = propertyCount.ToString(CultureInfo.InvariantCulture);
        if (constraints.MinProperties.HasValue &&
            propertyCount < constraints.MinProperties.Value)
        {
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.ConstraintViolation,
                tableName,
                $"{subject} in config file '{yamlPath}' must contain at least {constraints.MinProperties.Value.ToString(CultureInfo.InvariantCulture)} properties.",
                yamlPath: yamlPath,
                schemaPath: schemaNode.SchemaPathHint,
                displayPath: GetDiagnosticPath(displayPath),
                rawValue: rawValue,
                detail:
                $"Minimum property count: {constraints.MinProperties.Value.ToString(CultureInfo.InvariantCulture)}.");
        }

        if (constraints.MaxProperties.HasValue &&
            propertyCount > constraints.MaxProperties.Value)
        {
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.ConstraintViolation,
                tableName,
                $"{subject} in config file '{yamlPath}' must contain at most {constraints.MaxProperties.Value.ToString(CultureInfo.InvariantCulture)} properties.",
                yamlPath: yamlPath,
                schemaPath: schemaNode.SchemaPathHint,
                displayPath: GetDiagnosticPath(displayPath),
                rawValue: rawValue,
                detail:
                $"Maximum property count: {constraints.MaxProperties.Value.ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    /// <summary>
    ///     使用已见 sibling 集合校验 dependentRequired，确保对象主路径与试匹配路径共用同一判定语义。
    /// </summary>
    private static void ValidateDependentRequiredConstraints(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlConfigSchemaNode schemaNode,
        YamlConfigObjectConstraints constraints,
        HashSet<string> seenProperties)
    {
        if (constraints.DependentRequired is null ||
            constraints.DependentRequired.Count == 0)
        {
            return;
        }

        // Reuse the collected sibling-name set so the main validation path and
        // the contains/not matcher both interpret object dependencies identically.
        foreach (var dependency in constraints.DependentRequired)
        {
            if (!seenProperties.Contains(dependency.Key))
            {
                continue;
            }

            var triggerPath = CombineDisplayPath(displayPath, dependency.Key);
            foreach (var dependentProperty in dependency.Value)
            {
                if (seenProperties.Contains(dependentProperty))
                {
                    continue;
                }

                var requiredPath = CombineDisplayPath(displayPath, dependentProperty);
                throw ConfigLoadExceptionFactory.Create(
                    ConfigLoadFailureKind.MissingRequiredProperty,
                    tableName,
                    $"Property '{requiredPath}' in config file '{yamlPath}' is required when sibling property '{triggerPath}' is present.",
                    yamlPath: yamlPath,
                    schemaPath: schemaNode.SchemaPathHint,
                    displayPath: requiredPath,
                    detail:
                    $"Dependent requirement: when '{triggerPath}' exists, '{requiredPath}' must also be declared.");
            }
        }
    }

    /// <summary>
    ///     在触发字段出现时，以 focused matcher 语义试跑 dependentSchemas。
    /// </summary>
    private static void ValidateDependentSchemas(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlMappingNode mappingNode,
        YamlConfigSchemaNode schemaNode,
        YamlConfigObjectConstraints constraints,
        ICollection<YamlConfigReferenceUsage>? references,
        HashSet<string> seenProperties,
        string subject)
    {
        if (constraints.DependentSchemas is null ||
            constraints.DependentSchemas.Count == 0)
        {
            return;
        }

        foreach (var dependency in constraints.DependentSchemas)
        {
            if (!seenProperties.Contains(dependency.Key))
            {
                continue;
            }

            var triggerPath = CombineDisplayPath(displayPath, dependency.Key);
            // dependentSchemas acts as an additional conditional constraint block on the
            // current object. Keep undeclared sibling fields outside the dependent sub-schema
            // from blocking the match so schema authors can express focused follow-up rules.
            // The trial matcher merges only new reference usages back into the outer collector,
            // so re-checking the same scalar via a conditional sub-schema does not duplicate
            // cross-table validation work later in the loader pipeline.
            if (TryMatchSchemaNode(
                    tableName,
                    yamlPath,
                    displayPath,
                    mappingNode,
                    dependency.Value,
                    references,
                    allowUnknownObjectProperties: true))
            {
                continue;
            }

            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.ConstraintViolation,
                tableName,
                $"{subject} in config file '{yamlPath}' must satisfy the 'dependentSchemas' schema triggered by sibling property '{triggerPath}'.",
                yamlPath: yamlPath,
                schemaPath: schemaNode.SchemaPathHint,
                displayPath: GetDiagnosticPath(displayPath),
                detail:
                $"Dependent schema: when '{triggerPath}' exists, the current object must satisfy the corresponding inline schema.");
        }
    }

    /// <summary>
    ///     逐条校验 allOf 约束，保持与 dependentSchemas 相同的 focused object 匹配语义。
    /// </summary>
    private static void ValidateAllOfSchemas(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlMappingNode mappingNode,
        YamlConfigSchemaNode schemaNode,
        YamlConfigObjectConstraints constraints,
        ICollection<YamlConfigReferenceUsage>? references,
        string subject)
    {
        if (constraints.AllOfSchemas is null ||
            constraints.AllOfSchemas.Count == 0)
        {
            return;
        }

        for (var index = 0; index < constraints.AllOfSchemas.Count; index++)
        {
            var allOfSchema = constraints.AllOfSchemas[index];
            // allOf follows the same focused constraint block semantics as dependentSchemas:
            // the inline schema may validate a subset of the current object without forcing
            // unrelated sibling fields to be restated.
            if (TryMatchSchemaNode(
                    tableName,
                    yamlPath,
                    displayPath,
                    mappingNode,
                    allOfSchema,
                    references,
                    allowUnknownObjectProperties: true))
            {
                continue;
            }

            var allOfEntryNumber = index + 1;
            throw ConfigLoadExceptionFactory.Create(
                ConfigLoadFailureKind.ConstraintViolation,
                tableName,
                $"{subject} in config file '{yamlPath}' must satisfy all 'allOf' schemas, but entry #{allOfEntryNumber.ToString(CultureInfo.InvariantCulture)} did not match.",
                yamlPath: yamlPath,
                schemaPath: schemaNode.SchemaPathHint,
                displayPath: GetDiagnosticPath(displayPath),
                detail:
                $"allOf entry #{allOfEntryNumber.ToString(CultureInfo.InvariantCulture)} must match the current object.");
        }
    }

    /// <summary>
    ///     执行对象级 if/then/else 约束，并沿用 focused matcher 允许条件 schema 只声明关注字段。
    /// </summary>
    private static void ValidateConditionalObjectSchemas(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlMappingNode mappingNode,
        YamlConfigSchemaNode schemaNode,
        YamlConfigObjectConstraints constraints,
        ICollection<YamlConfigReferenceUsage>? references,
        string subject)
    {
        var conditionalSchemas = constraints.ConditionalSchemas;
        if (conditionalSchemas is null)
        {
            return;
        }

        // if/then/else follows the same object-focused matcher contract as dependentSchemas/allOf:
        // condition evaluation can inspect a subset of the current object without forcing unrelated
        // sibling fields to be re-declared inside the branch schema.
        var ifMatched = TryMatchSchemaNode(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            conditionalSchemas.IfSchema,
            references,
            allowUnknownObjectProperties: true);
        ValidateConditionalSchemaBranch(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            schemaNode,
            references,
            subject,
            ifMatched,
            conditionalSchemas.ThenSchema,
            branchName: "then",
            failureDetail:
            "Conditional schema: the current object matched the inline 'if' schema, so it must also satisfy the corresponding 'then' schema.");
        ValidateConditionalSchemaBranch(
            tableName,
            yamlPath,
            displayPath,
            mappingNode,
            schemaNode,
            references,
            subject,
            !ifMatched,
            conditionalSchemas.ElseSchema,
            branchName: "else",
            failureDetail:
            "Conditional schema: the current object did not match the inline 'if' schema, so it must satisfy the corresponding 'else' schema.");
    }

    /// <summary>
    ///     校验 if/then/else 的单个分支，并在条件命中但分支未通过时提供统一诊断。
    /// </summary>
    private static void ValidateConditionalSchemaBranch(
        string tableName,
        string yamlPath,
        string displayPath,
        YamlMappingNode mappingNode,
        YamlConfigSchemaNode schemaNode,
        ICollection<YamlConfigReferenceUsage>? references,
        string subject,
        bool shouldValidate,
        YamlConfigSchemaNode? branchSchema,
        string branchName,
        string failureDetail)
    {
        if (!shouldValidate ||
            branchSchema is null ||
            TryMatchSchemaNode(
                tableName,
                yamlPath,
                displayPath,
                mappingNode,
                branchSchema,
                references,
                allowUnknownObjectProperties: true))
        {
            return;
        }

        throw ConfigLoadExceptionFactory.Create(
            ConfigLoadFailureKind.ConstraintViolation,
            tableName,
            $"{subject} in config file '{yamlPath}' must satisfy the '{branchName}' schema because the inline 'if' condition {(string.Equals(branchName, "then", StringComparison.Ordinal) ? "matched" : "did not match")}.",
            yamlPath: yamlPath,
            schemaPath: schemaNode.SchemaPathHint,
            displayPath: GetDiagnosticPath(displayPath),
            detail: failureDetail);
    }
}
