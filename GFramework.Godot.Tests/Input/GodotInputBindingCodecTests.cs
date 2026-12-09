// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;
using Godot;

namespace GFramework.Godot.Tests.Input;

/// <summary>
///     验证 <see cref="GodotInputBindingCodec" /> 中不依赖原生事件构造的托管解析与格式化逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotInputBindingCodecTests
{
    /// <summary>
    ///     验证单段绑定编码解析能够正确处理鼠标和手柄按键编码。
    /// </summary>
    /// <param name="code">输入编码。</param>
    /// <param name="prefix">期望前缀。</param>
    /// <param name="expected">期望数值。</param>
    [TestCase("mouse:1", "mouse", 1)]
    [TestCase("joy-button: 2", "joy-button", 2)]
    public void ParseSingleSegment_ShouldParseValidCode(string code, string prefix, int expected)
    {
        Assert.That(GodotInputBindingCodec.ParseSingleSegment(code, prefix), Is.EqualTo(expected));
    }

    /// <summary>
    ///     验证非法单段编码会抛出 <see cref="ArgumentException" />。
    /// </summary>
    /// <param name="code">非法编码。</param>
    /// <param name="prefix">期望前缀。</param>
    [TestCase("mouse", "mouse")]
    [TestCase("mouse:1:extra", "mouse")]
    [TestCase("joy-button:1", "mouse")]
    [TestCase("mouse:not-an-int", "mouse")]
    public void ParseSingleSegment_ShouldRejectMalformedCode(string code, string prefix)
    {
        Assert.That(() => GodotInputBindingCodec.ParseSingleSegment(code, prefix), Throws.ArgumentException);
    }

    /// <summary>
    ///     验证手柄轴编码解析能够正确提取轴索引与方向。
    /// </summary>
    /// <param name="code">输入编码。</param>
    /// <param name="expectedAxis">期望手柄轴。</param>
    /// <param name="expectedDirection">期望方向值。</param>
    [TestCase("joy-axis:0:1", JoyAxis.LeftX, 1f)]
    [TestCase("joy-axis:1:-1.5", JoyAxis.LeftY, -1.5f)]
    public void ParseJoyAxisCode_ShouldParseValidCode(string code, JoyAxis expectedAxis, float expectedDirection)
    {
        var (axis, direction) = GodotInputBindingCodec.ParseJoyAxisCode(code);

        Assert.Multiple(() =>
        {
            Assert.That(axis, Is.EqualTo(expectedAxis));
            Assert.That(direction, Is.EqualTo(expectedDirection));
        });
    }

    /// <summary>
    ///     验证非法手柄轴编码会抛出 <see cref="ArgumentException" />。
    /// </summary>
    /// <param name="code">非法编码。</param>
    [TestCase("joy-axis:0")]
    [TestCase("joy-axis:0:1:extra")]
    [TestCase("mouse:0:1")]
    [TestCase("joy-axis:invalid:1")]
    [TestCase("joy-axis:0:not-a-float")]
    public void ParseJoyAxisCode_ShouldRejectMalformedCode(string code)
    {
        Assert.That(() => GodotInputBindingCodec.ParseJoyAxisCode(code), Throws.ArgumentException);
    }

    /// <summary>
    ///     验证手柄设备上下文构造与轴方向显示名称格式化。
    /// </summary>
    [Test]
    public void ContextAndDisplayNameHelpers_ShouldFormatExpectedValues()
    {
        var context = GodotInputBindingCodec.CreateGamepadContext(3);

        Assert.Multiple(() =>
        {
            Assert.That(context.DeviceKind, Is.EqualTo(InputDeviceKind.Gamepad));
            Assert.That(context.DeviceIndex, Is.EqualTo(3));
            Assert.That(context.DeviceName, Is.EqualTo("gamepad"));
            Assert.That(
                GodotInputBindingCodec.GetAxisDisplayName(JoyAxis.LeftX, 1f),
                Is.EqualTo("LeftX Positive"));
            Assert.That(
                GodotInputBindingCodec.GetAxisDisplayName(JoyAxis.LeftX, -1f),
                Is.EqualTo("LeftX Negative"));
        });
    }
}
