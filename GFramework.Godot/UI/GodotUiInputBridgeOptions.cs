// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Input;
using Godot;

namespace GFramework.Godot.UI;

/// <summary>
///     声明式配置 <see cref="GodotUiInputBridge" /> 的语义输入动作、导航焦点恢复、世界输入门控、摇杆死区与宿主执行边界。
/// </summary>
public sealed class GodotUiInputBridgeOptions
{
    /// <summary>
    ///     获取或设置用于 Back / Cancel 语义分发的原生输入动作名称，默认 <c>"ui_cancel"</c>。
    /// </summary>
    public string CancelAction { get; set; } = "ui_cancel";

    /// <summary>
    ///     获取或设置用于 Confirm 语义分发的原生输入动作名称，默认 <c>"ui_accept"</c>。
    /// </summary>
    public string ConfirmAction { get; set; } = "ui_accept";

    /// <summary>
    ///     获取或设置触发自动焦点恢复的导航动作名称集合；为 <see langword="null" /> 时使用内置默认导航动作
    ///     （<c>ui_up</c>、<c>ui_down</c>、<c>ui_left</c>、<c>ui_right</c>、<c>ui_focus_next</c>、<c>ui_focus_prev</c>、<c>ui_accept</c>）。
    ///     传入空集合时禁用基于动作的焦点恢复触发。
    /// </summary>
    public IReadOnlyList<string>? NavigationActions
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否在 <c>_Input</c> 优先阶段拦截活动视图捕获的 Confirm / Cancel 动作，默认 <see langword="true" />。
    /// </summary>
    public bool DispatchInInputPhase { get; set; } = true;

    /// <summary>
    ///     获取或设置在可见模态/阻断视图打开期间是否屏蔽未处理的世界输入事件，默认 <see langword="true" />。
    /// </summary>
    public bool GateWorldInput { get; set; } = true;

    /// <summary>
    ///     获取或设置在视口无活动焦点控件时是否启用自动焦点恢复，默认 <see langword="true" />。
    /// </summary>
    public bool EnableFocusRecovery { get; set; } = true;

    /// <summary>
    ///     获取或设置交互控件焦点策略（默认 <see cref="UiFocusPolicy.Always" />）；
    ///     设为 <see cref="UiFocusPolicy.GamepadOnly" /> 时仅在手柄模式下启用交互控件焦点与 <see cref="ScrollContainer" /> 滚动跟随，
    ///     切回键鼠时自动释放非文本焦点并将托管控件恢复为 <see cref="Control.FocusModeEnum.None" />。
    /// </summary>
    public UiFocusPolicy FocusPolicy { get; set; } = UiFocusPolicy.Always;

    /// <summary>
    ///     获取或设置在 <see cref="UiFocusPolicy.GamepadOnly" /> 模式下解析当前顶层活跃焦点根容器的可选回调；
    ///     为空时自动回退至宿主 <see cref="GodotUiRoot" /> 下的最前可见节点或当前场景根。
    /// </summary>
    public Func<Control?>? FocusRootResolver
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置底层 <see cref="GodotInputDeviceHysteresisTracker" /> 的可选设备切换迟滞阈值配置。
    /// </summary>
    public GodotInputDeviceSwitchOptions? DeviceSwitchOptions
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置最近聚焦控件失效时使用的可选回退焦点解析委托。
    /// </summary>
    public Func<Control?>? FocusRecoveryFallback
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置宿主异步 UI 动作执行边界；留空时若 <c>sceneRoot</c> 为 <see cref="Host.GodotGameHost" /> 则自动接入
    ///     <see cref="Host.GodotGameHost.RequestAction(Func{Task})" />，否则使用默认的异常观测执行器。
    /// </summary>
    public Action<Func<Task>>? RunAction
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置当前无任何 UI 视图消费 Cancel 时的异步回退回调（例如打开玩法暂停菜单）。
    /// </summary>
    public Func<Task>? UnhandledCancelAsync
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置需要在非重复按下时转发给 <see cref="RecordBufferedInput" /> 的缓冲动作集合。
    /// </summary>
    public IReadOnlyCollection<string>? BufferedActions
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置解耦的输入缓冲记录回调（参数依次为动作名称与单调时间戳秒数）。
    /// </summary>
    public Action<string, double>? RecordBufferedInput
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置解耦的土狼时间/动作窗口准入判定委托。
    /// </summary>
    public Func<string, bool>? ShouldAllowCoyoteAction
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的摇杆内圈死区阈值覆盖值。
    /// </summary>
    public float? StickInnerDeadzone
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的摇杆外圈饱和阈值覆盖值。
    /// </summary>
    public float? StickOuterThreshold
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的摇杆响应曲线指数覆盖值。
    /// </summary>
    public float? StickResponseExponent
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置在 <see cref="GodotUiInputBridge" /> 创建并应用基础选项后于 Godot 主线程执行的类型化配置回调，
    ///     可用于配置 <see cref="GodotUiInputBridge.GlyphResolver" /> 或订阅设备切换事件，无需按节点名称查找场景树。
    /// </summary>
    public Action<GodotUiInputBridge>? Configure
    {
        get;
        set;
    }

    /// <summary>
    ///     创建当前配置对象的浅拷贝快照，防止运行时启动前外部后续修改导致配置漂移。
    /// </summary>
    /// <returns>隔离的配置快照。</returns>
    internal GodotUiInputBridgeOptions Clone() => new()
    {
        CancelAction = CancelAction,
        ConfirmAction = ConfirmAction,
        NavigationActions = NavigationActions is null ? null : [.. NavigationActions],
        DispatchInInputPhase = DispatchInInputPhase,
        GateWorldInput = GateWorldInput,
        EnableFocusRecovery = EnableFocusRecovery,
        FocusPolicy = FocusPolicy,
        FocusRootResolver = FocusRootResolver,
        DeviceSwitchOptions = DeviceSwitchOptions is null
            ? null
            : new GodotInputDeviceSwitchOptions
            {
                GamepadAxisThreshold = DeviceSwitchOptions.GamepadAxisThreshold,
                MouseMotionDistanceSquared = DeviceSwitchOptions.MouseMotionDistanceSquared,
            },
        FocusRecoveryFallback = FocusRecoveryFallback,
        RunAction = RunAction,
        UnhandledCancelAsync = UnhandledCancelAsync,
        BufferedActions = BufferedActions is null ? null : [.. BufferedActions],
        RecordBufferedInput = RecordBufferedInput,
        ShouldAllowCoyoteAction = ShouldAllowCoyoteAction,
        StickInnerDeadzone = StickInnerDeadzone,
        StickOuterThreshold = StickOuterThreshold,
        StickResponseExponent = StickResponseExponent,
        Configure = Configure,
    };
}
