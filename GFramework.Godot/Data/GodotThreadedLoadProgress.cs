// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Data;

/// <summary>
///     表示一次后台线程资源加载轮询的进度快照。
/// </summary>
/// <param name="ResourcePath">正在加载的 Godot 资源路径。</param>
/// <param name="Progress">归一化进度值（范围 <c>[0, 1]</c>）。</param>
/// <param name="Status">当前后台加载状态。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GodotThreadedLoadProgress(
    string ResourcePath,
    float Progress,
    GodotThreadedLoadStatus Status);
