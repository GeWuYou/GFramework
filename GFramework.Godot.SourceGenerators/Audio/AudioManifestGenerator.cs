// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Audio;

/// <summary>
///     读取消费项目 <c>AdditionalFiles</c> 中的标准音频清单（文件名匹配 <c>*audio_manifest*.json</c>
///     且包含 <c>schemaVersion</c> 与 <c>cues</c>/<c>bgm</c>/<c>ambient</c> 特征字段），
///     在编译期单向生成强类型 <c>GFramework.Godot.Generated.AudioCues</c> 常量与清单路径。
/// </summary>
[Generator]
public sealed partial class AudioManifestGenerator : IIncrementalGenerator
{
    private const string ProjectFileName = "project.godot";
    private const string GeneratedNamespace = $"{PathContests.GodotNamespace}.Generated";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var projectDirectory = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetFileName(file.Path), ProjectFileName, StringComparison.OrdinalIgnoreCase))
            .Select(static (file, _) => NormalizeDirectoryPath(Path.GetDirectoryName(file.Path)))
            .Collect()
            .Select(static (items, _) => items.FirstOrDefault() ?? string.Empty);

        var buildProjectDirectory = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) =>
            {
                provider.GlobalOptions.TryGetValue("build_property.projectdir", out var dir);
                return NormalizeDirectoryPath(dir);
            });

        var manifests = context.AdditionalTextsProvider
            .Where(static file => IsAudioManifestFileName(file.Path))
            .Select(static (file, ct) => ParseAudioManifestFile(file, ct))
            .Where(static item => item.HasValue)
            .Select(static (item, _) => item!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<AudioManifestParseResult>(items));

        var input = manifests
            .Combine(projectDirectory)
            .Combine(buildProjectDirectory);

        context.RegisterSourceOutput(input, static (spc, state) =>
            EmitAudioCues(spc, state.Left.Left, state.Left.Right, state.Right));
    }

    private static void EmitAudioCues(
        SourceProductionContext context,
        EquatableArray<AudioManifestParseResult> manifests,
        string projectDirectory,
        string buildProjectDirectory)
    {
        if (manifests.IsDefaultOrEmpty)
        {
            return;
        }

        var ordered = OrderManifests(manifests);
        var rootDir = !string.IsNullOrEmpty(projectDirectory) ? projectDirectory : buildProjectDirectory;
        var primaryManifestPath = "res://" + ComputeRelativeResourcePath(ordered[0].FilePath, rootDir);
        var primaryFilePath = ordered[0].FilePath;

        var sfxIds = MergeDistinctSorted(ordered, static m => m.SfxIds);
        var bgmIds = MergeDistinctSorted(ordered, static m => m.BgmIds);
        var ambientIds = MergeDistinctSorted(ordered, static m => m.AmbientIds);

        var sfxMembers = BuildSectionMembers(context, primaryFilePath, "Sfx", sfxIds, "Cue");
        var bgmMembers = BuildSectionMembers(context, primaryFilePath, "Bgm", bgmIds, "Track");
        var ambientMembers = BuildSectionMembers(context, primaryFilePath, "Ambient", ambientIds, "Ambient");

        var source = GenerateAudioCuesSource(primaryManifestPath, sfxMembers, bgmMembers, ambientMembers);
        context.AddSource(
            "GFramework_Godot_Generated_AudioCues.g.cs",
            SourceText.From(source, Encoding.UTF8));
    }

    private static AudioManifestParseResult[] OrderManifests(EquatableArray<AudioManifestParseResult> manifests)
    {
        return
        [
            .. manifests
                .OrderBy(static m => m.FilePath, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static m => m.FilePath, StringComparer.Ordinal),
        ];
    }

    private static List<string> MergeDistinctSorted(
        AudioManifestParseResult[] ordered,
        Func<AudioManifestParseResult, EquatableArray<string>> selector)
    {
        var set = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var manifest in ordered)
        {
            foreach (var id in selector(manifest))
            {
                set.Add(id);
            }
        }

        return [.. set];
    }

    private static IReadOnlyList<GeneratedAudioMember> BuildSectionMembers(
        SourceProductionContext context,
        string filePath,
        string sectionName,
        List<string> rawIds,
        string fallbackPrefix)
    {
        var reservedKeywords = new HashSet<string>(StringComparer.Ordinal)
        {
            sectionName,
            "AudioCues",
            "ManifestResPath",
            "AllSfx",
            "AllBgm",
            "AllAmbient",
            "Sfx",
            "Bgm",
            "Ambient",
            "Equals",
            "GetHashCode",
            "GetType",
            "ToString",
            "ReferenceEquals",
        };
        var usedIdentifiers = new HashSet<string>(reservedKeywords, StringComparer.Ordinal);
        var members = new List<GeneratedAudioMember>(rawIds.Count);

        foreach (var rawId in rawIds)
        {
            var baseId = SanitizeIdentifier(rawId, fallbackPrefix);
            if (reservedKeywords.Contains(baseId))
            {
                baseId += fallbackPrefix;
            }

            var identifier = ReserveUniqueIdentifier(context, usedIdentifiers, filePath, sectionName, rawId, baseId);
            members.Add(new GeneratedAudioMember(rawId, identifier));
        }

        return members;
    }

    private static string ReserveUniqueIdentifier(
        SourceProductionContext context,
        HashSet<string> usedIdentifiers,
        string filePath,
        string sectionName,
        string rawId,
        string baseIdentifier)
    {
        if (usedIdentifiers.Add(baseIdentifier))
        {
            return baseIdentifier;
        }

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{baseIdentifier}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!usedIdentifiers.Add(candidate));

        context.ReportDiagnostic(Diagnostic.Create(
            GodotAudioDiagnostics.AudioCueIdentifierCollision,
            Location.Create(filePath, default, default),
            rawId,
            sectionName,
            baseIdentifier));

        return candidate;
    }
}
