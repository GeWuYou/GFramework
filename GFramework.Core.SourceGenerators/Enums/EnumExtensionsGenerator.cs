// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Globalization;
using GFramework.Core.SourceGenerators.Abstractions.Enums;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Diagnostics;
using GFramework.SourceGenerators.Common.Extensions;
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
                transform: static (ctx, _) => Transform(ctx))
            .Where(static model => model.HasValue)
            .Select(static (model, _) => model!.Value);

        context.RegisterSourceOutput(models, static (spc, model) => EmitSource(spc, model));

        var diagnostics = models
            .SelectMany(static (model, _) => model.Diagnostic is { } diagnostic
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
            return EnumExtensionsModel.FromDiagnostic(
                DiagnosticInfo.Create(CommonDiagnostics.ClassMustBePartial, syntax.Identifier.GetLocation(), symbol.Name));
        }

        var accessibility = ResolveAccessibility(symbol);
        if (accessibility == EnumExtensionAccessibility.Inaccessible)
        {
            // Top-level static extension classes cannot reference private/protected/file-local nested enums (CS0122).
            return null;
        }

        var options = GetGenerationOptions(attr);
        var (methodTypeParameters, methodConstraints) = ExtractEnclosingGenerics(symbol);
        var members = ExtractEnumMembers(symbol);

        return new EnumExtensionsModel(
            symbol.GetStableHintName("EnumExtensions.g.cs"),
            BuildExtensionClassName(symbol),
            symbol.ToDisplayString().Replace('<', '{').Replace('>', '}'),
            symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            symbol.GetNamespace(),
            accessibility == EnumExtensionAccessibility.Public,
            methodTypeParameters,
            methodConstraints,
            members,
            options,
            Diagnostic: null);
    }

    private static EquatableArray<EnumMemberEntry> ExtractEnumMembers(INamedTypeSymbol symbol)
    {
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

        return new EquatableArray<EnumMemberEntry>(memberEntries.ToImmutable());
    }

    private static EnumExtensionAccessibility ResolveAccessibility(INamedTypeSymbol symbol)
    {
        var allPublic = true;
        for (var current = symbol; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal)
            {
                return EnumExtensionAccessibility.Inaccessible;
            }

            switch (current.DeclaredAccessibility)
            {
                case Accessibility.Public:
                    break;
                case Accessibility.Internal:
                case Accessibility.ProtectedOrInternal:
                    allPublic = false;
                    break;
                default:
                    return EnumExtensionAccessibility.Inaccessible;
            }
        }

        return allPublic ? EnumExtensionAccessibility.Public : EnumExtensionAccessibility.Internal;
    }

    private static string BuildExtensionClassName(INamedTypeSymbol symbol)
    {
        if (symbol.ContainingType is null)
        {
            return symbol.Name + "Extensions";
        }

        var segments = new Stack<string>();
        segments.Push(EscapeNestedNameSegment(symbol.Name));
        for (var current = symbol.ContainingType; current is not null; current = current.ContainingType)
        {
            var escapedName = EscapeNestedNameSegment(current.Name);
            var segment = current.Arity > 0
                ? $"{escapedName}_{current.Arity.ToString(CultureInfo.InvariantCulture)}"
                : escapedName;
            segments.Push(segment);
        }

        return string.Join("__", segments) + "_NestedExtensions";
    }

    private static string EscapeNestedNameSegment(string segment) =>
        segment.Replace("_", "_0");

    private static (string TypeParameters, EquatableArray<string> Constraints) ExtractEnclosingGenerics(
        INamedTypeSymbol symbol)
    {
        if (symbol.ContainingType is null)
        {
            return (string.Empty, EquatableArray<string>.Empty);
        }

        var enclosingChain = new Stack<INamedTypeSymbol>();
        for (var current = symbol.ContainingType; current is not null; current = current.ContainingType)
        {
            enclosingChain.Push(current);
        }

        var typeParameterNames = new List<string>();
        ImmutableArray<string>.Builder? constraints = null;
        while (enclosingChain.Count > 0)
        {
            var container = enclosingChain.Pop();
            if (container.TypeParameters.Length == 0)
            {
                continue;
            }

            foreach (var tp in container.TypeParameters)
            {
                typeParameterNames.Add(tp.Name);
            }

            foreach (var clause in container.ResolveGenericConstraints())
            {
                constraints ??= ImmutableArray.CreateBuilder<string>();
                constraints.Add(clause);
            }
        }

        if (typeParameterNames.Count == 0)
        {
            return (string.Empty, EquatableArray<string>.Empty);
        }

        return (
            "<" + string.Join(", ", typeParameterNames) + ">",
            constraints is null
                ? EquatableArray<string>.Empty
                : new EquatableArray<string>(constraints.ToImmutable()));
    }

    private static void EmitSource(SourceProductionContext context, EnumExtensionsModel model)
    {
        if (model.Diagnostic.HasValue)
        {
            return;
        }

        context.AddSource(model.HintName, Generate(model));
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
        sb.AppendLine("#nullable enable");
        sb.AppendLine("using System;");

        sb.AppendLine(!string.IsNullOrEmpty(model.NamespaceName)
            ? $"namespace {model.NamespaceName}"
            : "namespace EnumExtensionsGenerated");

        sb.AppendLine("{");

        var accessibility = model.IsPubliclyAccessible ? "public" : "internal";
        sb.AppendLine("    /// <summary>");
        sb.Append("    /// 为 <see cref=\"").Append(model.XmlDocEnumName).AppendLine("\" /> 提供自动生成的扩展方法。");
        sb.AppendLine("    /// </summary>");
        sb.Append("    ").Append(accessibility).Append(" static partial class ").AppendLine(model.ExtensionClassName);
        sb.AppendLine("    {");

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
                model,
                options.GenerateIsDefinedFast);
        }

        if (!options.GenerateIsInMethod)
        {
            return;
        }

        AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
        AppendIsInMethod(sb, model);

        if (options.GenerateFastIsInOverloads)
        {
            AppendFastIsInOverloads(sb, model);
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
            AppendToStringFastMethod(sb, model);
        }

        if (options.GenerateTryParseFast)
        {
            AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
            AppendTryParseFastMethods(sb, model);
        }

        if (options.GenerateIsDefinedFast)
        {
            AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
            AppendIsDefinedFastMethod(sb, model);
        }

        if (options.GenerateDefinedValues)
        {
            AppendSectionBreakIfNeeded(sb, ref hasGeneratedMembers);
            AppendDefinedValuesMembers(sb, model);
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

    private static void AppendMethodConstraintsInline(StringBuilder builder, EquatableArray<string> constraints)
    {
        foreach (var constraint in constraints)
        {
            builder.Append(' ').Append(constraint);
        }
    }

    private static void AppendMethodConstraintsIndented(StringBuilder builder, EquatableArray<string> constraints)
    {
        foreach (var constraint in constraints)
        {
            builder.Append("            ").AppendLine(constraint);
        }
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
    /// <param name="model">枚举生成模型。</param>
    /// <param name="reserveIsDefinedFast">是否保留 <c>IsDefinedFast</c> 名称以避免冲突。</param>
    /// <returns>当至少生成了一个方法时返回 <see langword="true" />。</returns>
    private static bool AppendIsMethods(
        StringBuilder builder,
        EnumExtensionsModel model,
        bool reserveIsDefinedFast)
    {
        var usedMethodNames = new HashSet<string>(StringComparer.Ordinal);
        if (reserveIsDefinedFast)
        {
            usedMethodNames.Add("IsDefinedFast");
        }

        var hasGeneratedMembers = false;

        foreach (var member in model.Members)
        {
            if (hasGeneratedMembers)
            {
                builder.AppendLine();
            }

            var escapedMember = EscapeIdentifier(member.Name);
            var methodName = ResolveIsMemberMethodName(member.Name, usedMethodNames);
            builder.AppendLine("        /// <summary>");
            builder.Append("        /// 判断给定值是否为 <see cref=\"").Append(model.XmlDocEnumName).Append('.').Append(escapedMember).AppendLine("\" />。");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"value\">要检查的枚举值。</param>");
            builder.Append("        /// <returns>当 <paramref name=\"value\" /> 等于 <see cref=\"").Append(model.XmlDocEnumName).Append('.').Append(escapedMember).AppendLine("\" /> 时返回 <see langword=\"true\" />；否则返回 <see langword=\"false\" />。</returns>");
            builder.Append("        public static bool ").Append(methodName).Append(model.MethodTypeParameters)
                .Append("(this ").Append(model.QualifiedEnumName).Append(" value)");
            AppendMethodConstraintsInline(builder, model.MethodTypeConstraints);
            builder.Append(" => value == ").Append(model.QualifiedEnumName).Append('.').Append(escapedMember).Append(';').AppendLine();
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
            candidate = $"{memberVariant}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!usedMethodNames.Add(candidate));

        return candidate;
    }

    /// <summary>
    ///     追加用于多值匹配的 <c>IsIn</c> 扩展方法。
    /// </summary>
    /// <param name="builder">目标源码构建器。</param>
    /// <param name="model">枚举生成模型。</param>
    private static void AppendIsInMethod(StringBuilder builder, EnumExtensionsModel model)
    {
        var fullEnumName = model.QualifiedEnumName;
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 判断给定值是否属于指定候选集合。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">要检查的枚举值。</param>");
        builder.AppendLine(
            "        /// <param name=\"values\">用于匹配的候选枚举值集合；当为 <see langword=\"null\" /> 时返回 <see langword=\"false\" />。</param>");
        builder.AppendLine(
            "        /// <returns>当 <paramref name=\"value\" /> 命中任一候选值时返回 <see langword=\"true\" />；否则返回 <see langword=\"false\" />。</returns>");
        builder.Append("        public static bool IsIn").Append(model.MethodTypeParameters)
            .Append("(this ").Append(fullEnumName).Append(" value, params ").Append(fullEnumName).AppendLine("[]? values)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
        builder.AppendLine("        {");
        builder.AppendLine("            if (values == null) return false;");
        builder.AppendLine("            foreach (var v in values) if (value == v) return true;");
        builder.AppendLine("            return false;");
        builder.AppendLine("        }");
    }

    private static void AppendFastIsInOverloads(StringBuilder builder, EnumExtensionsModel model)
    {
        var fullEnumName = model.QualifiedEnumName;
        var typeParams = model.MethodTypeParameters;
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地判断给定值是否命中两个候选值之一。");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public static bool IsIn").Append(typeParams).Append("(this ").Append(fullEnumName)
            .Append(" value, ").Append(fullEnumName).Append(" first, ").Append(fullEnumName).AppendLine(" second)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
        builder.AppendLine("            => value == first || value == second;");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地判断给定值是否命中三个候选值之一。");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public static bool IsIn").Append(typeParams).Append("(this ").Append(fullEnumName)
            .Append(" value, ").Append(fullEnumName).Append(" first, ").Append(fullEnumName).Append(" second, ")
            .Append(fullEnumName).AppendLine(" third)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
        builder.AppendLine("            => value == first || value == second || value == third;");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地判断给定值是否命中四个候选值之一。");
        builder.AppendLine("        /// </summary>");
        builder.Append("        public static bool IsIn").Append(typeParams).Append("(this ").Append(fullEnumName)
            .Append(" value, ").Append(fullEnumName).Append(" first, ").Append(fullEnumName).Append(" second, ")
            .Append(fullEnumName).Append(" third, ").Append(fullEnumName).AppendLine(" fourth)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
        builder.AppendLine("            => value == first || value == second || value == third || value == fourth;");
    }

    private static void AppendToStringFastMethod(StringBuilder builder, EnumExtensionsModel model)
    {
        var fullEnumName = model.QualifiedEnumName;
        var distinctMembers = GetDistinctValueMembers(model.Members);
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地将枚举值转换为成员名；未定义值回退到 <see cref=\"object.ToString\" />。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待转换的枚举值。</param>");
        builder.AppendLine("        /// <returns>枚举成员名或数值字符串。</returns>");
        builder.Append("        public static string ToStringFast").Append(model.MethodTypeParameters)
            .Append("(this ").Append(fullEnumName).AppendLine(" value)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
        builder.AppendLine("        {");
        builder.AppendLine("            return value switch");
        builder.AppendLine("            {");
        foreach (var member in distinctMembers)
        {
            var escapedMember = EscapeIdentifier(member.Name);
            builder.Append("                ").Append(fullEnumName).Append('.').Append(escapedMember)
                .Append(" => nameof(").Append(fullEnumName).Append('.').Append(escapedMember).AppendLine("),");
        }

        builder.AppendLine("                _ => value.ToString(),");
        builder.AppendLine("            };");
        builder.AppendLine("        }");
    }

    private static void AppendTryParseFastMethods(StringBuilder builder, EnumExtensionsModel model)
    {
        AppendTryParseFastSpanMethod(builder, model);
        builder.AppendLine();
        AppendTryParseFastStringMethod(builder, model);
    }

    private static void AppendTryParseFastSpanMethod(StringBuilder builder, EnumExtensionsModel model)
    {
        var fullEnumName = model.QualifiedEnumName;
        var typeParams = model.MethodTypeParameters;
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地按成员名解析枚举值。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待解析的字符切片。</param>");
        builder.AppendLine("        /// <param name=\"result\">解析成功时输出的枚举值。</param>");
        builder.AppendLine("        /// <param name=\"ignoreCase\">是否忽略大小写。</param>");
        builder.AppendLine("        /// <returns>匹配到已定义成员时返回 <see langword=\"true\" />。</returns>");
        builder.Append("        public static bool TryParseFast").Append(typeParams)
            .Append("(global::System.ReadOnlySpan<char> value, out ").Append(fullEnumName).AppendLine(" result, bool ignoreCase = false)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
        builder.AppendLine("        {");
        builder.AppendLine("            var comparison = ignoreCase ? global::System.StringComparison.OrdinalIgnoreCase : global::System.StringComparison.Ordinal;");
        foreach (var member in model.Members)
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
    }

    private static void AppendTryParseFastStringMethod(StringBuilder builder, EnumExtensionsModel model)
    {
        var fullEnumName = model.QualifiedEnumName;
        var typeParams = model.MethodTypeParameters;
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地按成员名字符串解析枚举值。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待解析的字符串。</param>");
        builder.AppendLine("        /// <param name=\"result\">解析成功时输出的枚举值。</param>");
        builder.AppendLine("        /// <param name=\"ignoreCase\">是否忽略大小写。</param>");
        builder.AppendLine("        /// <returns>匹配到已定义成员时返回 <see langword=\"true\" />。</returns>");
        builder.Append("        public static bool TryParseFast").Append(typeParams)
            .Append("(string? value, out ").Append(fullEnumName).AppendLine(" result, bool ignoreCase = false)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
        builder.AppendLine("        {");
        builder.AppendLine("            if (string.IsNullOrEmpty(value))");
        builder.AppendLine("            {");
        builder.AppendLine("                result = default;");
        builder.AppendLine("                return false;");
        builder.AppendLine("            }");
        builder.Append("            return TryParseFast").Append(typeParams).AppendLine("(global::System.MemoryExtensions.AsSpan(value), out result, ignoreCase);");
        builder.AppendLine("        }");
    }

    private static void AppendIsDefinedFastMethod(StringBuilder builder, EnumExtensionsModel model)
    {
        var fullEnumName = model.QualifiedEnumName;
        var distinctMembers = GetDistinctValueMembers(model.Members);
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无反射地判断给定值是否为已定义的枚举成员。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <param name=\"value\">待校验的枚举值。</param>");
        builder.AppendLine("        /// <returns>命中任一已定义枚举成员时返回 <see langword=\"true\" />。</returns>");
        builder.Append("        public static bool IsDefinedFast").Append(model.MethodTypeParameters)
            .Append("(this ").Append(fullEnumName).AppendLine(" value)");
        AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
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

    private static void AppendDefinedValuesMembers(StringBuilder builder, EnumExtensionsModel model)
    {
        var fullEnumName = model.QualifiedEnumName;
        var typeParams = model.MethodTypeParameters;
        if (typeParams.Length > 0)
        {
            builder.Append("        private static class __DefinedValuesCache").AppendLine(typeParams);
            AppendMethodConstraintsIndented(builder, model.MethodTypeConstraints);
            builder.AppendLine("        {");
            AppendDefinedValuesArrayField(builder, "            public static readonly ", "Values", model.Members, fullEnumName, "            ");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        /// 无堆分配地返回枚举的全部已定义成员切片。");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <returns>按声明顺序排列的只读枚举值切片。</returns>");
            builder.Append("        public static global::System.ReadOnlySpan<").Append(fullEnumName)
                .Append("> GetValues").Append(typeParams).Append("()");
            AppendMethodConstraintsInline(builder, model.MethodTypeConstraints);
            builder.Append(" => __DefinedValuesCache").Append(typeParams).AppendLine(".Values;");
            return;
        }

        AppendDefinedValuesArrayField(builder, "        private static readonly ", "_definedValues", model.Members, fullEnumName, "        ");
        builder.AppendLine();
        builder.AppendLine("        /// <summary>");
        builder.AppendLine("        /// 无堆分配地返回枚举的全部已定义成员切片。");
        builder.AppendLine("        /// </summary>");
        builder.AppendLine("        /// <returns>按声明顺序排列的只读枚举值切片。</returns>");
        builder.Append("        public static global::System.ReadOnlySpan<").Append(fullEnumName).AppendLine("> GetValues() => _definedValues;");
    }

    private static void AppendDefinedValuesArrayField(
        StringBuilder builder,
        string modifiers,
        string fieldName,
        EquatableArray<EnumMemberEntry> members,
        string fullEnumName,
        string indent)
    {
        if (members.Length == 0)
        {
            builder.Append(modifiers).Append(fullEnumName).Append("[] ").Append(fieldName)
                .Append(" = global::System.Array.Empty<").Append(fullEnumName).AppendLine(">();");
            return;
        }

        builder.Append(modifiers).Append(fullEnumName).Append("[] ").Append(fieldName)
            .Append(" = new ").Append(fullEnumName).AppendLine("[]");
        builder.Append(indent).AppendLine("{");
        foreach (var member in members)
        {
            builder.Append(indent).Append("    ").Append(fullEnumName).Append('.').Append(EscapeIdentifier(member.Name)).AppendLine(",");
        }

        builder.Append(indent).AppendLine("};");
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

    private enum EnumExtensionAccessibility
    {
        Inaccessible = 0,
        Internal = 1,
        Public = 2,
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
        string HintName,
        string ExtensionClassName,
        string XmlDocEnumName,
        string QualifiedEnumName,
        string? NamespaceName,
        bool IsPubliclyAccessible,
        string MethodTypeParameters,
        EquatableArray<string> MethodTypeConstraints,
        EquatableArray<EnumMemberEntry> Members,
        EnumGenerationOptions Options,
        DiagnosticInfo? Diagnostic)
    {
        /// <summary>创建仅携带诊断信息的失败模型。</summary>
        public static EnumExtensionsModel FromDiagnostic(DiagnosticInfo diagnostic)
        {
            return new EnumExtensionsModel(
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                NamespaceName: null,
                IsPubliclyAccessible: false,
                string.Empty,
                EquatableArray<string>.Empty,
                EquatableArray<EnumMemberEntry>.Empty,
                new EnumGenerationOptions(
                    GenerateIsMethods: false,
                    GenerateIsInMethod: false,
                    GenerateFastIsInOverloads: false,
                    GenerateToStringFast: false,
                    GenerateTryParseFast: false,
                    GenerateIsDefinedFast: false,
                    GenerateDefinedValues: false),
                diagnostic);
        }
    }
}
