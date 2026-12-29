// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using GFramework.Godot.Acceptance;

namespace GFramework.Godot.Tests.Testing;

/// <summary>
///     验证 <see cref="GodotDevScriptParser" /> 的脚本词法拆分、等待时长解析及
///     <see cref="GodotDevScriptReport" /> 零反射 JSON 序列化。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotDevScriptParserTests
{
    private static readonly string[] ExpectedGotoArgs = ["1"];
    private static readonly string[] ExpectedWaitArgs = ["30f"];
    private static readonly string[] ExpectedCaptureArgs = ["/tmp/path with spaces/frame;01.png"];
    private static readonly string[] ExpectedUiAuditArgs = ["/tmp/a b/audit.json", "--strict"];
    private static readonly string[] ExpectedDumpStateArgs = ["/tmp/escaped \"quote\".json"];

    /// <summary>
    ///     验证分号、换行、注释行（含撇号与分号）以及含空格/分号的引号参数均可正确拆分。
    /// </summary>
    [Test]
    public void Parse_ShouldHandleSemicolonsNewlinesCommentsAndQuotedArguments()
    {
        const string script = """
            # Leading comment; quit
            # don't swallow following lines
            goto 1; wait 30f
            // Second comment; quit
            capture "/tmp/path with spaces/frame;01.png"; ui-audit '/tmp/a b/audit.json' --strict
            dump-state "/tmp/escaped \"quote\".json"; quit
            """;

        var commands = GodotDevScriptParser.Parse(script);

        Assert.Multiple(() =>
        {
            Assert.That(commands.Count, Is.EqualTo(6));
            Assert.That(commands[0].Index, Is.EqualTo(1));
            Assert.That(commands[0].Verb, Is.EqualTo("goto"));
            Assert.That(commands[0].Arguments, Is.EqualTo(ExpectedGotoArgs));
            Assert.That(commands[1].Verb, Is.EqualTo("wait"));
            Assert.That(commands[1].Arguments, Is.EqualTo(ExpectedWaitArgs));
            Assert.That(commands[2].Verb, Is.EqualTo("capture"));
            Assert.That(commands[2].Arguments, Is.EqualTo(ExpectedCaptureArgs));
            Assert.That(commands[3].Verb, Is.EqualTo("ui-audit"));
            Assert.That(commands[3].Arguments, Is.EqualTo(ExpectedUiAuditArgs));
            Assert.That(commands[4].Verb, Is.EqualTo("dump-state"));
            Assert.That(commands[4].Arguments, Is.EqualTo(ExpectedDumpStateArgs));
            Assert.That(commands[5].Verb, Is.EqualTo("quit"));
            Assert.That(commands[5].Arguments, Is.Empty);
        });
    }

    /// <summary>
    ///     验证空白脚本返回空命令列表。
    /// </summary>
    [Test]
    public void Parse_EmptyOrCommentOnlyScript_ShouldReturnEmpty()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotDevScriptParser.Parse(null), Is.Empty);
            Assert.That(GodotDevScriptParser.Parse("   \n ; ; # comment\n // another "), Is.Empty);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotDevScriptParser.TryParseWaitDuration" /> 支持帧、毫秒、裸帧数并拒绝非法值。
    /// </summary>
    [Test]
    public void TryParseWaitDuration_ShouldSupportFramesMillisecondsAndRejectInvalid()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotDevScriptParser.TryParseWaitDuration("30f", out var f1, out var m1), Is.True);
            Assert.That(f1, Is.EqualTo(30));
            Assert.That(m1, Is.Zero);

            Assert.That(GodotDevScriptParser.TryParseWaitDuration("250ms", out var f2, out var m2), Is.True);
            Assert.That(f2, Is.Zero);
            Assert.That(m2, Is.EqualTo(250));

            Assert.That(GodotDevScriptParser.TryParseWaitDuration("12", out var f3, out var m3), Is.True);
            Assert.That(f3, Is.EqualTo(12));
            Assert.That(m3, Is.Zero);

            Assert.That(GodotDevScriptParser.TryParseWaitDuration("-5f", out _, out _), Is.False);
            Assert.That(GodotDevScriptParser.TryParseWaitDuration("abc", out _, out _), Is.False);
            Assert.That(GodotDevScriptParser.TryParseWaitDuration("", out _, out _), Is.False);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotDevScriptReport.ToJson" /> 输出符合 camelCase 契约的有效 JSON。
    /// </summary>
    [Test]
    public void Report_ToJson_ShouldSerializeCamelCasePayload()
    {
        var report = new GodotDevScriptReport(
            SchemaVersion: 1,
            Ok: true,
            GeneratedAtUtc: "2026-01-01T00:00:00.0000000Z",
            TotalDurationMs: 42.5,
            PassedSteps: 1,
            FailedSteps: 0,
            Steps:
            [
                new GodotDevScriptStepResult(1, "wait 10f", Succeeded: true, 16.5, "Waited 10 frames.", "/tmp/a.png"),
            ]);

        var json = report.ToJson();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Multiple(() =>
        {
            Assert.That(root.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(1));
            Assert.That(root.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(root.GetProperty("passedSteps").GetInt32(), Is.EqualTo(1));
            Assert.That(root.GetProperty("steps")[0].GetProperty("artifactPath").GetString(), Is.EqualTo("/tmp/a.png"));
        });
    }
}
