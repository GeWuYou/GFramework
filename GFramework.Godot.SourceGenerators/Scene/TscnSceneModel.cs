// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     单个 <c>.tscn</c> 场景的纯值相等解析模型。
/// </summary>
internal readonly record struct TscnSceneModel(
    string FilePath,
    string FileName,
    string? RootScriptResourcePath,
    EquatableArray<TscnNodeModel> Nodes);
