// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Gameplay.Common.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     带迟滞滤波的输入设备与热插拔手柄布局追踪器：
///     对键鼠鼠标移动施加 <c>144px²</c> 阈值、对模拟摇杆/扳机施加 <c>0.35f</c> 阈值，
///     并监听 <c>Input.JoyConnectionChanged</c> 维护已连接手柄的 Xbox/Steam Deck、PlayStation 与 Nintendo 键位布局家族。
/// </summary>
/// <remarks>
///     使用可选迟滞阈值配置初始化输入设备与手柄家族追踪器。
/// </remarks>
/// <param name="options">可选设备切换迟滞配置；为空时使用默认 <c>0.35f</c> 摇杆与 <c>144px²</c> 鼠标移动阈值。</param>
public sealed class GodotInputDeviceHysteresisTracker(GodotInputDeviceSwitchOptions? options = null) : IInputDeviceTracker
{
    private readonly GodotInputDeviceSwitchOptions _options = options ?? new GodotInputDeviceSwitchOptions();
    private readonly Dictionary<int, (ControllerGlyphFamily Family, string Name)> _connectedPads = [];
    private InputDeviceContext _currentDevice = new(InputDeviceKind.KeyboardMouse);
    private ControllerGlyphFamily _activeControllerFamily = ControllerGlyphFamily.Xbox;

    /// <inheritdoc />
    public InputDeviceContext CurrentDevice => _currentDevice;

    /// <summary>获取当前配置的设备切换迟滞选项。</summary>
    public GodotInputDeviceSwitchOptions Options => _options;

    /// <summary>获取当前活跃的手柄键位布局家族（未识别时默认为 <see cref="ControllerGlyphFamily.Xbox" />）。</summary>
    public ControllerGlyphFamily ActiveControllerFamily => _activeControllerFamily;

    /// <summary>当活跃输入设备类型（例如键鼠与手柄之间）发生切换时触发。</summary>
    public event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged;

    /// <summary>当活跃手柄键位布局家族（例如 Xbox 切换为 PlayStation 或热插拔切换）发生变化时触发。</summary>
    public event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ControllerFamilyChanged;

    /// <summary>
    ///     处理按键或鼠标按键事件并立即切换至键鼠模式。
    /// </summary>
    /// <returns>若活跃设备类型发生实际切换返回 <see langword="true" />。</returns>
    public bool ProcessKeyboardOrMouseButtonInput()
    {
        return TransitionDevice(new InputDeviceContext(InputDeviceKind.KeyboardMouse));
    }

    /// <summary>
    ///     处理鼠标相对位移并应用 <see cref="GodotInputDeviceSwitchOptions.MouseMotionDistanceSquared" /> 迟滞阈值，
    ///     过滤小于阈值的微小桌面震动或传感器漂移。
    /// </summary>
    /// <param name="relativeX">相对水平位移（像素）。</param>
    /// <param name="relativeY">相对垂直位移（像素）。</param>
    /// <returns>位移达到阈值并实际切换到键鼠模式时返回 <see langword="true" />。</returns>
    public bool ProcessMouseMotion(float relativeX, float relativeY)
    {
        if (!float.IsFinite(relativeX) || !float.IsFinite(relativeY))
        {
            return false;
        }

        var distSq = (relativeX * relativeX) + (relativeY * relativeY);
        if (distSq < _options.MouseMotionDistanceSquared)
        {
            return false;
        }

        return TransitionDevice(new InputDeviceContext(InputDeviceKind.KeyboardMouse));
    }

    /// <summary>
    ///     处理手柄按键事件，立即切换至手柄模式并更新该设备对应的控制器键位布局家族。
    /// </summary>
    /// <param name="device">手柄设备索引。</param>
    /// <param name="joyName">可选手柄展示名称；为空时优先复用热插拔记录。</param>
    /// <param name="joyGuid">可选手柄 SDL GUID。</param>
    /// <returns>设备类型或布局家族发生变化时返回 <see langword="true" />。</returns>
    public bool ProcessGamepadButtonInput(int device, string? joyName = null, string? joyGuid = null)
    {
        return ActivateGamepad(device, joyName, joyGuid);
    }

