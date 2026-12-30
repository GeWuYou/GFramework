// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.UI;

/// <summary>
///     单次打开 UI 路由时的可选表现策略覆盖，允许在不重复注册路由的前提下动态调整模态、层级、暂停与返回行为。
/// </summary>
public sealed record UiOpenOptions
{
    /// <summary>获取可选的模态覆盖值；为 <see langword="null" /> 时沿用路由默认配置。</summary>
    public bool? Modal
    {
        get; init;
    }

    /// <summary>获取可选的视觉层级覆盖值；为 <see langword="null" /> 时沿用路由默认配置。</summary>
    public int? Layer
    {
        get; init;
    }

    /// <summary>获取可选的可见期间暂停策略覆盖值；为 <see langword="null" /> 时沿用路由默认配置。</summary>
    public bool? PauseWhileVisible
    {
        get; init;
    }

    /// <summary>获取可选的默认返回键关闭策略覆盖值；为 <see langword="null" /> 时沿用路由默认配置。</summary>
    public bool? AllowBack
    {
        get; init;
    }

    /// <summary>获取可选的常驻玩法覆盖层标记覆盖值；为 <see langword="null" /> 时沿用路由默认配置。</summary>
    public bool? PersistentOverlay
    {
        get; init;
    }
}
