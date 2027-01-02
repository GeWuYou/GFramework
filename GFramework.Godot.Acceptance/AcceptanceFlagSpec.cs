// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     声明验收或开发命令行标志的规格，供 <see cref="IAcceptanceContext.ValidateArguments" /> 校验拼写、缺失参数值与隔离触发规则。
/// </summary>
/// <param name="Flag">完整标志名（例如 <c>"--smoke"</c> 或 <c>"--capture-dir"</c>）。</param>
/// <param name="RequiresValue">指示该标志后是否必须紧跟一个非标志参数值。</param>
/// <param name="TriggersIsolation">指示该标志是否代表隔离验收模式。</param>
public sealed record AcceptanceFlagSpec(
    string Flag,
    bool RequiresValue = false,
    bool TriggersIsolation = false)
{
    /// <summary>
    ///     获取或设置可选的互斥参数组名称；属于同一非空互斥组的多个标志不能在同一命令行中同时出现。
    /// </summary>
    public string? ExclusiveGroup
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置当 <see cref="RequiresValue" /> 为 <see langword="true" /> 时是否允许空白参数值（默认 <see langword="false" />，拒绝空串或纯空白值）。
    /// </summary>
    public bool AllowBlankValue
    {
        get;
        init;
    }
}