    /// <summary>
    ///     处理手柄模拟轴移动并应用 <see cref="GodotInputDeviceSwitchOptions.GamepadAxisThreshold" /> 迟滞阈值，
    ///     过滤低于阈值的摇杆漂移噪声。
    /// </summary>
    /// <param name="device">手柄设备索引。</param>
    /// <param name="axisValue">轴原始数值。</param>
    /// <param name="joyName">可选手柄展示名称。</param>
    /// <param name="joyGuid">可选手柄 SDL GUID。</param>
    /// <returns>轴幅度达到阈值且引起设备或家族变化时返回 <see langword="true" />。</returns>
    public bool ProcessGamepadAxisMotion(int device, float axisValue, string? joyName = null, string? joyGuid = null)
    {
        if (!float.IsFinite(axisValue) || MathF.Abs(axisValue) < _options.GamepadAxisThreshold)
        {
            return false;
        }

        return ActivateGamepad(device, joyName, joyGuid);
    }

    /// <summary>
    ///     响应手柄热插拔连接/断开事件，维护已连接手柄的控制器布局家族表并在影响活跃手柄时广播 <see cref="ControllerFamilyChanged" />。
    /// </summary>
    /// <param name="device">手柄设备索引。</param>
    /// <param name="connected">连接为 <see langword="true" />，断开为 <see langword="false" />。</param>
    /// <param name="joyName">连接时的手柄展示名称。</param>
    /// <param name="joyGuid">连接时的可选 SDL GUID。</param>
    public void HandleJoyConnectionChanged(long device, bool connected, string? joyName = null, string? joyGuid = null)
    {
        var padId = (int)device;
        if (connected)
        {
            var resolvedName = joyName?.Trim() ?? string.Empty;
            var family = GamepadStickMath.DetectControllerFamily(resolvedName, joyGuid);
            _connectedPads[padId] = (family, resolvedName);

            // 若当前尚无其他活跃手柄或热插拔设备即当前活跃设备，则立即同步布局家族以刷新提示图标。
            if (_currentDevice.DeviceIndex is null || _currentDevice.DeviceIndex == padId || _connectedPads.Count == 1)
            {
                SetControllerFamily(family, padId, resolvedName);
            }

            return;
        }

        _ = _connectedPads.Remove(padId);
        if (_currentDevice.DeviceIndex == padId)
        {
            if (TryGetFirstConnectedPad(out var fallbackPadId, out var fallbackInfo))
            {
                var fallbackName = fallbackInfo.Name.Length > 0 ? fallbackInfo.Name : "gamepad";
                _ = TransitionDevice(new InputDeviceContext(InputDeviceKind.Gamepad, fallbackPadId, fallbackName));
                SetControllerFamily(fallbackInfo.Family, fallbackPadId, fallbackInfo.Name);
            }
            else
            {
                _ = TransitionDevice(new InputDeviceContext(InputDeviceKind.KeyboardMouse));
                SetControllerFamily(ControllerGlyphFamily.Xbox, deviceIndex: null, deviceName: string.Empty);
            }
        }
    }

    /// <summary>
    ///     查询指定设备索引已记录的控制器键位布局家族；未连接时返回 <see langword="false" />。
    /// </summary>
    /// <param name="device">手柄设备索引。</param>
    /// <param name="family">查询成功时输出对应布局家族。</param>
    /// <returns>该设备存在热插拔记录返回 <see langword="true" />。</returns>
    public bool TryGetConnectedControllerFamily(int device, out ControllerGlyphFamily family)
    {
        if (_connectedPads.TryGetValue(device, out var info))
        {
            family = info.Family;
            return true;
        }

        family = ControllerGlyphFamily.Xbox;
        return false;
    }

    /// <summary>
    ///     根据 Godot 原生 <see cref="InputEvent" /> 应用迟滞规则更新当前活跃设备与手柄布局家族。
    /// </summary>
    /// <param name="inputEvent">原生输入事件。</param>
    /// <returns>若触发设备切换或布局家族更新返回 <see langword="true" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inputEvent" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Inspects native Godot InputEvent instances and Input.GetJoyName/GetJoyGuid.")]
    public bool ProcessInputEvent(InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);

