// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     确定性 Godot 输入模拟器：支持键盘、鼠标、手柄与逻辑动作的按下、释放与跨帧轻击，
///     并追踪所有处于按住状态的输入以便在 <see cref="ResetAll" /> 或释放时自动归零，杜绝用例间卡键污染。
/// </summary>
public sealed class GodotInputSimulator
{
    private readonly IHeadlessSceneDriver _driver;
    private readonly IInputEventSink _sink;
    private readonly HashSet<Key> _heldKeys = [];
    private readonly HashSet<string> _heldActions = new(StringComparer.Ordinal);
    private readonly HashSet<(int DeviceId, JoyButton Button)> _heldJoyButtons = [];

    /// <summary>
    ///     使用场景步进驱动器与输入接收端初始化输入模拟器。
    /// </summary>
    /// <param name="driver">用于跨帧轻击步进的场景驱动器。</param>
    /// <param name="sink">输入事件接收端（真实 Godot 或内存记录器）。</param>
    public GodotInputSimulator(IHeadlessSceneDriver driver, IInputEventSink sink)
    {
        _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        _sink = sink ?? throw new ArgumentNullException(nameof(sink));
    }

    /// <summary>获取当前被按住且尚未释放的逻辑键集合。</summary>
    public IReadOnlyCollection<Key> HeldKeys => _heldKeys;

    /// <summary>获取当前被按住且尚未释放的逻辑动作集合。</summary>
    public IReadOnlyCollection<string> HeldActions => _heldActions;

    /// <summary>按下指定键盘逻辑键。</summary>
    /// <param name="key">目标键码。</param>
    /// <param name="modifiers">可选修饰键掩码。</param>
    public void PressKey(Key key, KeyModifierMask modifiers = default)
    {
        _heldKeys.Add(key);
        _sink.Dispatch(new SimulatedInputRecord(SimulatedInputKind.KeyPress, Key: key, Modifiers: modifiers));
    }

    /// <summary>释放指定键盘逻辑键。</summary>
    /// <param name="key">目标键码。</param>
    /// <param name="modifiers">可选修饰键掩码。</param>
    public void ReleaseKey(Key key, KeyModifierMask modifiers = default)
    {
        _heldKeys.Remove(key);
        _sink.Dispatch(new SimulatedInputRecord(SimulatedInputKind.KeyRelease, Key: key, Modifiers: modifiers));
    }

    /// <summary>按下指定键、推进 <paramref name="holdFrames" /> 逻辑帧后再自动释放。</summary>
    /// <param name="key">目标键码。</param>
    /// <param name="holdFrames">按住持续帧数（默认 1，不可为负）。</param>
    /// <param name="modifiers">可选修饰键掩码。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示轻击完成的异步任务。</returns>
    public async Task TapKeyAsync(
        Key key,
        int holdFrames = 1,
        KeyModifierMask modifiers = default,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(holdFrames);
        PressKey(key, modifiers);
        try
        {
            for (var i = 0; i < holdFrames; i++)
            {
                await _driver.StepProcessFrameAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            ReleaseKey(key, modifiers);
        }
    }

    /// <summary>在指定视口坐标按下并释放鼠标按键。</summary>
    /// <param name="position">视口坐标。</param>
    /// <param name="button">鼠标按键（默认左键）。</param>
    /// <param name="holdFrames">按住帧数（默认 1，不可为负）。</param>
    /// <param name="modifiers">可选修饰键掩码。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示点击完成的异步任务。</returns>
    public async Task ClickMouseAsync(
        Vector2 position,
        MouseButton button = MouseButton.Left,
        int holdFrames = 1,
        KeyModifierMask modifiers = default,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(holdFrames);
        _sink.Dispatch(new SimulatedInputRecord(
            SimulatedInputKind.MouseButtonPress,
            MouseButton: button,
            Position: position,
            Modifiers: modifiers));
        try
        {
            for (var i = 0; i < holdFrames; i++)
            {
                await _driver.StepProcessFrameAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _sink.Dispatch(new SimulatedInputRecord(
                SimulatedInputKind.MouseButtonRelease,
                MouseButton: button,
                Position: position,
                Modifiers: modifiers));
        }
    }

    /// <summary>派发鼠标移动事件。</summary>
    /// <param name="position">目标视口坐标。</param>
    /// <param name="relative">相对上一帧位移。</param>
    public void MoveMouse(Vector2 position, Vector2 relative = default)
    {
        _sink.Dispatch(new SimulatedInputRecord(
            SimulatedInputKind.MouseMotion,
            Position: position,
            Relative: relative));
    }

    /// <summary>按下指定逻辑输入动作。</summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="strength">触发强度（<c>[0, 1]</c>，默认 1）。</param>
    public void PressAction(string actionName, float strength = 1f)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        _heldActions.Add(actionName);
        _sink.Dispatch(new SimulatedInputRecord(
            SimulatedInputKind.ActionPress,
            ActionName: actionName,
            Strength: Math.Clamp(strength, 0f, 1f)));
    }

    /// <summary>释放指定逻辑输入动作。</summary>
    /// <param name="actionName">动作名称。</param>
    public void ReleaseAction(string actionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        _heldActions.Remove(actionName);
        _sink.Dispatch(new SimulatedInputRecord(
            SimulatedInputKind.ActionRelease,
            ActionName: actionName,
            Strength: 0f));
    }

    /// <summary>按下逻辑输入动作、推进 <paramref name="holdFrames" /> 帧后自动释放。</summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="holdFrames">按住帧数（默认 1）。</param>
    /// <param name="strength">动作触发强度（默认 1）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示动作轻击完成的异步任务。</returns>
    public async Task TapActionAsync(
        string actionName,
        int holdFrames = 1,
        float strength = 1f,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        ArgumentOutOfRangeException.ThrowIfNegative(holdFrames);
        PressAction(actionName, strength);
        try
        {
            for (var i = 0; i < holdFrames; i++)
            {
                await _driver.StepProcessFrameAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            ReleaseAction(actionName);
        }
    }

    /// <summary>按下手柄按钮。</summary>
    /// <param name="button">目标手柄按钮。</param>
    /// <param name="deviceId">设备索引（默认 0）。</param>
    public void PressJoypadButton(JoyButton button, int deviceId = 0)
    {
        _heldJoyButtons.Add((deviceId, button));
        _sink.Dispatch(new SimulatedInputRecord(
            SimulatedInputKind.JoypadButtonPress,
            JoyButton: button,
            DeviceId: deviceId));
    }

    /// <summary>释放手柄按钮。</summary>
    /// <param name="button">目标手柄按钮。</param>
    /// <param name="deviceId">设备索引（默认 0）。</param>
    public void ReleaseJoypadButton(JoyButton button, int deviceId = 0)
    {
        _heldJoyButtons.Remove((deviceId, button));
        _sink.Dispatch(new SimulatedInputRecord(
            SimulatedInputKind.JoypadButtonRelease,
            JoyButton: button,
            DeviceId: deviceId));
    }

    /// <summary>释放当前全部仍处于按住状态的键、逻辑动作与手柄按钮。</summary>
    public void ResetAll()
    {
        foreach (var key in new List<Key>(_heldKeys))
        {
            ReleaseKey(key);
        }

        foreach (var action in new List<string>(_heldActions))
        {
            ReleaseAction(action);
        }

        foreach (var (deviceId, button) in new List<(int DeviceId, JoyButton Button)>(_heldJoyButtons))
        {
            ReleaseJoypadButton(button, deviceId);
        }
    }
}
