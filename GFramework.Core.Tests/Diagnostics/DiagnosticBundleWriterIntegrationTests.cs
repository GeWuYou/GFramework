// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.IO.Compression;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using NUnit.Framework;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="ZipDiagnosticBundleWriter.WriteZipWithBudget" /> 的磁盘压缩、体积裁剪与硬预算守卫。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class DiagnosticBundleWriterIntegrationTests
{
    /// <summary>验证预算 ZIP 写入在超限时先裁掉历史会话前缀，再按配置截断大日志尾部。</summary>
    [Test]
    public void ZipDiagnosticBundleWriter_WriteZipWithBudget_Should_DropPrefixesAndTrimTail()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-zip-budget-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var zipPath = Path.Combine(tempDir, "bundle.zip");
            var randomLog = BuildHighEntropyText(60_000, seed: 7);
            var historyBlob = BuildHighEntropyText(60_000, seed: 13);
            var entries = new[]
            {
                new DiagnosticBundleEntry("summary.txt", "core summary"),
                new DiagnosticBundleEntry("recent_sessions/s1/perf.log", historyBlob),
                new DiagnosticBundleEntry("godot_engine.log", randomLog),
            };

            var bytes = ZipDiagnosticBundleWriter.WriteZipWithBudget(
                zipPath,
                entries,
                new DiagnosticBundleBudgetOptions
                {
                    MaxBundleBytes = 12_000,
                    FallbackTailMaxChars = 256,
                });

            using var archive = ZipFile.OpenRead(zipPath);
            var names = archive.Entries.Select(static e => e.FullName).ToArray();
            var engineEntry = archive.GetEntry("godot_engine.log");
            using var reader = new StreamReader(engineEntry!.Open());
            var trimmedText = reader.ReadToEnd();

            Assert.Multiple(() =>
            {
                Assert.That(bytes, Is.GreaterThan(0).And.LessThanOrEqualTo(12_000));
                Assert.That(names, Does.Contain("summary.txt"));
                Assert.That(names, Does.Not.Contain("recent_sessions/s1/perf.log"));
                Assert.That(trimmedText.Length, Is.EqualTo(256));
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    /// <summary>验证不可裁剪内容超出硬预算时抛出异常且不写出超限压缩包文件。</summary>
    [Test]
    public void ZipDiagnosticBundleWriter_WriteZipWithBudget_Should_RejectOversizedUnshrinkableBundleWithoutWritingFile()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "gf-zip-hardcap-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var zipPath = Path.Combine(tempDir, "over_budget.zip");
            var entries = new[]
            {
                new DiagnosticBundleEntry("summary.txt", BuildHighEntropyText(8_000, seed: 19)),
            };

            Assert.Throws<InvalidOperationException>(() => ZipDiagnosticBundleWriter.WriteZipWithBudget(
                zipPath,
                entries,
                new DiagnosticBundleBudgetOptions { MaxBundleBytes = 512 }));
            Assert.That(File.Exists(zipPath), Is.False);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private static string BuildHighEntropyText(int length, int seed)
    {
        var rng = new Random(seed);
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = (char)('!' + rng.Next(90));
        }

        return new string(chars);
    }
}
