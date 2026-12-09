// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Constants;

namespace GFramework.Core.Tests.Constants;

/// <summary>
///     GFrameworkConstants 类的单元测试
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GFrameworkConstantsTests
{
    /// <summary>
    ///     验证 FrameworkName 常量的公开标识值保持稳定
    /// </summary>
    [Test]
    public void FrameworkName_Should_Have_Expected_Value()
    {
        Assert.That(GFrameworkConstants.FrameworkName, Is.EqualTo("GFramework"));
    }
}
