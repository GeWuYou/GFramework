// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     汇总一次 <see cref="GodotDevScriptRunner" /> 脚本执行的完整报告。
/// </summary>
/// <param name="SchemaVersion">报告结构版本号。</param>
/// <param name="Ok">是否全部步骤均成功完成。</param>
/// <param name="GeneratedAtUtc">UTC ISO-8601 生成时间。</param>
/// <param name="TotalDurationMs">脚本总耗时（毫秒）。</param>
/// <param name="PassedSteps">通过步骤数。</param>
/// <param name="FailedSteps">失败步骤数。</param>
/// <param name="Steps">各步骤执行明细。</param>
public sealed record GodotDevScriptReport(
    int SchemaVersion,
    bool Ok,
    string GeneratedAtUtc,
    double TotalDurationMs,
    int PassedSteps,
    int FailedSteps,
    IReadOnlyList<GodotDevScriptStepResult> Steps)
{
    /// <summary>
    ///     使用零反射 JSON 源生成上下文序列化当前报告。
    /// </summary>
    /// <returns>格式化后的 UTF-8 JSON 字符串。</returns>
    public string ToJson() =>
        JsonSerializer.Serialize(this, GodotDevScriptJsonContext.Default.GodotDevScriptReport);
}
