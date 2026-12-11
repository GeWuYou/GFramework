// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Cqrs.SourceGenerators.Cqrs;

/// <summary>
///     承载 CQRS 处理器反射回退发射策略分析与符号辅助检查逻辑。
/// </summary>
public sealed partial class CqrsHandlerRegistryGenerator
{
    /// <summary>
    ///     选择本轮生成应采用的 fallback 元数据发射策略。
    /// </summary>
    /// <remarks>
    ///     当所有 fallback handlers 都能被生成代码直接引用，且 runtime 暴露了 <c>params Type[]</c> 重载时，
    ///     优先输出单个直接 <see cref="Type" /> 元数据特性；当 runtime 同时支持多个特性实例时，
    ///     mixed 场景会拆分成“直接 <see cref="Type" /> + 字符串类型名”两类特性；其余场景统一回退到字符串元数据。
    /// </remarks>
    private static ReflectionFallbackEmissionSpec CreateReflectionFallbackEmissionSpec(
        GenerationEnvironment generationEnvironment,
        IReadOnlyList<ImplementationRegistrationSpec> registrations)
    {
        var fallbackCandidates = CollectFallbackCandidates(registrations);
        if (fallbackCandidates.Count == 0)
            return new ReflectionFallbackEmissionSpec([]);

        var fallbackHandlerTypeMetadataNames = GetSortedFallbackMetadataNames(fallbackCandidates);
        var fallbackHandlerTypeDisplayNames = GetSortedDirectFallbackDisplayNames(fallbackCandidates);

        if (TryCreateDirectFallbackEmission(
                generationEnvironment,
                fallbackHandlerTypeDisplayNames,
                fallbackHandlerTypeMetadataNames,
                out var directFallbackEmission))
        {
            return directFallbackEmission;
        }

        if (TryCreateMixedFallbackEmission(
                generationEnvironment,
                fallbackCandidates,
                fallbackHandlerTypeDisplayNames,
                out var mixedFallbackEmission))
        {
            return mixedFallbackEmission;
        }

        return CreateNamedFallbackEmission(fallbackHandlerTypeMetadataNames);
    }

    /// <summary>
    ///     收集本轮所有 fallback handlers 的稳定元数据名和可选直接引用显示名。
    /// </summary>
    private static Dictionary<string, string?> CollectFallbackCandidates(
        IReadOnlyList<ImplementationRegistrationSpec> registrations)
    {
        var fallbackCandidates = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var registration in registrations)
        {
            if (string.IsNullOrWhiteSpace(registration.ReflectionFallbackHandlerTypeMetadataName))
                continue;

            fallbackCandidates[registration.ReflectionFallbackHandlerTypeMetadataName!] =
                registration.ReflectionFallbackHandlerTypeDisplayName;
        }

