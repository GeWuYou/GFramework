// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using GFramework.Gameplay.Common.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     零分配的 Godot 多手柄（默认 4 槽位）轮询辅助器：
///     直接按固定设备槽位 <c>[0, MaxPads)</c> 查询摇杆、按键与扳机状态，
///     彻底规避 <c>Input.GetConnectedJoypads()</c> 每帧分配原生集合带来的托管 GC 压力，
///     并内置径向死区/幂曲线整形、45° 八方向量化与双阈值扳机迟滞边沿检测。
/// </summary>
public sealed class GodotGamepadInputHelper
{
    /// <summary>默认轮询的固定手柄槽位数量（覆盖本地 4 人手柄与 Steam Deck + 外接手柄场景）。</summary>
    public const int DefaultMaxPads = 4;

    /// <summary>允许配置的最大手柄槽位上限。</summary>
    public const int MaxSupportedPads = 16;

    /// <summary>
    ///     封装 Godot 原生手柄查询的最小内部后端接口，用于无原生引擎环境的单元测试。
    /// </summary>
    internal interface IGodotGamepadBackend
    {
        /// <summary>读取指定设备槽位的手柄轴当前值。</summary>
        /// <param name="device">手柄设备索引。</param>
        /// <param name="axis">手柄轴枚举。</param>
        /// <returns>轴模拟值。</returns>
        float GetJoyAxis(int device, JoyAxis axis);

        /// <summary>判断指定设备槽位的手柄按键当前是否处于按住状态。</summary>
        /// <param name="device">手柄设备索引。</param>
        /// <param name="button">手柄按键枚举。</param>
        /// <returns>按住返回 <see langword="true" />。</returns>
        bool IsJoyButtonPressed(int device, JoyButton button);
    }

    private readonly IGodotGamepadBackend _backend;
    private readonly int _maxPads;
    private readonly float _stickDeadzone;
    private readonly float _stickExponent;
    private readonly float _triggerPressThreshold;
    private readonly float _triggerReleaseThreshold;
    private bool _leftTriggerPressed;
    private bool _rightTriggerPressed;

    /// <summary>
    ///     使用默认的 Godot 原生 <c>Input</c> 后端与可配置参数初始化零分配手柄轮询辅助器。
    /// </summary>
    /// <param name="maxPads">固定轮询的手柄槽位数量（范围 <c>[1, 16]</c>，默认 <c>4</c>）。</param>
    /// <param name="stickDeadzone">径向死区半径（默认 <c>0.20f</c>）。</param>
    /// <param name="stickExponent">摇杆响应幂指数（默认 <c>1.6f</c>）。</param>
    /// <param name="triggerPressThreshold">扳机按下迟滞上升阈值（默认 <c>0.55f</c>）。</param>
    /// <param name="triggerReleaseThreshold">扳机释放迟滞下降阈值（默认 <c>0.30f</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Binds to live Godot Input singleton.")]
    public GodotGamepadInputHelper(
        int maxPads = DefaultMaxPads,
        float stickDeadzone = GamepadStickMath.DefaultDeadzone,
        float stickExponent = GamepadStickMath.DefaultResponseExponent,
        float triggerPressThreshold = GamepadStickMath.DefaultTriggerPressThreshold,
        float triggerReleaseThreshold = GamepadStickMath.DefaultTriggerReleaseThreshold)
        : this(
            GodotEngineGamepadBackend.Instance,
            maxPads,
            stickDeadzone,
            stickExponent,
            triggerPressThreshold,
            triggerReleaseThreshold)
    {
    }

