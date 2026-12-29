// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Versioning;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Versioning;

/// <summary>
///     验证 <see cref="GameVersionFormatter" /> 对版本号、提交哈希及构建元数据的格式化与边界处理。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameVersionFormatterTests
{
    /// <summary>验证短版本、展示版本与完整信息版本的标准与边界输出。</summary>
    [Test]
    public void FormatterMethods_Should_HandleStandardUnknownAndMetadataInputs()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GameVersionFormatter.FormatShort("1.4.2+abcdef12"), Is.EqualTo("v1.4.2"));
            Assert.That(GameVersionFormatter.FormatShort("v1.4.2"), Is.EqualTo("v1.4.2"));
            Assert.That(GameVersionFormatter.FormatShort(version: null), Is.EqualTo("v0.0.0-dev"));
            Assert.That(GameVersionFormatter.FormatDisplay("1.4.2", "ABCDEF123456"), Is.EqualTo("v1.4.2 (abcdef1)"));
            Assert.That(GameVersionFormatter.FormatDisplay("1.4.2", "unknown"), Is.EqualTo("v1.4.2"));
            Assert.That(GameVersionFormatter.FormatFull("1.4.2", "a1b2c3d"), Is.EqualTo("1.4.2+a1b2c3d"));
            Assert.That(GameVersionFormatter.FormatFull("1.4.2", "a1b2c3d", "1.4.2-rc.1+deadbee"), Is.EqualTo("1.4.2-rc.1+deadbee"));
            Assert.That(GameVersionFormatter.NormalizeCommitShort("  UNKNOWN  "), Is.Empty);
        });
    }
}
