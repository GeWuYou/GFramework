// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.UI;

/// <summary>
///     <see cref="GodotUiInputBridge" /> 的纯托管状态与策略控制器：管理活跃控制器家族检测、动态图标键解析、
///     UI 焦点丢失恢复策略、摇杆死区参数以及与输入缓冲/土狼时间系统解耦的轻量桥接回调。
/// </summary>
/// <remarks>
///     使用可选图标解析器初始化控制器。
/// </remarks>
/// <param name="glyphResolver">可选的按键图标解析器；留空时创建默认解析器。</param>
public sealed class GodotUiInputBridgeController(GodotInputGlyphResolver? glyphResolver = null) : IInputDeviceTracker
{
    private GodotControllerFamily _currentFamily = GodotControllerFamily.KeyboardMouse;
    private InputDeviceContext _currentDevice = new(InputDeviceKind.KeyboardMouse);

    /// <summary>获取当前活跃的控制器家族。</summary>
    public GodotControllerFamily CurrentControllerFamily => _currentFamily;

    /// <inheritdoc />
    public InputDeviceContext CurrentDevice => _currentDevice;

    /// <summary>获取关联的动态按键图标键解析器。</summary>
    public GodotInputGlyphResolver GlyphResolver
    {
        get;
    } = glyphResolver ?? new GodotInputGlyphResolver();

    /// <summary>获取或设置摇杆内圈死区阈值，默认 <c>0.2</c>。</summary>
    public float StickInnerDeadzone { get; set; } = GodotStickDeadzoneShaper.DefaultInnerDeadzone;

    /// <summary>获取或设置摇杆外圈饱和阈值，默认 <c>1.0</c>。</summary>
    public float StickOuterThreshold { get; set; } = GodotStickDeadzoneShaper.DefaultOuterThreshold;

    /// <summary>获取或设置摇杆响应曲线指数，默认 <c>1.0</c>。</summary>
    public float StickResponseExponent { get; set; } = GodotStickDeadzoneShaper.DefaultResponseExponent;

    /// <summary>
    ///     获取或设置输入缓冲记录回调（参数依次为动作名与单调时间戳秒数），
    ///     用于在无需引入额外包依赖的前提下桥接外部输入缓冲队列。
    /// </summary>
    public Action<string, double>? RecordBufferedInput
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置土狼时间（Coyote Timing）或动作窗口准入判定钩子；返回 <see langword="false" /> 时跳过本次动作分发。
    /// </summary>
    public Func<string, bool>? ShouldAllowCoyoteAction
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置动作通过准入检查并分发后的观察回调。
    /// </summary>
    public Action<string, GodotControllerFamily>? OnActionDispatched
    {
        get;
        set;
    }

    /// <summary>当活跃控制器家族发生变化时触发。</summary>
    public event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged;

    /// <summary>
    ///     记录一次键盘或鼠标输入，并在控制器家族切换时触发 <see cref="ControllerFamilyChanged" />。
    /// </summary>
    /// <returns>若控制器家族实际发生变化返回 <see langword="true" />。</returns>
    public bool NotifyKeyboardMouseInput()
    {
        return TransitionFamily(GodotControllerFamily.KeyboardMouse, InputDeviceKind.KeyboardMouse, deviceIndex: null, deviceName: string.Empty);
    }

    /// <summary>
    ///     记录一次手柄输入，根据设备名称与 GUID 识别控制器家族并在变化时触发 <see cref="ControllerFamilyChanged" />。
    /// </summary>
    /// <param name="deviceIndex">手柄设备索引。</param>
    /// <param name="joyName">手柄展示名称。</param>
    /// <param name="joyGuid">可选手柄 GUID。</param>
    /// <returns>若控制器家族实际发生变化返回 <see langword="true" />。</returns>
    public bool NotifyGamepadInput(int deviceIndex, string? joyName, string? joyGuid = null)
    {
        var family = GodotControllerFamilyDetector.DetectFromJoyName(joyName, joyGuid);
        return TransitionFamily(family, InputDeviceKind.Gamepad, deviceIndex, joyName ?? string.Empty);
    }

