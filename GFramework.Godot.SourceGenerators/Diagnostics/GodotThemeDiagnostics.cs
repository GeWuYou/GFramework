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
}
