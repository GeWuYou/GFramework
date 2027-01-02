// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Scene;
using GFramework.Godot.Data;

namespace GFramework.Godot.Scene;

/// <summary>
///     表示一次异步场景加载并写入 <see cref="GodotSceneRegistry" /> 的进度快照，实现引擎无关的
///     <see cref="ISceneLoadingProgress" /> 契约以便加载界面统一展示进度。
/// </summary>
/// <param name="SceneKey">正在加载并注册的目标场景路由键。</param>
/// <param name="ResourcePath">目标 <see cref="PackedScene" /> 的 Godot 资源路径。</param>
/// <param name="Progress">归一化加载进度（范围 <c>[0, 1]</c>）。</param>
/// <param name="Message">当前加载阶段说明。</param>
/// <param name="IsCompleted">仅在场景成功加载并写入注册表后为 <see langword="true" />。</param>
/// <param name="Status">底层线程化资源加载器上报的状态。</param>
public sealed record GodotSceneLoadingProgress(
    string SceneKey,
    string ResourcePath,
    float Progress,
    string? Message,
    bool IsCompleted,
    GodotThreadedLoadStatus Status) : ISceneLoadingProgress;
