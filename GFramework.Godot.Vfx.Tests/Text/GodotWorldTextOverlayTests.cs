// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Vfx.Text;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Text;

/// <summary>
///     验证 <see cref="GodotWorldTextOverlay" /> 世界空间飘字的水平居中偏移计算逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotWorldTextOverlayTests
{
    /// <summary>
    ///     验证正有限文本宽度会将绘制起点左移半宽以实现以目标点为中心的水平对齐，
    ///     且零值、负值或非有限宽度安全回退为原始中心坐标。
    /// </summary>
    [Test]
    public void ComputeCenteredDrawOrigin_ShouldShiftByHalfWidthForPositiveFiniteWidths()
    {
        var center = new Vector2(120f, 80f);

        Assert.Multiple(() =>
        {
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, 64f), Is.EqualTo(new Vector2(88f, 80f)));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, 0f), Is.EqualTo(center));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, -12f), Is.EqualTo(center));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, float.NaN), Is.EqualTo(center));
            Assert.That(GodotWorldTextOverlay.ComputeCenteredDrawOrigin(center, float.PositiveInfinity), Is.EqualTo(center));
        });
    }
}
