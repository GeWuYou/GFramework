// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Theme;

/// <summary>
///     承载 <see cref="GodotThemeMetadataGenerator" /> 内部使用的不可变解析模型。
/// </summary>
public sealed partial class GodotThemeMetadataGenerator
{
    private readonly record struct ThemeVariationEntry(
        string Name,
        string BaseType);

    private readonly record struct ThemeResourceParseResult(
        string FilePath,
        EquatableArray<ThemeVariationEntry> Variations,
        EquatableArray<string> Colors,
        EquatableArray<string> Constants,
        EquatableArray<string> FontSizes,
        EquatableArray<string> Fonts);

    private readonly record struct GodotThemeCapabilities(
        bool HasGodotNode,
        bool HasStringName);

    private readonly record struct GeneratedThemeMember(
        string RawName,
        string Identifier,
        string? Metadata);

    private readonly record struct ThemeConfigSelection(
        string ProjectDirectory,
        string? ConfiguredPath);

    private readonly record struct ThemeBuildOptions(
        string? PrimaryThemeFile,
        string ProjectDirectory);
}
