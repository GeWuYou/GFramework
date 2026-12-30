// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;

namespace GFramework.Game.SourceGenerators.Config;

/// <summary>
///     承载配置绑定元数据与引用访问辅助类型源码发射逻辑。
/// </summary>
public sealed partial class SchemaConfigGenerator
{
    private static void AppendBindingsTypeHeader(StringBuilder builder, SchemaFileSpec schema, string bindingsClassName)
    {
        builder.AppendLine("/// <summary>");
        builder.Append("///     Auto-generated registration and lookup helpers for schema file '").Append(EscapeXmlDocumentation(schema.FileName)).Append("'.").AppendLine();
        builder.AppendLine(
            "///     The helper centralizes table naming, config directory, schema path, and strongly-typed registry access so consumer projects do not need to duplicate the same conventions.");
        builder.AppendLine("/// </summary>");
        builder.Append("public static class ").Append(bindingsClassName).AppendLine();
        builder.AppendLine("{");
        builder.Append("    private static readonly global::System.Runtime.CompilerServices.ConditionalWeakTable<global::GFramework.Game.Abstractions.Config.IConfigTable<").Append(schema.KeyClrType).Append(", ").Append(schema.ClassName).Append(">, ").Append(schema.TableName).Append("> TableWrapperCache = new();").AppendLine();
        builder.AppendLine();
    }

