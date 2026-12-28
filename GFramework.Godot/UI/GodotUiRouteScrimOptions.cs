// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     单路由模态遮罩覆盖配置：允许为特定路由定制遮罩颜色、是否启用遮罩以及点击遮罩是否自动关闭。
/// </summary>
/// <param name="ScrimColor">可选的路由专属遮罩背景色；为空时沿用全局 <see cref="GodotUiRootOptions.ModalShieldColor" />。</param>
/// <param name="DismissOnClick">可选的点击遮罩关闭开关；为空时沿用路由或全局设置。</param>
/// <param name="Enabled">可选的遮罩显隐覆盖；为空时沿用路由的 <see cref="UiRouteOptions.ShowScrim" /> 或 <see cref="UiRouteOptions.Modal" />。</param>
public sealed record GodotUiRouteScrimOptions(
    Color? ScrimColor = null,
    bool? DismissOnClick = null,
    bool? Enabled = null);
