// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     脱敏后的 Godot 运行环境快照。
/// </summary>
/// <param name="ApplicationVersion">应用版本号。</param>
/// <param name="BuildConfiguration">构建配置（Debug / Release）。</param>
/// <param name="GodotVersion">Godot 引擎版本字符串。</param>
/// <param name="PlatformName">操作系统名称。</param>
/// <param name="ProcessorCount">逻辑处理器线程数。</param>
/// <param name="RenderingMethod">Godot 渲染后端方法名。</param>
/// <param name="VideoAdapterName">显卡适配器名称。</param>
public sealed record GodotEnvironmentSummary(
    string ApplicationVersion,
    string BuildConfiguration,
    string GodotVersion,
    string PlatformName,
    int ProcessorCount,
    string RenderingMethod,
    string VideoAdapterName);
