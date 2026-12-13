// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Authority;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Packaging;

/// <summary>
///     验证可选网络包的依赖隔离边界与 transitive global usings 构建产物契约。
/// </summary>
[TestFixture]
[Category("Contract")]
public sealed class NetworkingPackageBoundaryTests
{
    [TestCase("GFramework.csproj")]
    [TestCase("GFramework.Core/GFramework.Core.csproj")]
    [TestCase("GFramework.Core.Abstractions/GFramework.Core.Abstractions.csproj")]
    [TestCase("GFramework.Game/GFramework.Game.csproj")]
    [TestCase("GFramework.Game.Abstractions/GFramework.Game.Abstractions.csproj")]
    [TestCase("GFramework.Godot/GFramework.Godot.csproj")]
    public void CoreGameGodotAndMetaPackageMustNotDependOnNetworkingPackages(string relativeProjectPath)
    {
        var repositoryRoot = ResolveRepositoryRoot();
        var projectPath = Path.Combine(repositoryRoot, relativeProjectPath);
        Assert.That(File.Exists(projectPath), Is.True, $"Project file not found: {projectPath}");

        var document = XDocument.Load(projectPath);
        foreach (var element in document.Descendants())
        {
            var localName = element.Name.LocalName;
            if (!string.Equals(localName, "ProjectReference", StringComparison.Ordinal)
                && !string.Equals(localName, "PackageReference", StringComparison.Ordinal))
            {
                continue;
            }

            var include = element.Attribute("Include")?.Value ?? string.Empty;
            Assert.That(
                include,
                Does.Not.Contain("Networking").IgnoreCase,
                $"{relativeProjectPath} must stay free of optional networking dependencies: {include}");
        }
    }

    [Test]
    public void NetworkingAbstractionsBuildGeneratesTransitiveGlobalUsingsProps()
    {
        var repositoryRoot = ResolveRepositoryRoot();
        var abstractionsPropsPath = Path.Combine(
            repositoryRoot,
            "GFramework.Networking.Abstractions",
            "obj",
            "gframework",
            "GeWuYou.GFramework.Networking.Abstractions.props");

        Assert.That(File.Exists(abstractionsPropsPath), Is.True, $"Expected props file: {abstractionsPropsPath}");

        var abstractionsProps = File.ReadAllText(abstractionsPropsPath);
        Assert.That(abstractionsProps, Does.Contain(typeof(NetworkingConstants).Namespace!));
        Assert.That(abstractionsProps, Does.Contain("Remove=\"@(GFrameworkExcludedUsing)\""));
        Assert.That(typeof(HostSeatAuthority).Namespace, Is.EqualTo("GFramework.Networking.Authority"));
    }

    [TestCase("GFramework.Networking.Abstractions/GFramework.Networking.Abstractions.csproj")]
    [TestCase("GFramework.Networking/GFramework.Networking.csproj")]
    [TestCase("GFramework.Networking.Steam/GFramework.Networking.Steam.csproj")]
    [TestCase("GFramework.Godot.Networking/GFramework.Godot.Networking.csproj")]
    public void NetworkingPackagesEnableTransitiveGlobalUsingsAndPackageReadme(string relativeProjectPath)
    {
        var repositoryRoot = ResolveRepositoryRoot();
        var projectPath = Path.Combine(repositoryRoot, relativeProjectPath);
        var document = XDocument.Load(projectPath);

        var enabled = false;
        var readmeFile = string.Empty;
        foreach (var element in document.Descendants())
        {
            if (string.Equals(element.Name.LocalName, "EnableGFrameworkPackageTransitiveGlobalUsings", StringComparison.Ordinal))
            {
                enabled = string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase);
            }
            else if (string.Equals(element.Name.LocalName, "PackageReadmeFile", StringComparison.Ordinal))
            {
                readmeFile = element.Value.Trim();
            }
        }

        Assert.That(enabled, Is.True, $"{relativeProjectPath} must enable transitive global usings.");
        Assert.That(readmeFile, Is.EqualTo("README.md"), $"{relativeProjectPath} must pack README.md.");
    }

    private static string ResolveRepositoryRoot([CallerFilePath] string sourceFilePath = "")
    {
        var directory = Path.GetDirectoryName(sourceFilePath)
                        ?? throw new DirectoryNotFoundException(
                            $"Could not determine directory for {sourceFilePath}");
        return Path.GetFullPath(Path.Combine(directory, "..", ".."));
    }
}
