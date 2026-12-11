// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Data;

/// <summary>
///     抽象 <see cref="GodotAssetCache" /> 依赖的最小资源探测与加载后端，
///     便于在无原生 Godot 引擎环境下测试懒加载、缺失负缓存与按类型隔离行为。
/// </summary>
public interface IGodotResourceLoaderBackend
{
    /// <summary>
    ///     检查指定路径的 Godot 资源是否存在。
    /// </summary>
    /// <param name="resourcePath">资源路径（例如 <c>res://assets/ui/icon.png</c>）。</param>
    /// <returns>资源存在时返回 <see langword="true" />。</returns>
    bool Exists(string resourcePath);

    /// <summary>
    ///     按期望资源类型加载指定路径的资源；类型不兼容或加载失败时返回 <see langword="null" />。
    /// </summary>
    /// <param name="resourcePath">资源路径。</param>
    /// <param name="resourceType">期望的资源 CLR 类型。</param>
    /// <returns>兼容目标类型的资源实例，或 <see langword="null" />。</returns>
    object? Load(string resourcePath, Type resourceType);
}
