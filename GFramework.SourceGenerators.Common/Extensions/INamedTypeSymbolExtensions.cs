// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Globalization;
using GFramework.SourceGenerators.Common.Incremental;
using GFramework.SourceGenerators.Common.Info;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GFramework.SourceGenerators.Common.Extensions;

/// <summary>
///     提供 <see cref="INamedTypeSymbol" /> 类型的扩展方法。
/// </summary>
public static class INamedTypeSymbolExtensions
{
    /// <summary>
    ///     根据类型种类与记录标记解析对应的 C# 类型声明关键字。
    /// </summary>
    /// <param name="symbol">要解析类型的命名类型符号。</param>
    /// <returns>对应的类型关键字，例如 <c>"class"</c>、<c>"struct"</c>、<c>"record"</c>、<c>"record struct"</c> 或 <c>"interface"</c>。</returns>
    public static string ResolveTypeKind(this INamedTypeSymbol symbol)
    {
        if (symbol.IsRecord)
        {
            return symbol.TypeKind == TypeKind.Struct ? "record struct" : "record";
        }

        return symbol.TypeKind switch
        {
            TypeKind.Struct => "struct",
            TypeKind.Interface => "interface",
            _ => "class",
        };
    }

    /// <summary>
    ///     解析带 <see langword="partial" /> 修饰符的类型声明关键字（如 <c>"partial class"</c>、<c>"partial record"</c>、<c>"partial record struct"</c>）。
    /// </summary>
    /// <param name="symbol">要解析类型的命名类型符号。</param>
    /// <returns>带 <see langword="partial" /> 前缀的类型声明关键字。</returns>
    public static string ResolvePartialDeclarationKeyword(this INamedTypeSymbol symbol)
    {
        return "partial " + symbol.ResolveTypeKind();
    }

    /// <summary>
    ///     获取带泛型类型参数列表的类型声明名称（如 <c>MyType&lt;TKey, TValue&gt;</c>）。
    /// </summary>
    /// <param name="symbol">命名类型符号。</param>
    /// <returns>包含泛型参数的类型声明名；非泛型类型直接返回简单名称。</returns>
    public static string GetTypeDeclarationName(this INamedTypeSymbol symbol)
    {
        if (symbol.TypeParameters.Length == 0)
        {
            return symbol.Name;
        }

        return $"{symbol.Name}<{string.Join(", ", symbol.TypeParameters.Select(static parameter => parameter.Name))}>";
    }

    /// <summary>
    ///     解析泛型信息，包括泛型参数和完全限定约束条件。
    /// </summary>
    /// <param name="symbol">要解析泛型信息的命名类型符号。</param>
    /// <returns>包含泛型参数和约束条件的 <see cref="GenericInfo" /> 对象。</returns>
    public static GenericInfo ResolveGenerics(this INamedTypeSymbol symbol)
    {
        if (symbol.TypeParameters.Length == 0)
        {
            return new GenericInfo(string.Empty, []);
        }

        var parameters =
            "<" + string.Join(", ", symbol.TypeParameters.Select(static tp => tp.Name)) + ">";

        var constraints = symbol.TypeParameters
            .Select(static tp => BuildConstraint(tp, indent: string.Empty))
            .Where(static c => c is not null)
            .Cast<string>()
            .ToList();

        return new GenericInfo(parameters, constraints);
    }

    /// <summary>
    ///     提取可直接缓存于增量模型中的泛型约束行集合，每个约束类型均使用 <c>global::</c> 完全限定名。
    /// </summary>
    /// <param name="symbol">命名类型符号。</param>
    /// <param name="indent">每条 <c>where</c> 子句前的前导缩进字符串。</param>
    /// <returns>值相等的约束行数组。</returns>
    public static EquatableArray<string> ResolveGenericConstraints(
        this INamedTypeSymbol symbol,
        string indent = "")
    {
        if (symbol.TypeParameters.Length == 0)
        {
            return EquatableArray<string>.Empty;
        }

        ImmutableArray<string>.Builder? lines = null;
        foreach (var typeParameter in symbol.TypeParameters)
        {
            var clause = BuildConstraint(typeParameter, indent);
            if (clause is null)
            {
                continue;
            }

            lines ??= ImmutableArray.CreateBuilder<string>();
            lines.Add(clause);
        }

        return lines is null
            ? EquatableArray<string>.Empty
            : new EquatableArray<string>(lines.ToImmutable());
    }

