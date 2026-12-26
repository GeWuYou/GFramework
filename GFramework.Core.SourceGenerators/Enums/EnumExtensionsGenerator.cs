// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Globalization;
using GFramework.Core.SourceGenerators.Abstractions.Enums;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Diagnostics;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Core.SourceGenerators.Enums;

/// <summary>
///     枚举扩展方法生成器，用于自动生成枚举相关的扩展方法。
/// </summary>
[Generator]
public sealed class EnumExtensionsGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName =
        $"{PathContests.SourceGeneratorsAbstractionsPath}.Enums.GenerateEnumExtensionsAttribute";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeMetadataName,
            predicate: static (node, _) => node is EnumDeclarationSyntax,
            transform: static (ctx, _) => Transform(ctx));

        context.RegisterSourceOutput(models, static (spc, model) => EmitSource(spc, model));

        var diagnostics = models
            .SelectMany(static (model, _) => model is { Diagnostic: { } diagnostic }
                ? [diagnostic]
                : (ImmutableArray<DiagnosticInfo>)[]);
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static EnumExtensionsModel? Transform(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetNode is not EnumDeclarationSyntax syntax ||
            context.TargetSymbol is not INamedTypeSymbol symbol ||
            context.Attributes.Length == 0)
        {
            return null;
        }

        var attr = context.Attributes[0];
        if (symbol.TypeKind != TypeKind.Enum)
        {
            return new EnumExtensionsModel(
                string.Empty,
                string.Empty,
                string.Empty,
                NamespaceName: null,
                IsPubliclyAccessible: false,
                EquatableArray<EnumMemberEntry>.Empty,
                new EnumGenerationOptions(
                    GenerateIsMethods: false,
                    GenerateIsInMethod: false,
                    GenerateFastIsInOverloads: false,
                    GenerateToStringFast: false,
                    GenerateTryParseFast: false,
                    GenerateIsDefinedFast: false,
                    GenerateDefinedValues: false),
                DiagnosticInfo.Create(CommonDiagnostics.ClassMustBePartial, syntax.Identifier.GetLocation(), symbol.Name));
        }

        var options = GetGenerationOptions(attr);
        var ns = symbol.ContainingNamespace.IsGlobalNamespace
            ? null
            : symbol.ContainingNamespace.ToDisplayString();

        var members = symbol.GetMembers();
        var memberEntries = ImmutableArray.CreateBuilder<EnumMemberEntry>(members.Length);
        foreach (var member in members)
        {
            if (member is IFieldSymbol { ConstantValue: { } constantValue } field)
            {
                var constantKey = Convert.ToString(constantValue, CultureInfo.InvariantCulture) ?? field.Name;
                memberEntries.Add(new EnumMemberEntry(field.Name, constantKey));
            }
        }

        return new EnumExtensionsModel(
            symbol.Name,
            symbol.ToDisplayString(),
            symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            ns,
            IsPubliclyAccessible(symbol),
            new EquatableArray<EnumMemberEntry>(memberEntries.ToImmutable()),
            options,
            Diagnostic: null);
    }

    private static bool IsPubliclyAccessible(INamedTypeSymbol symbol)
    {
        for (var current = symbol; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }

    private static void EmitSource(SourceProductionContext context, EnumExtensionsModel? nullableModel)
    {
        if (!nullableModel.HasValue)
            return;

        var model = nullableModel.Value;
        if (model.Diagnostic.HasValue)
            return;

        context.AddSource(GetHintName(model), Generate(model));
    }

    private static string GetHintName(EnumExtensionsModel model)
    {
        // Keep namespace/enclosing-type dots intact so A.B_C and A_B.C never collide.
        var key = model.QualifiedEnumName.Replace("global::", string.Empty);
        return $"{key}.EnumExtensions.g.cs";
    }

    /// <summary>
    ///     生成枚举扩展方法的源代码。
    /// </summary>
    /// <param name="model">纯值相等枚举模型。</param>
    /// <returns>生成的源代码字符串。</returns>
    private static string Generate(EnumExtensionsModel model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("using System;");

        sb.AppendLine(!string.IsNullOrEmpty(model.NamespaceName)
            ? $"namespace {model.NamespaceName}"
            : "namespace EnumExtensionsGenerated");

        sb.AppendLine("{");

        var accessibility = model.IsPubliclyAccessible ? "public" : "internal";
        sb.AppendLine("    /// <summary>");
        sb.Append("    /// 为 <see cref=\"").Append(model.FullEnumName).AppendLine("\" /> 提供自动生成的扩展方法。");
        sb.AppendLine("    /// </summary>");
        sb.Append("    ").Append(accessibility).Append(" static partial class ").Append(model.EnumName).AppendLine("Extensions");
        sb.AppendLine("    {");

        // 各个生成开关彼此独立，默认仅启用 IsXxx 与 IsIn(params T[]) 以保持既有快照输出字节级稳定。
        var hasGeneratedMembers = false;
        AppendPrimaryMethods(sb, model, ref hasGeneratedMembers);
        AppendFastHelperMethods(sb, model, ref hasGeneratedMembers);

        sb.AppendLine("    }");
        sb.AppendLine("}"); // namespace

        return sb.ToString();
    }

    private static void AppendPrimaryMethods(
        StringBuilder sb,
        EnumExtensionsModel model,
        ref bool hasGeneratedMembers)
    {
        var options = model.Options;
        if (options.GenerateIsMethods)
        {
            hasGeneratedMembers = AppendIsMethods(
                sb,
                model.Members,
                model.FullEnumName,
                model.QualifiedEnumName,
                options.GenerateIsDefinedFast);
        }

        if (!options.GenerateIsInMethod)
            return;

        AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
        AppendIsInMethod(sb, model.QualifiedEnumName);

        if (options.GenerateFastIsInOverloads)
        {
            AppendFastIsInOverloads(sb, model.QualifiedEnumName);
        }
    }

    private static void AppendFastHelperMethods(
        StringBuilder sb,
        EnumExtensionsModel model,
        ref bool hasGeneratedMembers)
    {
        var options = model.Options;
        if (options.GenerateToStringFast)
        {
            AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
            AppendToStringFastMethod(sb, model.Members, model.QualifiedEnumName);
        }

        if (options.GenerateTryParseFast)
        {
            AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
            AppendTryParseFastMethods(sb, model.Members, model.QualifiedEnumName);
        }

        if (options.GenerateIsDefinedFast)
        {
            AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
            AppendIsDefinedFastMethod(sb, model.Members, model.QualifiedEnumName);
        }

        if (options.GenerateDefinedValues)
        {
            AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
            AppendDefinedValuesMembers(sb, model.Members, model.QualifiedEnumName);
        }
    }

    private static void AppendSectionBreakIfNeeded(StringBuilder builder, ref bool hasGeneratedMembers)
    {
        if (hasGeneratedMembers)
        {
            builder.AppendLine();
        }

        hasGeneratedMembers = true;
    }

    /// <summary>
    ///     读取枚举扩展生成选项，并在属性未显式指定时回退到契约默认值。
    /// </summary>
    /// <param name="attribute">待分析的特性数据。</param>
    /// <returns>包含各个生成开关的配置模型。</returns>
    private static EnumGenerationOptions GetGenerationOptions(AttributeData attribute)
    {
        var generateIsMethods = GetNamedBooleanArgument(
            attribute,
            nameof(GenerateEnumExtensionsAttribute.GenerateIsMethods),
            defaultValue: true);
        var generateIsInMethod = GetNamedBooleanArgument(
            attribute,
            nameof(GenerateEnumExtensionsAttribute.GenerateIsInMethod),
            defaultValue: true);
        var generateFastHelpers = GetNamedBooleanArgument(
            attribute,
            nameof(GenerateEnumExtensionsAttribute.GenerateFastHelpers),
            defaultValue: false);

        return new EnumGenerationOptions(
            generateIsMethods,
            generateIsInMethod,
            GenerateFastIsInOverloads: generateFastHelpers,
            GenerateToStringFast: GetNamedBooleanArgument(
                attribute,
                nameof(GenerateEnumExtensionsAttribute.GenerateToStringFast),
                defaultValue: generateFastHelpers),
            GenerateTryParseFast: GetNamedBooleanArgument(
                attribute,
                nameof(GenerateEnumExtensionsAttribute.GenerateTryParseFast),
                defaultValue: generateFastHelpers),
            GenerateIsDefinedFast: GetNamedBooleanArgument(
                attribute,
                nameof(GenerateEnumExtensionsAttribute.GenerateIsDefinedFast),
                defaultValue: generateFastHelpers),
            GenerateDefinedValues: GetNamedBooleanArgument(
                attribute,
                nameof(GenerateEnumExtensionsAttribute.GenerateDefinedValues),
                defaultValue: generateFastHelpers));
    }

    /// <summary>
    ///     读取属性上的命名布尔参数，并在参数未显式提供时回退到属性契约默认值。
    /// </summary>
    /// <param name="attribute">待读取的属性数据。</param>
    /// <param name="argumentName">命名参数名称。</param>
    /// <param name="defaultValue">属性未提供该参数时使用的默认值。</param>
    /// <returns>解析得到的布尔值；若参数缺失或类型不匹配则返回 <paramref name="defaultValue" />。</returns>
    private static bool GetNamedBooleanArgument(AttributeData attribute, string argumentName, bool defaultValue)
    {
        foreach (var namedArgument in attribute.NamedArguments)
        {
            if (string.Equals(namedArgument.Key, argumentName, StringComparison.Ordinal) &&
                namedArgument.Value.Value is bool value)
            {
                return value;
            }
        }

        return defaultValue;
    }

    /// <summary>
    ///     为每个枚举成员追加单值判断扩展方法。
    /// </summary>
    /// <param name="builder">目标源码构建器。</param>
    /// <param name="members">需要生成扩展方法的枚举成员集合。</param>
    /// <param name="fullEnumName">枚举的完整类型名。</param>
    /// <returns>当至少生成了一个方法时返回 <see langword="true" />。</returns>
    private static bool AppendIsMethods(
        StringBuilder builder,
        EquatableArray<EnumMemberEntry> members,
        string fullEnumName,
        string qualifiedEnumName,
        bool reserveIsDefinedFast)
    {
        var usedMethodNames = new HashSet<string>(StringComparer.Ordinal);
        if (reserveIsDefinedFast)
        {
            usedMethodNames.Add("IsDefinedFast");
        }

        var hasGeneratedMembers = false;

        foreach (var member in members)
        {
            if (hasGeneratedMembers)
            {
                builder.AppendLine();
            }

            var escapedMember = EscapeIdentifier(member.Name);
            var methodName = ResolveIsMemberMethodName(member.Name, usedMethodNames);
            builder.AppendLine("        /// <summary>");
            builder.Append("        /// 判断给定值是否为 <see cref=\"").Append(fullEnumName).Append('.').Append(escapedMember).AppendLine("\" />。");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"value\">要检查的枚举值。</param>");
            builder.Append("        /// <returns>当 <paramref name=\"value\" /> 等于 <see cref=\"").Append(fullEnumName).Append('.').Append(escapedMember).AppendLine("\" /> 时返回 <see langword=\"true\" />；否则返回 <see langword=\"false\" />。</returns>");
            builder.Append("        public static bool ").Append(methodName).Append("(this ").Append(qualifiedEnumName).Append(" value) => value == ").Append(qualifiedEnumName).Append('.').Append(escapedMember).Append(';').AppendLine();
            hasGeneratedMembers = true;
        }

        return hasGeneratedMembers;
    }

    private static string ResolveIsMemberMethodName(string memberName, HashSet<string> usedMethodNames)
    {
        var baseName = "Is" + memberName;
        if (usedMethodNames.Add(baseName))
        {
            return baseName;
        }

        var valueVariant = baseName + "Value";
        if (usedMethodNames.Add(valueVariant))
        {
            return valueVariant;
        }

        var memberVariant = baseName + "Member";
        if (usedMethodNames.Add(memberVariant))
        {
            return memberVariant;
        }

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{memberVariant}_{suffix.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!usedMethodNames.Add(candidate));

        return candidate;
    }

    /// <summary>
    ///     追加用于多值匹配的 <c>IsIn</c> 扩展方法。
    /// </summary>
    /// <param name="builder">目标源码构建器。</param>
    /// <param name="fullEnumName">枚举的完整类型名。</param>
    private static void AppendIsInMethod(StringBuilder builder, string fullEnumName)
    {
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 判断给定值是否属于指定候选集合。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">要检查的枚举值。</param>");
        builder.AppendLine(
            "        /// <param name=\"values\">用于匹配的候选枚举值集合；当为 <see langword=\"null\" /> 时返回 <see langword=\"false\" />。</param>");
        builder.AppendLine(
            "        /// <returns>当 <paramref name=\"value\" /> 命中任一候选值时返回 <see langword=\"true\" />；否则返回 <see langword=\"false\" />。</returns>");
        builder.Append("        public static bool IsIn(this ").Append(fullEnumName).Append(" value, params ").Append(fullEnumName).AppendLine("[] values)");
        builder.AppendLine("        {");
        builder.AppendLine("            if (values == null) return false;");
        builder.AppendLine("            foreach (var v in values) if (value == v) return true;");
        builder.AppendLine("            return false;");
        builder.AppendLine("        }");
    }

    private static void AppendFastIsInOverloads(StringBuilder builder, string fullEnumName)
    {
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地判断给定值是否命中两个候选值之一。");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public static bool IsIn(this ").Append(fullEnumName).Append(" value, ").Append(fullEnumName).Append(" first, ").Append(fullEnumName).AppendLine(" second)");
        builder.AppendLine("            => value == first || value == second;");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地判断给定值是否命中三个候选值之一。");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public static bool IsIn(this ").Append(fullEnumName).Append(" value, ").Append(fullEnumName).Append(" first, ").Append(fullEnumName).Append(" second, ").Append(fullEnumName).AppendLine(" third)");
        builder.AppendLine("            => value == first || value == second || value == third;");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地判断给定值是否命中四个候选值之一。");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public static bool IsIn(this ").Append(fullEnumName).Append(" value, ").Append(fullEnumName).Append(" first, ").Append(fullEnumName).Append(" second, ").Append(fullEnumName).Append(" third, ").Append(fullEnumName).AppendLine(" fourth)");
        builder.AppendLine("            => value == first || value == second || value == third || value == fourth;");
    }

    private static void AppendToStringFastMethod(
        StringBuilder builder,
        EquatableArray<EnumMemberEntry> members,
        string fullEnumName)
    {
        var distinctMembers = GetDistinctValueMembers(members);
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地将枚举值转换为成员名；未定义值回退到 <see cref=\"object.ToString\" />。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待转换的枚举值。</param>");
        builder.AppendLine("        /// <returns>枚举成员名或数值字符串。</returns>");
        builder.Append("        public static string ToStringFast(this ").Append(fullEnumName).AppendLine(" value)");
        builder.AppendLine("        {");
        builder.AppendLine("            return value switch");
        builder.AppendLine("            {");
        foreach (var member in distinctMembers)
        {
            var escapedMember = EscapeIdentifier(member.Name);
            builder.Append("                ").Append(fullEnumName).Append('.').Append(escapedMember).Append(" => nameof(").Append(fullEnumName).Append('.').Append(escapedMember).AppendLine("),");
        }

        builder.AppendLine("                _ => value.ToString(),");
        builder.AppendLine("            };");
        builder.AppendLine("        }");
    }

    private static void AppendTryParseFastMethods(
        StringBuilder builder,
        EquatableArray<EnumMemberEntry> members,
        string fullEnumName)
    {
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地按成员名解析枚举值。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待解析的字符切片。</param>");
        builder.AppendLine("        /// <param name=\"result\">解析成功时输出的枚举值。</param>");
        builder.AppendLine("        /// <param name=\"ignoreCase\">是否忽略大小写。</param>");
        builder.AppendLine("        /// <returns>匹配到已定义成员时返回 <see langword=\"true\" />。</returns>");
        builder.Append("        public static bool TryParseFast(global::System.ReadOnlySpan<char> value, out ").Append(fullEnumName).AppendLine(" result, bool ignoreCase = false)");
        builder.AppendLine("        {");
        builder.AppendLine("            var comparison = ignoreCase ? global::System.StringComparison.OrdinalIgnoreCase : global::System.StringComparison.Ordinal;");
        foreach (var member in members)
        {
            var escapedMember = EscapeIdentifier(member.Name);
            builder.Append("            if (global::System.MemoryExtensions.Equals(value, nameof(").Append(fullEnumName).Append('.').Append(escapedMember).AppendLine("), comparison))");
            builder.AppendLine("            {");
            builder.Append("                result = ").Append(fullEnumName).Append('.').Append(escapedMember).AppendLine(";");
            builder.AppendLine("                return true;");
            builder.AppendLine("            }");
        }

        builder.AppendLine("            result = default;");
        builder.AppendLine("            return false;");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地按成员名字符串解析枚举值。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待解析的字符串。</param>");
        builder.AppendLine("        /// <param name=\"result\">解析成功时输出的枚举值。</param>");
        builder.AppendLine("        /// <param name=\"ignoreCase\">是否忽略大小写。</param>");
        builder.AppendLine("        /// <returns>匹配到已定义成员时返回 <see langword=\"true\" />。</returns>");
        builder.Append("        public static bool TryParseFast(string value, out ").Append(fullEnumName).AppendLine(" result, bool ignoreCase = false)");
        builder.AppendLine("        {");
        builder.AppendLine("            if (string.IsNullOrEmpty(value))");
        builder.AppendLine("            {");
        builder.AppendLine("                result = default;");
        builder.AppendLine("                return false;");
        builder.AppendLine("            }");
        builder.AppendLine("            return TryParseFast(global::System.MemoryExtensions.AsSpan(value), out result, ignoreCase);");
        builder.AppendLine("        }");
    }

    private static void AppendIsDefinedFastMethod(
        StringBuilder builder,
        EquatableArray<EnumMemberEntry> members,
        string fullEnumName)
    {
        var distinctMembers = GetDistinctValueMembers(members);
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地判断给定值是否为已定义的枚举成员。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待校验的枚举值。</param>");
        builder.AppendLine("        /// <returns>命中任一已定义枚举成员时返回 <see langword=\"true\" />。</returns>");
        builder.Append("        public static bool IsDefinedFast(this ").Append(fullEnumName).AppendLine(" value)");
        builder.AppendLine("        {");
        if (distinctMembers.Count == 0)
        {
            builder.AppendLine("            return false;");
        }
        else
        {
            builder.AppendLine("            return value switch");
            builder.AppendLine("            {");
            foreach (var member in distinctMembers)
            {
                var escapedMember = EscapeIdentifier(member.Name);
                builder.Append("                ").Append(fullEnumName).Append('.').Append(escapedMember).AppendLine(" => true,");
            }

            builder.AppendLine("                _ => false,");
            builder.AppendLine("            };");
        }

        builder.AppendLine("        }");
    }

    private static void AppendDefinedValuesMembers(
        StringBuilder builder,
        EquatableArray<EnumMemberEntry> members,
        string fullEnumName)
    {
        if (members.Length == 0)
        {
            builder.Append("        private static readonly ").Append(fullEnumName).Append("[] _definedValues = global::System.Array.Empty<").Append(fullEnumName).AppendLine(">();");
        }
        else
        {
            builder.Append("        private static readonly ").Append(fullEnumName).Append("[] _definedValues = new ").Append(fullEnumName).AppendLine("[]");
            builder.AppendLine("        {");
            foreach (var member in members)
            {
                builder.Append("            ").Append(fullEnumName).Append('.').Append(EscapeIdentifier(member.Name)).AppendLine(",");
            }

            builder.AppendLine("        };");
        }

        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地返回枚举的全部已定义成员切片。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <returns>按声明顺序排列的只读枚举值切片。</returns>");
        builder.Append("        public static global::System.ReadOnlySpan<").Append(fullEnumName).AppendLine("> GetValues() => _definedValues;");
    }

    private static string EscapeIdentifier(string name) =>
        SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;

    private static List<EnumMemberEntry> GetDistinctValueMembers(EquatableArray<EnumMemberEntry> members)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var distinct = new List<EnumMemberEntry>(members.Length);
        foreach (var member in members)
        {
            if (seen.Add(member.ConstantKey))
            {
                distinct.Add(member);
            }
        }

        return distinct;
    }

    private readonly record struct EnumMemberEntry(
        string Name,
        string ConstantKey);

    private readonly record struct EnumGenerationOptions(
        bool GenerateIsMethods,
        bool GenerateIsInMethod,
        bool GenerateFastIsInOverloads,
        bool GenerateToStringFast,
        bool GenerateTryParseFast,
        bool GenerateIsDefinedFast,
        bool GenerateDefinedValues);

    private readonly record struct EnumExtensionsModel(
        string EnumName,
        string FullEnumName,
        string QualifiedEnumName,
        string? NamespaceName,
        bool IsPubliclyAccessible,
        EquatableArray<EnumMemberEntry> Members,
        EnumGenerationOptions Options,
        DiagnosticInfo? Diagnostic);
}
