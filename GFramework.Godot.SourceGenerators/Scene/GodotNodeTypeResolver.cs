// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     按需解析 <c>.tscn</c> 场景中实际引用到的 <c>Godot.Node</c> 派生类型名与继承链，
///     避免增量生成器在每次按键触发 <see cref="Compilation" /> 更新时全量扫描整个 <c>Godot</c> 命名空间。
/// </summary>
/// <remarks>
///     线程安全与缓存生命周期说明：
///     <see cref="EngineNameMapCache" /> 以引用程序集 <see cref="IAssemblySymbol" /> 为弱键，
///     仅缓存纯不可变字符串映射（<see cref="ImmutableDictionary{TKey, TValue}" />），不持有任何符号引用，
///     随引用程序集卸载自动回收；对于当前源程序集内定义的 stub 类型则直接按需查询而不写入跨编译缓存。
/// </remarks>
internal static class GodotNodeTypeResolver
{
    private static readonly ConditionalWeakTable<IAssemblySymbol, ImmutableDictionary<string, string>>
        EngineNameMapCache = new();

    /// <summary>
    ///     收集场景集合中实际出现的所有去重、排序后的 Godot 引擎节点类型名。
    /// </summary>
    /// <param name="scenes">已解析的 <c>.tscn</c> 场景列表。</param>
    /// <returns>纯值相等的引擎类型名集合；无场景或无内置类型引用时返回空集合。</returns>
    public static EquatableArray<string> CollectReferencedGodotTypeNames(EquatableArray<TscnSceneModel> scenes)
    {
        if (scenes.IsDefaultOrEmpty)
        {
            return EquatableArray<string>.Empty;
        }

        var uniqueNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var scene in scenes)
        {
            if (!string.IsNullOrEmpty(scene.RootGodotType))
            {
                uniqueNames.Add(scene.RootGodotType);
            }

            foreach (var node in scene.Nodes)
            {
                if (!string.IsNullOrEmpty(node.GodotType))
                {
                    uniqueNames.Add(node.GodotType);
                }
            }
        }

        if (uniqueNames.Count == 0)
        {
            return EquatableArray<string>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<string>(uniqueNames.Count);
        foreach (var name in uniqueNames)
        {
            builder.Add(name);
        }

        builder.Sort(StringComparer.Ordinal);
        return new EquatableArray<string>(builder.ToImmutable());
    }

    /// <summary>
    ///     仅为 <paramref name="referencedTypeNames" /> 解析 <c>.tscn</c> 引擎类名到 C# <c>Godot.*</c> 类名的映射。
    /// </summary>
    /// <param name="compilation">当前编译上下文。</param>
    /// <param name="referencedTypeNames">场景中实际引用的 Godot 引擎类型名。</param>
    /// <returns>按引擎类名排序的纯值相等映射表。</returns>
    public static EquatableArray<GodotTypeMapping> ResolveGodotTypeMappings(
        Compilation compilation,
        EquatableArray<string> referencedTypeNames)
    {
        if (referencedTypeNames.IsDefaultOrEmpty)
        {
            return EquatableArray<GodotTypeMapping>.Empty;
        }

        var nodeType = compilation.GetTypeByMetadataName("Godot.Node");
        if (nodeType is null)
        {
            return EquatableArray<GodotTypeMapping>.Empty;
        }

        ImmutableDictionary<string, string>? engineNameMap = null;
        var mappings = ImmutableArray.CreateBuilder<GodotTypeMapping>(referencedTypeNames.Length);

        foreach (var tscnTypeName in referencedTypeNames)
        {
            var resolved = ResolveGodotNodeSymbol(compilation, nodeType, tscnTypeName, ref engineNameMap);
            if (resolved is not null)
            {
                mappings.Add(new GodotTypeMapping(tscnTypeName, resolved.Name));
            }
        }

        mappings.Sort(static (a, b) => StringComparer.Ordinal.Compare(a.TscnTypeName, b.TscnTypeName));
        return new EquatableArray<GodotTypeMapping>(mappings.ToImmutable());
    }

    /// <summary>
    ///     仅为 <paramref name="referencedTypeNames" /> 解析 <c>.tscn</c> 节点类型对应的基类简单名继承链，
    ///     供 <c>[GetNode]</c> 校验字段类型兼容性。
    /// </summary>
    /// <param name="compilation">当前编译上下文。</param>
    /// <param name="referencedTypeNames">场景中实际引用的 Godot 引擎类型名。</param>
    /// <returns>按引擎类名排序的纯值相等继承链表。</returns>
    public static EquatableArray<GodotTypeHierarchyEntry> ResolveGodotTypeHierarchy(
        Compilation compilation,
        EquatableArray<string> referencedTypeNames)
    {
        if (referencedTypeNames.IsDefaultOrEmpty)
        {
            return EquatableArray<GodotTypeHierarchyEntry>.Empty;
        }

        var nodeType = compilation.GetTypeByMetadataName("Godot.Node");
        if (nodeType is null)
        {
            return EquatableArray<GodotTypeHierarchyEntry>.Empty;
        }

        ImmutableDictionary<string, string>? engineNameMap = null;
        var entries = ImmutableArray.CreateBuilder<GodotTypeHierarchyEntry>(referencedTypeNames.Length);

        foreach (var tscnTypeName in referencedTypeNames)
        {
            var resolved = ResolveGodotNodeSymbol(compilation, nodeType, tscnTypeName, ref engineNameMap);
            if (resolved is not null)
            {
                entries.Add(new GodotTypeHierarchyEntry(
                    tscnTypeName,
                    resolved.Name,
                    ExtractBaseTypeSimpleNames(resolved)));
            }
        }

        entries.Sort(static (a, b) => StringComparer.Ordinal.Compare(a.TypeName, b.TypeName));
        return new EquatableArray<GodotTypeHierarchyEntry>(entries.ToImmutable());
    }

