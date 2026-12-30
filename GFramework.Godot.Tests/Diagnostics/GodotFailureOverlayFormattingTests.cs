// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Diagnostics;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="GodotFailureOverlay" /> 的纯托管错误摘要规范化与脱敏致命错误报告格式化逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotFailureOverlayFormattingTests
{
    /// <summary>验证错误标题与完整报告会对敏感路径脱敏、包含会话标识与异常类型，并安全处理空白输入。</summary>
    [Test]
    public void FormatFailureReport_Should_SanitizePathsAndFormatSections()
    {
        var ex = new InvalidOperationException("Failed reading /home/alice/project/data.bin");
        var headlineFromSummary = GodotFailureOverlay.FormatSummaryHeadline("Crash in /home/alice/run\nsecond line");
        var headlineFromException = GodotFailureOverlay.FormatSummaryHeadline(summary: null, ex);
        var fallbackHeadline = GodotFailureOverlay.FormatSummaryHeadline("   ");

        var report = GodotFailureOverlay.FormatFailureReport(
            "Startup failure",
            "Loaded from /home/alice/cfg.json",
            ex,
            sessionId: "20260401_000001_abcd");

        Assert.Multiple(() =>
        {
            Assert.That(headlineFromSummary, Does.Not.Contain("/home/alice"));
            Assert.That(headlineFromSummary, Does.Not.Contain("\n"));
            Assert.That(headlineFromException, Does.Contain("InvalidOperationException"));
            Assert.That(fallbackHeadline, Is.EqualTo("Unexpected runtime failure."));
            Assert.That(report, Does.Contain("=== Fatal Error Report ==="));
            Assert.That(report, Does.Contain("SessionId    : 20260401_000001_abcd"));
            Assert.That(report, Does.Contain("--- Details ---"));
            Assert.That(report, Does.Contain("--- Exception ---"));
            Assert.That(report, Does.Not.Contain("/home/alice"));
            Assert.That(report, Does.Contain("<USER_DIR>"));
        });
    }
}
