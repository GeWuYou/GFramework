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
internal readonly record struct TscnSceneModel(
    string FilePath,
    string FileName,
    string? RootScriptResourcePath,
    EquatableArray<TscnNodeModel> Nodes);
