// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Audio;

/// <summary>
///     承载标准音频清单（<c>*audio_manifest*.json</c>）的文件名过滤、结构校验与分区标识提取逻辑。
/// </summary>
public sealed partial class AudioManifestGenerator
{
    private readonly record struct AudioManifestParseResult(
        string FilePath,
        EquatableArray<string> SfxIds,
        EquatableArray<string> BgmIds,
        EquatableArray<string> AmbientIds);

    private readonly record struct GeneratedAudioMember(
        string RawId,
        string Identifier);

    private static bool IsAudioManifestFileName(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        return fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) &&
               fileName.IndexOf("audio_manifest", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static AudioManifestParseResult? ParseAudioManifestFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var sourceText = file.GetText(cancellationToken);
        if (sourceText is null ||
            !AudioManifestJsonReader.TryParse(sourceText.ToString(), out var root) ||
            root is null ||
            root.Kind != AudioManifestJsonReader.NodeKind.Object)
        {
            return null;
        }

        if (!root.TryGetProperty("schemaVersion", out var versionNode) ||
            versionNode is null ||
            !versionNode.TryGetInt32(out _))
        {
            return null;
        }

        var hasCues = TryGetArrayProperty(root, "cues", out var cuesNode);
        var hasBgm = TryGetArrayProperty(root, "bgm", out var bgmNode);
        var hasAmbient = TryGetArrayProperty(root, "ambient", out var ambientNode);
        if (!hasCues && !hasBgm && !hasAmbient)
        {
            return null;
        }

        var sfxIds = ExtractSectionIds(cuesNode, isCueSection: true);
        var bgmIds = ExtractSectionIds(bgmNode, isCueSection: false);
        var ambientIds = ExtractSectionIds(ambientNode, isCueSection: false);
        return new AudioManifestParseResult(file.Path, sfxIds, bgmIds, ambientIds);
    }

    private static bool TryGetArrayProperty(
        AudioManifestJsonReader.JsonNode root,
        string propertyName,
        out AudioManifestJsonReader.JsonNode? arrayNode)
    {
        if (root.TryGetProperty(propertyName, out var candidate) &&
            candidate is not null &&
            candidate.Kind == AudioManifestJsonReader.NodeKind.Array)
        {
            arrayNode = candidate;
            return true;
        }

        arrayNode = null;
        return false;
    }

    private static EquatableArray<string> ExtractSectionIds(
        AudioManifestJsonReader.JsonNode? arrayNode,
        bool isCueSection)
    {
        if (arrayNode is null || arrayNode.Items.Count == 0)
        {
            return EquatableArray<string>.Empty;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ids = ImmutableArray.CreateBuilder<string>();
        foreach (var item in arrayNode.Items)
        {
            if (item.Kind != AudioManifestJsonReader.NodeKind.Object)
            {
                continue;
            }

            var id = isCueSection
                ? ReadFirstNonEmptyString(item, "cueId", "id", thirdKey: null)
                : ReadFirstNonEmptyString(item, "trackId", "id", "cueId");
            if (id is not null && seen.Add(id))
            {
                ids.Add(id);
            }
        }

        ids.Sort(StringComparer.Ordinal);
        return new EquatableArray<string>(ids.ToImmutable());
    }

    private static string? ReadFirstNonEmptyString(
        AudioManifestJsonReader.JsonNode item,
        string firstKey,
        string secondKey,
        string? thirdKey)
    {
        if (TryReadNonEmptyString(item, firstKey, out var value))
        {
            return value;
        }

        if (TryReadNonEmptyString(item, secondKey, out value))
        {
            return value;
        }

        if (thirdKey is not null && TryReadNonEmptyString(item, thirdKey, out value))
        {
            return value;
        }

        return null;
    }

    private static bool TryReadNonEmptyString(
        AudioManifestJsonReader.JsonNode item,
        string key,
        out string value)
    {
        value = string.Empty;
        if (!item.TryGetProperty(key, out var prop) ||
            prop is null ||
            prop.Kind != AudioManifestJsonReader.NodeKind.String ||
            string.IsNullOrWhiteSpace(prop.RawText))
        {
            return false;
        }

        value = prop.RawText!.Trim();
        return true;
    }

    private static string ComputeRelativeResourcePath(string filePath, string rootDir)
    {
        var normalized = filePath.Trim().Replace('\\', '/');
        if (normalized.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
        {
            return normalized.Substring("res://".Length).TrimStart('/');
        }

        if (!string.IsNullOrEmpty(rootDir))
        {
            var prefix = rootDir + "/";
            if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return normalized.Substring(prefix.Length).TrimStart('/');
            }
        }

        if (normalized.Length >= 2 && normalized[1] == ':')
        {
            normalized = normalized.Substring(2);
        }

        return normalized.TrimStart('/');
    }

    private static string NormalizeDirectoryPath(string? directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            return string.Empty;
        }

        return directoryPath!.Trim().Replace('\\', '/').TrimEnd('/');
    }

    private static string SanitizeIdentifier(string rawId, string fallbackPrefix)
    {
        var sb = new StringBuilder(rawId.Length);
        var capitalizeNext = true;

        foreach (var ch in rawId)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(capitalizeNext ? char.ToUpperInvariant(ch) : ch);
                capitalizeNext = false;
            }
            else
            {
                capitalizeNext = true;
            }
        }

        if (sb.Length == 0)
        {
            return fallbackPrefix;
        }

        if (!SyntaxFacts.IsIdentifierStartCharacter(sb[0]))
        {
            sb.Insert(0, fallbackPrefix);
        }

        var result = sb.ToString();
        return SyntaxFacts.GetKeywordKind(result) != SyntaxKind.None ? result + "Value" : result;
    }
}
