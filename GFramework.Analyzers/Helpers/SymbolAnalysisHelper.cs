// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Helpers;

/// <summary>
///     Provides reusable Roslyn symbol and operation inspection utilities for architecture and lifecycle analyzers.
/// </summary>
internal static class SymbolAnalysisHelper
{
    /// <summary>
    ///     Returns the full dot-separated namespace name, or <see cref="string.Empty" /> for the global namespace.
    /// </summary>
    /// <param name="namespaceSymbol">The namespace symbol to format.</param>
    /// <returns>The full namespace string.</returns>
    public static string GetFullNamespace(INamespaceSymbol? namespaceSymbol)
    {
        if (namespaceSymbol is null || namespaceSymbol.IsGlobalNamespace)
        {
            return string.Empty;
        }

        return namespaceSymbol.ToDisplayString();
    }

    /// <summary>
    ///     Determines whether <paramref name="type" /> equals, derives from, or implements <paramref name="target" />.
    /// </summary>
    /// <param name="type">The candidate type symbol.</param>
    /// <param name="target">The base class or interface metadata symbol.</param>
    /// <returns><see langword="true" /> if <paramref name="type" /> is assignable to <paramref name="target" />.</returns>
    public static bool DerivesFromOrImplements(ITypeSymbol? type, INamedTypeSymbol? target)
    {
        if (type is null || target is null)
        {
            return false;
        }

        if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, target))
        {
            return true;
        }

        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, target))
            {
                return true;
            }
        }

        foreach (var iface in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(iface.OriginalDefinition, target))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Determines whether <paramref name="method" /> is or implements <paramref name="methodName" /> on
    ///     <paramref name="interfaceType" />.
    /// </summary>
    /// <param name="method">The invoked method symbol.</param>
    /// <param name="interfaceType">The target interface metadata symbol.</param>
    /// <param name="methodName">The expected interface method name.</param>
    /// <returns><see langword="true" /> when the method matches the interface contract.</returns>
    public static bool ImplementsInterfaceMethod(
        IMethodSymbol method,
        INamedTypeSymbol? interfaceType,
        string methodName)
    {
        if (interfaceType is null)
        {
            return false;
        }

        var original = method.OriginalDefinition;
        if (string.Equals(original.Name, methodName, StringComparison.Ordinal)
            && SymbolEqualityComparer.Default.Equals(original.ContainingType?.OriginalDefinition, interfaceType))
        {
            return true;
        }

        var containingType = original.ContainingType;
        if (containingType is null || !DerivesFromOrImplements(containingType, interfaceType))
        {
            return false;
        }

        foreach (var member in interfaceType.GetMembers(methodName))
        {
            if (member is not IMethodSymbol interfaceMethod)
            {
                continue;
            }

            foreach (var implemented in containingType.AllInterfaces)
            {
                if (!SymbolEqualityComparer.Default.Equals(implemented.OriginalDefinition, interfaceType))
                {
                    continue;
                }

                foreach (var constructedMember in implemented.GetMembers(interfaceMethod.Name))
                {
                    var implementation = containingType.FindImplementationForInterfaceMember(constructedMember);
                    if (implementation is not null
                        && SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, original))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    ///     Determines whether <paramref name="property" /> is or implements <paramref name="propertyName" /> on
    ///     <paramref name="interfaceType" />.
    /// </summary>
    /// <param name="property">The referenced property symbol.</param>
    /// <param name="interfaceType">The target interface metadata symbol.</param>
    /// <param name="propertyName">The expected interface property name.</param>
    /// <returns><see langword="true" /> when the property matches the interface contract.</returns>
    public static bool ImplementsInterfaceProperty(
        IPropertySymbol property,
        INamedTypeSymbol? interfaceType,
        string propertyName)
    {
        if (interfaceType is null)
        {
            return false;
        }

        var original = property.OriginalDefinition;
        if (string.Equals(original.Name, propertyName, StringComparison.Ordinal)
            && SymbolEqualityComparer.Default.Equals(original.ContainingType?.OriginalDefinition, interfaceType))
        {
            return true;
        }

        var containingType = original.ContainingType;
        if (containingType is null || !DerivesFromOrImplements(containingType, interfaceType))
        {
            return false;
        }

        foreach (var implemented in containingType.AllInterfaces)
        {
            if (!SymbolEqualityComparer.Default.Equals(implemented.OriginalDefinition, interfaceType))
            {
                continue;
            }

            foreach (var member in implemented.GetMembers(propertyName))
            {
                var implementation = containingType.FindImplementationForInterfaceMember(member);
                if (implementation is not null
                    && SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, original))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    ///     Unwraps conversions, <see langword="await" /> expressions, conditional accesses, and <c>ConfigureAwait(...)</c>
    ///     calls to locate the underlying invocation operation, if any.
    /// </summary>
    /// <param name="operation">The operation to unwrap.</param>
    /// <returns>The underlying <see cref="IInvocationOperation" />, or <see langword="null" />.</returns>
    public static IInvocationOperation? UnwrapToInvocation(IOperation? operation)
    {
        var current = operation;
        while (current is not null)
        {
            if (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
                continue;
            }

            if (current is IAwaitOperation awaitOperation)
            {
                current = awaitOperation.Operation;
                continue;
            }

            if (current is IConditionalAccessOperation conditionalAccess)
            {
                current = conditionalAccess.WhenNotNull;
                continue;
            }

            if (current is IConditionalAccessInstanceOperation conditionalInstance)
            {
                current = TryGetConditionalAccessReceiver(conditionalInstance);
                continue;
            }

            if (current is IInvocationOperation invocation)
            {
                if (string.Equals(invocation.TargetMethod.Name, "ConfigureAwait", StringComparison.Ordinal)
                    && invocation.Instance is not null)
                {
                    current = invocation.Instance;
                    continue;
                }

                return invocation;
            }

            return null;
        }

        return null;
    }

    private static IOperation? TryGetConditionalAccessReceiver(IConditionalAccessInstanceOperation instance)
    {
        IOperation child = instance;
        for (var parent = instance.Parent; parent is not null; child = parent, parent = parent.Parent)
        {
            if (parent is IConditionalAccessOperation conditionalAccess
                && !ReferenceEquals(child, conditionalAccess.Operation))
            {
                return conditionalAccess.Operation;
            }
        }

        return null;
    }

    /// <summary>
    ///     Recursively collects all non-global containing namespaces referenced by <paramref name="type" />
    ///     and its generic type arguments, array elements, or pointer targets.
    /// </summary>
    /// <param name="type">The root type symbol.</param>
    /// <param name="namespaces">Destination set receiving discovered namespace names.</param>
    public static void CollectTypeNamespaces(ITypeSymbol? type, HashSet<string> namespaces)
    {
        if (type is null)
        {
            return;
        }

        var visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        CollectTypeNamespacesCore(type, namespaces, visited);
    }

    private static void CollectTypeNamespacesCore(
        ITypeSymbol? type,
        HashSet<string> namespaces,
        HashSet<ITypeSymbol> visited)
    {
        if (type is null || !visited.Add(type))
        {
            return;
        }

        var ns = GetFullNamespace(type.ContainingNamespace);
        if (ns.Length > 0)
        {
            namespaces.Add(ns);
        }

        if (type is INamedTypeSymbol namedType)
        {
            foreach (var argument in namedType.TypeArguments)
            {
                CollectTypeNamespacesCore(argument, namespaces, visited);
            }
        }
        else if (type is IArrayTypeSymbol arrayType)
        {
            CollectTypeNamespacesCore(arrayType.ElementType, namespaces, visited);
        }
        else if (type is IPointerTypeSymbol pointerType)
        {
            CollectTypeNamespacesCore(pointerType.PointedAtType, namespaces, visited);
        }
        else if (type is IFunctionPointerTypeSymbol functionPointer)
        {
            CollectTypeNamespacesCore(functionPointer.Signature.ReturnType, namespaces, visited);
            foreach (var parameter in functionPointer.Signature.Parameters)
            {
                CollectTypeNamespacesCore(parameter.Type, namespaces, visited);
            }
        }
    }
}
