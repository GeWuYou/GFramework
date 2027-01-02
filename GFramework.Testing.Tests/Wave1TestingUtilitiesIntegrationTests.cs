// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Text;
using GFramework.Testing.Contracts;
using NUnit.Framework;

namespace GFramework.Testing.Tests;

/// <summary>
///     临时目录文件系统集成测试：验证 <see cref="ReflectionGateContractAssert.Evaluate(string, ReflectionGateOptions)" />
///     的目录遍历、构建输出目录排除、生成文件过滤与白名单行为。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class Wave1TestingUtilitiesIntegrationTests
{
    /// <summary>
    ///     验证真实目录扫描会自动跳过 <c>bin/</c>、<c>obj/</c> 与 <c>*.g.cs</c>，按白名单放行指定文件与目录前缀，
    ///     并准确报告违规文件的归一化相对路径与行号。
    /// </summary>
    [Test]
    public void ReflectionGate_DirectoryScan_Should_SkipBuildAndGeneratedFilesAndDetectViolations()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"gf-reflection-gate-{Guid.NewGuid():N}");
        try
        {
            WriteFile(tempRoot, "Core/Clean.cs", "namespace Sample.Core;\npublic sealed class Clean {}\n");
            WriteFile(tempRoot, "Core/Generated.g.cs", "using System.Reflection;\npublic sealed class Gen { public dynamic? X; }\n");
            WriteFile(tempRoot, "bin/Debug/Ignored.cs", "using Godot;\npublic sealed class BinIgnored {}\n");
            WriteFile(tempRoot, "obj/Release/Ignored.cs", "using System.Reflection;\npublic sealed class ObjIgnored {}\n");
            WriteFile(tempRoot, "AllowedDir/Bridge.cs", "using Godot;\npublic sealed class Bridge {}\n");
            WriteFile(tempRoot, "Core/Whitelisted.cs", "public sealed class Whitelisted { public dynamic? Tag; }\n");
            WriteFile(tempRoot, "Core/Broken.cs", "using System.Text.Json;\nnamespace Sample.Core;\npublic sealed class Broken { public string Bad(object x) => JsonSerializer.Serialize(x); }\n");

            var options = new ReflectionGateOptions
            {
                AllowedRelativeFiles = ["Core/Whitelisted.cs"],
                AllowedPathPrefixes = ["AllowedDir/"],
            };

            var report = ReflectionGateContractAssert.Evaluate(tempRoot, options);
            Assert.Multiple(() =>
            {
                Assert.That(report.Passed, Is.False);
                Assert.That(report.ScannedFileCount, Is.EqualTo(2));
                Assert.That(report.SkippedFileCount, Is.EqualTo(3));
                Assert.That(report.Violations, Has.Count.EqualTo(1));
                Assert.That(report.Violations[0].RelativePath, Is.EqualTo("Core/Broken.cs"));
                Assert.That(report.Violations[0].RuleId, Is.EqualTo(ReflectionGateOptions.ReflectionJsonRuleId));
                Assert.That(report.Violations[0].LineNumber, Is.EqualTo(3));
            });

            Assert.Throws<ReflectionGateViolationException>(() =>
                ReflectionGateContractAssert.AssertNoViolations(tempRoot, options));

            File.Delete(Path.Combine(tempRoot, "Core", "Broken.cs"));
            Assert.DoesNotThrow(() => ReflectionGateContractAssert.AssertNoViolations(tempRoot, options));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static void WriteFile(string root, string relativePath, string content)
    {
        var fullPath = Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fullPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
