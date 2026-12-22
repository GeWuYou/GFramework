// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using GFramework.Core.Diagnostics;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="DiagnosticTextSanitizer" /> 与 <see cref="DiagnosticSessionJournal" />
///     的路径脱敏、无 BOM UTF-8 落盘、滚动保留策略、崩溃留痕与上次异常退出检测契约。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class DiagnosticSessionJournalTests
{
    /// <summary>
    ///     验证 <see cref="DiagnosticTextSanitizer.StripUtf8Bom" /> 与 <see cref="DiagnosticTextSanitizer.SanitizePathAndSecrets" />
    ///     可剥离 UTF-8 BOM 并将多平台用户主目录前缀脱敏为 <c>&lt;USER_DIR&gt;</c> 同时保留相对子路径。
    /// </summary>
    [Test]
    public void Sanitizer_ShouldStripBomAndRedactCrossPlatformUserDirectories()
    {
        Assert.Multiple(() =>
        {
            Assert.That(DiagnosticTextSanitizer.StripUtf8Bom(null), Is.EqualTo(string.Empty));
            Assert.That(DiagnosticTextSanitizer.StripUtf8Bom(string.Empty), Is.EqualTo(string.Empty));
            Assert.That(DiagnosticTextSanitizer.StripUtf8Bom("plain"), Is.EqualTo("plain"));
            Assert.That(DiagnosticTextSanitizer.StripUtf8Bom("\uFEFF\uFEFFhello"), Is.EqualTo("hello"));
        });

        const string raw =
            "\uFEFFwin=C:\\Users\\Alice\\AppData\\Local\\app.log " +
            "winSlash=D:/Users/Bob/save.json " +
            "linux=/home/charlie/project/src/Main.cs:42 " +
            "mac=/Users/dana/Library/Logs/runtime.log";

        var sanitized = DiagnosticTextSanitizer.SanitizePathAndSecrets(raw);
        Assert.Multiple(() =>
        {
            Assert.That(sanitized.StartsWith('\uFEFF'), Is.False);
            Assert.That(sanitized, Does.Contain("win=<USER_DIR>\\AppData\\Local\\app.log"));
            Assert.That(sanitized, Does.Contain("winSlash=<USER_DIR>/save.json"));
            Assert.That(sanitized, Does.Contain("linux=<USER_DIR>/project/src/Main.cs:42"));
            Assert.That(sanitized, Does.Contain("mac=<USER_DIR>/Library/Logs/runtime.log"));
            Assert.That(sanitized, Does.Not.Contain("Alice"));
            Assert.That(sanitized, Does.Not.Contain("Bob"));
            Assert.That(sanitized, Does.Not.Contain("charlie"));
            Assert.That(sanitized, Does.Not.Contain("dana"));
        });
    }

    /// <summary>
    ///     验证 <see cref="DiagnosticTextSanitizer.ReadUtf8Tail" /> 的并发共享读取、BOM 剥离、尾部截断行对齐及脱敏开关。
    /// </summary>
    [Test]
    public void ReadUtf8Tail_ShouldStripBomAlignTruncatedTailAndSupportSharedRead()
    {
        var tempDir = CreateTempDir();
        try
        {
            var filePath = Path.Combine(tempDir, "runtime.log");
            var sb = new StringBuilder();
            for (var i = 0; i < 200; i++)
            {
                sb.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"line-{i:000} path=/home/tester/work/item_{i:000}.txt"));
            }

            // 故意写入带 UTF-8 BOM 的测试日志，验证读取时自动剥离。
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            using var writerLock = new FileStream(filePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            var fullRead = DiagnosticTextSanitizer.ReadUtf8Tail(filePath, maxBytes: 1024 * 1024, sanitize: false);
            Assert.Multiple(() =>
            {
                Assert.That(fullRead.StartsWith('\uFEFF'), Is.False);
                Assert.That(fullRead, Does.StartWith("line-000 "));
                Assert.That(fullRead, Does.Contain("/home/tester/work/item_000.txt"));
                Assert.That(fullRead, Does.Not.Contain("truncated to last"));
            });

            var tailRead = DiagnosticTextSanitizer.ReadUtf8Tail(filePath, maxBytes: 2048, sanitize: true);
            Assert.Multiple(() =>
            {
                Assert.That(tailRead, Does.StartWith("... (truncated to last 2 KB of runtime.log) ...\n"));
                Assert.That(tailRead, Does.Contain("line-199 path=<USER_DIR>/work/item_199.txt"));
                Assert.That(tailRead, Does.Not.Contain("/home/tester"));
                var lines = tailRead.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                Assert.That(lines[1], Does.StartWith("line-"));
            });
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    /// <summary>
    ///     验证会话目录 5 份滚动保留策略、正常/异常退出检测与最新优先枚举。
    /// </summary>
    [Test]
    public void SessionJournal_ShouldEnforceRollingRetentionAndDetectPreviousUncleanSession()
    {
        var tempDir = CreateTempDir();
        try
        {
            var baseUtc = new DateTime(2026, 4, 1, 10, 0, 0, DateTimeKind.Utc);
            RunSequentialSessions(tempDir, baseUtc);

            var retainedNames = Directory.GetDirectories(Path.Combine(tempDir, "sessions"))
                .Select(Path.GetFileName)
                .OrderBy(static n => n, StringComparer.Ordinal)
                .ToArray();
            Assert.That(
                retainedNames,
                Is.EqualTo(new[]
                {
                    "20260401_100003_0003",
                    "20260401_100004_0004",
                    "20260401_100005_0005",
                    "20260401_100006_0006",
                    "20260401_100007_0007",
                }));

            var latestJournal = new DiagnosticSessionJournal(
                tempDir,
                maxRetainedSessions: 5,
                sessionId: "20260401_100008_0008",
                startedUtc: baseUtc.AddMinutes(8));
            Assert.That(latestJournal.StartSession("1.0.8")?.SessionId, Is.EqualTo("20260401_100006_0006"));

            var excludingCurrent = latestJournal.EnumerateRecentSessions(maxCount: 2, excludeCurrent: true);
            var includingCurrent = latestJournal.EnumerateRecentSessions(maxCount: 2, excludeCurrent: false);
            Assert.Multiple(() =>
            {
                Assert.That(excludingCurrent, Has.Count.EqualTo(2));
                Assert.That(excludingCurrent[0].Metadata.SessionId, Is.EqualTo("20260401_100007_0007"));
                Assert.That(excludingCurrent[1].Metadata.SessionId, Is.EqualTo("20260401_100006_0006"));
                Assert.That(includingCurrent[0].Metadata.SessionId, Is.EqualTo("20260401_100008_0008"));
            });
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    /// <summary>
    ///     验证崩溃报告脱敏落盘、无 BOM 编码保证与后续会话异常退出检测。
    /// </summary>
    [Test]
    public void SessionJournal_WriteCrashReport_ShouldSanitizePersistBomFreeAndFlagNextSession()
    {
        var tempDir = CreateTempDir();
        try
        {
            const string sharedSessionId = "20260402_120000_abcd";
            var journal = new DiagnosticSessionJournal(
                tempDir,
                maxRetainedSessions: 5,
                sessionId: sharedSessionId,
                startedUtc: new DateTime(2026, 4, 2, 12, 0, 0, DateTimeKind.Utc));
            Assert.That(journal.StartSession("2.1.0"), Is.Null);

            var captured = CaptureSampleException();
            Assert.That(journal.WriteCrashReport(captured, "scene=/home/alice/scenes/boot.tscn"), Is.True);
            Assert.That(journal.WriteCrashReport(null), Is.False);

            var crashPath = Path.Combine(journal.SessionDirectory, DiagnosticSessionJournal.CrashReportFileName);
            AssertNoUtf8Bom(crashPath);
            AssertNoUtf8Bom(Path.Combine(journal.SessionDirectory, DiagnosticSessionJournal.MetadataFileName));

            var crashReport = JsonSerializer.Deserialize<DiagnosticCrashReport>(File.ReadAllText(crashPath, Encoding.UTF8));
            Assert.That(crashReport, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(crashReport!.SessionId, Is.EqualTo(sharedSessionId));
                Assert.That(crashReport.ExceptionType, Is.EqualTo("System.InvalidOperationException"));
                Assert.That(crashReport.Message, Does.Contain("<USER_DIR>\\save\\slot1.dat"));
                Assert.That(crashReport.Message, Does.Not.Contain("Alice"));
                Assert.That(crashReport.ContextSummary, Is.EqualTo("scene=<USER_DIR>/scenes/boot.tscn"));
                Assert.That(journal.CurrentMetadata?.CrashDetected, Is.True);
                Assert.That(journal.CurrentMetadata?.CrashSummary, Does.Contain("<USER_DIR>\\save\\slot1.dat"));
            });

            var nextJournal = new DiagnosticSessionJournal(
                tempDir,
                startedUtc: new DateTime(2026, 4, 2, 12, 5, 0, DateTimeKind.Utc));
            var unclean = nextJournal.StartSession("2.1.0");
            Assert.Multiple(() =>
            {
                Assert.That(unclean?.SessionId, Is.EqualTo(sharedSessionId));
                Assert.That(unclean?.CrashDetected, Is.True);
                Assert.That(unclean?.CleanShutdown, Is.False);
            });
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    /// <summary>
    ///     验证同会话产物原子写入、BOM 剥离读取及路径穿越与非法 SessionId 拒绝契约。
    /// </summary>
    [Test]
    public void SessionJournal_ArtifactsAndSecurityGuards_ShouldStripBomAndRejectTraversal()
    {
        var tempDir = CreateTempDir();
        try
        {
            var journal = new DiagnosticSessionJournal(
                tempDir,
                maxRetainedSessions: 5,
                sessionId: "20260402_120000_beef",
                startedUtc: new DateTime(2026, 4, 2, 12, 0, 0, DateTimeKind.Utc));
            _ = journal.StartSession("2.1.0");

            var artifactPath = journal.WriteArtifact("notes/summary.txt", "session-ok");
            Assert.That(File.Exists(artifactPath), Is.True);
            AssertNoUtf8Bom(artifactPath);

            File.WriteAllText(
                Path.Combine(journal.SessionDirectory, "bom_artifact.txt"),
                "payload-without-bom",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            var snapshots = journal.EnumerateRecentSessions(maxCount: 1, excludeCurrent: false);
            Assert.Multiple(() =>
            {
                Assert.That(snapshots, Has.Count.EqualTo(1));
                Assert.That(snapshots[0].Artifacts["notes/summary.txt"], Is.EqualTo("session-ok"));
                Assert.That(snapshots[0].Artifacts["bom_artifact.txt"], Is.EqualTo("payload-without-bom"));
                Assert.That(snapshots[0].TryReadArtifact("bom_artifact.txt"), Is.EqualTo("payload-without-bom"));
                Assert.That(snapshots[0].TryReadArtifact("../escape.txt"), Is.Null);
            });

            Assert.Throws<ArgumentException>(() => journal.WriteArtifact("../escape.txt", "bad"));
            Assert.Throws<ArgumentException>(() => journal.WriteArtifact("/abs.txt", "bad"));
            Assert.Throws<ArgumentException>(() => journal.WriteArtifact("C:\\abs.txt", "bad"));
            Assert.Throws<ArgumentException>(() => journal.WriteArtifact(string.Empty, "bad"));
            Assert.Throws<ArgumentException>(() => _ = new DiagnosticSessionJournal(tempDir, sessionId: "../evil"));
            Assert.Throws<ArgumentException>(() => _ = new DiagnosticSessionJournal(tempDir, sessionId: "a/b"));
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    private static void RunSequentialSessions(string tempDir, DateTime baseUtc)
    {
        for (var i = 1; i <= 7; i++)
        {
            var sessionId = string.Create(CultureInfo.InvariantCulture, $"20260401_10000{i}_000{i}");
            var journal = new DiagnosticSessionJournal(
                tempDir,
                maxRetainedSessions: 5,
                sessionId: sessionId,
                startedUtc: baseUtc.AddMinutes(i));

            var previousUnclean = journal.StartSession(string.Create(CultureInfo.InvariantCulture, $"1.0.{i}"));
            if (i == 4)
            {
                Assert.That(previousUnclean?.SessionId, Is.EqualTo("20260401_100003_0003"));
            }

            if (i is not 3 and not 6)
            {
                journal.MarkCleanShutdown();
            }

            if (i == 7)
            {
                Assert.That(previousUnclean?.SessionId, Is.EqualTo("20260401_100006_0006"));
            }
        }
    }

    private static Exception CaptureSampleException()
    {
        try
        {
            throw new InvalidOperationException("Failed reading C:\\Users\\Alice\\save\\slot1.dat");
        }
        catch (InvalidOperationException ex)
        {
            return ex;
        }
    }

    private static void AssertNoUtf8Bom(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var hasBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        Assert.That(hasBom, Is.False, $"File '{path}' must be written in UTF-8 without BOM.");
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"gframework_diag_journal_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void DeleteTempDir(string dir)
    {
        if (Directory.Exists(dir))
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
