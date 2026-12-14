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
                EquatableArray<ProjectLayerNameEntry>.Empty,
                EquatableArray<DiagnosticInfo>.Empty);
        }

        var currentSection = string.Empty;
        var autoLoads = ImmutableArray.CreateBuilder<ProjectAutoLoadEntry>();
        var inputActions = ImmutableArray.CreateBuilder<string>();
        var layerNames = ImmutableArray.CreateBuilder<ProjectLayerNameEntry>();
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

            if (TryCollectLayerNameEntry(currentSection, key, value, layerNames))
                continue;

            TryCollectInputAction(currentSection, key, seenInputActions, inputActions, diagnostics, file.Path);
        }

        return new ProjectMetadataParseResult(
            file.Path,
            new EquatableArray<ProjectAutoLoadEntry>(autoLoads.ToImmutable()),
            new EquatableArray<string>(inputActions.ToImmutable()),
            new EquatableArray<ProjectLayerNameEntry>(layerNames.ToImmutable()),
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    private static bool TryCollectLayerNameEntry(
        string currentSection,
        string key,
        string value,
        ImmutableArray<ProjectLayerNameEntry>.Builder layerNames)
    {
        if (!string.Equals(currentSection, "layer_names", StringComparison.OrdinalIgnoreCase))
            return false;

        var slashIndex = key.IndexOf('/');
        if (slashIndex <= 0 || slashIndex + 1 >= key.Length)
            return true;

        var rawDomain = key.Substring(0, slashIndex).Trim();
        var rawLayerKey = key.Substring(slashIndex + 1).Trim();
        if (!TryMapLayerDomain(rawDomain, out var categoryIdentifier) ||
            !rawLayerKey.StartsWith("layer_", StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(
                rawLayerKey.Substring("layer_".Length),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var layerIndex) ||
            layerIndex is < 1 or > 32)
        {
            return true;
        }

        var unquoted = UnquoteGodotString(value);
        if (!string.IsNullOrWhiteSpace(unquoted))
        {
            layerNames.Add(new ProjectLayerNameEntry(categoryIdentifier, layerIndex, unquoted));
        }

        return true;
    }

    private static bool TryMapLayerDomain(string rawDomain, out string categoryIdentifier)
    {
        categoryIdentifier = rawDomain.ToLowerInvariant() switch
        {
            "2d_physics" => "Physics2D",
            "3d_physics" => "Physics3D",
            "2d_render" => "Render2D",
            "3d_render" => "Render3D",
            "2d_navigation" => "Navigation2D",
            "3d_navigation" => "Navigation3D",
            "avoidance" => "Avoidance",
            _ => string.Empty,
        };
        return categoryIdentifier.Length > 0;
    }

    private static AudioBusLayoutParseResult? ParseAudioBusLayoutFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
            return null;

        var isAudioBusLayout = false;
        var inResourceSection = false;
        var busesByIndex = new SortedDictionary<int, string> { [0] = "Master" };

        foreach (var line in text.Lines)
        {
            var trimmed = line.ToString().Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed[0] == ';')
                continue;

            if (trimmed.StartsWith("[gd_resource", StringComparison.Ordinal))
            {
                isAudioBusLayout = trimmed.IndexOf("type=\"AudioBusLayout\"", StringComparison.Ordinal) >= 0;
                if (!isAudioBusLayout)
                    return null;
                continue;
            }

            if (trimmed[0] == '[' && trimmed[trimmed.Length - 1] == ']')
            {
                inResourceSection = string.Equals(trimmed, "[resource]", StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!isAudioBusLayout || !inResourceSection)
                continue;

            TryRecordAudioBusName(trimmed, busesByIndex);
        }

        if (!isAudioBusLayout)
            return null;

        return new AudioBusLayoutParseResult(
            file.Path,
            new EquatableArray<string>([.. busesByIndex.Values]));
    }

    private static void TryRecordAudioBusName(string line, SortedDictionary<int, string> busesByIndex)
    {
        if (!TryParseAssignment(line, out var key, out var value))
            return;

        if (!key.StartsWith("bus/", StringComparison.Ordinal) ||
            !key.EndsWith("/name", StringComparison.Ordinal))
        {
            return;
        }

        var indexSegment = key.Substring("bus/".Length, key.Length - "bus/".Length - "/name".Length);
        if (!int.TryParse(indexSegment, NumberStyles.None, CultureInfo.InvariantCulture, out var busIndex))
            return;

        var name = UnquoteGodotString(value);
        if (!string.IsNullOrWhiteSpace(name))
        {
            busesByIndex[busIndex] = name;
        }
    }

    private static string UnquoteGodotString(string rawValue)
    {
        var trimmed = rawValue.Trim();
        if (trimmed.StartsWith("&\"", StringComparison.Ordinal))
            trimmed = trimmed.Substring(1);

        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
            return trimmed.Substring(1, trimmed.Length - 2);

        return trimmed;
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