        return inputEvent switch
        {
            InputEventKey { Pressed: true } => ProcessKeyboardOrMouseButtonInput(),
            InputEventMouseButton { Pressed: true } => ProcessKeyboardOrMouseButtonInput(),
            InputEventMouseMotion motion => ProcessMouseMotion(motion.Relative.X, motion.Relative.Y),
            InputEventJoypadButton { Pressed: true } joyButton => ProcessGamepadButtonInput(
                joyButton.Device,
                global::Godot.Input.GetJoyName(joyButton.Device),
                global::Godot.Input.GetJoyGuid(joyButton.Device)),
            InputEventJoypadMotion joyMotion => ProcessGamepadAxisMotion(
                joyMotion.Device,
                joyMotion.AxisValue,
                global::Godot.Input.GetJoyName(joyMotion.Device),
                global::Godot.Input.GetJoyGuid(joyMotion.Device)),
            InputEventScreenTouch { Pressed: true } => TransitionDevice(new InputDeviceContext(InputDeviceKind.Touch)),
            _ => false,
        };
    }

    /// <summary>
    ///     订阅 Godot <c>Input.JoyConnectionChanged</c> 信号以自动追踪手柄热插拔，返回释放时自动退订的句柄。
    /// </summary>
    /// <returns>调用 <see cref="IDisposable.Dispose" /> 即可安全退订的生命周期句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Subscribes to live Godot Input.JoyConnectionChanged signal.")]
    public IDisposable AttachJoyConnectionChanged()
    {
        global::Godot.Input.JoyConnectionChangedEventHandler handler = OnNativeJoyConnectionChanged;
        global::Godot.Input.JoyConnectionChanged += handler;
        return new JoyConnectionSubscription(handler);
    }

    [ExcludeFromCodeCoverage(Justification = "Invoked by live Godot Input.JoyConnectionChanged signal.")]
    private void OnNativeJoyConnectionChanged(long device, bool connected)
    {
        var padId = (int)device;
        var name = connected ? global::Godot.Input.GetJoyName(padId) : null;
        var guid = connected ? global::Godot.Input.GetJoyGuid(padId) : null;
        HandleJoyConnectionChanged(device, connected, name, guid);
    }

    private bool ActivateGamepad(int device, string? joyName, string? joyGuid)
    {
        ControllerGlyphFamily family;
        string resolvedName;
        if (!string.IsNullOrWhiteSpace(joyName) || !string.IsNullOrWhiteSpace(joyGuid))
        {
            resolvedName = joyName?.Trim() ?? string.Empty;
            family = GamepadStickMath.DetectControllerFamily(resolvedName, joyGuid);
            _connectedPads[device] = (family, resolvedName);
        }
        else if (_connectedPads.TryGetValue(device, out var cached))
        {
            family = cached.Family;
            resolvedName = cached.Name;
        }
        else
        {
            family = _activeControllerFamily;
            resolvedName = "gamepad";
        }

        var deviceChanged = TransitionDevice(
            new InputDeviceContext(
                InputDeviceKind.Gamepad,
                device,
                resolvedName.Length > 0 ? resolvedName : "gamepad"));
        var familyChanged = SetControllerFamily(family, device, resolvedName);
        return deviceChanged || familyChanged;
    }

    private bool TransitionDevice(InputDeviceContext next)
    {
        var changed = _currentDevice.DeviceKind != next.DeviceKind
            || _currentDevice.DeviceIndex != next.DeviceIndex
            || !string.Equals(_currentDevice.DeviceName, next.DeviceName, StringComparison.Ordinal);
        _currentDevice = next;
        if (changed)
        {
            DeviceChanged?.Invoke(this, new InputDeviceChangedEventArgs(next));
            return true;
        }

        return false;
    }

    private bool SetControllerFamily(ControllerGlyphFamily nextFamily, int? deviceIndex, string deviceName)
    {
        if (_activeControllerFamily == nextFamily)
        {
            return false;
        }

        var previous = _activeControllerFamily;
        _activeControllerFamily = nextFamily;
        ControllerFamilyChanged?.Invoke(
            this,
            new ControllerGlyphFamilyChangedEventArgs(previous, nextFamily, deviceIndex, deviceName));
        return true;
    }

    private bool TryGetFirstConnectedPad(out int padId, out (ControllerGlyphFamily Family, string Name) info)
    {
        var found = false;
        padId = int.MaxValue;
        info = default;
        foreach (var pair in _connectedPads)
        {
            if (pair.Key < padId)
            {
                padId = pair.Key;
                info = pair.Value;
                found = true;
            }
        }

        return found;
    }

    [ExcludeFromCodeCoverage(Justification = "Unsubscribes from live Godot Input.JoyConnectionChanged signal.")]
    private sealed class JoyConnectionSubscription(global::Godot.Input.JoyConnectionChangedEventHandler handler)
        : IDisposable
    {
        private bool _disposed;

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            global::Godot.Input.JoyConnectionChanged -= handler;
        }
    }
}
