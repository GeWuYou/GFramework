// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Godot.UI;

namespace GFramework.Godot.Host;

/// <summary>
///     配置 <see cref="GodotRuntimeExtensions" /> 的运行时桥接选项，
///     支持声明式开关与定制 <see cref="GodotUiInputBridge" />、转场暂停锁与场景挂载根玩法暂停绑定，
///     无需在启动后按节点名称检索或手工胶水接线。
/// </summary>
public sealed class GodotRuntimeOptions
{
    private GodotUiInputBridgeOptions _uiInputBridge = new();

    /// <summary>
    ///     获取或设置是否在运行时初始化阶段自动在 <see cref="GodotUiRoot" /> 下装配 <see cref="GodotUiInputBridge" />，
    ///     默认值为 <see langword="true" />。
    /// </summary>
    public bool WireUiInputBridge { get; set; } = true;

    /// <summary>
    ///     获取或设置是否在场景转场期间自动向 <see cref="IPauseStackManager" /> 申请暂停锁（仅在传入转场帷幕时生效），
    ///     默认值为 <see langword="false" />。
    /// </summary>
    public bool PauseDuringTransition
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置启用 <see cref="PauseDuringTransition" /> 时使用的目标暂停组，
    ///     默认值为 <see cref="PauseGroup.Gameplay" />。
    /// </summary>
    public PauseGroup TransitionPauseGroup { get; set; } = PauseGroup.Gameplay;

    /// <summary>
    ///     获取或设置是否在运行时初始化阶段将场景挂载根（<see cref="GodotUiRoot.SceneMountRoot" /> 或 <see cref="GodotGameHost" /> 的 <c>SceneMountRoot</c>）
    ///     自动绑定到 <see cref="PauseGroup.Gameplay" />（暂停时设为 <see cref="Node.ProcessModeEnum.Disabled" />），
    ///     默认值为 <see langword="false" />。
    /// </summary>
    public bool BindSceneMountRootToGameplayPause
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置自动装配 <see cref="GodotUiInputBridge" /> 时应用的输入桥接配置选项。
    /// </summary>
    /// <exception cref="ArgumentNullException">赋值为 <see langword="null" /> 时抛出。</exception>
    public GodotUiInputBridgeOptions UiInputBridge
    {
        get => _uiInputBridge;
        set => _uiInputBridge = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    ///     创建当前运行时配置对象的隔离副本。
    /// </summary>
    /// <returns>配置快照。</returns>
    internal GodotRuntimeOptions Clone() => new()
    {
        WireUiInputBridge = WireUiInputBridge,
        PauseDuringTransition = PauseDuringTransition,
        TransitionPauseGroup = TransitionPauseGroup,
        BindSceneMountRootToGameplayPause = BindSceneMountRootToGameplayPause,
        UiInputBridge = _uiInputBridge.Clone(),
    };
}
