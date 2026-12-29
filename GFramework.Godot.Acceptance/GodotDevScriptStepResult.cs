// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     记录开发脚本单步命令的执行状态、耗时与产出物。
/// </summary>
/// <param name="Index">1-based 步骤序号。</param>
/// <param name="Command">执行的原始命令文本。</param>
/// <param name="Succeeded">该步骤是否成功。</param>
/// <param name="DurationMs">步骤耗时（毫秒）。</param>
/// <param name="Message">可选输出或失败原因。</param>
/// <param name="ArtifactPath">可选产出物路径。</param>
public sealed record GodotDevScriptStepResult(
    int Index,
    string Command,
    bool Succeeded,
    double DurationMs,
    string? Message = null,
    string? ArtifactPath = null);
