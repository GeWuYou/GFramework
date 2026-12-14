// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.IO.Compression;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="ZipDiagnosticBundleWriter" /> 的压缩包写入、原子覆盖与路径穿越防护。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class ZipDiagnosticBundleWriterTests
{
    /// <summary>
    ///     验证多条目 UTF-8 写入与原子覆盖替换。
    /// </summary>
    [Test]
    public void WriteZip_ShouldWriteEntriesAndOverwriteAtomically()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gframework_diag_zip_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var writer = new ZipDiagnosticBundleWriter();
            var zipPath = Path.Combine(tempDir, "bundle.zip");

            var size1 = writer.WriteZip(zipPath,
            [
                new DiagnosticBundleEntry("summary.txt", "first-pass"),
                new DiagnosticBundleEntry("nested\\metrics.json", "{\"fps\":60}"),
            ]);
            Assert.That(size1, Is.GreaterThan(0));

            var size2 = writer.WriteZip(zipPath,
            [
                new DiagnosticBundleEntry("summary.txt", "second-pass"),
            ]);
            Assert.That(size2, Is.GreaterThan(0));

            using var archive = ZipFile.OpenRead(zipPath);
            Assert.That(archive.Entries, Has.Count.EqualTo(1));
            using var reader = new StreamReader(archive.GetEntry("summary.txt")!.Open());
            Assert.That(reader.ReadToEnd(), Is.EqualTo("second-pass"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>
    ///     验证非法条目路径（目录穿越、绝对路径、重复路径、空路径）会被拒绝。
    /// </summary>
    [Test]
    public void WriteZip_InvalidOrDuplicateEntryPaths_ShouldThrowArgumentException()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"gframework_diag_invalid_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var writer = new ZipDiagnosticBundleWriter();
            var zipPath = Path.Combine(tempDir, "invalid.zip");

            Assert.Throws<ArgumentException>(() =>
                writer.WriteZip(zipPath, [new DiagnosticBundleEntry("../escape.txt", "x")]));
            Assert.Throws<ArgumentException>(() =>
                writer.WriteZip(zipPath, [new DiagnosticBundleEntry("/root.txt", "x")]));
            Assert.Throws<ArgumentException>(() =>
                writer.WriteZip(zipPath, [new DiagnosticBundleEntry(string.Empty, "x")]));
            Assert.Throws<ArgumentException>(() =>
                writer.WriteZip(zipPath,
                [
                    new DiagnosticBundleEntry("dup.txt", "a"),
                    new DiagnosticBundleEntry("DUP.TXT", "b"),
                ]));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