    private static void AppendBindingsReferenceMetadataType(StringBuilder builder)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Describes one schema property that declares <c>x-gframework-ref-table</c> metadata.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    public readonly struct ReferenceMetadata");
        builder.AppendLine("    {");
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        ///     Initializes one generated cross-table reference descriptor.");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"displayPath\">Schema property path.</param>");
        builder.AppendLine("        /// <param name=\"referencedTableName\">Referenced runtime table name.</param>");
        builder.AppendLine(
            "        /// <param name=\"valueSchemaType\">Schema scalar type used by the reference value.</param>");
        builder.AppendLine(
            "        /// <param name=\"isCollection\">Whether the property stores multiple reference keys.</param>");
        builder.AppendLine("        public ReferenceMetadata(");
        builder.AppendLine("            string displayPath,");
        builder.AppendLine("            string referencedTableName,");
        builder.AppendLine("            string valueSchemaType,");
        builder.AppendLine("            bool isCollection)");
        AppendBindingsReferenceMetadataConstructorBody(builder);
        AppendBindingsReferenceMetadataProperties(builder);
        builder.AppendLine("    }");
    }

    private static void AppendBindingsReferenceMetadataConstructorBody(StringBuilder builder)
    {
        builder.AppendLine("        {");
        builder.AppendLine(
            "            DisplayPath = displayPath ?? throw new global::System.ArgumentNullException(nameof(displayPath));");
        builder.AppendLine(
            "            ReferencedTableName = referencedTableName ?? throw new global::System.ArgumentNullException(nameof(referencedTableName));");
        builder.AppendLine(
            "            ValueSchemaType = valueSchemaType ?? throw new global::System.ArgumentNullException(nameof(valueSchemaType));");
        builder.AppendLine("            IsCollection = isCollection;");
        builder.AppendLine("        }");
    }

    private static void AppendBindingsReferenceMetadataProperties(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine(
            "        ///     Gets the schema property path such as <c>dropItems</c> or <c>phases[].monsterId</c>.");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        public string DisplayPath { get; }");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        ///     Gets the runtime registration name of the referenced config table.");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        public string ReferencedTableName { get; }");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        ///     Gets the schema scalar type used by the referenced key value.");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        public string ValueSchemaType { get; }");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine(
            "        ///     Gets a value indicating whether the property stores multiple reference keys.");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        public bool IsCollection { get; }");
    }

    private static void AppendBindingsMetadataType(StringBuilder builder, SchemaFileSpec schema)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Groups the schema-derived metadata constants so consumer code can reuse one stable entry point.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    public static class Metadata");
        builder.AppendLine("    {");
        builder.AppendLine("        /// <summary>");
        builder.AppendLine(
            "        ///     Gets the logical config domain derived from the schema base name. The current runtime convention keeps this value aligned with the generated table name.");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public const string ConfigDomain = ").Append(SymbolDisplay.FormatLiteral(schema.TableRegistrationName, quote: true)).Append(';').AppendLine();
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        ///     Gets the runtime registration name of the generated config table.");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public const string TableName = ").Append(SymbolDisplay.FormatLiteral(schema.TableRegistrationName, quote: true)).Append(';').AppendLine();
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine(
            "        ///     Gets the config directory path expected by the generated registration helper.");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public const string ConfigRelativePath = ").Append(SymbolDisplay.FormatLiteral(schema.ConfigRelativePath, quote: true)).Append(';').AppendLine();
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        ///     Gets the schema file path expected by the generated registration helper.");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public const string SchemaRelativePath = ").Append(SymbolDisplay.FormatLiteral(schema.SchemaRelativePath, quote: true)).Append(';').AppendLine();
        builder.AppendLine("    }");
    }

    private static void AppendBindingsMetadataAliases(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Gets the logical config domain derived from the schema base name. The current runtime convention keeps this value aligned with the generated table name.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    public const string ConfigDomain = Metadata.ConfigDomain;");
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     Gets the runtime registration name of the generated config table.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    public const string TableName = Metadata.TableName;");
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     Gets the config directory path expected by the generated registration helper.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    public const string ConfigRelativePath = Metadata.ConfigRelativePath;");
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     Gets the schema file path expected by the generated registration helper.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    public const string SchemaRelativePath = Metadata.SchemaRelativePath;");
        builder.AppendLine();
    }

    private static void AppendBindingsReferencesType(
        StringBuilder builder,
        IReadOnlyList<GeneratedReferenceSpec> referenceSpecs)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Exposes generated metadata for schema properties that declare <c>x-gframework-ref-table</c>.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    public static class References");
        builder.AppendLine("    {");
        AppendBindingsReferenceMembers(builder, referenceSpecs);
        AppendBindingsReferenceCollectionProperty(builder, referenceSpecs);
        AppendBindingsTryGetByDisplayPathMethod(builder, referenceSpecs);
        builder.AppendLine("    }");
    }

    private static void AppendBindingsReferenceMembers(
        StringBuilder builder,
        IReadOnlyList<GeneratedReferenceSpec> referenceSpecs)
    {
        foreach (var referenceSpec in referenceSpecs)
        {
            builder.AppendLine("        /// <summary>");
            builder.Append("        ///     Gets generated reference metadata for schema property path '").Append(EscapeXmlDocumentation(referenceSpec.DisplayPath)).Append("'.").AppendLine();
            builder.AppendLine("        /// </summary>");
            builder.Append("        public static readonly ReferenceMetadata ").Append(referenceSpec.MemberName).Append(" = new(").AppendLine();
            builder.Append("            ").Append(SymbolDisplay.FormatLiteral(referenceSpec.DisplayPath, quote: true)).Append(',').AppendLine();
            builder.Append("            ").Append(SymbolDisplay.FormatLiteral(referenceSpec.ReferencedTableName, quote: true)).Append(',').AppendLine();
            builder.Append("            ").Append(SymbolDisplay.FormatLiteral(referenceSpec.ValueSchemaType, quote: true)).Append(',').AppendLine();
            builder.Append("            ").Append((referenceSpec.IsCollection ? "true" : "false")).Append(");").AppendLine();
            builder.AppendLine();
        }
    }

    private static void AppendBindingsReferenceCollectionProperty(
        StringBuilder builder,
        IReadOnlyList<GeneratedReferenceSpec> referenceSpecs)
    {
        builder.AppendLine("        /// <summary>");
        builder.AppendLine(
            "        ///     Gets all generated cross-table reference descriptors for the current schema.");
        builder.AppendLine("        /// </summary>");
        if (referenceSpecs.Count == 0)
        {
            builder.AppendLine(
                "        public static global::System.Collections.Generic.IReadOnlyList<ReferenceMetadata> All { get; } = global::System.Array.Empty<ReferenceMetadata>();");
            return;
        }

        builder.AppendLine(
            "        public static global::System.Collections.Generic.IReadOnlyList<ReferenceMetadata> All { get; } = global::System.Array.AsReadOnly(new ReferenceMetadata[]");
        builder.AppendLine("        {");
        foreach (var referenceSpec in referenceSpecs)
        {
            builder.Append("            ").Append(referenceSpec.MemberName).Append(',').AppendLine();
        }

        builder.AppendLine("        });");
    }

    private static void AppendBindingsTryGetByDisplayPathMethod(
        StringBuilder builder,
        IReadOnlyList<GeneratedReferenceSpec> referenceSpecs)
    {
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        ///     Tries to resolve generated reference metadata by schema property path.");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"displayPath\">Schema property path.</param>");
        builder.AppendLine(
            "        /// <param name=\"metadata\">Resolved generated reference metadata when the path is known; otherwise the default value.</param>");
        builder.AppendLine(
            "        /// <returns>True when the schema property path has generated cross-table metadata; otherwise false.</returns>");
        builder.AppendLine(
            "        public static bool TryGetByDisplayPath(string displayPath, out ReferenceMetadata metadata)");
        builder.AppendLine("        {");
        builder.AppendLine("            if (displayPath is null)");
        builder.AppendLine("            {");
        builder.AppendLine("                throw new global::System.ArgumentNullException(nameof(displayPath));");
        builder.AppendLine("            }");
        builder.AppendLine();

        if (referenceSpecs.Count == 0)
        {
            builder.AppendLine("            metadata = default;");
            builder.AppendLine("            return false;");
        }
        else
        {
            foreach (var referenceSpec in referenceSpecs)
            {
                builder.Append("            if (string.Equals(displayPath, ").Append(SymbolDisplay.FormatLiteral(referenceSpec.DisplayPath, quote: true)).Append(", global::System.StringComparison.Ordinal))").AppendLine();
                builder.AppendLine("            {");
                builder.Append("                metadata = ").Append(referenceSpec.MemberName).Append(';').AppendLine();
                builder.AppendLine("                return true;");
                builder.AppendLine("            }");
            }

            builder.AppendLine();
            builder.AppendLine("            metadata = default;");
            builder.AppendLine("            return false;");
        }

        builder.AppendLine("        }");
    }

    private static void AppendBindingsRegisterMethod(
        StringBuilder builder,
        SchemaFileSpec schema,
        string registerMethodName)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine(
            "    ///     Registers the generated config table using the schema-derived runtime conventions.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <param name=\"loader\">The target YAML config loader.</param>");
        builder.AppendLine(
            "    /// <param name=\"comparer\">Optional key comparer for the generated table registration.</param>");
        builder.AppendLine("    /// <returns>The same loader instance so registration can keep chaining.</returns>");
        builder.Append("    public static global::GFramework.Game.Yaml.Config.YamlConfigLoader ").Append(registerMethodName).Append('(').AppendLine();
        builder.AppendLine("        this global::GFramework.Game.Yaml.Config.YamlConfigLoader loader,");
        builder.Append("        global::System.Collections.Generic.IEqualityComparer<").Append(schema.KeyClrType).Append(">? comparer = null)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        if (loader is null)");
        builder.AppendLine("        {");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(loader));");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.Append("        return loader.RegisterTable<").Append(schema.KeyClrType).Append(", ").Append(schema.ClassName).Append(">(").AppendLine();
        builder.AppendLine("            Metadata.TableName,");
        builder.AppendLine("            Metadata.ConfigRelativePath,");
        builder.AppendLine("            Metadata.SchemaRelativePath,");
        builder.Append("            static config => config.").Append(schema.KeyPropertyName).Append(',').AppendLine();
        builder.AppendLine("            comparer);");
        builder.AppendLine("    }");
    }

    private static void AppendBindingsGetMethod(
        StringBuilder builder,
        SchemaFileSpec schema,
        string getMethodName)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     Gets the generated config table wrapper from the registry.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <remarks>");
        builder.AppendLine(
            "    ///     Wrappers are cached per underlying <see cref=\"global::GFramework.Game.Abstractions.Config.IConfigTable{TKey, TValue}\" /> instance via <see cref=\"global::System.Runtime.CompilerServices.ConditionalWeakTable{TKey, TValue}\" /> so repeated calls safely share lazily built lookup indexes without retaining old snapshots.");
        builder.AppendLine(
            "    ///     Reloading must register a new table instance in <paramref name=\"registry\" /> to invalidate the cached wrapper and rebuild indexes; in-place table mutations will not refresh cached indexes.");
        builder.AppendLine("    /// </remarks>");
        builder.AppendLine("    /// <param name=\"registry\">The source config registry.</param>");
        builder.AppendLine("    /// <returns>The generated strongly-typed table wrapper.</returns>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentNullException\">When <paramref name=\"registry\"/> is null.</exception>");
        builder.Append("    public static ").Append(schema.TableName).Append(' ').Append(getMethodName).Append("(this global::GFramework.Game.Abstractions.Config.IConfigRegistry registry)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        if (registry is null)");
        builder.AppendLine("        {");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(registry));");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.Append("        var innerTable = registry.GetTable<").Append(schema.KeyClrType).Append(", ").Append(schema.ClassName).Append(">(Metadata.TableName);").AppendLine();
        builder.Append("        return TableWrapperCache.GetValue(innerTable, static inner => new ").Append(schema.TableName).Append("(inner));").AppendLine();
        builder.AppendLine("    }");
    }

    private static void AppendBindingsTryGetMethod(
        StringBuilder builder,
        SchemaFileSpec schema,
        string tryGetMethodName)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     Tries to get the generated config table wrapper from the registry.");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <remarks>");
        builder.AppendLine(
            "    ///     Wrappers are cached per underlying <see cref=\"global::GFramework.Game.Abstractions.Config.IConfigTable{TKey, TValue}\" /> instance via <see cref=\"global::System.Runtime.CompilerServices.ConditionalWeakTable{TKey, TValue}\" /> so repeated calls safely share lazily built lookup indexes without retaining old snapshots.");
        builder.AppendLine(
            "    ///     Reloading must register a new table instance in <paramref name=\"registry\" /> to invalidate the cached wrapper and rebuild indexes; in-place table mutations will not refresh cached indexes.");
        builder.AppendLine("    /// </remarks>");
        builder.AppendLine("    /// <param name=\"registry\">The source config registry.</param>");
        builder.AppendLine(
            "    /// <param name=\"table\">The generated strongly-typed table wrapper when lookup succeeds; otherwise null.</param>");
        builder.AppendLine(
            "    /// <returns>True when the generated table is registered and type-compatible; otherwise false.</returns>");
        builder.AppendLine(
            "    /// <exception cref=\"global::System.ArgumentNullException\">When <paramref name=\"registry\"/> is null.</exception>");
        builder.Append("    public static bool ").Append(tryGetMethodName).Append("(this global::GFramework.Game.Abstractions.Config.IConfigRegistry registry, out ").Append(schema.TableName).Append("? table)").AppendLine();
        builder.AppendLine("    {");
        builder.AppendLine("        if (registry is null)");
        builder.AppendLine("        {");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(registry));");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.Append("        if (registry.TryGetTable<").Append(schema.KeyClrType).Append(", ").Append(schema.ClassName).Append(">(Metadata.TableName, out var innerTable) && innerTable is not null)").AppendLine();
        builder.AppendLine("        {");
        builder.Append("            table = TableWrapperCache.GetValue(innerTable, static inner => new ").Append(schema.TableName).Append("(inner));").AppendLine();
        builder.AppendLine("            return true;");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine("        table = null;");
        builder.AppendLine("        return false;");
        builder.AppendLine("    }");
    }
}
