// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Flags calls to <c>Godot.Control.SetAnchorsPreset</c> and
///     <c>Godot.Control.SetAnchorsAndOffsetsPreset(..., Control.LayoutPresetMode.KeepSize)</c>, recommending
///     <c>SetAnchorsAndOffsetsPreset</c> (with <c>Minsize</c>) or <c>GodotControlAnchors.Pin*</c> (<c>GF_Godot_001</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotControlAnchorAnalyzer : DiagnosticAnalyzer
{
    private const long DefaultKeepSizeValue = 3L;

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.BareSetAnchorsPreset];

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
        var controlSymbol = startContext.Compilation.GetTypeByMetadataName("Godot.Control");
        if (controlSymbol is null)
        {
            return;
        }

        var layoutPresetModeSymbol = startContext.Compilation.GetTypeByMetadataName("Godot.Control+LayoutPresetMode");
        var keepSizeValue = ReadEnumConstant(layoutPresetModeSymbol, "KeepSize", DefaultKeepSizeValue);
        var symbols = new ControlAnchorSymbols(controlSymbol, layoutPresetModeSymbol, keepSizeValue);
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, symbols, generatedTreeCache),
            OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        ControlAnchorSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        if (!SymbolEqualityComparer.Default.Equals(
                invocation.TargetMethod.OriginalDefinition.ContainingType,
                symbols.ControlSymbol))
        {
            return;
        }

        string? callDescription;
        if (string.Equals(invocation.TargetMethod.Name, "SetAnchorsPreset", StringComparison.Ordinal))
        {
            callDescription = "bare SetAnchorsPreset";
        }
        else if (string.Equals(invocation.TargetMethod.Name, "SetAnchorsAndOffsetsPreset", StringComparison.Ordinal)
                 && HasKeepSizeResizeMode(invocation.Arguments, symbols))
        {
            callDescription = "SetAnchorsAndOffsetsPreset(..., LayoutPresetMode.KeepSize)";
        }
        else
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        var targetName = invocation.Instance?.Type?.Name ?? invocation.TargetMethod.ContainingType.Name;
        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.BareSetAnchorsPreset,
            invocation.Syntax.GetLocation(),
            callDescription,
            targetName));
    }

    private static bool HasKeepSizeResizeMode(
        ImmutableArray<IArgumentOperation> arguments,
        ControlAnchorSymbols symbols)
    {
        if (symbols.LayoutPresetModeSymbol is null)
        {
            return false;
        }

        foreach (var arg in arguments)
        {
            if (arg.IsImplicit
                || !SymbolEqualityComparer.Default.Equals(arg.Parameter?.Type, symbols.LayoutPresetModeSymbol))
            {
                continue;
            }

            return IsKeepSizeValue(arg.Value, symbols);
        }

        return false;
    }

    private static bool IsKeepSizeValue(IOperation valueOperation, ControlAnchorSymbols symbols)
    {
        var current = valueOperation;
        while (current is IConversionOperation conversion)
        {
            current = conversion.Operand;
        }

        if (current is IFieldReferenceOperation fieldRef
            && SymbolEqualityComparer.Default.Equals(fieldRef.Field.ContainingType, symbols.LayoutPresetModeSymbol)
            && string.Equals(fieldRef.Field.Name, "KeepSize", StringComparison.Ordinal))
        {
            return true;
        }

        return valueOperation.ConstantValue is { HasValue: true, Value: not null } constant
               && TryToInt64(constant.Value, out var numeric)
               && numeric == symbols.KeepSizeValue;
    }

    private static long ReadEnumConstant(INamedTypeSymbol? enumSymbol, string memberName, long defaultValue)
    {
        if (enumSymbol is null)
        {
            return defaultValue;
        }

        foreach (var member in enumSymbol.GetMembers(memberName))
        {
            if (member is IFieldSymbol { HasConstantValue: true, ConstantValue: not null } field
                && TryToInt64(field.ConstantValue, out var value))
            {
                return value;
            }
        }

        return defaultValue;
    }

    private static bool TryToInt64(object value, out long result)
    {
        switch (value)
        {
            case long l:
                result = l;
                return true;
            case int i:
                result = i;
                return true;
            case ulong ul when ul <= long.MaxValue:
                result = (long)ul;
                return true;
            case uint ui:
                result = ui;
                return true;
            case short s:
                result = s;
                return true;
            case ushort us:
                result = us;
                return true;
            case byte b:
                result = b;
                return true;
            case sbyte sb:
                result = sb;
                return true;
            default:
                result = 0;
                return false;
        }
    }

    private readonly struct ControlAnchorSymbols(
        INamedTypeSymbol controlSymbol,
        INamedTypeSymbol? layoutPresetModeSymbol,
        long keepSizeValue)
    {
        public INamedTypeSymbol ControlSymbol { get; } = controlSymbol;

        public INamedTypeSymbol? LayoutPresetModeSymbol { get; } = layoutPresetModeSymbol;

        public long KeepSizeValue { get; } = keepSizeValue;
    }
}