    /// <summary>
    ///     按当前活跃控制器家族解析指定动作的按键图标键。
    /// </summary>
    /// <param name="actionName">输入动作名称。</param>
    /// <returns>解析得到的图标键。</returns>
    public string ResolveGlyphKey(string actionName) => GlyphResolver.ResolveGlyphKey(actionName, _currentFamily);

    /// <summary>
    ///     使用当前配置的死区与响应曲线参数整形单轴摇杆输入。
    /// </summary>
    /// <param name="rawValue">原始轴值。</param>
    /// <returns>整形后的轴值。</returns>
    public float ShapeAxis(float rawValue) =>
        GodotStickDeadzoneShaper.ShapeAxis(rawValue, StickInnerDeadzone, StickOuterThreshold, StickResponseExponent);

    /// <summary>
    ///     使用当前配置的死区与响应曲线参数整形二维摇杆向量。
    /// </summary>
    /// <param name="rawInput">原始二维摇杆输入。</param>
    /// <returns>整形后的二维摇杆向量。</returns>
    public Vector2 ShapeStick(Vector2 rawInput) =>
        GodotStickDeadzoneShaper.ShapeStick(rawInput, StickInnerDeadzone, StickOuterThreshold, StickResponseExponent);

    /// <summary>
    ///     在当前视口失去焦点时执行确定性焦点恢复：先尝试恢复首选目标（如最近聚焦控件），失败时再尝试回退目标。
    /// </summary>
    /// <param name="hasActiveFocus">视口当前是否已存在有效焦点控件。</param>
    /// <param name="tryFocusPreferred">尝试将焦点恢复到首选控件的回调。</param>
    /// <param name="tryFocusFallback">可选的回退聚焦回调（例如当前页初始焦点控件）。</param>
    /// <returns>成功执行焦点恢复返回 <see langword="true" />；已有焦点或无可用目标时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tryFocusPreferred" /> 为 <see langword="null" /> 时抛出。</exception>
    public static bool TryRecoverFocus(
        bool hasActiveFocus,
        Func<bool> tryFocusPreferred,
        Func<bool>? tryFocusFallback = null)
    {
        ArgumentNullException.ThrowIfNull(tryFocusPreferred);
        if (hasActiveFocus)
        {
            return false;
        }

        if (tryFocusPreferred())
        {
            return true;
        }

        return tryFocusFallback?.Invoke() ?? false;
    }

    /// <summary>
    ///     处理一次非重复动作按下：先记录到可选的输入缓冲钩子，再经可选的土狼时间/窗口准入钩子判定是否分发动作。
    /// </summary>
    /// <param name="actionName">被按下的动作名称。</param>
    /// <param name="timestampSeconds">事件单调时间戳（秒）。</param>
    /// <returns>动作被允许分发时返回 <see langword="true" />；被土狼/窗口准入钩子拒绝时返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentException"><paramref name="actionName" /> 为空或空白时抛出。</exception>
    public bool NotifyActionPressed(string actionName, double timestampSeconds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        var normalized = actionName.Trim();
        RecordBufferedInput?.Invoke(normalized, timestampSeconds);

        if (ShouldAllowCoyoteAction is not null && !ShouldAllowCoyoteAction(normalized))
        {
            return false;
        }

        OnActionDispatched?.Invoke(normalized, _currentFamily);
        return true;
    }

    private bool TransitionFamily(
        GodotControllerFamily nextFamily,
        InputDeviceKind deviceKind,
        int? deviceIndex,
        string deviceName)
    {
        _currentDevice = new InputDeviceContext(deviceKind, deviceIndex, deviceName);
        if (_currentFamily == nextFamily)
        {
            return false;
        }

        var previous = _currentFamily;
        _currentFamily = nextFamily;
        ControllerFamilyChanged?.Invoke(
            this,
            new GodotControllerFamilyChangedEventArgs(previous, nextFamily, deviceIndex, deviceName));
        return true;
    }
}
