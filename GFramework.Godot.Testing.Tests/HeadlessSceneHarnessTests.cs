// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using System.Threading.Tasks;
using GFramework.Godot.Testing;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Testing.Tests;

/// <summary>
///     验证 <see cref="HeadlessSceneHarness" />、<see cref="DeterministicSceneDriver" /> 与
///     <see cref="GodotInputSimulator" /> 的无头帧步进、条件等待及输入归零契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class HeadlessSceneHarnessTests
{
    /// <summary>验证逻辑帧/物理帧步进与条件等待正确推进计数与模拟时钟。</summary>
    [Test]
    public async Task Harness_Should_StepFramesAndAwaitConditionDeterministically()
    {
        var driver = new DeterministicSceneDriver(processDeltaSeconds: 0.05, physicsDeltaSeconds: 0.02);
        var sink = new RecordingInputEventSink();
        using var harness = new HeadlessSceneHarness(driver, sink);

        await harness.StepFramesAsync(3);
        await harness.StepPhysicsFramesAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(driver.ProcessFrameCount, Is.EqualTo(3));
            Assert.That(driver.PhysicsFrameCount, Is.EqualTo(2));
            Assert.That(driver.ElapsedSeconds, Is.EqualTo(0.19).Within(1e-9));
        });

        var hit = await harness.StepUntilAsync(() => driver.ProcessFrameCount >= 6, maxFrames: 10);
        Assert.Multiple(() =>
        {
            Assert.That(hit.ConditionMet, Is.True);
            Assert.That(hit.FramesStepped, Is.EqualTo(3));
            Assert.That(hit.SimulatedElapsedSeconds, Is.EqualTo(0.15).Within(1e-9));
        });

        var miss = await harness.StepUntilAsync(static () => false, maxFrames: 4);
        Assert.Multiple(() =>
        {
            Assert.That(miss.ConditionMet, Is.False);
            Assert.That(miss.FramesStepped, Is.EqualTo(4));
        });
    }

    /// <summary>验证输入模拟器的轻击、鼠标点击、手柄按下及 Dispose 自动释放按住状态。</summary>
    [Test]
    public async Task InputSimulator_Should_DispatchEventsAndReleaseHeldInputsOnDispose()
    {
        var driver = new DeterministicSceneDriver();
        var sink = new RecordingInputEventSink();

        using (var harness = new HeadlessSceneHarness(driver, sink))
        {
            await harness.Input.TapKeyAsync(Key.Space, holdFrames: 2, KeyModifierMask.MaskShift);
            await harness.Input.ClickMouseAsync(new Vector2(120f, 80f), MouseButton.Left, holdFrames: 1);
            await harness.Input.TapActionAsync("ui_accept", holdFrames: 1, strength: 0.8f);
            harness.Input.MoveMouse(new Vector2(200f, 150f), new Vector2(80f, 70f));

            // Intentionally leave held inputs before Dispose to verify cleanup.
            harness.Input.PressKey(Key.W);
            harness.Input.PressAction("move_up");
            harness.Input.PressJoypadButton(JoyButton.A, deviceId: 1);
            Assert.That(harness.Input.HeldKeys, Contains.Item(Key.W));
            Assert.That(harness.Input.HeldActions, Contains.Item("move_up"));
        }

        Assert.Multiple(() =>
        {
            Assert.That(driver.ProcessFrameCount, Is.EqualTo(4));
            Assert.That(sink.Records.Count(static r => r.Kind == SimulatedInputKind.KeyPress), Is.EqualTo(2));
            Assert.That(sink.Records.Count(static r => r.Kind == SimulatedInputKind.KeyRelease), Is.EqualTo(2));
            Assert.That(sink.Records.Count(static r => r.Kind == SimulatedInputKind.ActionPress), Is.EqualTo(2));
            Assert.That(sink.Records.Count(static r => r.Kind == SimulatedInputKind.ActionRelease), Is.EqualTo(2));
            Assert.That(sink.Records.Count(static r => r.Kind == SimulatedInputKind.JoypadButtonRelease), Is.EqualTo(1));
            Assert.That(sink.Records.Any(static r => r.Kind == SimulatedInputKind.MouseMotion && r.Position == new Vector2(200f, 150f)), Is.True);
        });
    }
}
