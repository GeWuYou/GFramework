// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;

namespace GFramework.Godot.SourceGenerators.Diagnostics;

/// <summary>
///     基于 Godot <c>Theme</c> <c>.tres</c> 资源元数据生成的相关诊断。
/// </summary>
public static class GodotThemeDiagnostics
{
    /// <summary>
    ///     多个主题类型变体名称规范化为同一 C# 标识符时自动附加稳定数字后缀。
    /// </summary>
    public static readonly DiagnosticDescriptor ThemeVariationIdentifierCollision = new(
        "GF_GodotTheme_001",
        "Generated theme variation identifier collision",
        "Theme variation '{0}' collides with another generated identifier '{1}'; a stable numeric suffix was appended",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     多个主题令牌键名规范化为同一 C# 标识符时自动附加稳定数字后缀。
    /// </summary>
    public static readonly DiagnosticDescriptor ThemeTokenIdentifierCollision = new(
        "GF_GodotTheme_002",
        "Generated theme token identifier collision",
        "Theme token '{0}' collides with another generated identifier '{1}'; a stable numeric suffix was appended",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     <c>project.godot</c> 中显式配置的 <c>[gui] theme/custom</c> 未匹配到任何传入 <c>AdditionalFiles</c> 的主题资源。
    /// </summary>
    public static readonly DiagnosticDescriptor ConfiguredThemeNotFound = new(
        "GF_GodotTheme_003",
        "Configured project custom theme was not found in AdditionalFiles",
        "Configured project.godot [gui] theme/custom '{0}' did not match any Theme .tres resource in AdditionalFiles; ensure the theme file is included as an AdditionalFiles item",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     未在 <c>project.godot</c> 中配置 <c>[gui] theme/custom</c> 且 <c>AdditionalFiles</c> 中存在多个
    ///     <c>Theme</c> <c>.tres</c> 资源时发出歧义提醒，并按路径字典序稳定回退选择首个主题。
    /// </summary>
    public static readonly DiagnosticDescriptor MultipleThemesWithoutConfiguration = new(
        "GF_GodotTheme_004",
        "Multiple Theme resources found without configured project custom theme",
        "Found {0} Theme .tres resources in AdditionalFiles without [gui] theme/custom in project.godot; deterministically selected '{1}' by path order (candidates: {2})",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
