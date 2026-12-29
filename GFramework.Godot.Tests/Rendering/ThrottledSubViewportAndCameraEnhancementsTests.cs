// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Camera;
using GFramework.Godot.Rendering;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Rendering;

/// <summary>
///     验证 <see cref="ThrottledSubViewportController" /> 的子节点处理模式切换与活跃子视口计数，
///     以及 <see cref="GodotTopDownCamera2D.ComputePostJumpCooldownRemaining" /> 跳转后冷却衰减逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ThrottledSubViewportAndCameraEnhancementsTests
{
    /// <summary>验证 ThrottledSubViewportController 在启用闲置切换时于非渲染帧或暂停态输出 Disabled，并正确维护活跃计数。</summary>
    [Test]
    public void ThrottledSubViewportController_Should_ResolveChildProcessModeAndTrackActiveCount()
    {
        var baseline = ThrottledSubViewportController.ActiveViewportCount;
        using var first = new ThrottledSubViewportController(targetFps: 15.0)
        {
            ToggleChildrenProcessModeWhenIdle = true,
            ActiveChildProcessMode = Node.ProcessModeEnum.Pausable,
        };
        using var second = new ThrottledSubViewportController(targetFps: 30.0);

        first.SetViewportActive(active: true);
        second.SetViewportActive(active: true);
        var activeBoth = ThrottledSubViewportController.ActiveViewportCount;

        first.IsPaused = true;
        var afterPause = ThrottledSubViewportController.ActiveViewportCount;

        second.Dispose();
        var afterDispose = ThrottledSubViewportController.ActiveViewportCount;

        Assert.Multiple(() =>
        {
            Assert.That(activeBoth, Is.EqualTo(baseline + 2));
            Assert.That(afterPause, Is.EqualTo(baseline + 1));
            Assert.That(afterDispose, Is.EqualTo(baseline));
            Assert.That(first.IsCountedActive, Is.False);

            Assert.That(
                ThrottledSubViewportController.ResolveChildProcessMode(
                    shouldRender: true,
                    isPaused: false,
                    toggleChildrenWhenIdle: true,
                    Node.ProcessModeEnum.Pausable),
                Is.EqualTo(Node.ProcessModeEnum.Pausable));
            Assert.That(
                ThrottledSubViewportController.ResolveChildProcessMode(
                    shouldRender: false,
                    isPaused: false,
                    toggleChildrenWhenIdle: true,
                    Node.ProcessModeEnum.Pausable),
                Is.EqualTo(Node.ProcessModeEnum.Disabled));
            Assert.That(
                ThrottledSubViewportController.ResolveChildProcessMode(
                    shouldRender: true,
                    isPaused: true,
                    toggleChildrenWhenIdle: true,
                    Node.ProcessModeEnum.Pausable),
                Is.EqualTo(Node.ProcessModeEnum.Disabled));
            Assert.That(
                ThrottledSubViewportController.ResolveChildProcessMode(
                    shouldRender: false,
                    isPaused: true,
                    toggleChildrenWhenIdle: false,
                    Node.ProcessModeEnum.Inherit),
                Is.EqualTo(Node.ProcessModeEnum.Inherit));
        });
    }

    /// <summary>验证 GodotTopDownCamera2D 跳转后边缘滚动冷却时间衰减与边界输入安全处理。</summary>
    [Test]
    public void GodotTopDownCamera2D_ComputePostJumpCooldownRemaining_Should_DecaySafely()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotTopDownCamera2D.ComputePostJumpCooldownRemaining(0.35f, 0.10f), Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(GodotTopDownCamera2D.ComputePostJumpCooldownRemaining(0.10f, 0.25f), Is.Zero);
            Assert.That(GodotTopDownCamera2D.ComputePostJumpCooldownRemaining(0.30f, -0.1f), Is.EqualTo(0.30f));
            Assert.That(GodotTopDownCamera2D.ComputePostJumpCooldownRemaining(float.NaN, 0.1f), Is.Zero);
        });
    }
}