        return fallbackCandidates;
    }

    /// <summary>
    ///     获取按稳定顺序排列的 fallback handler 元数据名称集合。
    /// </summary>
    private static ImmutableArray<string> GetSortedFallbackMetadataNames(
        IReadOnlyDictionary<string, string?> fallbackCandidates)
    {
        return [.. fallbackCandidates.Keys.OrderBy(static metadataName => metadataName, StringComparer.Ordinal)];
    }

    /// <summary>
    ///     获取按稳定顺序排列的可直接引用 fallback handler 显示名集合。
    /// </summary>
    private static ImmutableArray<string> GetSortedDirectFallbackDisplayNames(
        IReadOnlyDictionary<string, string?> fallbackCandidates)
    {
        return [.. fallbackCandidates.Values
            .Where(static typeDisplayName => !string.IsNullOrWhiteSpace(typeDisplayName))
            .Cast<string>()
            .OrderBy(static typeDisplayName => typeDisplayName, StringComparer.Ordinal)];
    }

    /// <summary>
    ///     当全部 fallback handlers 都可直接引用时，尝试创建直接 <see cref="Type" /> 元数据发射策略。
    /// </summary>
    private static bool TryCreateDirectFallbackEmission(
        GenerationEnvironment generationEnvironment,
        ImmutableArray<string> fallbackHandlerTypeDisplayNames,
        ImmutableArray<string> fallbackHandlerTypeMetadataNames,
        out ReflectionFallbackEmissionSpec emission)
    {
        if (generationEnvironment.SupportsDirectReflectionFallbackTypes &&
            fallbackHandlerTypeDisplayNames.Length == fallbackHandlerTypeMetadataNames.Length)
        {
            emission = new ReflectionFallbackEmissionSpec(
                [
                    new ReflectionFallbackAttributeEmissionSpec(
                        EmitDirectTypeReferences: true,
                        fallbackHandlerTypeDisplayNames),
                ]);
            return true;
        }

        emission = default;
        return false;
    }

    /// <summary>
    ///     当 runtime 允许多个 fallback 特性实例时，尝试为 mixed 场景拆分直接 <see cref="Type" /> 与字符串元数据。
    /// </summary>
    private static bool TryCreateMixedFallbackEmission(
        GenerationEnvironment generationEnvironment,
        IReadOnlyDictionary<string, string?> fallbackCandidates,
        ImmutableArray<string> fallbackHandlerTypeDisplayNames,
        out ReflectionFallbackEmissionSpec emission)
    {
        if (!generationEnvironment.SupportsDirectReflectionFallbackTypes ||
            !generationEnvironment.SupportsNamedReflectionFallbackTypes ||
            !generationEnvironment.SupportsMultipleReflectionFallbackAttributes ||
            fallbackHandlerTypeDisplayNames.Length == 0)
        {
            emission = default;
            return false;
        }

        var namedOnlyFallbackMetadataNames = fallbackCandidates
            .Where(static pair => string.IsNullOrWhiteSpace(pair.Value))
            .Select(static pair => pair.Key)
            .OrderBy(static metadataName => metadataName, StringComparer.Ordinal)
            .ToImmutableArray();

        if (namedOnlyFallbackMetadataNames.Length == 0)
        {
            emission = default;
            return false;
        }

        emission = new ReflectionFallbackEmissionSpec(
            [
                new ReflectionFallbackAttributeEmissionSpec(
                    EmitDirectTypeReferences: true,
                    fallbackHandlerTypeDisplayNames),
                new ReflectionFallbackAttributeEmissionSpec(
                    EmitDirectTypeReferences: false,
                    namedOnlyFallbackMetadataNames),
            ]);
        return true;
    }

    /// <summary>
    ///     创建统一的字符串 fallback 元数据发射策略。
    /// </summary>
    private static ReflectionFallbackEmissionSpec CreateNamedFallbackEmission(
        ImmutableArray<string> fallbackHandlerTypeMetadataNames)
    {
        return new ReflectionFallbackEmissionSpec(
            [
                new ReflectionFallbackAttributeEmissionSpec(
                    EmitDirectTypeReferences: false,
                    fallbackHandlerTypeMetadataNames),
            ]);
    }

    /// <summary>
    ///     判断目标特性是否暴露了指定元素类型的 <c>params T[]</c> 构造函数。
    /// </summary>
    private static bool HasParamsArrayConstructor(INamedTypeSymbol attributeType, ITypeSymbol elementType)
    {
        foreach (var constructor in attributeType.InstanceConstructors)
        {
            if (constructor.Parameters.Length != 1)
                continue;

            var parameter = constructor.Parameters[0];
            if (!parameter.IsParams)
                continue;

            if (parameter.Type is IArrayTypeSymbol { Rank: 1 } arrayType &&
                SymbolEqualityComparer.Default.Equals(arrayType.ElementType, elementType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     判断目标特性的 <see cref="AttributeUsageAttribute" /> 是否允许在同一程序集上声明多个实例。
    /// </summary>
    private static bool SupportsMultipleAttributeInstances(INamedTypeSymbol attributeType)
    {
        foreach (var attribute in attributeType.GetAttributes())
        {
            if (!string.Equals(
                    attribute.AttributeClass?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    "global::System.AttributeUsageAttribute",
                    StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var namedArgument in attribute.NamedArguments)
            {
                if (string.Equals(namedArgument.Key, "AllowMultiple", StringComparison.Ordinal) &&
                    namedArgument.Value.Value is bool allowMultiple)
                {
                    return allowMultiple;
                }
            }

            return false;
        }

        return false;
    }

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
}
