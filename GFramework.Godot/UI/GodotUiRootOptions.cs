// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     配置 <see cref="GodotUiRoot" /> 的模态遮罩颜色与点击遮罩关闭行为。
/// </summary>
public sealed class GodotUiRootOptions
{
    /// <summary>
    ///     获取或设置模态遮罩层的默认背景色（默认半透明黑 <c>(0, 0, 0, 0.55)</c>）。
    /// </summary>
    public Color ModalShieldColor { get; set; } = new(0f, 0f, 0f, 0.55f);

    /// <summary>
    ///     获取或设置点击模态遮罩背景时是否自动触发关闭回调或返回导航（默认 <see langword="false" />）。
    /// </summary>
    public bool ClickShieldToDismissModal
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置点击模态遮罩时的自定义回调；未设置且绑定了 <see cref="GodotUiRoot.UiService" /> 时将调用 <see cref="IUiService.BackAsync" />。
    /// </summary>
    public Action<IUiView>? OnModalShieldClicked
    {
        get;
        set;
    }

    /// <summary>
    ///     获取按路由键配置的模态遮罩覆盖映射表。
    /// </summary>
    public IDictionary<string, GodotUiRouteScrimOptions> RouteScrims
    {
        get;
    } = new Dictionary<string, GodotUiRouteScrimOptions>(StringComparer.Ordinal);

    /// <summary>
    ///     获取或设置常驻玩法覆盖层（<see cref="GodotUiRoot.GetOrCreatePersistentOverlayLayer" />）的默认渲染层级（默认 <c>20</c>）。
    /// </summary>
    public int PersistentOverlayLayer { get; set; } = GodotUiRoot.DefaultPersistentOverlayLayer;
}
