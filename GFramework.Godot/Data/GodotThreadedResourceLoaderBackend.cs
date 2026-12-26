// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Data;

/// <summary>
///     基于 Godot 原生 <see cref="ResourceLoader" /> 线程加载 API 的默认后端实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot ResourceLoader native runtime.")]
public sealed class GodotThreadedResourceLoaderBackend : IGodotThreadedResourceLoaderBackend
{
    /// <summary>
    ///     获取无状态的默认单例实例。
    /// </summary>
    public static GodotThreadedResourceLoaderBackend Instance { get; } = new();

    private GodotThreadedResourceLoaderBackend()
    {
    }

    /// <inheritdoc />
    public Error RequestLoad(
        string resourcePath,
        string typeHint = "",
        bool useSubThreads = false,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse)
    {
        return ResourceLoader.LoadThreadedRequest(resourcePath, typeHint, useSubThreads, cacheMode);
    }

    /// <inheritdoc />
    public GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)
    {
        using var progressArray = new global::Godot.Collections.Array();
        var nativeStatus = ResourceLoader.LoadThreadedGetStatus(resourcePath, progressArray);
        progress = progressArray.Count > 0 ? (float)progressArray[0].AsDouble() : 0f;
        return nativeStatus switch
        {
            ResourceLoader.ThreadLoadStatus.InProgress => GodotThreadedLoadStatus.InProgress,
            ResourceLoader.ThreadLoadStatus.Failed => GodotThreadedLoadStatus.Failed,
            ResourceLoader.ThreadLoadStatus.Loaded => GodotThreadedLoadStatus.Loaded,
            _ => GodotThreadedLoadStatus.InvalidResource,
        };
    }

    /// <inheritdoc />
    public object? GetResource(string resourcePath) => ResourceLoader.LoadThreadedGet(resourcePath);
}
