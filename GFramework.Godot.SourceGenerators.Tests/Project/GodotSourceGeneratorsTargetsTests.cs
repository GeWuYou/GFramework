// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Xml.Linq;

namespace GFramework.Godot.SourceGenerators.Tests.Project;

/// <summary>
///     验证 <c>GeWuYou.GFramework.Godot.SourceGenerators.targets</c> 的打包与消费契约，
///     防止重复注入分析器或重复追加 <c>project.godot</c> 到 <c>AdditionalFiles</c>。
/// </summary>
[TestFixture]
[Category("Contract")]
public sealed class GodotSourceGeneratorsTargetsTests
{
    /// <summary>
    ///     验证 targets 不再手动注入 <c>Analyzer</c> 项（由 NuGet <c>analyzers/dotnet/cs</c> 布局自动加载）。
    /// </summary>
    [Test]
    public void Targets_ShouldNotDuplicateNuGetAnalyzerEntries()
    {
        var document = LoadTargetsDocument();
        var ns = document.Root!.Name.Namespace;

        var analyzerElements = document.Descendants(ns + "Analyzer").ToArray();

        Assert.That(analyzerElements, Is.Empty);
    }

    /// <summary>
    ///     验证 targets 提供 <c>GFrameworkAutoIncludeGodotProjectFile</c> 开关，
    ///     并在追加 <c>AdditionalFiles</c> 前对消费者已显式声明的 <c>project.godot</c> 去重。
    /// </summary>
    [Test]
    public void Targets_ShouldGateAndDeduplicateProjectGodotAdditionalFile()
    {
        var document = LoadTargetsDocument();
        var ns = document.Root!.Name.Namespace;

        var toggleElement = document.Descendants(ns + "GFrameworkAutoIncludeGodotProjectFile").SingleOrDefault();
        var ensureTarget = document.Descendants(ns + "Target")
            .SingleOrDefault(element => string.Equals(
                element.Attribute("Name")?.Value,
                "GFrameworkEnsureGodotProjectAdditionalFile",
                StringComparison.Ordinal));
        var existingFilter = document.Descendants(ns + "_GFrameworkExistingGodotProjectFile").SingleOrDefault();
        var additionalFile = document.Descendants(ns + "AdditionalFiles").SingleOrDefault();
        var validateTarget = document.Descendants(ns + "Target")
            .SingleOrDefault(element => string.Equals(
                element.Attribute("Name")?.Value,
                "ValidateGFrameworkGodotProjectFileName",
                StringComparison.Ordinal));
        var topLevelProperties = document.Root!
            .Elements(ns + "PropertyGroup")
            .Elements()
            .Select(element => element.Name.LocalName)
            .ToArray();
        var compilerVisibleProperties = document.Descendants(ns + "CompilerVisibleProperty")
            .Select(element => element.Attribute("Include")?.Value)
            .ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(toggleElement, Is.Not.Null);
            Assert.That(toggleElement!.Value, Is.EqualTo("true"));
            Assert.That(ensureTarget, Is.Not.Null);
            Assert.That(ensureTarget!.Attribute("Condition")?.Value, Does.Contain("GFrameworkAutoIncludeGodotProjectFile"));
            Assert.That(ensureTarget.Descendants(ns + "_GFrameworkGodotProjectFilePath").SingleOrDefault(), Is.Not.Null);
            Assert.That(existingFilter, Is.Not.Null);
            Assert.That(additionalFile, Is.Not.Null);
            Assert.That(additionalFile!.Attribute("Condition")?.Value, Does.Contain("_GFrameworkExistingGodotProjectFile"));
            Assert.That(validateTarget, Is.Not.Null);
            Assert.That(validateTarget!.Descendants(ns + "_GFrameworkGodotProjectFilePath").SingleOrDefault(), Is.Not.Null);
            Assert.That(validateTarget.Descendants(ns + "_GFrameworkGodotProjectFileName").SingleOrDefault(), Is.Not.Null);
            Assert.That(topLevelProperties, Does.Not.Contain("_GFrameworkGodotProjectFilePath"));
            Assert.That(topLevelProperties, Does.Not.Contain("_GFrameworkGodotProjectFileName"));
            Assert.That(compilerVisibleProperties, Does.Contain("GFrameworkLocalizationNamespace"));
            Assert.That(compilerVisibleProperties, Does.Contain("GFrameworkLocalizationDefaultLocale"));
        });
    }

    private static XDocument LoadTargetsDocument()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "GFramework.Godot.SourceGenerators",
                "GeWuYou.GFramework.Godot.SourceGenerators.targets");
            if (File.Exists(candidate))
            {
                return XDocument.Load(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not locate GeWuYou.GFramework.Godot.SourceGenerators.targets.");
    }
}
