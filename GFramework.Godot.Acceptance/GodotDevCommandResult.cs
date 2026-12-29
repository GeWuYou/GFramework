// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表示宿主自定义开发脚本命令的执行结果。
/// </summary>
/// <param name="Succeeded">命令是否成功执行。</param>
/// <param name="Message">可选的状态或错误消息。</param>
/// <param name="ArtifactPath">可选的产出物完整路径。</param>
public sealed record GodotDevCommandResult(
    bool Succeeded,
    string? Message = null,
    string? ArtifactPath = null)
{
    /// <summary>
    ///     创建成功结果。
    /// </summary>
    /// <param name="message">可选的说明文本。</param>
    /// <param name="artifactPath">可选的产出物路径。</param>
    /// <returns>成功状态的命令结果。</returns>
    public static GodotDevCommandResult Ok(string? message = null, string? artifactPath = null) =>
        new(Succeeded: true, message, artifactPath);

    /// <summary>
    ///     创建失败结果。
    /// </summary>
    /// <param name="message">失败原因描述。</param>
    /// <returns>失败状态的命令结果。</returns>
    public static GodotDevCommandResult Fail(string message) =>
        new(Succeeded: false, message);
}
