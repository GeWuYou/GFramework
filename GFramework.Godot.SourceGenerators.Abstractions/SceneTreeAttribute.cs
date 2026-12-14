// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.SourceGenerators.Abstractions;

/// <summary>
///     标注在 <see langword="partial" /> Godot 节点类上，从关联的 <c>.tscn</c> 场景文件生成强类型节点访问器（<c>Nodes</c>）。
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class SceneTreeAttribute : Attribute
{
    /// <summary>
    ///     自动按场景根节点脚本路径或同目录文件名匹配关联的 <c>.tscn</c> 文件。
    /// </summary>
    public SceneTreeAttribute()
    {
    }

    /// <summary>
    ///     指定关联的 <c>.tscn</c> 场景路径（支持文件名、相对路径或 <c>res://</c> 路径）。
    /// </summary>
    /// <param name="scenePath">场景路径。</param>
    public SceneTreeAttribute(string scenePath)
    {
        ScenePath = scenePath;
    }

    /// <summary>
    ///     获取显式指定的场景路径；未指定时为 <see langword="null" />。
    /// </summary>
    public string? ScenePath
    {
        get;
    }

    /// <summary>
    ///     是否仅生成标记了 <c>unique_name_in_owner = true</c> 的唯一名节点属性（默认 <see langword="true" />）。
    ///     设为 <see langword="false" /> 时额外包含根节点的直接子节点。
    /// </summary>
    public bool UniqueNamesOnly { get; set; } = true;
}
