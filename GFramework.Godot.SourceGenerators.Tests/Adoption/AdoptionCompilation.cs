// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using GFramework.Godot.UI;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.Godot.SourceGenerators.Tests.Adoption;

/// <summary>Compiles adoption inputs against the actual Godot and framework contracts without starting native code.</summary>
internal static class AdoptionCompilation
{
    // PublicationOnly ensures thread-safe concurrent initialization without caching transient load failures;
    // the published ImmutableArray<MetadataReference> is immutable and safe to share across parallel compilations.
    private static readonly Lazy<ImmutableArray<MetadataReference>> CachedReferences =
        new(CreateMetadataReferences, LazyThreadSafetyMode.PublicationOnly);

    /// <summary>Creates a consumer compilation using the test host's resolved dependency graph.</summary>
    /// <param name="source">Expanded template or generator consumer source.</param>
    /// <returns>A compilation with actual runtime and attribute metadata.</returns>
    internal static CSharpCompilation Create(string source)
    {
        return CSharpCompilation.Create(
            "AdoptionProbe",
            [CSharpSyntaxTree.ParseText(source)],
            CachedReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static ImmutableArray<MetadataReference> CreateMetadataReferences()
    {
        var assemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Append(typeof(IGodotUiLifecycle).Assembly.Location)
            .Append(typeof(global::Godot.Node).Assembly.Location)
            .Append(typeof(global::GFramework.Godot.SourceGenerators.Abstractions.GetNodeAttribute).Assembly.Location)
            .Distinct(StringComparer.Ordinal);

        return [.. assemblies.Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))];
    }
}
