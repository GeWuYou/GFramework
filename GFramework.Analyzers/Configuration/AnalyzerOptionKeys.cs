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
    ///     should be checked against generated <c>LocalizationKeys</c> (<c>GF_Godot_005</c>).
    ///     Prefer commas in <c>.editorconfig</c> because semicolons begin inline comments.
    /// </summary>
    public const string LocalizationMethods = "gframework_godot.localization_methods";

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
}
