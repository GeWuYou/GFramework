// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Validates localization format argument counts against <c>[LocalizationArity(N)]</c> metadata attached to
///     generated <c>LocalizationKeys</c> constants on <c>ILocalizationService.Get</c>/<c>Format</c>/<c>GetPlural</c>
///     and configured <c>gframework_godot.localization_methods</c> /
///     <c>gframework_godot.localization_plural_methods</c> helpers (<c>GF_Godot_008</c>). Dynamic
///     <c>object[]</c> variables whose element count cannot be determined statically are silently allowed.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotLocalizationArityAnalyzer : DiagnosticAnalyzer
{
    private const string DefaultLocalizationNamespace = "GFramework.Godot.Generated";
    private const string LocalizationNamespaceBuildProperty = "build_property.GFrameworkLocalizationNamespace";
    private const string LocalizationKeysTypeName = "LocalizationKeys";
    private const string LocalizationArityAttributeShortName = "LocalizationArityAttribute";

    private static readonly char[] OptionSeparators = [',', ';'];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.LocalizationFormatArityMismatch];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    private static void OnCompilationStart(CompilationStartAnalysisContext startContext)
    {
        var localizationNamespace = ResolveLocalizationNamespace(startContext.Options.AnalyzerConfigOptionsProvider);
        var localizationKeysType = startContext.Compilation.GetTypeByMetadataName(
            string.Concat(localizationNamespace, ".", LocalizationKeysTypeName));
        if (localizationKeysType is null)
        {
            return;
        }

        var arityIndex = LocalizationArityIndex.Create(localizationKeysType);
        if (!arityIndex.HasAny)
        {
            return;
        }

        var localizationServiceType = startContext.Compilation.GetTypeByMetadataName(
            "GFramework.Core.Abstractions.Localization.ILocalizationService");
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var customMethodsCache = new ConcurrentDictionary<SyntaxTree, CustomLocalizationMethodSets>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, arityIndex, localizationServiceType, generatedTreeCache, customMethodsCache),
            OperationKind.Invocation);
    }

    private static string ResolveLocalizationNamespace(AnalyzerConfigOptionsProvider optionsProvider)
    {
        if (optionsProvider.GlobalOptions.TryGetValue(LocalizationNamespaceBuildProperty, out var configured)
            && !string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        return DefaultLocalizationNamespace;
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        LocalizationArityIndex arityIndex,
        INamedTypeSymbol? localizationServiceType,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, CustomLocalizationMethodSets> customMethodsCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, generatedTreeCache, context.CancellationToken))
        {
            return;
        }

        var customMethods = GetCustomLocalizationMethodSets(tree, optionsProvider, customMethodsCache);
        if (!TryClassifyCall(invocation.TargetMethod, localizationServiceType, customMethods, out var callShape))
        {
            return;
        }

        if (!TryCountFormatArguments(invocation, callShape.FormatStartOrdinal, out var suppliedCount))
        {
            return;
        }

        if (callShape.IsDualKey)
        {
            ValidatePluralCall(context, invocation, callShape, arityIndex, suppliedCount);
        }
        else
        {
            ValidateSingleKeyCall(context, invocation, callShape.KeyOrdinal, arityIndex, suppliedCount);
        }
    }

    private static void ValidateSingleKeyCall(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        int keyOrdinal,
        LocalizationArityIndex arityIndex,
        int suppliedCount)
    {
        var keyArg = FindArgumentByOrdinal(invocation, keyOrdinal);
        if (keyArg is null || !TryResolveKeyArity(keyArg.Value, arityIndex, out var keyDisplay, out var expectedArity))
        {
            return;
        }

        if (suppliedCount != expectedArity)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                AnalyzerDiagnostics.LocalizationFormatArityMismatch,
                invocation.Syntax.GetLocation(),
                keyDisplay,
                expectedArity,
                suppliedCount));
        }
    }

    private static void ValidatePluralCall(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        LocalizationCallShape callShape,
        LocalizationArityIndex arityIndex,
        int suppliedCount)
    {
        var singularArg = FindArgumentByOrdinal(invocation, callShape.KeyOrdinal);
        var pluralArg = FindArgumentByOrdinal(invocation, callShape.SecondKeyOrdinal);
        var singularKey = string.Empty;
        var singularArity = 0;
        var hasSingular = singularArg is not null
                          && TryResolveKeyArity(singularArg.Value, arityIndex, out singularKey, out singularArity);
        var pluralKey = string.Empty;
        var pluralArity = 0;
        var hasPlural = pluralArg is not null
                        && TryResolveKeyArity(pluralArg.Value, arityIndex, out pluralKey, out pluralArity);

        var countArg = FindArgumentByOrdinal(invocation, callShape.SecondKeyOrdinal + 1);
        var isConstSingular = false;
        var hasConstCount = countArg is not null
                            && TryEvaluateConstantCountIsSingular(countArg.Value, out isConstSingular);

        if (hasSingular && hasPlural)
        {
            ValidateBothPluralKeys(
                context,
                invocation,
                singularKey,
                singularArity,
                pluralKey,
                pluralArity,
                hasConstCount,
                isConstSingular,
                suppliedCount);
            return;
        }

        if (hasSingular && (!hasConstCount || isConstSingular) && suppliedCount < singularArity)
        {
            ReportArityMismatch(context, invocation, singularKey, singularArity, suppliedCount);
        }
        else if (hasPlural && (!hasConstCount || !isConstSingular) && suppliedCount < pluralArity)
        {
            ReportArityMismatch(context, invocation, pluralKey, pluralArity, suppliedCount);
        }
    }

    private static void ValidateBothPluralKeys(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        string singularKey,
        int singularArity,
        string pluralKey,
        int pluralArity,
        bool hasConstCount,
        bool isConstSingular,
        int suppliedCount)
    {
        var maxArity = Math.Max(singularArity, pluralArity);
        if (hasConstCount)
        {
            var selectedArity = isConstSingular ? singularArity : pluralArity;
            var selectedKey = isConstSingular ? singularKey : pluralKey;
            if (suppliedCount != selectedArity && suppliedCount != maxArity)
            {
                ReportArityMismatch(context, invocation, selectedKey, selectedArity, suppliedCount);
            }

            return;
        }

        if (suppliedCount != maxArity)
        {
            var display = singularArity >= pluralArity ? singularKey : pluralKey;
            ReportArityMismatch(context, invocation, display, maxArity, suppliedCount);
        }
    }

    private static void ReportArityMismatch(
        OperationAnalysisContext context,
        IInvocationOperation invocation,
        string keyDisplay,
        int expectedArity,
        int suppliedCount)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.LocalizationFormatArityMismatch,
            invocation.Syntax.GetLocation(),
            keyDisplay,
            expectedArity,
            suppliedCount));
    }

    private static bool TryEvaluateConstantCountIsSingular(IOperation operation, out bool isSingular)
    {
        var constant = operation.ConstantValue;
        if (!constant.HasValue || constant.Value is null)
        {
            isSingular = false;
            return false;
        }

        switch (constant.Value)
        {
            case sbyte sb:
                isSingular = sb == 1;
                return true;
            case byte b:
                isSingular = b == 1;
                return true;
            case short s:
                isSingular = s == 1;
                return true;
            case ushort us:
                isSingular = us == 1;
                return true;
            case int i:
                isSingular = i == 1;
                return true;
            case uint ui:
                isSingular = ui == 1;
                return true;
            case long l:
                isSingular = l == 1;
                return true;
            case ulong ul:
                isSingular = ul == 1;
                return true;
            default:
                isSingular = false;
                return false;
        }
    }

    private static bool TryClassifyCall(
        IMethodSymbol method,
        INamedTypeSymbol? localizationServiceType,
        CustomLocalizationMethodSets customMethods,
        out LocalizationCallShape callShape)
    {
        var original = method.OriginalDefinition;
        var containingType = original.ContainingType;
        var parameters = method.Parameters;
        var name = method.Name;

        if (localizationServiceType is not null
            && containingType is not null
            && SymbolAnalysisHelper.DerivesFromOrImplements(containingType, localizationServiceType))
        {
            if (TryClassifyCustomPluralMethod(method, keyOrdinal: 0, customMethods, out callShape))
            {
                return true;
            }

            if (TryClassifyServiceMember(name, parameters, keyOrdinal: 0, out callShape))
            {
                return true;
            }
        }

        if (method.IsExtensionMethod
            && parameters.Length >= 2
            && localizationServiceType is not null
            && SymbolAnalysisHelper.DerivesFromOrImplements(parameters[0].Type, localizationServiceType))
        {
            if (TryClassifyCustomPluralMethod(method, keyOrdinal: 1, customMethods, out callShape))
            {
                return true;
            }

            if (TryClassifyServiceMember(name, parameters, keyOrdinal: 1, out callShape))
            {
                return true;
            }

            if (customMethods.SingleOrNamedPlural.Contains(name)
                && IsEligibleCustomMethod(method, keyOrdinal: 1))
            {
                callShape = new LocalizationCallShape(keyOrdinal: 1, secondKeyOrdinal: -1, formatStartOrdinal: 2);
                return true;
            }
        }

        if (TryClassifyCustomPluralMethod(method, keyOrdinal: 0, customMethods, out callShape))
        {
            return true;
        }

        if (customMethods.SingleOrNamedPlural.Contains(name)
            && IsEligibleCustomMethod(method, keyOrdinal: 0))
        {
            callShape = new LocalizationCallShape(keyOrdinal: 0, secondKeyOrdinal: -1, formatStartOrdinal: 1);
            return true;
        }

        callShape = default;
        return false;
    }

    private static bool TryClassifyCustomPluralMethod(
        IMethodSymbol method,
        int keyOrdinal,
        CustomLocalizationMethodSets customMethods,
        out LocalizationCallShape callShape)
    {
        var name = method.Name;
        var isExplicitPlural = customMethods.ExplicitPlural.Contains(name)
                               || (customMethods.SingleOrNamedPlural.Contains(name)
                                   && name.IndexOf("Plural", StringComparison.OrdinalIgnoreCase) >= 0);
        if (!isExplicitPlural
            || !IsEligibleCustomMethod(method, keyOrdinal)
            || !HasPluralParameterShape(method.Parameters, keyOrdinal))
        {
            callShape = default;
            return false;
        }

        callShape = new LocalizationCallShape(
            keyOrdinal,
            secondKeyOrdinal: keyOrdinal + 1,
            formatStartOrdinal: keyOrdinal + 3);
        return true;
    }

    private static bool HasPluralParameterShape(
        ImmutableArray<IParameterSymbol> parameters,
        int keyOrdinal)
    {
        return parameters.Length >= keyOrdinal + 3
               && IsKeyParameterType(parameters[keyOrdinal].Type)
               && IsKeyParameterType(parameters[keyOrdinal + 1].Type)
               && IsIntegralParameterType(parameters[keyOrdinal + 2].Type);
    }

    private static bool TryClassifyServiceMember(
        string methodName,
        ImmutableArray<IParameterSymbol> parameters,
        int keyOrdinal,
        out LocalizationCallShape callShape)
    {
        if (string.Equals(methodName, "Get", StringComparison.Ordinal)
            || string.Equals(methodName, "Format", StringComparison.Ordinal))
        {
            if (parameters.Length > keyOrdinal && IsKeyParameterType(parameters[keyOrdinal].Type))
            {
                callShape = new LocalizationCallShape(keyOrdinal, secondKeyOrdinal: -1, formatStartOrdinal: keyOrdinal + 1);
                return true;
            }
        }
        else if (string.Equals(methodName, "GetPlural", StringComparison.Ordinal)
                 && parameters.Length >= keyOrdinal + 3
                 && IsKeyParameterType(parameters[keyOrdinal].Type)
                 && IsKeyParameterType(parameters[keyOrdinal + 1].Type)
                 && IsIntegralParameterType(parameters[keyOrdinal + 2].Type))
        {
            callShape = new LocalizationCallShape(keyOrdinal, secondKeyOrdinal: keyOrdinal + 1, formatStartOrdinal: keyOrdinal + 3);
            return true;
        }

        callShape = default;
        return false;
    }

    private static bool IsEligibleCustomMethod(IMethodSymbol method, int keyOrdinal)
    {
        var parameters = method.Parameters;
        if (parameters.Length <= keyOrdinal
            || !IsKeyParameterType(parameters[keyOrdinal].Type)
            || method.ReturnType.SpecialType == SpecialType.System_Boolean)
        {
            return false;
        }

        for (var i = keyOrdinal + 1; i < parameters.Length; i++)
        {
            if (parameters[i].RefKind is RefKind.Out or RefKind.Ref)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsKeyParameterType(ITypeSymbol type)
    {
        return type.SpecialType == SpecialType.System_String
               || string.Equals(type.Name, "StringName", StringComparison.Ordinal);
    }

    private static bool IsIntegralParameterType(ITypeSymbol type)
    {
        return type.SpecialType is SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64;
    }

    private static bool TryCountFormatArguments(
        IInvocationOperation invocation,
        int formatStartOrdinal,
        out int suppliedCount)
    {
        var parameters = invocation.TargetMethod.Parameters;
        if (formatStartOrdinal >= parameters.Length)
        {
            suppliedCount = 0;
            return true;
        }

        if (formatStartOrdinal == parameters.Length - 1)
        {
            var trailingParam = parameters[formatStartOrdinal];
            var trailingArg = FindArgumentByOrdinal(invocation, formatStartOrdinal);
            if (trailingParam.IsParams || trailingParam.Type is IArrayTypeSymbol)
            {
                return TryCountArrayOrParamsArgument(trailingArg, out suppliedCount);
            }
        }

        var count = 0;
        for (var i = formatStartOrdinal; i < parameters.Length; i++)
        {
            var param = parameters[i];
            if (IsIgnoredAuxiliaryParameter(param.Type))
            {
                continue;
            }

            var arg = FindArgumentByOrdinal(invocation, i);
            if (i == parameters.Length - 1 && param.IsParams)
            {
                if (!TryCountArrayOrParamsArgument(arg, out var trailingCount))
                {
                    suppliedCount = 0;
                    return false;
                }

                count += trailingCount;
                continue;
            }

            if (arg is not null && !arg.IsImplicit && arg.ArgumentKind != ArgumentKind.DefaultValue)
            {
                count++;
            }
        }

        suppliedCount = count;
        return true;
    }

    private static bool TryCountArrayOrParamsArgument(IArgumentOperation? argument, out int suppliedCount)
    {
        if (argument is null || argument.ArgumentKind == ArgumentKind.DefaultValue)
        {
            suppliedCount = 0;
            return true;
        }

        var value = UnwrapConversions(argument.Value);
        if (value is ILiteralOperation { ConstantValue: { HasValue: true, Value: null } }
            or IDefaultValueOperation)
        {
            suppliedCount = 0;
            return true;
        }

        if (value is IArrayCreationOperation arrayCreation)
        {
            return TryGetStaticArrayLength(arrayCreation, out suppliedCount);
        }

        if (value is ICollectionExpressionOperation collectionExpr)
        {
            return TryGetStaticCollectionLength(collectionExpr, out suppliedCount);
        }

        if (value is IInvocationOperation arrayEmptyCall
            && string.Equals(arrayEmptyCall.TargetMethod.Name, "Empty", StringComparison.Ordinal)
            && string.Equals(arrayEmptyCall.TargetMethod.ContainingType?.Name, "Array", StringComparison.Ordinal))
        {
            suppliedCount = 0;
            return true;
        }

        // Dynamic object[] variables, fields, properties, or method results cannot be verified statically.
        suppliedCount = 0;
        return false;
    }

    private static bool TryGetStaticArrayLength(IArrayCreationOperation arrayCreation, out int length)
    {
        if (arrayCreation.Initializer is not null)
        {
            length = arrayCreation.Initializer.ElementValues.Length;
            return true;
        }

        if (arrayCreation.DimensionSizes.Length == 1
            && arrayCreation.DimensionSizes[0].ConstantValue is { HasValue: true, Value: int size }
            && size >= 0)
        {
            length = size;
            return true;
        }

        length = 0;
        return false;
    }

    private static bool TryGetStaticCollectionLength(ICollectionExpressionOperation collectionExpr, out int length)
    {
        foreach (var element in collectionExpr.Elements)
        {
            if (element is ISpreadOperation)
            {
                length = 0;
                return false;
            }
        }

        length = collectionExpr.Elements.Length;
        return true;
    }

    private static bool IsIgnoredAuxiliaryParameter(ITypeSymbol type)
    {
        var name = type.Name;
        return string.Equals(name, "CancellationToken", StringComparison.Ordinal)
               || string.Equals(name, "IFormatProvider", StringComparison.Ordinal)
               || string.Equals(name, "CultureInfo", StringComparison.Ordinal);
    }

    private static bool TryResolveKeyArity(
        IOperation keyOperation,
        LocalizationArityIndex arityIndex,
        out string keyDisplay,
        out int expectedArity)
    {
        var current = UnwrapStringOperation(keyOperation);
        if (current is IFieldReferenceOperation fieldRef
            && arityIndex.FieldArities.TryGetValue(fieldRef.Field, out expectedArity))
        {
            keyDisplay = fieldRef.Field.ConstantValue as string ?? fieldRef.Field.Name;
            return true;
        }

        if (current.ConstantValue is { HasValue: true, Value: string keyLiteral }
            && arityIndex.KeyArities.TryGetValue(keyLiteral, out expectedArity))
        {
            keyDisplay = keyLiteral;
            return true;
        }

        keyDisplay = string.Empty;
        expectedArity = 0;
        return false;
    }

    private static IOperation UnwrapStringOperation(IOperation operation)
    {
        var current = UnwrapConversions(operation);
        if (current is IObjectCreationOperation { Arguments.Length: 1 } creation
            && string.Equals(creation.Type?.Name, "StringName", StringComparison.Ordinal))
        {
            current = UnwrapConversions(creation.Arguments[0].Value);
        }

        return current;
    }

    private static IOperation UnwrapConversions(IOperation operation)
    {
        var current = operation;
        while (current is IConversionOperation conversion)
        {
            current = conversion.Operand;
        }

        return current;
    }

    private static IArgumentOperation? FindArgumentByOrdinal(IInvocationOperation invocation, int ordinal)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter?.Ordinal == ordinal)
            {
                return argument;
            }
        }

        return null;
    }

    private static CustomLocalizationMethodSets GetCustomLocalizationMethodSets(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, CustomLocalizationMethodSets> customMethodsCache)
    {
        if (customMethodsCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var options = optionsProvider.GetOptions(tree);
        var singleOrNamedPlural = ParseMethodNameSet(options, AnalyzerOptionKeys.LocalizationMethods);
        var explicitPlural = ParseMethodNameSet(options, AnalyzerOptionKeys.LocalizationPluralMethods);
        var resolved = new CustomLocalizationMethodSets(singleOrNamedPlural, explicitPlural);

        customMethodsCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static ImmutableHashSet<string> ParseMethodNameSet(AnalyzerConfigOptions options, string optionKey)
    {
        if (!options.TryGetValue(optionKey, out var rawMethods) || string.IsNullOrWhiteSpace(rawMethods))
        {
            return [];
        }

        var builder = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);
        foreach (var token in rawMethods.Split(OptionSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = token.Trim();
            if (trimmed.Length > 0)
            {
                builder.Add(trimmed);
            }
        }

        return builder.ToImmutable();
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly struct CustomLocalizationMethodSets(
        ImmutableHashSet<string> singleOrNamedPlural,
        ImmutableHashSet<string> explicitPlural)
    {
        public ImmutableHashSet<string> SingleOrNamedPlural { get; } = singleOrNamedPlural;

        public ImmutableHashSet<string> ExplicitPlural { get; } = explicitPlural;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly struct LocalizationCallShape(int keyOrdinal, int secondKeyOrdinal, int formatStartOrdinal)
    {
        public int KeyOrdinal { get; } = keyOrdinal;

        public int SecondKeyOrdinal { get; } = secondKeyOrdinal;

        public int FormatStartOrdinal { get; } = formatStartOrdinal;

        public bool IsDualKey => SecondKeyOrdinal >= 0;
    }

    private sealed class LocalizationArityIndex
    {
        private LocalizationArityIndex(
            ImmutableDictionary<IFieldSymbol, int> fieldArities,
            ImmutableDictionary<string, int> keyArities)
        {
            FieldArities = fieldArities;
            KeyArities = keyArities;
        }

        public ImmutableDictionary<IFieldSymbol, int> FieldArities
        {
            get;
        }

        public ImmutableDictionary<string, int> KeyArities
        {
            get;
        }

        public bool HasAny => FieldArities.Count > 0;

        public static LocalizationArityIndex Create(INamedTypeSymbol localizationKeysType)
        {
            var fieldBuilder = ImmutableDictionary.CreateBuilder<IFieldSymbol, int>(SymbolEqualityComparer.Default);
            var keyBuilder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);
            CollectFromType(localizationKeysType, fieldBuilder, keyBuilder);
            return new LocalizationArityIndex(fieldBuilder.ToImmutable(), keyBuilder.ToImmutable());
        }

        private static void CollectFromType(
            INamedTypeSymbol type,
            ImmutableDictionary<IFieldSymbol, int>.Builder fieldBuilder,
            ImmutableDictionary<string, int>.Builder keyBuilder)
        {
            foreach (var member in type.GetMembers())
            {
                if (member is not IFieldSymbol { IsConst: true, ConstantValue: string key } field
                    || field.DeclaredAccessibility == Accessibility.Private
                    || string.IsNullOrEmpty(key))
                {
                    continue;
                }

                if (!TryReadLocalizationArity(field, out var arity))
                {
                    continue;
                }

                fieldBuilder[field] = arity;
                if (!keyBuilder.ContainsKey(key))
                {
                    keyBuilder.Add(key, arity);
                }
            }

            foreach (var nested in type.GetTypeMembers())
            {
                if (nested.DeclaredAccessibility != Accessibility.Private)
                {
                    CollectFromType(nested, fieldBuilder, keyBuilder);
                }
            }
        }

        private static bool TryReadLocalizationArity(IFieldSymbol field, out int arity)
        {
            foreach (var attribute in field.GetAttributes())
            {
                if (!string.Equals(
                        attribute.AttributeClass?.Name,
                        LocalizationArityAttributeShortName,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                if (attribute.ConstructorArguments.Length >= 1
                    && attribute.ConstructorArguments[0].Value is int parsed
                    && parsed >= 0)
                {
                    arity = parsed;
                    return true;
                }
            }

            arity = 0;
            return false;
        }
    }
}