    /// <summary>使用可替换的手柄后端初始化可测试的手柄轮询辅助器。</summary>
    /// <param name="backend">手柄后端实现。</param>
    /// <param name="maxPads">固定轮询的手柄槽位数量。</param>
    /// <param name="stickDeadzone">径向死区半径。</param>
    /// <param name="stickExponent">摇杆响应幂指数。</param>
    /// <param name="triggerPressThreshold">扳机按下迟滞上升阈值。</param>
    /// <param name="triggerReleaseThreshold">扳机释放迟滞下降阈值。</param>
    internal GodotGamepadInputHelper(
        IGodotGamepadBackend backend,
        int maxPads = DefaultMaxPads,
        float stickDeadzone = GamepadStickMath.DefaultDeadzone,
        float stickExponent = GamepadStickMath.DefaultResponseExponent,
        float triggerPressThreshold = GamepadStickMath.DefaultTriggerPressThreshold,
        float triggerReleaseThreshold = GamepadStickMath.DefaultTriggerReleaseThreshold)
    {
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        if (maxPads is < 1 or > MaxSupportedPads)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxPads),
                maxPads,
                $"MaxPads must be within [1, {MaxSupportedPads}].");
        }

        _maxPads = maxPads;
        _stickDeadzone = stickDeadzone;
        _stickExponent = stickExponent;
        _triggerPressThreshold = triggerPressThreshold;
        _triggerReleaseThreshold = triggerReleaseThreshold;
    }

    /// <summary>获取当前配置的固定轮询槽位数量。</summary>
    public int MaxPads => _maxPads;

    /// <summary>获取左扳机（LT / L2 / ZL）当前迟滞逻辑按压态。</summary>
    public bool IsLeftTriggerPressed => _leftTriggerPressed;

    /// <summary>获取右扳机（RT / R2 / ZR）当前迟滞逻辑按压态。</summary>
    public bool IsRightTriggerPressed => _rightTriggerPressed;

    /// <summary>
    ///     零分配扫描 <c>0..MaxPads-1</c> 号手柄并经径向死区与幂曲线整形后，返回幅度最大的摇杆向量。
    /// </summary>
    /// <param name="xAxis">水平摇杆轴（默认 <see cref="JoyAxis.LeftX" />）。</param>
    /// <param name="yAxis">垂直摇杆轴（默认 <see cref="JoyAxis.LeftY" />）。</param>
    /// <returns>最强有效摇杆向量；所有手柄均在死区内时返回 <see cref="Vector2.Zero" />。</returns>
    public Vector2 ReadStrongestStick(JoyAxis xAxis = JoyAxis.LeftX, JoyAxis yAxis = JoyAxis.LeftY)
    {
        return ReadStrongestStick(out _, xAxis, yAxis);
    }

    /// <summary>
    ///     零分配扫描 <c>0..MaxPads-1</c> 号手柄，返回幅度最大的整形摇杆向量及其来源设备槽位索引。
    /// </summary>
    /// <param name="activeDevice">存在有效输入时输出最强手柄设备索引；无有效输入时为 <c>-1</c>。</param>
    /// <param name="xAxis">水平摇杆轴（默认 <see cref="JoyAxis.LeftX" />）。</param>
    /// <param name="yAxis">垂直摇杆轴（默认 <see cref="JoyAxis.LeftY" />）。</param>
    /// <returns>最强有效摇杆向量。</returns>
    public Vector2 ReadStrongestStick(
        out int activeDevice,
        JoyAxis xAxis = JoyAxis.LeftX,
        JoyAxis yAxis = JoyAxis.LeftY)
    {
        var bestX = 0f;
        var bestY = 0f;
        var bestLenSq = 0f;
        activeDevice = -1;

        for (var pad = 0; pad < _maxPads; pad++)
        {
            var rawX = _backend.GetJoyAxis(pad, xAxis);
            var rawY = _backend.GetJoyAxis(pad, yAxis);
            var (shapedX, shapedY) = GamepadStickMath.ShapeAnalogVector(rawX, rawY, _stickDeadzone, _stickExponent);
            var lenSq = (shapedX * shapedX) + (shapedY * shapedY);
            if (lenSq > bestLenSq)
            {
                bestLenSq = lenSq;
                bestX = shapedX;
                bestY = shapedY;
                activeDevice = pad;
            }
        }

        return new Vector2(bestX, bestY);
    }

    /// <summary>
    ///     零分配读取最强摇杆并按 45° 扇区量化为八方向离散网格向量。
    /// </summary>
    /// <param name="xAxis">水平摇杆轴。</param>
    /// <param name="yAxis">垂直摇杆轴。</param>
    /// <returns>离散八方向向量（各分量取值 <c>-1</c>、<c>0</c> 或 <c>+1</c>）。</returns>
    public Vector2I ReadStrongestStickOctant(JoyAxis xAxis = JoyAxis.LeftX, JoyAxis yAxis = JoyAxis.LeftY)
    {
        var stick = ReadStrongestStick(xAxis, yAxis);
        var (octantX, octantY) = GamepadStickMath.QuantizeOctant(stick.X, stick.Y, deadzone: 0.001f);
        return new Vector2I(octantX, octantY);
    }

    /// <summary>
    ///     零分配扫描 <c>0..MaxPads-1</c> 号手柄，判断任意手柄是否正按住指定按钮。
    /// </summary>
    /// <param name="button">目标手柄按键。</param>
    /// <returns>任意槽位按住返回 <see langword="true" />。</returns>
    public bool IsJoyButtonHeld(JoyButton button)
    {
        return IsJoyButtonHeld(button, out _);
    }

    /// <summary>
    ///     零分配扫描 <c>0..MaxPads-1</c> 号手柄，判断任意手柄是否正按住指定按钮并输出首个命中槽位。
    /// </summary>
    /// <param name="button">目标手柄按键。</param>
    /// <param name="activeDevice">命中时输出手柄设备索引；未按住时为 <c>-1</c>。</param>
    /// <returns>任意槽位按住返回 <see langword="true" />。</returns>
    public bool IsJoyButtonHeld(JoyButton button, out int activeDevice)
    {
        for (var pad = 0; pad < _maxPads; pad++)
        {
            if (_backend.IsJoyButtonPressed(pad, button))
            {
                activeDevice = pad;
                return true;
            }
        }

        activeDevice = -1;
        return false;
    }

    /// <summary>
    ///     零分配扫描 <c>0..MaxPads-1</c> 号手柄，读取指定单轴（如扳机轴）的最大正向数值。
    /// </summary>
    /// <param name="axis">目标手柄轴。</param>
    /// <returns>所有槽位中的最大非负有限轴值。</returns>
    public float ReadStrongestPositiveAxis(JoyAxis axis)
    {
        var strongest = 0f;
        for (var pad = 0; pad < _maxPads; pad++)
        {
            var value = _backend.GetJoyAxis(pad, axis);
            if (float.IsFinite(value) && value > strongest)
            {
                strongest = value;
            }
        }

        return strongest;
    }

    /// <summary>
    ///     轮询左扳机（<see cref="JoyAxis.TriggerLeft" />）并基于双阈值迟滞状态机返回按压与边沿状态。
    /// </summary>
    /// <returns>本帧左扳机迟滞评估结果。</returns>
    public TriggerHysteresisResult PollLeftTrigger()
    {
        var value = ReadStrongestPositiveAxis(JoyAxis.TriggerLeft);
        var result = GamepadStickMath.EvaluateTriggerHysteresis(
            value,
            _leftTriggerPressed,
            _triggerPressThreshold,
            _triggerReleaseThreshold);
        _leftTriggerPressed = result.IsPressed;
        return result;
    }

    /// <summary>
    ///     轮询右扳机（<see cref="JoyAxis.TriggerRight" />）并基于双阈值迟滞状态机返回按压与边沿状态。
    /// </summary>
    /// <returns>本帧右扳机迟滞评估结果。</returns>
    public TriggerHysteresisResult PollRightTrigger()
    {
        var value = ReadStrongestPositiveAxis(JoyAxis.TriggerRight);
        var result = GamepadStickMath.EvaluateTriggerHysteresis(
            value,
            _rightTriggerPressed,
            _triggerPressThreshold,
            _triggerReleaseThreshold);
        _rightTriggerPressed = result.IsPressed;
        return result;
    }

    /// <summary>重置左右扳机的迟滞按压状态（适用于切场景、失焦或暂停恢复时清除残留状态）。</summary>
    public void ResetTriggerStates()
    {
        _leftTriggerPressed = false;
        _rightTriggerPressed = false;
    }

    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot Input singleton.")]
    private sealed class GodotEngineGamepadBackend : IGodotGamepadBackend
    {
        /// <summary>获取全局单例后端实例。</summary>
        public static readonly GodotEngineGamepadBackend Instance = new();

        /// <inheritdoc />
        public float GetJoyAxis(int device, JoyAxis axis) => global::Godot.Input.GetJoyAxis(device, axis);

        /// <inheritdoc />
        public bool IsJoyButtonPressed(int device, JoyButton button) =>
            global::Godot.Input.IsJoyButtonPressed(device, button);
    }
}
