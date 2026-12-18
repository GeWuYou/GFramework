// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Analyzers.Size;
using GFramework.Analyzers.Tests.Helpers;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Analyzers.Tests.Size;

/// <summary>Checks source identity independently of aggregate size settings.</summary>
[TestFixture]
public sealed class PartialFileBaselineAnalyzerTests
{
    /// <summary>Supplies a virtual source inventory without requiring a physical project.</summary>
    private sealed class Inventory(string content) : AdditionalText
    {
        /// <summary>Places the manifest beside the root source file to test relative resolution.</summary>
        public override string Path => "src/GFramework.Partials.txt";

        /// <summary>Returns the exact manifest text for the current test case.</summary>
        /// <param name="cancellationToken">Unused because the manifest is already in memory.</param>
        /// <returns>The source text passed to the analyzer.</returns>
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content);
    }

    /// <summary>Generated parts and unrelated types must not change the inventory.</summary>
    [TestCase("Demo.Run|A.cs\nDemo.Run|parts/B.cs", 0)]
    [TestCase("Demo.Run|A.cs\nDemo.Run|parts/C.cs", 2)]
    [TestCase("Demo.Run|A.cs", 1)]
    [TestCase("Demo.Run|A.cs\nDemo.Run|parts\\B.cs", 0)]
    [TestCase("Demo.Run|A.cs\nDemo.Run|A.cs\nDemo.Run|parts/B.cs", 1)]
    [TestCase("Removed|A.cs", 1)]
    [TestCase("Demo.Run|../B.cs", 2)]
    [TestCase("", 1)]
    public async Task ComparesDeclaredPaths(string manifest, int count)
    {
        var results = await AnalyzerTestRunner.AnalyzeAsync<PartialFileBaselineAnalyzer>(
            [("src/A.cs", "namespace Demo; partial class Run {}"),
             ("src/parts/B.cs", "namespace Demo; partial class Run {}"),
             ("src/C.g.cs", "namespace Demo; partial class Run {}"),
             ("src/Generator/RunExtra.cs", "namespace Demo; partial class Run {}"),
             ("src/D.cs", "namespace Other; class Run {}")],
            editorConfig: "root = true\n[src/Generator/*.cs]\ngenerated_code = true",
            additionalFiles: [new Inventory(manifest)]).ConfigureAwait(false);
        Assert.That(results, Has.Length.EqualTo(count));
        Assert.That(results, Has.All.Property("Id").EqualTo("GF_Size_004"));
    }
}
