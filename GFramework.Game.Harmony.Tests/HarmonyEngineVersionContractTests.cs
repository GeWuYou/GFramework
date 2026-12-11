// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using NUnit.Framework;

namespace GFramework.Game.Harmony.Tests;

/// <summary>
///     Verifies that <c>HarmonyEngine</c>'s pinned runtime version matches the central package version
///     configured for <c>Lib.Harmony</c> so dependency bumps cannot silently break runtime loading.
/// </summary>
[TestFixture]
[Category("Contract")]
public sealed class HarmonyEngineVersionContractTests
{
    /// <summary>
    ///     Ensures <c>HarmonyEngine.RequiredVersion</c> matches the major.minor.build version of
    ///     <c>Lib.Harmony</c> declared in <c>Directory.Packages.props</c>.
    /// </summary>
    [Test]
    public void RequiredVersion_Should_Match_CentralPackageVersion()
    {
        var repositoryRoot = ResolveRepositoryRoot();
        var packagesPropsPath = Path.Combine(repositoryRoot, "Directory.Packages.props");
        Assert.That(File.Exists(packagesPropsPath), Is.True, $"Expected Directory.Packages.props at: {packagesPropsPath}");

        var document = XDocument.Load(packagesPropsPath);
        var harmonyVersionText = document.Descendants()
            .Where(static element => string.Equals(element.Name.LocalName, "PackageVersion", StringComparison.Ordinal))
            .Where(static element => string.Equals((string?)element.Attribute("Include"), "Lib.Harmony", StringComparison.Ordinal))
            .Select(static element => (string?)element.Attribute("Version"))
            .FirstOrDefault();

        Assert.That(harmonyVersionText, Is.Not.Null.And.Not.Empty, "Lib.Harmony PackageVersion entry was not found.");

        var normalizedPackageVersion = Version.Parse(harmonyVersionText!.Split('-', '+')[0]);
        var engineType = typeof(HarmonyModExtension).Assembly.GetType("GFramework.Game.Harmony.HarmonyEngine", throwOnError: true)!;
        var requiredVersionField = engineType.GetField("RequiredVersion", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(requiredVersionField, Is.Not.Null, "HarmonyEngine.RequiredVersion field was not found.");

        var requiredVersion = (Version)requiredVersionField!.GetValue(null)!;
        Assert.Multiple(() =>
        {
            Assert.That(requiredVersion.Major, Is.EqualTo(normalizedPackageVersion.Major));
            Assert.That(requiredVersion.Minor, Is.EqualTo(normalizedPackageVersion.Minor));
            Assert.That(requiredVersion.Build, Is.EqualTo(normalizedPackageVersion.Build));
        });
    }

    private static string ResolveRepositoryRoot([CallerFilePath] string sourceFilePath = "")
    {
        var directory = Path.GetDirectoryName(sourceFilePath)
                        ?? throw new DirectoryNotFoundException($"Unable to resolve directory for {sourceFilePath}");
        return Path.GetFullPath(Path.Combine(directory, ".."));
    }
}
