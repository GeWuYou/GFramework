// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     单个 <c>.tscn</c> 场景的纯值相等解析模型。
/// </summary>
/// <param name="FilePath">规范化后的 <c>.tscn</c> 文件路径。</param>
/// <param name="FileName"><c>.tscn</c> 文件名。</param>
/// <param name="RootScriptResourcePath">根节点挂载脚本的 <c>res://</c> 资源路径（如有）。</param>
/// <param name="Nodes">场景中所有子节点的不可变列表。</param>
/// <param name="RootGodotType">根节点声明的 Godot 内置类型名（如有）。</param>
/// <param name="RootInstanceSceneResourcePath">继承场景根节点引用的基础 <c>.tscn</c> 资源路径（如有）。</param>
/// <param name="HasExplicitRootScriptAssignment">根节点在场景文本中是否显式声明了 <c>script = ...</c>（含 <c>script = null</c> 或非 C# 脚本覆盖）。</param>
internal readonly record struct TscnSceneModel(
    string FilePath,
    string FileName,
    string? RootScriptResourcePath,
    EquatableArray<TscnNodeModel> Nodes,
    string RootGodotType = "",
    string? RootInstanceSceneResourcePath = null,
    bool HasExplicitRootScriptAssignment = false);
