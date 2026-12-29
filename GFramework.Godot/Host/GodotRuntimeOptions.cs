// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.UI;

namespace GFramework.Godot.Host;

/// <summary>
///     配置 <see cref="GodotRuntimeExtensions.AddGodotGameRuntime" /> 的运行时桥接选项，
///     支持声明式开关与定制 <see cref="GodotUiInputBridge" />，无需在启动后按节点名称检索或移除桥接节点。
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
        UiInputBridge = _uiInputBridge.Clone(),
    };
}