    /// <summary>
    ///     构建单个类型参数的完全限定约束条件字符串。
    /// </summary>
    /// <param name="tp">类型参数符号。</param>
    /// <param name="indent">约束行前导缩进。</param>
    /// <returns>约束条件的字符串表示，如果没有约束则返回 <see langword="null" />。</returns>
    private static string? BuildConstraint(ITypeParameterSymbol tp, string indent)
    {
        var parts = new List<string>();

        if (tp.HasReferenceTypeConstraint)
        {
            parts.Add(
                tp.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated
                    ? "class?"
                    : "class");
        }

        if (tp.HasNotNullConstraint)
        {
            parts.Add("notnull");
        }

        // unmanaged 已隐含值类型约束，在 C# 语法中必须替代 struct 输出。
        if (tp.HasUnmanagedTypeConstraint)
        {
            parts.Add("unmanaged");
        }
        else if (tp.HasValueTypeConstraint)
        {
            parts.Add("struct");
        }

        foreach (var constraintType in tp.ConstraintTypes)
        {
            parts.Add(constraintType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        }

        if (tp.HasConstructorConstraint)
        {
            parts.Add("new()");
        }

        return parts.Count == 0
            ? null
            : $"{indent}where {tp.Name} : {string.Join(", ", parts)}";
    }

    /// <summary>
    ///     判断类型的所有语法声明（包括 <see langword="class" />、<see langword="struct" />、<see langword="record" />、<c>record struct</c> 与 <see langword="interface" />）是否均带有 <see langword="partial" /> 关键字。
    /// </summary>
    /// <param name="symbol">要检查的命名类型符号。</param>
    /// <returns>如果所有声明均为 <see langword="partial" />，则返回 <see langword="true" />。</returns>
    public static bool AreAllDeclarationsPartial(this INamedTypeSymbol symbol)
    {
        foreach (var reference in symbol.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is not TypeDeclarationSyntax declaration)
            {
                continue;
            }

            var hasPartial = false;
            foreach (var modifier in declaration.Modifiers)
            {
                if (modifier.IsKind(SyntaxKind.PartialKeyword))
                {
                    hasPartial = true;
                    break;
                }
            }

            if (!hasPartial)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     判断类型及其全部外层包含类型是否均为公开可访问（<see cref="Accessibility.Public" /> 且非 <c>file</c> 局部类型）。
    /// </summary>
    /// <param name="symbol">要检查的命名类型符号。</param>
    /// <returns>当类型链全程公开可访问时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public static bool IsPubliclyAccessible(this INamedTypeSymbol symbol)
    {
        for (var current = symbol; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public || current.IsFileLocal)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     构建包含完整命名空间、外层嵌套类型链与 CLR 泛型元数（<c>`N</c>）的稳定生成文件 HintName，
    ///     确保不同命名空间、不同外层容器、点/下划线边界差异与泛型重载类型绝不发生 HintName 冲突。
    /// </summary>
    /// <param name="symbol">目标命名类型符号。</param>
    /// <param name="suffix">不带前导点号的生成文件后缀（例如 <c>"Priority.g.cs"</c> 或 <c>"GetNode.g.cs"</c>）。</param>
    /// <returns>稳定且唯一的 Roslyn HintName。</returns>
    public static string GetStableHintName(this INamedTypeSymbol symbol, string suffix)
    {
        var typeSegments = new Stack<string>();
        for (var current = symbol; current is not null; current = current.ContainingType)
        {
            var segment = current.Arity > 0
                ? $"{current.Name}`{current.Arity.ToString(CultureInfo.InvariantCulture)}"
                : current.Name;
            typeSegments.Push(segment);
        }

        var ns = symbol.GetNamespace();
        var typeChain = string.Join(".", typeSegments);
        var prefix = string.IsNullOrEmpty(ns) ? typeChain : $"{ns}.{typeChain}";
        return string.IsNullOrEmpty(suffix) ? prefix : $"{prefix}.{suffix}";
    }

    /// <summary>
    ///     获取命名类型符号的完整类名（包括嵌套类型名称）。
    /// </summary>
    /// <param name="symbol">要获取完整类名的命名类型符号。</param>
    /// <returns>完整的类名，格式为 <c>"外层类名.内层类名.当前类名"</c>。</returns>
    public static string GetFullClassName(this INamedTypeSymbol symbol)
    {
        var names = new Stack<string>();
        var current = symbol;

        while (current is not null)
        {
            names.Push(current.Name);
            current = current.ContainingType;
        }

        return string.Join(".", names);
    }

    /// <summary>
    ///     获取命名类型符号的命名空间名称。
    /// </summary>
    /// <param name="symbol">要获取命名空间的命名类型符号。</param>
    /// <returns>命名空间名称，如果是全局命名空间则返回 <see langword="null" />。</returns>
    public static string? GetNamespace(this INamedTypeSymbol symbol)
    {
        return symbol.ContainingNamespace.IsGlobalNamespace
            ? null
            : symbol.ContainingNamespace.ToDisplayString();
    }
}
