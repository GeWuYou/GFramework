// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Analyzers.Configuration;

/// <summary>
///     Defines the <c>.editorconfig</c> option keys recognized by <c>GFramework.Analyzers</c>.
/// </summary>
public static class AnalyzerOptionKeys
{
    /// <summary>
    ///     Maximum line count allowed for a single non-generated C# source file (<c>GF_Size_001</c>).
    /// </summary>
    public const string MaxFileLines = "gframework_size.max_file_lines";

    /// <summary>
    ///     Line-counting mode (<c>physical</c> or <c>non_blank</c>) used by size rules.
    /// </summary>
    public const string CountMode = "gframework_size.count_mode";

    /// <summary>
    ///     Maximum aggregated line count across a multi-file partial type (<c>GF_Size_002</c>).
    /// </summary>
    public const string MaxPartialTypeLines = "gframework_size.max_partial_type_lines";

    /// <summary>
    ///     Maximum number of non-generated source files a single partial type may span (<c>GF_Size_002</c>).
    /// </summary>
    public const string MaxPartialFiles = "gframework_size.max_partial_files";

    /// <summary>
    ///     Enables or disables rejection of mechanical numbered split filenames (<c>GF_Size_003</c>).
    /// </summary>
    public const string ForbidNumberedSplitNames = "gframework_size.forbid_numbered_split_names";

    /// <summary>
    ///     Comma- or semicolon-separated list of forbidden namespace patterns for a file (<c>GF_Arch_001</c>).
    /// </summary>
    public const string ForbiddenNamespaces = "gframework_arch.forbidden_namespaces";

    /// <summary>
    ///     Comma- or semicolon-separated list of namespace patterns exempted from <see cref="ForbiddenNamespaces" />.
    /// </summary>
    public const string AllowedNamespaces = "gframework_arch.allowed_namespaces";

    /// <summary>
    ///     Marks files that belong to a composition root or test harness exempted from <c>GF_Arch_002</c>.
    /// </summary>
    public const string CompositionRoot = "gframework_arch.composition_root";

    /// <summary>
    ///     Explicitly enables or disables <c>GF_Arch_002</c> composition-root enforcement for a file.
    /// </summary>
    public const string EnforceCompositionRoot = "gframework_arch.enforce_composition_root";

    /// <summary>
    ///     Explicitly enables or disables <c>GF_Life_003</c> synchronization-context enforcement for a file.
    /// </summary>
    public const string RequireSynchronizationContext = "gframework_arch.require_synchronization_context";

    /// <summary>
    ///     Optional comma- or semicolon-separated list of additional method names whose string literal arguments
    ///     should be checked against generated <c>InputActions</c> (<c>GF_Godot_002</c>).
    /// </summary>
    public const string InputActionMethods = "gframework_godot.input_action_methods";

    /// <summary>
    ///     Optional comma-separated list of additional method names whose string literal arguments
    ///     should be checked against generated <c>LocalizationKeys</c> (<c>GF_Godot_005</c>) and
    ///     <c>[LocalizationArity(N)]</c> metadata (<c>GF_Godot_008</c>).
    ///     Prefer commas in <c>.editorconfig</c> because semicolons begin inline comments.
    /// </summary>
    public const string LocalizationMethods = "gframework_godot.localization_methods";

    /// <summary>
    ///     Optional comma-separated list of project plural helper method names (for example <c>TrN, Format</c>)
    ///     whose <c>(singularKey, pluralKey, integralCount, ...)</c> overloads should be explicitly classified as
    ///     dual-key plural calls by <c>GF_Godot_008</c> (and checked for hardcoded keys by <c>GF_Godot_005</c>).
    ///     Prefer commas in <c>.editorconfig</c> because semicolons begin inline comments.
    /// </summary>
    public const string LocalizationPluralMethods = "gframework_godot.localization_plural_methods";

    /// <summary>
    ///     Enables or disables the compile-time reflection gate (<c>GF_Reflect_001</c>) for matching files.
    /// </summary>
    public const string ForbidReflection = "gframework_reflection.forbid_reflection";

    /// <summary>
    ///     Allows reading embedded manifest resources via <c>System.Reflection.Assembly</c> when
    ///     <see cref="ForbidReflection" /> is enabled (default <see langword="true" />).
    /// </summary>
    public const string AllowEmbeddedResources = "gframework_reflection.allow_embedded_resources";

    /// <summary>
    ///     Forbids reflection-based <c>System.Text.Json</c> serialization APIs and non-generic
    ///     <c>JsonStringEnumConverter</c> when <see cref="ForbidReflection" /> is enabled (default <see langword="true" />).
    /// </summary>
    public const string ForbidReflectionJson = "gframework_reflection.forbid_reflection_json";

    /// <summary>
    ///     Forbids C# <see langword="dynamic" /> declarations and dynamic operations when
    ///     <see cref="ForbidReflection" /> is enabled (default <see langword="true" />).
    /// </summary>
    public const string ForbidDynamic = "gframework_reflection.forbid_dynamic";

    /// <summary>
    ///     Optional comma-separated list of namespace patterns restricting <c>GF_Det_001</c> to matching
    ///     simulation namespaces (for example <c>*.Core, *.Core.*</c>). When unset, all namespaces are checked.
    /// </summary>
    public const string DeterminismIncludeNamespaces = "gframework_determinism_include_namespaces";

    /// <summary>
    ///     Optional comma-separated list of namespace patterns exempted from <c>GF_Det_001</c>
    ///     (for example <c>*.Diagnostics.*, *.Storage.*</c>). Overrides <see cref="DeterminismIncludeNamespaces" />.
    /// </summary>
    public const string DeterminismExcludeNamespaces = "gframework_determinism_exclude_namespaces";

    /// <summary>
    ///     Optional comma-separated list of file path globs or prefixes exempted from <c>GF_Det_001</c>
    ///     (for example <c>game/Host/**, tools/**</c>).
    /// </summary>
    public const string DeterminismExcludePaths = "gframework_determinism_exclude_paths";

    /// <summary>
    ///     Optional comma-separated list of centralized theme facade type names or wildcard patterns exempted from
    ///     <c>GF_Godot_003</c> (for example <c>UiTheme, UiStyle, *.UI.ThemeFacade</c>).
    /// </summary>
    public const string ThemeFacadeTypes = "gframework_theme_facade_types";

    /// <summary>
    ///     Optional comma-separated list of file path globs or prefixes exempted from <c>GF_Godot_003</c>
    ///     (for example <c>game/UI/Theme/**, UiTheme.cs</c>).
    /// </summary>
    public const string ThemeFacadePaths = "gframework_theme_facade_paths";

    /// <summary>
    ///     Optional comma-separated list of file path globs or prefixes exempted from <c>GF_Godot_006</c>
    ///     (for example <c>game/Storage/**, tests/Acceptance/**, tools/**</c>).
    /// </summary>
    public const string RawFileWriteAllowedPaths = "gframework_raw_file_write_allowed_paths";

    /// <summary>
    ///     Controls whether <c>GF_Godot_004</c> also checks <c>_Input</c>, <c>_UnhandledInput</c>,
    ///     <c>_UnhandledKeyInput</c>, <c>_ShortcutInput</c>, and <c>_GuiInput</c> overrides
    ///     in addition to <c>_Process</c>, <c>_PhysicsProcess</c>, and <c>_Draw</c> (default <see langword="true" />).
    /// </summary>
    public const string HotPathCheckInputMethods = "gframework_hotpath_check_input_methods";
}
