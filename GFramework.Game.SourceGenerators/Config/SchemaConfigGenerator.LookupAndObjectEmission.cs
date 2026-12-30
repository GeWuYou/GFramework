// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载 YAML 辅助方法、索引查询成员与嵌套对象源码发射逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    /// <summary>
    ///     为生成的绑定类输出 YAML 序列化与 schema 路径辅助。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="schema">生成器级 schema 模型。</param>
    private static void AppendYamlSerializationHelpers(
        StringBuilder builder,
        SchemaFileSpec schema)
    {
        AppendYamlSerializeMethod(builder, schema);
        builder.AppendLine();
        AppendYamlPathMethods(builder);
        builder.AppendLine();
        AppendYamlValidationMethods(builder);
    }

    /// <summary>
    ///     Emits the generated YAML serialization method.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    /// <param name="schema">Generator-level schema model.</param>
    private static void AppendYamlSerializeMethod(StringBuilder builder, SchemaFileSpec schema)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Serializes one generated config instance to YAML text using the shared runtime naming convention.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <param name=\"config\">The generated config instance to serialize.</param>");
        builder.AppendLine(
            "    /// <returns>YAML text that preserves the shared camelCase field naming convention.</returns>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentNullException\">Thrown when <paramref name=\"config\"/> is <see langword=\"null\"/>.</exception>");
        builder.Append("    public static string SerializeToYaml(").Append(schema.ClassName).Append(" config)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        return global::GFramework.Game.Yaml.Config.YamlConfigTextSerializer.Serialize(config);");
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     Emits generated helpers that resolve config and schema paths at runtime.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    private static void AppendYamlPathMethods(StringBuilder builder)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Resolves the absolute config directory path by combining the caller-supplied config root with the generated relative directory.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine(
            "    /// <param name=\"configRootPath\">Absolute or workspace-local config root directory.</param>");
        builder.AppendLine("    /// <returns>The absolute config directory path for the generated table.</returns>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentException\">Thrown when <paramref name=\"configRootPath\"/> is null, empty, or whitespace.</exception>");
        builder.AppendLine("    public static string GetConfigDirectoryPath(string configRootPath)");
        builder.AppendLine("    {");
        builder.AppendLine(
            "        return GeneratedConfigCatalog.ResolveAbsolutePath(configRootPath, Metadata.ConfigRelativePath);");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Resolves the absolute schema file path by combining the caller-supplied config root with the generated relative schema path.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine(
            "    /// <param name=\"configRootPath\">Absolute or workspace-local config root directory.</param>");
        builder.AppendLine("    /// <returns>The absolute schema file path for the generated table.</returns>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentException\">Thrown when <paramref name=\"configRootPath\"/> is null, empty, or whitespace.</exception>");
        builder.AppendLine("    public static string GetSchemaPath(string configRootPath)");
        builder.AppendLine("    {");
        builder.AppendLine(
            "        return GeneratedConfigCatalog.ResolveAbsolutePath(configRootPath, Metadata.SchemaRelativePath);");
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     Emits generated synchronous and asynchronous YAML validation methods.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    private static void AppendYamlValidationMethods(StringBuilder builder)
    {
        AppendValidateYamlMethod(builder);
        builder.AppendLine();
        AppendValidateYamlAsyncMethod(builder);
    }

    /// <summary>
    ///     Emits the generated synchronous YAML validation method.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    private static void AppendValidateYamlMethod(StringBuilder builder)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Validates YAML text against the generated schema file located under the supplied config root directory.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine(
            "    /// <param name=\"configRootPath\">Absolute or workspace-local config root directory.</param>");
        builder.AppendLine(
            "    /// <param name=\"yamlPath\">Logical or absolute YAML path used for diagnostics.</param>");
        builder.AppendLine("    /// <param name=\"yamlText\">YAML text to validate.</param>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentException\">Thrown when <paramref name=\"configRootPath\"/> is null, empty, or whitespace.</exception>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentNullException\">Thrown when <paramref name=\"yamlPath\"/> or <paramref name=\"yamlText\"/> is <see langword=\"null\"/>.</exception>");
        builder.AppendLine(
            "    /// <exception cref=\"global::GFramework.Game.Abstractions.Config.ConfigLoadException\">Thrown when the generated schema file cannot be loaded or the YAML text fails schema validation.</exception>");
        builder.AppendLine(
            "    public static void ValidateYaml(string configRootPath, string yamlPath, string yamlText)");
        builder.AppendLine("    {");
        builder.AppendLine("        global::GFramework.Game.Yaml.Config.YamlConfigTextValidator.Validate(");
        builder.AppendLine("            Metadata.TableName,");
        builder.AppendLine("            GetSchemaPath(configRootPath),");
        builder.AppendLine("            yamlPath,");
        builder.AppendLine("            yamlText);");
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     Emits the generated asynchronous YAML validation method.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    private static void AppendValidateYamlAsyncMethod(StringBuilder builder)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Asynchronously validates YAML text against the generated schema file located under the supplied config root directory.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine(
            "    /// <param name=\"configRootPath\">Absolute or workspace-local config root directory.</param>");
        builder.AppendLine(
            "    /// <param name=\"yamlPath\">Logical or absolute YAML path used for diagnostics.</param>");
        builder.AppendLine("    /// <param name=\"yamlText\">YAML text to validate.</param>");
        builder.AppendLine("    /// <param name=\"cancellationToken\">Cancellation token.</param>");
        builder.AppendLine("    /// <returns>A task that represents the asynchronous validation operation.</returns>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentException\">Thrown when <paramref name=\"configRootPath\"/> is null, empty, or whitespace.</exception>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentNullException\">Thrown when <paramref name=\"yamlPath\"/> or <paramref name=\"yamlText\"/> is <see langword=\"null\"/>.</exception>");
        builder.AppendLine(
            "    /// <exception cref=\"global::GFramework.Game.Abstractions.Config.ConfigLoadException\">Thrown when the generated schema file cannot be loaded or the YAML text fails schema validation.</exception>");
        builder.AppendLine(
            "    public static global::System.Threading.Tasks.Task ValidateYamlAsync(");
        builder.AppendLine("        string configRootPath,");
        builder.AppendLine("        string yamlPath,");
        builder.AppendLine("        string yamlText,");
        builder.AppendLine("        global::System.Threading.CancellationToken cancellationToken = default)");
        builder.AppendLine("    {");
        builder.AppendLine("        return global::GFramework.Game.Yaml.Config.YamlConfigTextValidator.ValidateAsync(");
        builder.AppendLine("            Metadata.TableName,");
        builder.AppendLine("            GetSchemaPath(configRootPath),");
        builder.AppendLine("            yamlPath,");
        builder.AppendLine("            yamlText,");
        builder.AppendLine("            cancellationToken);");
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     收集 schema 中声明的跨表引用元数据，并为生成代码分配稳定成员名。
    /// </summary>
    /// <param name="rootObject">根对象模型。</param>
    /// <returns>生成期引用元数据集合。</returns>
    private static IEnumerable<GeneratedReferenceSpec> CollectReferenceSpecs(SchemaObjectSpec rootObject)
    {
        var nextSuffixByBaseMemberName = new Dictionary<string, int>(StringComparer.Ordinal);
        var allocatedMemberNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var referenceSeed in EnumerateReferenceSeeds(rootObject.Properties))
        {
            var baseMemberName = BuildReferenceMemberName(referenceSeed.DisplayPath);
            var memberName = baseMemberName;
            if (!allocatedMemberNames.Add(memberName))
            {
                // Track globally allocated member names because a suffixed duplicate from one path can collide
                // with the unsuffixed base name produced by a later, different path.
                var duplicateCount = nextSuffixByBaseMemberName.TryGetValue(baseMemberName, out var nextSuffix)
                    ? nextSuffix + 1
                    : 1;

                memberName = $"{baseMemberName}{duplicateCount.ToString(CultureInfo.InvariantCulture)}";
                while (!allocatedMemberNames.Add(memberName))
                {
                    duplicateCount++;
                    memberName = $"{baseMemberName}{duplicateCount.ToString(CultureInfo.InvariantCulture)}";
                }

                nextSuffixByBaseMemberName[baseMemberName] = duplicateCount;
            }
            else
            {
                nextSuffixByBaseMemberName[baseMemberName] = 0;
            }

            yield return new GeneratedReferenceSpec(
                memberName,
                referenceSeed.DisplayPath,
                referenceSeed.ReferencedTableName,
                referenceSeed.ValueSchemaType,
                referenceSeed.IsCollection);
        }
    }

    /// <summary>
    ///     收集适合生成轻量查询辅助的根级标量字段。
    ///     当前实现故意限定在顶层非主键标量字段，避免把嵌套结构、数组或引用语义提前固化为运行时契约。
    /// </summary>
    /// <param name="schema">生成器级 schema 模型。</param>
    /// <returns>可生成查询辅助的属性集合。</returns>
    private static IEnumerable<SchemaPropertySpec> CollectQueryableProperties(SchemaFileSpec schema)
    {
        foreach (var property in schema.RootObject.Properties)
        {
            if (property.TypeSpec.Kind != SchemaNodeKind.Scalar)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(property.TypeSpec.RefTableName))
            {
                continue;
            }

            if (string.Equals(property.PropertyName, schema.KeyPropertyName, StringComparison.Ordinal))
            {
                continue;
            }

            yield return property;
        }
    }

    /// <summary>
    ///     为单个索引字段生成延迟构建器。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="schema">生成器级 schema 模型。</param>
    /// <param name="property">声明了索引元数据的字段。</param>
    private static void AppendIndexedLookupBuilderMethod(
        StringBuilder builder,
        SchemaFileSpec schema,
        SchemaPropertySpec property)
    {
        builder.AppendLine("    /// <summary>");
        builder.Append("    ///     Builds the exact-match lookup index declared for property '").Append(EscapeXmlDocumentation(property.DisplayPath)).Append("'.").AppendLine();
        builder.AppendLine("    /// </summary>");
        builder.Append("    /// <returns>A read-only lookup index keyed by <c>").Append(EscapeXmlDocumentation(property.PropertyName)).Append("</c>.</returns>").AppendLine();
        builder.Append("    private global::System.Collections.Generic.IReadOnlyDictionary<").Append(property.TypeSpec.ClrType).Append(", global::System.Collections.Generic.IReadOnlyList<").Append(schema.ClassName).Append(">> Build").Append(property.PropertyName).Append("Index()").AppendLine();
        builder.AppendLine("    {");
        builder.Append("        return BuildLookupIndex(static config => config.").Append(property.PropertyName).Append(");").AppendLine();
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     为当前生成表输出共享索引构建逻辑。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="schema">生成器级 schema 模型。</param>
    private static void AppendSharedLookupIndexBuilderMethod(
        StringBuilder builder,
        SchemaFileSpec schema)
    {
        AppendSharedLookupIndexBuilderDocumentation(builder, schema);
        AppendSharedLookupIndexBuilderBody(builder, schema);
    }

    /// <summary>
    ///     Emits XML documentation and signature for the shared generated lookup index builder.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    /// <param name="schema">Generator-level schema model.</param>
    private static void AppendSharedLookupIndexBuilderDocumentation(
        StringBuilder builder,
        SchemaFileSpec schema)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Materializes a read-only exact-match lookup index from the current table snapshot.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <typeparam name=\"TProperty\">Indexed property type.</typeparam>");
        builder.AppendLine(
            "    /// <param name=\"keySelector\">Selects the indexed property from one config entry.</param>");
        builder.AppendLine(
            "    /// <returns>A read-only dictionary whose values preserve snapshot iteration order.</returns>");
        builder.AppendLine("    /// <remarks>");
        builder.AppendLine(
            "    ///     The generated index skips runtime null keys even though <typeparamref name=\"TProperty\"/> is constrained to <c>notnull</c>. Malformed YAML payloads can still deserialize missing indexed values to <see langword=\"null\" />, and throwing from this lazy path would permanently poison the cached index for the current table wrapper instance.");
        builder.AppendLine("    /// </remarks>");
        builder.Append("    private global::System.Collections.Generic.IReadOnlyDictionary<TProperty, global::System.Collections.Generic.IReadOnlyList<").Append(schema.ClassName).Append(">> BuildLookupIndex<TProperty>(").AppendLine();
        builder.Append("        global::System.Func<").Append(schema.ClassName).Append(", TProperty> keySelector)").AppendLine();
        builder.AppendLine("        where TProperty : notnull");
        builder.AppendLine("    {");
        builder.Append("        var buckets = new global::System.Collections.Generic.Dictionary<TProperty, global::System.Collections.Generic.List<").Append(schema.ClassName).Append(">>();").AppendLine();
    }

    /// <summary>
    ///     Emits the implementation body for the shared generated lookup index builder.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    /// <param name="schema">Generator-level schema model.</param>
    private static void AppendSharedLookupIndexBuilderBody(
        StringBuilder builder,
        SchemaFileSpec schema)
    {
        builder.AppendLine();
        builder.AppendLine(
            "        // Capture the current table snapshot once so indexed lookups stay deterministic for this wrapper instance.");
        builder.AppendLine("        foreach (var candidate in All())");
        builder.AppendLine("        {");
        builder.AppendLine("            var key = keySelector(candidate);");
        builder.AppendLine("            if (key is null)");
        builder.AppendLine("            {");
        builder.AppendLine(
            "                // Skip malformed runtime data so the lazy lookup cache remains usable for valid keys.");
        builder.AppendLine(
            "                // Throwing here would permanently poison the cached index for this wrapper instance.");
        builder.AppendLine("                continue;");
        builder.AppendLine("            }");
        builder.AppendLine();
        builder.AppendLine("            if (!buckets.TryGetValue(key, out var matches))");
        builder.AppendLine("            {");
        builder.Append("                matches = new global::System.Collections.Generic.List<").Append(schema.ClassName).Append(">();").AppendLine();
        builder.AppendLine("                buckets.Add(key, matches);");
        builder.AppendLine("            }");
        builder.AppendLine();
        builder.AppendLine("            matches.Add(candidate);");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.Append("        var materialized = new global::System.Collections.Generic.Dictionary<TProperty, global::System.Collections.Generic.IReadOnlyList<").Append(schema.ClassName).Append(">>(buckets.Count, buckets.Comparer);").AppendLine();
        builder.AppendLine("        foreach (var pair in buckets)");
        builder.AppendLine("        {");
        builder.AppendLine(
            $"            materialized.Add(pair.Key, pair.Value.AsReadOnly());");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.Append("        return new global::System.Collections.ObjectModel.ReadOnlyDictionary<TProperty, global::System.Collections.Generic.IReadOnlyList<").Append(schema.ClassName).Append(">>(materialized);").AppendLine();
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     生成按字段匹配全部结果的轻量查询辅助。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="schema">生成器级 schema 模型。</param>
    /// <param name="property">要生成查询辅助的字段模型。</param>
    private static void AppendFindByPropertyMethod(
        StringBuilder builder,
        SchemaFileSpec schema,
        SchemaPropertySpec property)
    {
        builder.AppendLine("    /// <summary>");
        builder.Append("    ///     Finds all config entries whose property '").Append(EscapeXmlDocumentation(property.DisplayPath)).Append("' equals the supplied value.").AppendLine();
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <param name=\"value\">The property value to match.</param>");
        builder.AppendLine("    /// <returns>A read-only snapshot containing every matching config entry.</returns>");
        builder.AppendLine("    /// <remarks>");
        if (property.IsIndexedLookup)
        {
            builder.AppendLine(
                "    ///     This property declares <c>x-gframework-index</c>, so the generated helper resolves matches through a lazily materialized read-only lookup index built from the current table snapshot.");
        }
        else
        {
            builder.AppendLine(
                "    ///     The generated helper performs a deterministic linear scan over <see cref=\"All\"/> so it stays compatible with runtime hot reload and does not require secondary index infrastructure.");
        }

        builder.AppendLine("    /// </remarks>");
        builder.Append("    public global::System.Collections.Generic.IReadOnlyList<").Append(schema.ClassName).Append("> FindBy").Append(property.PropertyName).Append('(').Append(property.TypeSpec.ClrType).Append(" value)").AppendLine();
        builder.AppendLine("    {");
        AppendFindByPropertyBody(builder, schema, property);
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     Emits the body of a generated <c>FindBy*</c> lookup helper.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    /// <param name="schema">Generator-level schema model.</param>
    /// <param name="property">Property model used by the lookup helper.</param>
    private static void AppendFindByPropertyBody(
        StringBuilder builder,
        SchemaFileSpec schema,
        SchemaPropertySpec property)
    {
        if (property.IsIndexedLookup)
        {
            if (RequiresIndexedLookupNullGuard(property.TypeSpec))
            {
                builder.AppendLine("        if (value is null)");
                builder.AppendLine("        {");
                builder.Append("            return global::System.Array.Empty<").Append(schema.ClassName).Append(">();").AppendLine();
                builder.AppendLine("        }");
                builder.AppendLine();
            }

            builder.Append("        if (_").Append(ToCamelCase(property.PropertyName)).Append("Index.Value.TryGetValue(value, out var matches))").AppendLine();
            builder.AppendLine("        {");
            builder.AppendLine("            return matches;");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.Append("        return global::System.Array.Empty<").Append(schema.ClassName).Append(">();").AppendLine();
        }
        else
        {
            builder.Append("        var matches = new global::System.Collections.Generic.List<").Append(schema.ClassName).Append(">();").AppendLine();
            builder.AppendLine();
            builder.AppendLine(
                "        // Scan the current table snapshot on demand so generated helpers stay aligned with reloadable runtime data.");
            builder.AppendLine("        foreach (var candidate in All())");
            builder.AppendLine("        {");
            builder.Append("            if (global::System.Collections.Generic.EqualityComparer<").Append(property.TypeSpec.ClrType).Append(">.Default.Equals(candidate.").Append(property.PropertyName).Append(", value))").AppendLine();
            builder.AppendLine("            {");
            builder.AppendLine("                matches.Add(candidate);");
            builder.AppendLine("            }");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.Append("        return matches.Count == 0 ? global::System.Array.Empty<").Append(schema.ClassName).Append(">() : matches.AsReadOnly();").AppendLine();
        }
    }

    /// <summary>
    ///     生成按字段匹配首个结果的轻量查询辅助。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="schema">生成器级 schema 模型。</param>
    /// <param name="property">要生成查询辅助的字段模型。</param>
    private static void AppendTryFindFirstByPropertyMethod(
        StringBuilder builder,
        SchemaFileSpec schema,
        SchemaPropertySpec property)
    {
        builder.AppendLine("    /// <summary>");
        builder.Append("    ///     Tries to find the first config entry whose property '").Append(EscapeXmlDocumentation(property.DisplayPath)).Append("' equals the supplied value.").AppendLine();
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <param name=\"value\">The property value to match.</param>");
        builder.AppendLine(
            "    /// <param name=\"result\">The first matching config entry when lookup succeeds; otherwise <see langword=\"null\" />.</param>");
        builder.AppendLine(
            "    /// <returns><see langword=\"true\" /> when a matching config entry is found; otherwise <see langword=\"false\" />.</returns>");
        builder.AppendLine("    /// <remarks>");
        if (property.IsIndexedLookup)
        {
            builder.AppendLine(
                "    ///     This property declares <c>x-gframework-index</c>, so the generated helper returns the first element from the lazily materialized exact-match bucket.");
        }
        else
        {
            builder.AppendLine(
                "    ///     The generated helper walks the same snapshot exposed by <see cref=\"All\"/> and returns the first match in iteration order.");
        }

        builder.AppendLine("    /// </remarks>");
        builder.Append("    public bool TryFindFirstBy").Append(property.PropertyName).Append('(').Append(property.TypeSpec.ClrType).Append(" value, out ").Append(schema.ClassName).Append("? result)").AppendLine();
        builder.AppendLine("    {");
        AppendTryFindFirstByPropertyBody(builder, property);
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     Emits the body of a generated <c>TryFindFirstBy*</c> lookup helper.
    /// </summary>
    /// <param name="builder">Output buffer.</param>
    /// <param name="property">Property model used by the lookup helper.</param>
    private static void AppendTryFindFirstByPropertyBody(
        StringBuilder builder,
        SchemaPropertySpec property)
    {
        if (property.IsIndexedLookup)
        {
            if (RequiresIndexedLookupNullGuard(property.TypeSpec))
            {
                builder.AppendLine("        if (value is null)");
                builder.AppendLine("        {");
                builder.AppendLine("            result = null;");
                builder.AppendLine("            return false;");
                builder.AppendLine("        }");
                builder.AppendLine();
            }

            builder.Append("        if (_").Append(ToCamelCase(property.PropertyName)).Append("Index.Value.TryGetValue(value, out var matches) && matches.Count > 0)").AppendLine();
            builder.AppendLine("        {");
            builder.AppendLine("            result = matches[0];");
            builder.AppendLine("            return true;");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        result = null;");
            builder.AppendLine("        return false;");
        }
        else
        {
            builder.AppendLine(
                "        // Keep the search path allocation-free for the first-match case by exiting as soon as one entry matches.");
            builder.AppendLine("        foreach (var candidate in All())");
            builder.AppendLine("        {");
            builder.Append("            if (global::System.Collections.Generic.EqualityComparer<").Append(property.TypeSpec.ClrType).Append(">.Default.Equals(candidate.").Append(property.PropertyName).Append(", value))").AppendLine();
            builder.AppendLine("            {");
            builder.AppendLine("                result = candidate;");
            builder.AppendLine("                return true;");
            builder.AppendLine("            }");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        result = null;");
            builder.AppendLine("        return false;");
        }
    }

    /// <summary>
    ///     递归枚举对象树中所有带 ref-table 元数据的字段。
    /// </summary>
    /// <param name="properties">对象属性集合。</param>
    /// <returns>原始引用字段信息。</returns>
    private static IEnumerable<GeneratedReferenceSeed> EnumerateReferenceSeeds(
        IEnumerable<SchemaPropertySpec> properties)
    {
        foreach (var property in properties)
        {
            if (!string.IsNullOrWhiteSpace(property.TypeSpec.RefTableName))
            {
                yield return new GeneratedReferenceSeed(
                    property.DisplayPath,
                    property.TypeSpec.RefTableName!,
                    property.TypeSpec.Kind == SchemaNodeKind.Array
                        ? property.TypeSpec.ItemTypeSpec?.SchemaType ?? property.TypeSpec.SchemaType
                        : property.TypeSpec.SchemaType,
                    property.TypeSpec.Kind == SchemaNodeKind.Array);
            }

            if (property.TypeSpec.NestedObject is not null)
            {
                foreach (var nestedReference in EnumerateReferenceSeeds(property.TypeSpec.NestedObject.Properties))
                {
                    yield return nestedReference;
                }
            }

            if (property.TypeSpec.ItemTypeSpec?.NestedObject is not null)
            {
                foreach (var nestedReference in EnumerateReferenceSeeds(property.TypeSpec.ItemTypeSpec.NestedObject
                             .Properties))
                {
                    yield return nestedReference;
                }
            }
        }
    }

    /// <summary>
    ///     递归生成配置对象类型。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="objectSpec">要生成的对象类型。</param>
    /// <param name="fileName">Schema 文件名。</param>
    /// <param name="title">对象标题元数据。</param>
    /// <param name="description">对象说明元数据。</param>
    /// <param name="isRoot">是否为根配置类型。</param>
    /// <param name="indentationLevel">缩进层级。</param>
    private static void AppendObjectType(
        StringBuilder builder,
        SchemaObjectSpec objectSpec,
        string fileName,
        string? title,
        string? description,
        bool isRoot,
        int indentationLevel)
    {
        var indent = new string(' ', indentationLevel * 4);
        AppendObjectTypeHeader(builder, objectSpec, fileName, title, description, isRoot, indent);
        AppendObjectTypeProperties(builder, objectSpec, indentationLevel);
        AppendNestedObjectTypes(builder, objectSpec, fileName, indentationLevel);
        builder.Append(indent).Append('}').AppendLine();
    }

    /// <summary>
    ///     生成单个配置对象类型的 XML 文档和类型声明。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="objectSpec">要生成的对象类型。</param>
    /// <param name="fileName">Schema 文件名。</param>
    /// <param name="title">对象标题元数据。</param>
    /// <param name="description">对象说明元数据。</param>
    /// <param name="isRoot">是否为根配置类型。</param>
    /// <param name="indent">当前缩进。</param>
    private static void AppendObjectTypeHeader(
        StringBuilder builder,
        SchemaObjectSpec objectSpec,
        string fileName,
        string? title,
        string? description,
        bool isRoot,
        string indent)
    {
        builder.Append(indent).Append("/// <summary>").AppendLine();
        if (isRoot)
        {
            builder.Append(indent).Append("///     Auto-generated config type for schema file '").Append(EscapeXmlDocumentation(fileName)).Append("'.").AppendLine();
            builder.Append(indent).Append("///     ").Append(EscapeXmlDocumentation(description ?? title ?? "This type is generated from JSON schema so runtime loading and editor tooling can share the same contract.")).AppendLine();
        }
        else
        {
            builder.Append(indent).Append("///     Auto-generated nested config type for schema property path '").Append(EscapeXmlDocumentation(objectSpec.DisplayPath)).Append("'.").AppendLine();
            builder.Append(indent).Append("///     ").Append(EscapeXmlDocumentation(description ?? title ?? "This nested type is generated so object-valued schema fields remain strongly typed in consumer code.")).AppendLine();
        }

        builder.Append(indent).Append("/// </summary>").AppendLine();
        if (!string.IsNullOrWhiteSpace(objectSpec.ConstraintDocumentation))
        {
            builder.Append(indent).Append("/// <remarks>").AppendLine();
            builder.Append(indent).Append("///     Constraints: ").Append(EscapeXmlDocumentation(objectSpec.ConstraintDocumentation!)).Append('.').AppendLine();
            builder.Append(indent).Append("/// </remarks>").AppendLine();
        }

        builder.Append(indent).Append("public sealed partial class ").Append(objectSpec.ClassName).AppendLine();
        builder.Append(indent).Append('{').AppendLine();
    }

    /// <summary>
    ///     生成配置对象直接拥有的 CLR 属性。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="objectSpec">要生成的对象类型。</param>
    /// <param name="indentationLevel">当前缩进层级。</param>
    private static void AppendObjectTypeProperties(
        StringBuilder builder,
        SchemaObjectSpec objectSpec,
        int indentationLevel)
    {
        for (var index = 0; index < objectSpec.Properties.Length; index++)
        {
            var property = objectSpec.Properties[index];
            AppendPropertyDocumentation(builder, property, indentationLevel + 1);

            var propertyIndent = new string(' ', (indentationLevel + 1) * 4);
            builder.Append(propertyIndent).Append("public ").Append(property.TypeSpec.ClrType).Append(' ').Append(property.PropertyName).Append(" { get; set; }");
            if (!string.IsNullOrEmpty(property.TypeSpec.Initializer))
            {
                builder.Append(property.TypeSpec.Initializer);
            }

            builder.AppendLine();
            builder.AppendLine();
        }
    }

    /// <summary>
    ///     在直接属性之后递归生成嵌套对象类型，保持输出顺序稳定。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="objectSpec">父对象类型。</param>
    /// <param name="fileName">Schema 文件名。</param>
    /// <param name="indentationLevel">父对象缩进层级。</param>
    private static void AppendNestedObjectTypes(
        StringBuilder builder,
        SchemaObjectSpec objectSpec,
        string fileName,
        int indentationLevel)
    {
        var nestedTypes = CollectNestedTypes(objectSpec.Properties).ToArray();
        for (var index = 0; index < nestedTypes.Length; index++)
        {
            var nestedType = nestedTypes[index];
            AppendObjectType(
                builder,
                nestedType,
                fileName,
                nestedType.Title,
                nestedType.Description,
                isRoot: false,
                indentationLevel: indentationLevel + 1);

            if (index < nestedTypes.Length - 1)
            {
                builder.AppendLine();
            }
        }
    }

    /// <summary>
    ///     枚举一个对象直接拥有的嵌套类型。
    /// </summary>
    /// <param name="properties">对象属性集合。</param>
    /// <returns>嵌套对象类型序列。</returns>
    private static IEnumerable<SchemaObjectSpec> CollectNestedTypes(IEnumerable<SchemaPropertySpec> properties)
    {
        foreach (var property in properties)
        {
            if (property.TypeSpec.Kind == SchemaNodeKind.Object && property.TypeSpec.NestedObject is not null)
            {
                yield return property.TypeSpec.NestedObject;
                continue;
            }

            if (property.TypeSpec.Kind == SchemaNodeKind.Array &&
                property.TypeSpec.ItemTypeSpec?.Kind == SchemaNodeKind.Object &&
                property.TypeSpec.ItemTypeSpec.NestedObject is not null)
            {
                yield return property.TypeSpec.ItemTypeSpec.NestedObject;
            }
        }
    }

    /// <summary>
    ///     为生成属性输出 XML 文档。
    /// </summary>
    /// <param name="builder">输出缓冲区。</param>
    /// <param name="property">属性模型。</param>
    /// <param name="indentationLevel">缩进层级。</param>
    private static void AppendPropertyDocumentation(
        StringBuilder builder,
        SchemaPropertySpec property,
        int indentationLevel)
    {
        var indent = new string(' ', indentationLevel * 4);
        builder.Append(indent).Append("/// <summary>").AppendLine();
        builder.Append(indent).Append("///     ").Append(EscapeXmlDocumentation(property.Description ?? property.Title ?? $"Gets or sets the value mapped from schema property path '{property.DisplayPath}'.")).AppendLine();
        builder.Append(indent).Append("/// </summary>").AppendLine();
        builder.Append(indent).Append("/// <remarks>").AppendLine();
        builder.Append(indent).Append("///     Schema property path: '").Append(EscapeXmlDocumentation(property.DisplayPath)).Append("'.").AppendLine();

        if (!string.IsNullOrWhiteSpace(property.Title))
        {
            builder.Append(indent).Append("///     Display title: '").Append(EscapeXmlDocumentation(property.Title!)).Append("'.").AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(property.TypeSpec.EnumDocumentation))
        {
            builder.Append(indent).Append("///     Allowed values: ").Append(EscapeXmlDocumentation(property.TypeSpec.EnumDocumentation!)).Append('.').AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(property.TypeSpec.ConstraintDocumentation))
        {
            builder.Append(indent).Append("///     Constraints: ").Append(EscapeXmlDocumentation(property.TypeSpec.ConstraintDocumentation!)).Append('.').AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(property.TypeSpec.RefTableName))
        {
            builder.Append(indent).Append("///     References config table: '").Append(EscapeXmlDocumentation(property.TypeSpec.RefTableName!)).Append("'.").AppendLine();
        }

        var itemConstraintDocumentation = property.TypeSpec.ItemTypeSpec?.ConstraintDocumentation;
        if (property.TypeSpec.Kind == SchemaNodeKind.Array &&
            !string.IsNullOrWhiteSpace(itemConstraintDocumentation))
        {
            builder.Append(indent).Append("///     Item constraints: ").Append(EscapeXmlDocumentation(itemConstraintDocumentation!)).Append('.').AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(property.TypeSpec.Initializer))
        {
            builder.Append(indent).Append("///     Generated default initializer: ").Append(EscapeXmlDocumentation(property.TypeSpec.Initializer!.Trim())).AppendLine();
        }

        builder.Append(indent).Append("/// </remarks>").AppendLine();
    }
}
