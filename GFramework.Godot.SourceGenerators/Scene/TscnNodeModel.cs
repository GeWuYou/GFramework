// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     单个 <c>.tscn</c> 子节点的纯值相等模型。
/// </summary>
/// <param name="Name">节点在场景中的名称。</param>
/// <param name="RelativePath">相对于场景根节点的路径。</param>
/// <param name="GodotType">场景中声明的 Godot 内置类型名。</param>
/// <param name="IsUniqueName">是否启用了 <c>unique_name_in_owner</c>。</param>
/// <param name="IsInstancedScene">该节点是否为外部实例化子场景。</param>
/// <param name="ScriptResourcePath">节点挂载脚本的 <c>res://</c> 资源路径（如有）。</param>
/// <param name="InstanceSceneResourcePath">节点实例化外部子场景的 <c>res://</c> 资源路径（如有）。</param>
/// <param name="HasExplicitScriptAssignment">该节点在场景文本中是否显式声明了 <c>script = ...</c>（含 <c>script = null</c> 或非 C# 脚本覆盖）。</param>
/// <param name="HasExplicitUniqueNameAssignment">该节点在场景文本中是否显式声明了 <c>unique_name_in_owner = ...</c>，用于继承场景覆盖合并时区分显式改写与缺省沿用。</param>
internal readonly record struct TscnNodeModel(
    string Name,
    string RelativePath,
    string GodotType,
    bool IsUniqueName,
    bool IsInstancedScene,
    string? ScriptResourcePath,
    string? InstanceSceneResourcePath = null,
    bool HasExplicitScriptAssignment = false,
    bool HasExplicitUniqueNameAssignment = false);
