// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     配置 <see cref="GodotDevScriptRunner" /> 的宿主回调、超时与报告输出选项。
/// </summary>
public sealed class GodotDevScriptOptions
{
    /// <summary>
    ///     宿主自定义命令处理器；当命令动词非内置指令时调用。
    /// </summary>
    public Func<string, IReadOnlyList<string>, CancellationToken, Task<GodotDevCommandResult>>? ExecuteCommandAsync
    {
        get;
        set;
    }

    /// <summary>
    ///     宿主运行期状态 JSON 导出器，供内置 <c>dump-state</c> 命令调用。
    /// </summary>
    public Func<CancellationToken, Task<string>>? DumpStateJsonAsync
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的 UI 可读性审计配置解析器，供内置 <c>ui-audit</c> 命令调用。
    /// </summary>
    public Func<UiReadabilityOptions>? ResolveUiReadabilityOptions
    {
        get;
        set;
    }

    /// <summary>
    ///     可选的 UI 审计根节点解析器；未指定时默认使用当前宿主节点。
    /// </summary>
    public Func<Node>? ResolveAuditRoot
    {
        get;
        set;
    }

    /// <summary>
    ///     单步命令的最大执行超时，默认 30 秒。
    /// </summary>
    public TimeSpan StepTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     遇单步失败时是否立即中止后续步骤，默认 <see langword="true" />。
    ///     注意：单步超时因底层宿主回调可能仍在运行，始终中止后续步骤以避免并发竞争。
    /// </summary>
    public bool StopOnError { get; set; } = true;

    /// <summary>
    ///     可选的结构化执行报告 JSON 输出路径。
    /// </summary>
    public string? ReportOutputPath
    {
        get;
        set;
    }
}
