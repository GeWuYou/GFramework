// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.SourceGenerators.Abstractions.Enums;

/// <summary>
///     标注在 enum 上，Source Generator 会为该 enum 生成扩展方法。
/// </summary>
[AttributeUsage(AttributeTargets.Enum)]
public sealed class GenerateEnumExtensionsAttribute : Attribute
{
    /// <summary>
    ///     是否为每个枚举项生成单独的 IsXXX 方法（默认 true）。
    /// </summary>
    public bool GenerateIsMethods { get; set; } = true;

    /// <summary>
    ///     是否生成一个 IsIn(params T[]) 方法以简化多值判断（默认 true）。
    /// </summary>
    public bool GenerateIsInMethod { get; set; } = true;

    /// <summary>
    ///     是否启用全部零分配快速辅助方法（包含 <c>ToStringFast</c>、<c>TryParseFast</c>、<c>IsDefinedFast</c>、
    ///     <c>GetValues</c> 以及 2–4 参数无数组分配 <c>IsIn</c> 重载，默认 false）。
    /// </summary>
    public bool GenerateFastHelpers
    {
        get; set;
    }

    /// <summary>
    ///     是否生成零分配的 <c>ToStringFast</c> 扩展方法（默认 false）。
    /// </summary>
    public bool GenerateToStringFast
    {
        get; set;
    }

    /// <summary>
    ///     是否生成零分配的 <c>TryParseFast</c> 静态解析方法（默认 false）。
    /// </summary>
    public bool GenerateTryParseFast
    {
        get; set;
    }

    /// <summary>
    ///     是否生成零分配的 <c>IsDefinedFast</c> 扩展方法（默认 false）。
    /// </summary>
    public bool GenerateIsDefinedFast
    {
        get; set;
    }

    /// <summary>
    ///     是否生成返回所有已定义枚举成员的 <c>GetValues</c> 静态方法（默认 false）。
    /// </summary>
    public bool GenerateDefinedValues
    {
        get; set;
    }
}
