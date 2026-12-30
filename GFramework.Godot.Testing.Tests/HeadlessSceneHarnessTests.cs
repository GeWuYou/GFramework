// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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

    /// <summary>验证异步帧步进、条件谓词检查与输入释放均保留调用方同步上下文（保障 Godot 主线程安全）。</summary>
    [Test]
    public async Task HarnessAndInputSimulator_Should_PreserveCallerSynchronizationContext()
    {
        var driver = new AsyncYieldingSceneDriver();
        var observedContexts = new List<SynchronizationContext?>();
        var sink = new ContextTrackingInputSink(observedContexts);
        var customContext = new InlineTrackingSynchronizationContext();
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(customContext);
        try
        {
            using var harness = new HeadlessSceneHarness(driver, sink);

            await harness.StepFramesAsync(2);
            observedContexts.Add(SynchronizationContext.Current);

            await harness.StepPhysicsFramesAsync(1);
            observedContexts.Add(SynchronizationContext.Current);

            var wait = await harness.StepUntilAsync(
                () =>
                {
                    observedContexts.Add(SynchronizationContext.Current);
                    return driver.ProcessFrameCount >= 4;
                },
                maxFrames: 5);
            Assert.That(wait.ConditionMet, Is.True);

            await harness.Input.TapKeyAsync(Key.Space, holdFrames: 1);
            await harness.Input.ClickMouseAsync(new Vector2(10f, 20f), holdFrames: 1);
            await harness.Input.TapActionAsync("ui_accept", holdFrames: 1);

            Assert.That(observedContexts, Is.Not.Empty);
            Assert.That(observedContexts.TrueForAll(ctx => ReferenceEquals(ctx, customContext)), Is.True);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
    }

    /// <summary>
    ///     验证 <see cref="GodotNativeInputEventSink" /> 为 <see cref="SimulatedInputKind.ActionPress" /> /
    ///     <see cref="SimulatedInputKind.ActionRelease" /> 生成合法 <c>InputEventAction</c> 规格，并为可打印按键正确计算 <c>Unicode</c> 码点。
    /// </summary>
    [Test]
    public void GodotNativeInputEventSink_ShouldBuildActionEventSpecsAndResolvePrintableKeyUnicode()
    {
        var press = GodotNativeInputEventSink.BuildActionEventSpec(
            new SimulatedInputRecord(SimulatedInputKind.ActionPress, ActionName: "ui_accept", Strength: 1.5f));
        var release = GodotNativeInputEventSink.BuildActionEventSpec(
            new SimulatedInputRecord(SimulatedInputKind.ActionRelease, ActionName: "ui_accept", Strength: 1.0f));
        var blank = GodotNativeInputEventSink.BuildActionEventSpec(
            new SimulatedInputRecord(SimulatedInputKind.ActionPress, ActionName: "   "));

        Assert.Multiple(() =>
        {
            Assert.That(press, Is.EqualTo(new GodotNativeInputEventSink.ActionEventSpec("ui_accept", Pressed: true, Strength: 1f)));
            Assert.That(release, Is.EqualTo(new GodotNativeInputEventSink.ActionEventSpec("ui_accept", Pressed: false, Strength: 0f)));
            Assert.That(blank, Is.Null);

            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.A, default, pressed: true), Is.EqualTo((long)'a'));
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.A, KeyModifierMask.MaskShift, pressed: true), Is.EqualTo((long)'A'));
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.A, KeyModifierMask.MaskCtrl, pressed: true), Is.Zero);
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.A, default, pressed: false), Is.Zero);
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.Key1, default, pressed: true), Is.EqualTo((long)'1'));
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.Key1, KeyModifierMask.MaskShift, pressed: true), Is.EqualTo((long)'!'));
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.Kp7, default, pressed: true), Is.EqualTo((long)'7'));
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.Space, default, pressed: true), Is.EqualTo((long)' '));
            Assert.That(GodotNativeInputEventSink.ResolveKeyUnicode(Key.Escape, default, pressed: true), Is.Zero);
        });
    }

    private sealed class AsyncYieldingSceneDriver : IHeadlessSceneDriver
    {
        public long ProcessFrameCount
        {
            get; private set;
        }

        public long PhysicsFrameCount
        {
            get; private set;
        }

        public double ElapsedSeconds
        {
            get; private set;
        }

        public async Task StepProcessFrameAsync(CancellationToken cancellationToken = default)
        {
            await Task.Run(() => { }, cancellationToken).ConfigureAwait(false);
            ProcessFrameCount++;
            ElapsedSeconds += 1.0 / 60.0;
        }

        public async Task StepPhysicsFrameAsync(CancellationToken cancellationToken = default)
        {
            await Task.Run(() => { }, cancellationToken).ConfigureAwait(false);
            PhysicsFrameCount++;
            ElapsedSeconds += 1.0 / 60.0;
        }

        public bool TryMountNode(Node node) => false;

        public Node? FindNode(string nodePath) => null;
    }

    private sealed class ContextTrackingInputSink(List<SynchronizationContext?> observed) : IInputEventSink
    {
        public void Dispatch(SimulatedInputRecord record) => observed.Add(SynchronizationContext.Current);
    }

    private sealed class InlineTrackingSynchronizationContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state)
        {
            var prev = Current;
            SetSynchronizationContext(this);
            try
            {
                d(state);
            }
            finally
            {
                SetSynchronizationContext(prev);
            }
        }
    }
}
