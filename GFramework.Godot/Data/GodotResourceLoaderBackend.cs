// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Data;

/// <summary>
///     基于 Godot 原生 <see cref="ResourceLoader" /> 的默认资源加载后端实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot ResourceLoader native runtime.")]
public sealed class GodotResourceLoaderBackend : IGodotResourceLoaderBackend
{
    /// <summary>
    ///     获取无状态的默认单例实例。
    /// </summary>
    public static GodotResourceLoaderBackend Instance { get; } = new();

    private GodotResourceLoaderBackend()
    {
    }

    /// <inheritdoc />
    public bool Exists(string resourcePath) => ResourceLoader.Exists(resourcePath);

    /// <inheritdoc />
    public object? Load(string resourcePath, Type resourceType)
    {
        ArgumentNullException.ThrowIfNull(resourceType);
        var loaded = ResourceLoader.Load(resourcePath);
        return loaded is not null && resourceType.IsInstanceOfType(loaded) ? loaded : null;
    }
}
