// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Shaders;

/// <summary>
///     读取消费项目通过 <c>AdditionalFiles</c> 提供的 Godot <c>.gdshader</c> 着色器源码，
///     在编译期单向生成强类型 <c>GFramework.Godot.Generated.ShaderParams</c> 资源路径与 uniform 常量。
/// </summary>
[Generator]
public sealed partial class GodotShaderMetadataGenerator : IIncrementalGenerator
{
    private const string ProjectFileName = "project.godot";
    private const string GeneratedNamespace = $"{PathContests.GodotNamespace}.Generated";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hasStringName = context.CompilationProvider
            .Select(static (compilation, _) =>
                compilation.GetTypeByMetadataName("Godot.StringName") is not null);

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

        var shaderFiles = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetExtension(file.Path), ".gdshader", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, ct) => ParseShaderFile(file, ct))
            .Where(static item => item.HasValue)
            .Select(static (item, _) => item!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<ShaderFileParseResult>(items));

        var input = hasStringName
            .Combine(shaderFiles)
            .Combine(projectDirectory)
            .Combine(buildProjectDirectory);

        context.RegisterSourceOutput(input, static (spc, state) =>
            EmitShaderMetadata(
                spc,
                state.Left.Left.Left,
                state.Left.Left.Right,
                state.Left.Right,
                state.Right));
    }

    private static void EmitShaderMetadata(
        SourceProductionContext context,
        bool hasStringName,
        EquatableArray<ShaderFileParseResult> shaderFiles,
        string projectDirectory,
        string buildProjectDirectory)
    {
        if (shaderFiles.IsDefaultOrEmpty)
        {
            return;
        }

        var rootDir = !string.IsNullOrEmpty(projectDirectory) ? projectDirectory : buildProjectDirectory;
        var resolvedEntries = ResolveShaderEntries(shaderFiles, rootDir);
        var generatedShaders = BuildGeneratedShaders(context, resolvedEntries);
        if (generatedShaders.Count == 0)
        {
            return;
        }

        var source = GenerateShaderParamsSource(generatedShaders, hasStringName);
        context.AddSource(
            "GFramework_Godot_Generated_ShaderParams.g.cs",
            SourceText.From(source, Encoding.UTF8));
    }

    private static ResolvedShaderEntry[] ResolveShaderEntries(
        EquatableArray<ShaderFileParseResult> shaderFiles,
        string rootDir)
    {
        var entries = new List<ResolvedShaderEntry>(shaderFiles.Length);
        foreach (var file in shaderFiles)
        {
            var relativePath = ComputeRelativeResourcePath(file.FilePath, rootDir);
            var stem = Path.GetFileNameWithoutExtension(relativePath);
            var baseName = SanitizeIdentifier(stem, "Shader");
            if (IsReservedShaderClassName(baseName))
            {
                baseName += "Shader";
            }

            entries.Add(new ResolvedShaderEntry(file, relativePath, "res://" + relativePath, baseName));
        }

        entries.Sort(static (left, right) =>
        {
            var relCmp = StringComparer.OrdinalIgnoreCase.Compare(left.RelativePath, right.RelativePath);
            return relCmp != 0
                ? relCmp
                : StringComparer.Ordinal.Compare(left.File.FilePath, right.File.FilePath);
        });
        return [.. entries];
    }

    private static List<GeneratedShaderClass> BuildGeneratedShaders(
        SourceProductionContext context,
        ResolvedShaderEntry[] orderedEntries)
    {
        var baseNameCounts = CountBaseNames(orderedEntries);
        var usedClassNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "ShaderParams",
            "Equals",
            "GetHashCode",
            "GetType",
            "ToString",
            "ReferenceEquals",
        };
        var results = new List<GeneratedShaderClass>(orderedEntries.Length);

        foreach (var entry in orderedEntries)
        {
            var hasBaseCollision = baseNameCounts[entry.BaseClassName] > 1;
            var candidateClassName = hasBaseCollision
                ? BuildDisambiguatedClassName(entry.RelativePath, entry.BaseClassName)
                : entry.BaseClassName;
            var resolvedClassName = ReserveUniqueClassName(usedClassNames, candidateClassName);

            if (hasBaseCollision)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    GodotShaderDiagnostics.ShaderNameCollision,
                    Location.Create(entry.File.FilePath, default, default),
                    entry.RelativePath,
                    entry.BaseClassName,
                    resolvedClassName));
            }

            var uniforms = BuildUniformMembers(context, entry.File.FilePath, resolvedClassName, entry.File.Uniforms);
            results.Add(new GeneratedShaderClass(resolvedClassName, entry.ResourcePath, uniforms));
        }

        return results;
    }

    private static Dictionary<string, int> CountBaseNames(ResolvedShaderEntry[] entries)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            counts.TryGetValue(entry.BaseClassName, out var count);
            counts[entry.BaseClassName] = count + 1;
        }

        return counts;
    }

    private static string BuildDisambiguatedClassName(string relativePath, string fallbackBaseName)
    {
        var withoutExt = StripExtension(relativePath);
        var candidate = SanitizeIdentifier(withoutExt, fallbackBaseName);
        if (IsReservedShaderClassName(candidate))
        {
            candidate += "Shader";
        }

        return candidate;
    }

    private static string ReserveUniqueClassName(HashSet<string> usedClassNames, string candidate)
    {
        if (usedClassNames.Add(candidate))
        {
            return candidate;
        }

        var suffix = 2;
        string next;
        do
        {
            next = $"{candidate}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!usedClassNames.Add(next));

        return next;
    }

    private static IReadOnlyList<GeneratedShaderUniform> BuildUniformMembers(
        SourceProductionContext context,
        string filePath,
        string shaderClassName,
        EquatableArray<ShaderUniformEntry> uniforms)
    {
        var reservedKeywords = new HashSet<string>(StringComparer.Ordinal)
        {
            shaderClassName,
            "ShaderParams",
            "ResourcePath",
            "AllUniforms",
            "Equals",
            "GetHashCode",
            "GetType",
            "ToString",
            "ReferenceEquals",
        };
        var usedIdentifiers = new HashSet<string>(reservedKeywords, StringComparer.Ordinal);
        var members = new List<GeneratedShaderUniform>(uniforms.Length);

        foreach (var uniform in uniforms)
        {
            var baseId = SanitizeIdentifier(uniform.Name, "Uniform");
            if (reservedKeywords.Contains(baseId))
            {
                baseId += "Uniform";
            }

            var identifier = ReserveUniqueUniformIdentifier(context, usedIdentifiers, filePath, uniform.Name, baseId);
            members.Add(new GeneratedShaderUniform(uniform.Name, uniform.GlslType, identifier));
        }

        return members;
    }

    private static string ReserveUniqueUniformIdentifier(
        SourceProductionContext context,
        HashSet<string> usedIdentifiers,
        string filePath,
        string rawName,
        string baseIdentifier)
    {
        if (TryReserveNamePair(usedIdentifiers, baseIdentifier))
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
        while (!TryReserveNamePair(usedIdentifiers, candidate));

        context.ReportDiagnostic(Diagnostic.Create(
            GodotShaderDiagnostics.UniformIdentifierCollision,
            Location.Create(filePath, default, default),
            rawName,
            filePath,
            baseIdentifier));

        return candidate;
    }

    private static bool TryReserveNamePair(HashSet<string> usedIdentifiers, string candidate)
    {
        var nameConst = candidate + "Name";
        if (usedIdentifiers.Contains(candidate) || usedIdentifiers.Contains(nameConst))
        {
            return false;
        }

        usedIdentifiers.Add(candidate);
        usedIdentifiers.Add(nameConst);
        return true;
    }

    private static bool IsReservedShaderClassName(string name) =>
        name is "ShaderParams" or "Equals" or "GetHashCode" or "GetType" or "ToString" or "ReferenceEquals";

    private readonly record struct ResolvedShaderEntry(
        ShaderFileParseResult File,
        string RelativePath,
        string ResourcePath,
        string BaseClassName);
}
