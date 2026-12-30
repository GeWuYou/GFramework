// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Opt-in analyzer (<c>GF_Godot_006</c>, disabled by default) flagging direct <c>System.IO.File</c>,
///     <c>System.IO.FileStream</c>, and <c>Godot.FileAccess</c> write/mutation calls in game code so teams
///     standardize persistence on <c>IStorage</c>, <c>GodotFileStorage</c>, or <c>VersionedDocumentStore&lt;T&gt;</c>.
///     Storage, acceptance, and tooling paths can be exempted via <c>gframework_raw_file_write_allowed_paths</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotRawFileWriteAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableHashSet<string> WriteAndMutationMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "WriteAllText",
        "WriteAllTextAsync",
        "WriteAllBytes",
        "WriteAllBytesAsync",
        "WriteAllLines",
        "WriteAllLinesAsync",
        "AppendAllText",
        "AppendAllTextAsync",
        "AppendAllLines",
        "AppendAllLinesAsync",
        "AppendText",
        "Create",
        "CreateText",
        "OpenWrite",
        "Copy",
        "Delete",
        "Move",
        "Replace");

    private static readonly ImmutableHashSet<string> GodotFileAccessOpenMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "Open",
        "OpenEncrypted",
        "OpenEncryptedWithPass",
        "OpenCompressed");

    private const int FileModeOpenValue = 3; // System.IO.FileMode.Open
    private const int FileAccessReadValue = 1; // System.IO.FileAccess.Read

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.RawFileWriteInGameCode];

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
        var symbols = KnownFileWriteSymbols.Create(startContext.Compilation);
        if (!symbols.HasAny)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var matcherCache = new ConcurrentDictionary<string, PathPatternMatcher>(StringComparer.Ordinal);
        var treeMatcherCache = new ConcurrentDictionary<SyntaxTree, PathPatternMatcher>();

        if (symbols.FileSymbol is not null || symbols.GodotFileAccessSymbol is not null)
        {
            startContext.RegisterOperationAction(
                ctx => AnalyzeInvocation(ctx, symbols, generatedTreeCache, treeMatcherCache, matcherCache),
                OperationKind.Invocation);
        }

        if (symbols.FileStreamSymbol is not null)
        {
            startContext.RegisterOperationAction(
                ctx => AnalyzeObjectCreation(ctx, symbols, generatedTreeCache, treeMatcherCache, matcherCache),
                OperationKind.ObjectCreation);
        }
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        KnownFileWriteSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, PathPatternMatcher> treeMatcherCache,
        ConcurrentDictionary<string, PathPatternMatcher> matcherCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var method = invocation.TargetMethod;
        var containingType = method.OriginalDefinition.ContainingType;
        string? apiDisplayName = null;

        if (symbols.FileSymbol is not null
            && SymbolEqualityComparer.Default.Equals(containingType, symbols.FileSymbol))
        {
            var isWriteCall = WriteAndMutationMethods.Contains(method.Name)
                              || (string.Equals(method.Name, "Open", StringComparison.Ordinal)
                                  && IsWritableFileOpen(invocation.Arguments, symbols));
            if (isWriteCall)
            {
                apiDisplayName = "System.IO.File." + method.Name;
            }
        }
        else if (symbols.GodotFileAccessSymbol is not null
                 && SymbolEqualityComparer.Default.Equals(containingType, symbols.GodotFileAccessSymbol)
                 && GodotFileAccessOpenMethods.Contains(method.Name)
                 && IsWritableGodotFileAccessOpen(invocation.Arguments, symbols))
        {
            apiDisplayName = "Godot.FileAccess." + method.Name;
        }

        if (apiDisplayName is null)
        {
            return;
        }

        ReportIfNotExempt(context, invocation.Syntax, apiDisplayName, generatedTreeCache, treeMatcherCache, matcherCache);
    }

    private static void AnalyzeObjectCreation(
        OperationAnalysisContext context,
        KnownFileWriteSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, PathPatternMatcher> treeMatcherCache,
        ConcurrentDictionary<string, PathPatternMatcher> matcherCache)
    {
        if (context.Operation is not IObjectCreationOperation creation || creation.IsImplicit)
        {
            return;
        }

        if (symbols.FileStreamSymbol is null
            || !SymbolEqualityComparer.Default.Equals(creation.Type, symbols.FileStreamSymbol))
        {
            return;
        }

        if (!IsWritableFileStreamCreation(creation.Arguments, symbols))
        {
            return;
        }

        ReportIfNotExempt(
            context,
            creation.Syntax,
            "new System.IO.FileStream",
            generatedTreeCache,
            treeMatcherCache,
            matcherCache);
    }

    private static void ReportIfNotExempt(
        OperationAnalysisContext context,
        SyntaxNode syntax,
        string apiDisplayName,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, PathPatternMatcher> treeMatcherCache,
        ConcurrentDictionary<string, PathPatternMatcher> matcherCache)
    {
        var tree = syntax.SyntaxTree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                optionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        var allowedPaths = GetAllowedPaths(tree, optionsProvider, treeMatcherCache, matcherCache);
        if (allowedPaths.IsMatch(tree.FilePath))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.RawFileWriteInGameCode,
            syntax.GetLocation(),
            apiDisplayName));
    }

    private static PathPatternMatcher GetAllowedPaths(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, PathPatternMatcher> treeMatcherCache,
        ConcurrentDictionary<string, PathPatternMatcher> matcherCache)
    {
        if (treeMatcherCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var options = optionsProvider.GetOptions(tree);
        options.TryGetValue(AnalyzerOptionKeys.RawFileWriteAllowedPaths, out var rawPaths);
        var resolved = string.IsNullOrWhiteSpace(rawPaths)
            ? PathPatternMatcher.Empty
            : matcherCache.GetOrAdd(rawPaths!, static key => PathPatternMatcher.Parse(key));

        treeMatcherCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static bool IsWritableFileOpen(
        ImmutableArray<IArgumentOperation> arguments,
        KnownFileWriteSymbols symbols)
    {
        int? modeValue = null;
        int? accessValue = null;
        var hasAccessParam = false;

        foreach (var arg in arguments)
        {
            var paramType = arg.Parameter?.Type;
            if (symbols.FileModeSymbol is not null
                && SymbolEqualityComparer.Default.Equals(paramType, symbols.FileModeSymbol))
            {
                if (arg.Value.ConstantValue is { HasValue: true, Value: int m })
                {
                    modeValue = m;
                }
            }
            else if (symbols.FileAccessSymbol is not null
                     && SymbolEqualityComparer.Default.Equals(paramType, symbols.FileAccessSymbol))
            {
                hasAccessParam = true;
                if (arg.Value.ConstantValue is { HasValue: true, Value: int a })
                {
                    accessValue = a;
                }
            }
        }

        // File.Open(path, FileMode.Open, FileAccess.Read[, ...]) is explicitly read-only.
        if (modeValue == FileModeOpenValue && hasAccessParam && accessValue == FileAccessReadValue)
        {
            return false;
        }

        // File.Open(path, FileMode.Open) defaults to FileAccess.ReadWrite; all other modes/accesses can mutate disk.
        return true;
    }

    private static bool IsWritableFileStreamCreation(
        ImmutableArray<IArgumentOperation> arguments,
        KnownFileWriteSymbols symbols)
    {
        var hasModeParam = false;
        int? modeValue = null;
        var hasAccessParam = false;
        int? accessValue = null;
        IArgumentOperation? optionsArg = null;

        foreach (var arg in arguments)
        {
            var paramType = arg.Parameter?.Type;
            if (symbols.FileModeSymbol is not null
                && SymbolEqualityComparer.Default.Equals(paramType, symbols.FileModeSymbol))
            {
                hasModeParam = true;
                if (arg.Value.ConstantValue is { HasValue: true, Value: int m })
                {
                    modeValue = m;
                }
            }
            else if (symbols.FileAccessSymbol is not null
                     && SymbolEqualityComparer.Default.Equals(paramType, symbols.FileAccessSymbol))
            {
                hasAccessParam = true;
                if (arg.Value.ConstantValue is { HasValue: true, Value: int a })
                {
                    accessValue = a;
                }
            }
            else if (symbols.FileStreamOptionsSymbol is not null
                     && SymbolEqualityComparer.Default.Equals(paramType, symbols.FileStreamOptionsSymbol))
            {
                optionsArg = arg;
            }
        }

        if (optionsArg is not null)
        {
            return IsWritableFileStreamOptions(optionsArg.Value);
        }

        if (!hasModeParam && hasAccessParam)
        {
            // new FileStream(SafeFileHandle, FileAccess[, ...]): read-only only when FileAccess.Read.
            return accessValue != FileAccessReadValue;
        }

        // new FileStream(path, FileMode.Open, FileAccess.Read[, ...]) is explicitly read-only.
        if (modeValue == FileModeOpenValue && hasAccessParam && accessValue == FileAccessReadValue)
        {
            return false;
        }

        // All other FileMode (Create/CreateNew/OpenOrCreate/Truncate/Append) or omitted FileAccess (ReadWrite) can mutate disk.
        return hasModeParam || hasAccessParam;
    }

    private static bool IsWritableFileStreamOptions(IOperation valueOperation)
    {
        var unwrapped = UnwrapConversions(valueOperation);
        if (unwrapped is not IObjectCreationOperation creation)
        {
            // Non-inline FileStreamOptions variables/parameters/calls cannot be proven read-only.
            return true;
        }

        if (creation.Initializer is null)
        {
            // Bare new FileStreamOptions() defaults to Mode = FileMode.Open and Access = FileAccess.Read.
            return false;
        }

        int? modeValue = null;
        int? accessValue = null;
        foreach (var init in creation.Initializer.Initializers)
        {
            if (init is not ISimpleAssignmentOperation { Target: IPropertyReferenceOperation propRef } assignment)
            {
                continue;
            }

            if (string.Equals(propRef.Property.Name, "Mode", StringComparison.Ordinal))
            {
                if (assignment.Value.ConstantValue is not { HasValue: true, Value: int enumVal })
                {
                    return true;
                }

                modeValue = enumVal;
            }
            else if (string.Equals(propRef.Property.Name, "Access", StringComparison.Ordinal))
            {
                if (assignment.Value.ConstantValue is not { HasValue: true, Value: int enumVal })
                {
                    return true;
                }

                accessValue = enumVal;
            }
        }

        // FileStreamOptions defaults to Mode = FileMode.Open, Access = FileAccess.Read.
        var effectiveMode = modeValue ?? FileModeOpenValue;
        var effectiveAccess = accessValue ?? FileAccessReadValue;
        return effectiveMode != FileModeOpenValue || effectiveAccess != FileAccessReadValue;
    }

    private static bool IsWritableGodotFileAccessOpen(
        ImmutableArray<IArgumentOperation> arguments,
        KnownFileWriteSymbols symbols)
    {
        if (symbols.GodotModeFlagsSymbol is null)
        {
            return false;
        }

        foreach (var arg in arguments)
        {
            if (!SymbolEqualityComparer.Default.Equals(arg.Parameter?.Type, symbols.GodotModeFlagsSymbol))
            {
                continue;
            }

            return IsWritableGodotModeFlags(arg.Value, symbols);
        }

        return false;
    }

    private static bool IsWritableGodotModeFlags(IOperation valueOperation, KnownFileWriteSymbols symbols)
    {
        var unwrapped = UnwrapConversions(valueOperation);
        if (unwrapped is IFieldReferenceOperation fieldRef
            && SymbolEqualityComparer.Default.Equals(fieldRef.Field.ContainingType, symbols.GodotModeFlagsSymbol))
        {
            return !string.Equals(fieldRef.Field.Name, "Read", StringComparison.Ordinal);
        }

        if (valueOperation.ConstantValue is { HasValue: true, Value: not null } constant
            && TryToInt64(constant.Value, out var numericValue))
        {
            return numericValue != symbols.GodotModeReadValue;
        }

        // Non-constant ModeFlags variables/parameters cannot be proven read-only.
        return true;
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

    /// <summary>
    ///     Resolves and caches file-write-related BCL and Godot type symbols once per compilation.
    /// </summary>
    private sealed class KnownFileWriteSymbols
    {
        private KnownFileWriteSymbols(Compilation compilation)
        {
            FileSymbol = compilation.GetTypeByMetadataName("System.IO.File");
            FileStreamSymbol = compilation.GetTypeByMetadataName("System.IO.FileStream");
            FileModeSymbol = compilation.GetTypeByMetadataName("System.IO.FileMode");
            FileAccessSymbol = compilation.GetTypeByMetadataName("System.IO.FileAccess");
            FileStreamOptionsSymbol = compilation.GetTypeByMetadataName("System.IO.FileStreamOptions");
            GodotFileAccessSymbol = compilation.GetTypeByMetadataName("Godot.FileAccess");
            GodotModeFlagsSymbol = compilation.GetTypeByMetadataName("Godot.FileAccess+ModeFlags");

            GodotModeReadValue = ReadEnumConstant(GodotModeFlagsSymbol, "Read", defaultValue: 1L);
        }

        /// <summary>Gets <c>System.IO.File</c>.</summary>
        public INamedTypeSymbol? FileSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.IO.FileStream</c>.</summary>
        public INamedTypeSymbol? FileStreamSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.IO.FileMode</c>.</summary>
        public INamedTypeSymbol? FileModeSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.IO.FileAccess</c>.</summary>
        public INamedTypeSymbol? FileAccessSymbol
        {
            get;
        }

        /// <summary>Gets <c>System.IO.FileStreamOptions</c>.</summary>
        public INamedTypeSymbol? FileStreamOptionsSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.FileAccess</c>.</summary>
        public INamedTypeSymbol? GodotFileAccessSymbol
        {
            get;
        }

        /// <summary>Gets <c>Godot.FileAccess.ModeFlags</c>.</summary>
        public INamedTypeSymbol? GodotModeFlagsSymbol
        {
            get;
        }

        /// <summary>Gets the numeric value of <c>Godot.FileAccess.ModeFlags.Read</c>.</summary>
        public long GodotModeReadValue
        {
            get;
        }

        /// <summary>Gets a value indicating whether any tracked file-write type was resolved.</summary>
        public bool HasAny =>
            FileSymbol is not null
            || FileStreamSymbol is not null
            || GodotFileAccessSymbol is not null;

        /// <summary>Resolves all tracked file-write symbols for a compilation.</summary>
        /// <param name="compilation">The active compilation.</param>
        /// <returns>The resolved symbol container.</returns>
        public static KnownFileWriteSymbols Create(Compilation compilation) => new(compilation);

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
    }
}
