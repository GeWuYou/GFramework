// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.SourceGenerators.Cqrs;

/// <summary>
///     承载 CQRS 处理器符号识别与元数据命名辅助检查逻辑。
/// </summary>
public sealed partial class CqrsHandlerRegistryGenerator
{
    private static bool IsConcreteHandlerType(INamedTypeSymbol type)
    {
        return type.TypeKind is TypeKind.Class or TypeKind.Struct &&
               !type.IsAbstract &&
               !ContainsGenericParameters(type);
    }

    private static bool ContainsGenericParameters(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.TypeParameters.Length > 0)
                return true;
        }

        return false;
    }

    private static bool IsSupportedHandlerInterface(INamedTypeSymbol interfaceType)
    {
        if (!interfaceType.IsGenericType)
            return false;

        var original = interfaceType.OriginalDefinition;
        if (original.ContainingType is not null)
            return false;

        var arity = original.Arity;
        if (!((arity == 2 &&
               (string.Equals(original.Name, "IRequestHandler", StringComparison.Ordinal) ||
                string.Equals(original.Name, "IStreamRequestHandler", StringComparison.Ordinal))) ||
              (arity == 1 &&
               string.Equals(original.Name, "INotificationHandler", StringComparison.Ordinal))))
        {
            return false;
        }

        return IsCqrsContractsNamespace(original.ContainingNamespace);
    }

    private static bool IsCqrsContractsNamespace(INamespaceSymbol? ns)
    {
        return ns is
        {
            Name: "Cqrs",
            ContainingNamespace:
            {
                Name: "Abstractions",
                ContainingNamespace:
                {
                    Name: "Cqrs",
                    ContainingNamespace:
                    {
                        Name: "GFramework",
                        ContainingNamespace.IsGlobalNamespace: true,
                    },
                },
            },
        };
    }

    private static string GetReflectionTypeMetadataName(INamedTypeSymbol type)
    {
        var nestedTypes = new Stack<string>();
        for (var current = type; current is not null; current = current.ContainingType)
        {
            nestedTypes.Push(current.MetadataName);
        }

        var builder = new StringBuilder();
        if (!type.ContainingNamespace.IsGlobalNamespace)
        {
            builder.Append(type.ContainingNamespace.ToDisplayString());
            builder.Append('.');
        }

        var isFirstType = true;
        while (nestedTypes.Count > 0)
        {
            if (!isFirstType)
                builder.Append('+');

            builder.Append(nestedTypes.Pop());
            isFirstType = false;
        }

        return builder.ToString();
    }

    private static string GetTypeSortKey(ITypeSymbol type)
    {
        return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static string GetLogDisplayName(ITypeSymbol type)
    {
        return GetTypeSortKey(type).Replace("global::", string.Empty);
    }

    private static bool CanReferenceFromGeneratedRegistry(Compilation compilation, ITypeSymbol type)
    {
        // Roslyn error symbols stringify to unresolved type names; emitting them via typeof(...) would turn
        // an existing user-code error into a second generator-produced compile error instead of reporting GF_Cqrs_001.
        if (type.TypeKind is TypeKind.Error or TypeKind.Dynamic)
            return false;

        switch (type)
        {
            case IArrayTypeSymbol arrayType:
                return CanReferenceFromGeneratedRegistry(compilation, arrayType.ElementType);
            case INamedTypeSymbol namedType:
                if (!compilation.IsSymbolAccessibleWithin(namedType, compilation.Assembly, throughType: null))
                    return false;

                foreach (var typeArgument in namedType.TypeArguments)
                {
                    if (!CanReferenceFromGeneratedRegistry(compilation, typeArgument))
                        return false;
                }

                return true;
            case IPointerTypeSymbol:
            case IFunctionPointerTypeSymbol:
                return false;
            case ITypeParameterSymbol:
                return false;
            default:
                return true;
        }
    }
}
