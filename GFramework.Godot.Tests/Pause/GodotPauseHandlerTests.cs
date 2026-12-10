// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Pause;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Godot.Tests.Pause;

/// <summary>
///     验证 <see cref="GodotPauseHandler" /> 的构造函数契约与空参数校验。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotPauseHandlerTests
{
    /// <summary>
    ///     验证单参和双参构造函数均拒绝空 <see cref="Godot.SceneTree" />。
    /// </summary>
    [Test]
    public void Constructor_WhenTreeIsNull_ThrowsArgumentNullException()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new GodotPauseHandler(null!));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotPauseHandler(null!, NullLogger<GodotPauseHandler>.Instance));
        });
    }
}
