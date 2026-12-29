// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Acceptance;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Testing;

/// <summary>
///     验证 <see cref="GodotAcceptance" /> 对 <c>--capture</c> 值要求与重复标志检测的命令行校验语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotAcceptanceValidationTests
{
    /// <summary>
    ///     验证 <c>--capture</c> 必须携带输出路径参数，且重复传入同一标志时会被校验拦截。
    /// </summary>
    [Test]
    public void ValidateArguments_Should_RequireCaptureValueAndRejectDuplicateFlags()
    {
        var validCapture = new GodotAcceptance(["--capture", "frame.png"]).ValidateArguments();
        var missingCaptureValue = new GodotAcceptance(["--capture"]).ValidateArguments();
        var duplicateFlag = new GodotAcceptance(["--smoke", "--smoke"]).ValidateArguments();

        Assert.Multiple(() =>
        {
            Assert.That(validCapture.IsValid, Is.True);
            Assert.That(missingCaptureValue.IsValid, Is.False);
            Assert.That(missingCaptureValue.Errors, Has.Some.Contains("--capture"));
            Assert.That(duplicateFlag.IsValid, Is.False);
            Assert.That(duplicateFlag.Errors, Has.Some.Contains("Duplicate"));
        });
    }
}
