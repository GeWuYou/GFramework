// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;

namespace GFramework.Godot.SourceGenerators.Diagnostics;

/// <summary>
///     基于 <c>.po</c> 翻译目录的强类型本地化键生成诊断。
/// </summary>
public static class LocalizationDiagnostics
{
    /// <summary>
    ///     同一语言的目录中存在重复的 <c>msgid</c> 键。
    /// </summary>
    public static readonly DiagnosticDescriptor DuplicateKeyInLocale = new(
        "GF_Godot_L10n_001",
        "Duplicate localization key in locale",
        "Localization key '{0}' is declared multiple times in locale '{1}'; only the first entry is used",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     某个本地化键在一个或多个语言目录中缺失。
    /// </summary>
    public static readonly DiagnosticDescriptor MissingKeyInLocale = new(
        "GF_Godot_L10n_002",
        "Localization key missing in locale",
        "Localization key '{0}' is missing in locale '{1}'",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     同一本地化键在不同语言中的格式化占位符数量不一致。
    /// </summary>
    public static readonly DiagnosticDescriptor PlaceholderArityMismatch = new(
        "GF_Godot_L10n_003",
        "Localization placeholder count mismatch across locales",
        "Localization key '{0}' expects {1} placeholder argument(s) in '{2}' but {3} in '{4}'",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     多个本地化键规范化为同一个 C# 标识符时自动附加稳定数字后缀。
    /// </summary>
    public static readonly DiagnosticDescriptor IdentifierCollision = new(
        "GF_Godot_L10n_004",
        "Generated localization identifier collision",
        "Localization key '{0}' collides with generated identifier '{1}'; a stable numeric suffix was appended",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <summary>
    ///     翻译文本中存在未闭合或非法的复合格式占位符花括号。
    /// </summary>
    public static readonly DiagnosticDescriptor MalformedFormatPlaceholder = new(
        "GF_Godot_L10n_005",
        "Malformed composite format placeholder in localization entry",
        "Localization key '{0}' in locale '{1}' contains a malformed format placeholder",
        PathContests.GodotNamespace,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