    /// <summary>
    ///     提取类型符号沿基类链向上直到根类型的简单名序列。
    /// </summary>
    /// <param name="symbol">待提取继承链的类型符号。</param>
    /// <returns>纯值相等的基类简单名数组。</returns>
    public static EquatableArray<string> ExtractBaseTypeSimpleNames(INamedTypeSymbol? symbol)
    {
        var builder = ImmutableArray.CreateBuilder<string>();
        var current = symbol;
        while (current is not null)
        {
            builder.Add(current.Name);
            current = current.BaseType;
        }

        return new EquatableArray<string>(builder.ToImmutable());
    }

    private static INamedTypeSymbol? ResolveGodotNodeSymbol(
        Compilation compilation,
        INamedTypeSymbol nodeType,
        string tscnTypeName,
        ref ImmutableDictionary<string, string>? engineNameMap)
    {
        var direct = compilation.GetTypeByMetadataName("Godot." + tscnTypeName);
        if (direct is { TypeKind: TypeKind.Class } && direct.IsAssignableTo(nodeType))
        {
            return direct;
        }

        // 仅在直接元数据查找未命中时（例如 GPUParticles2D -> GpuParticles2D 的 [GodotClassName] 差异）
        // 延迟构建或复用按程序集缓存的引擎名反向映射表。
        engineNameMap ??= GetOrBuildEngineNameMap(compilation, nodeType);
        if (!engineNameMap.TryGetValue(tscnTypeName, out var csharpName))
        {
            return null;
        }

        var mapped = compilation.GetTypeByMetadataName("Godot." + csharpName);
        return mapped is { TypeKind: TypeKind.Class } && mapped.IsAssignableTo(nodeType) ? mapped : null;
    }

    private static ImmutableDictionary<string, string> GetOrBuildEngineNameMap(
        Compilation compilation,
        INamedTypeSymbol nodeType)
    {
        var containingAssembly = nodeType.ContainingAssembly;
        if (containingAssembly is not null
            && !SymbolEqualityComparer.Default.Equals(containingAssembly, compilation.Assembly))
        {
            return EngineNameMapCache.GetValue(
                containingAssembly,
                assembly => BuildEngineNameMapForAssembly(assembly, compilation, nodeType));
        }

        return BuildEngineNameMapForNamespace(compilation.GlobalNamespace, compilation, nodeType);
    }

    private static ImmutableDictionary<string, string> BuildEngineNameMapForAssembly(
        IAssemblySymbol assembly,
        Compilation compilation,
        INamedTypeSymbol nodeType)
    {
        return BuildEngineNameMapForNamespace(assembly.GlobalNamespace, compilation, nodeType);
    }

    private static ImmutableDictionary<string, string> BuildEngineNameMapForNamespace(
        INamespaceSymbol rootNamespace,
        Compilation compilation,
        INamedTypeSymbol nodeType)
    {
        var godotNs = rootNamespace
            .GetNamespaceMembers()
            .FirstOrDefault(static ns => string.Equals(ns.Name, "Godot", StringComparison.Ordinal));
        if (godotNs is null)
        {
            return [];
        }

        var godotClassNameAttr = compilation.GetTypeByMetadataName("Godot.GodotClassNameAttribute");
        var builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        foreach (var type in godotNs.GetTypeMembers())
        {
            if (type.TypeKind != TypeKind.Class || !type.IsAssignableTo(nodeType))
            {
                continue;
            }

            var engineName = TryReadGodotClassName(type, godotClassNameAttr);
            if (!string.IsNullOrEmpty(engineName)
                && !string.Equals(engineName, type.Name, StringComparison.Ordinal)
                && !builder.ContainsKey(engineName!))
            {
                builder.Add(engineName!, type.Name);
            }
        }

        return builder.ToImmutable();
    }

    private static string? TryReadGodotClassName(INamedTypeSymbol type, INamedTypeSymbol? godotClassNameAttr)
    {
        foreach (var attr in type.GetAttributes())
        {
            var isMatch = godotClassNameAttr is not null
                ? SymbolEqualityComparer.Default.Equals(attr.AttributeClass, godotClassNameAttr)
                : string.Equals(attr.AttributeClass?.Name, "GodotClassNameAttribute", StringComparison.Ordinal);
            if (isMatch
                && attr.ConstructorArguments.Length == 1
                && attr.ConstructorArguments[0].Value is string name
                && !string.IsNullOrWhiteSpace(name))
            {
                return name;
            }
        }

        return null;
    }
}
