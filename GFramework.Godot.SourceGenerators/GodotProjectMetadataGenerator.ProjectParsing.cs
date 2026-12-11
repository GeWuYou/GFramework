// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators;

/// <summary>
///     承载 project.godot 元数据解析与路径规范化逻辑。
/// </summary>
public sealed partial class GodotProjectMetadataGenerator
{
    private static ProjectMetadataParseResult ParseProjectFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
        {
            return new ProjectMetadataParseResult(
                file.Path,
                EquatableArray<ProjectAutoLoadEntry>.Empty,
                EquatableArray<string>.Empty,
                EquatableArray<DiagnosticInfo>.Empty);
        }

        var currentSection = string.Empty;
        var autoLoads = ImmutableArray.CreateBuilder<ProjectAutoLoadEntry>();
        var inputActions = ImmutableArray.CreateBuilder<string>();
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var seenAutoLoads = new HashSet<string>(StringComparer.Ordinal);
        var seenInputActions = new HashSet<string>(StringComparer.Ordinal);

        foreach (var line in text.Lines)
        {
            var content = line.ToString().Trim();
            if (string.IsNullOrWhiteSpace(content) || content.StartsWith(";", StringComparison.Ordinal))
                continue;

            if (TryUpdateSection(content, ref currentSection))
                continue;

            if (!TryParseAssignment(content, out var key, out var value))
                continue;

            if (TryCollectAutoLoadEntry(file.Path, currentSection, key, value, seenAutoLoads, autoLoads, diagnostics))
                continue;

            TryCollectInputAction(currentSection, key, seenInputActions, inputActions, diagnostics, file.Path);
        }

        return new ProjectMetadataParseResult(
            file.Path,
            new EquatableArray<ProjectAutoLoadEntry>(autoLoads.ToImmutable()),
            new EquatableArray<string>(inputActions.ToImmutable()),
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    private static bool TryUpdateSection(string content, ref string currentSection)
    {
        if (!content.StartsWith("[", StringComparison.Ordinal) ||
            !content.EndsWith("]", StringComparison.Ordinal))
        {
            return false;
        }

        currentSection = content.Substring(1, content.Length - 2).Trim();
        return true;
    }

    private static bool TryCollectAutoLoadEntry(
        string filePath,
        string currentSection,
        string key,
        string value,
        ISet<string> seenAutoLoads,
        ImmutableArray<ProjectAutoLoadEntry>.Builder autoLoads,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        if (!string.Equals(currentSection, "autoload", StringComparison.OrdinalIgnoreCase))
            return false;

        if (!seenAutoLoads.Add(key))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                GodotProjectDiagnostics.DuplicateAutoLoadEntry,
                CreateFileLocationInfo(filePath),
                key));
            return true;
        }

        autoLoads.Add(new ProjectAutoLoadEntry(
            key,
            NormalizeProjectPath(value)));
        return true;
    }

    private static void TryCollectInputAction(
        string currentSection,
        string key,
        ISet<string> seenInputActions,
        ImmutableArray<string>.Builder inputActions,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        string filePath)
    {
        if (!string.Equals(currentSection, "input", StringComparison.OrdinalIgnoreCase))
            return;

        if (!seenInputActions.Add(key))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                GodotProjectDiagnostics.DuplicateInputActionEntry,
                CreateFileLocationInfo(filePath),
                key));
            return;
        }

        inputActions.Add(key);
    }

    private static string NormalizeProjectPath(string rawValue)
    {
        var trimmed = rawValue.Trim();

        if (trimmed.Length >= 2 &&
            trimmed[0] == '"' &&
            trimmed[trimmed.Length - 1] == '"')
        {
            trimmed = trimmed.Substring(1, trimmed.Length - 2);
        }

        return trimmed.TrimStart('*');
    }

    private static bool TryParseAssignment(
        string line,
        out string key,
        out string value)
    {
        key = string.Empty;
        value = string.Empty;

        var separatorIndex = line.IndexOf('=');
        if (separatorIndex <= 0)
            return false;

        key = line.Substring(0, separatorIndex).Trim();
        if (string.IsNullOrWhiteSpace(key))
            return false;

        value = line.Substring(separatorIndex + 1).Trim();
        return true;
    }
}
