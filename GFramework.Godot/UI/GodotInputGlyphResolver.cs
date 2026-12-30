// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Common.Input;

namespace GFramework.Godot.UI;

#pragma warning disable CS0618 // Legacy GodotControllerFamily glyph resolver; scheduled for removal in v6.0.0.
/// <summary>
///     按动作名称与当前控制器家族动态解析按键提示图标键（Glyph Key），支持按家族显式覆写、默认动作回退及规范化前缀回退。
/// </summary>
public sealed class GodotInputGlyphResolver
{
    private readonly Dictionary<(string ActionName, GodotControllerFamily Family), string> _familyOverrides = [];
    private readonly Dictionary<string, string> _defaultOverrides = new(StringComparer.Ordinal);

    /// <summary>
    ///     为指定动作和统一手柄布局家族（<see cref="ControllerGlyphFamily" />）注册显式图标键覆写。
    /// </summary>
    /// <param name="actionName">输入动作名称（例如 <c>"ui_accept"</c>）。</param>
    /// <param name="family">目标手柄布局家族。</param>
    /// <param name="glyphKey">要返回的图标资源键。</param>
    /// <returns>当前解析器实例，便于链式配置。</returns>
    public GodotInputGlyphResolver RegisterGlyph(string actionName, ControllerGlyphFamily family, string glyphKey) =>
        RegisterGlyph(actionName, MapGlyphFamily(family), glyphKey);

    /// <summary>
    ///     为指定动作和控制器家族注册显式图标键覆写。
    /// </summary>
    /// <param name="actionName">输入动作名称（例如 <c>"ui_accept"</c>）。</param>
    /// <param name="family">目标控制器家族。</param>
    /// <param name="glyphKey">要返回的图标资源键。</param>
    /// <returns>当前解析器实例，便于链式配置。</returns>
    /// <exception cref="ArgumentException"><paramref name="actionName" /> 或 <paramref name="glyphKey" /> 为空或空白时抛出。</exception>
    public GodotInputGlyphResolver RegisterGlyph(string actionName, GodotControllerFamily family, string glyphKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        ArgumentException.ThrowIfNullOrWhiteSpace(glyphKey);
        _familyOverrides[(actionName.Trim(), family)] = glyphKey.Trim();
        return this;
    }

    /// <summary>
    ///     为指定动作注册跨家族通用回退图标键（当未配置具体家族覆写时使用）。
    /// </summary>
    /// <param name="actionName">输入动作名称。</param>
    /// <param name="glyphKey">回退图标资源键。</param>
    /// <returns>当前解析器实例，便于链式配置。</returns>
    /// <exception cref="ArgumentException"><paramref name="actionName" /> 或 <paramref name="glyphKey" /> 为空或空白时抛出。</exception>
    public GodotInputGlyphResolver RegisterDefaultGlyph(string actionName, string glyphKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        ArgumentException.ThrowIfNullOrWhiteSpace(glyphKey);
        _defaultOverrides[actionName.Trim()] = glyphKey.Trim();
        return this;
    }

    /// <summary>
    ///     解析指定输入动作在给定统一手柄布局家族（<see cref="ControllerGlyphFamily" />）下的图标键。
    /// </summary>
    /// <param name="actionName">输入动作名称。</param>
    /// <param name="family">当前活跃手柄布局家族。</param>
    /// <returns>解析得到的图标键。</returns>
    public string ResolveGlyphKey(string actionName, ControllerGlyphFamily family) =>
        ResolveGlyphKey(actionName, MapGlyphFamily(family));

    private static GodotControllerFamily MapGlyphFamily(ControllerGlyphFamily family) => family switch
    {
        ControllerGlyphFamily.PlayStation => GodotControllerFamily.PlayStation,
        ControllerGlyphFamily.Nintendo => GodotControllerFamily.Nintendo,
        _ => GodotControllerFamily.Xbox,
    };

    /// <summary>
    ///     解析指定输入动作在给定控制器家族下的图标键。
    /// </summary>
    /// <param name="actionName">输入动作名称。</param>
    /// <param name="family">当前活跃控制器家族。</param>
    /// <returns>
    ///     优先返回精确的家族覆写键；当 <paramref name="family" /> 为 <see cref="GodotControllerFamily.SteamDeck" /> 或
    ///     <see cref="GodotControllerFamily.GenericGamepad" /> 且未单独覆写时，回退复用统一 Xbox 布局
    ///     （<see cref="ControllerGlyphFamily.Xbox" />）的覆写键；其次返回通用默认覆写键；否则返回规范化格式
    ///     <c>"{familyPrefix}.{actionName}"</c>（例如 <c>"ps.ui_accept"</c>）。
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="actionName" /> 为空或空白时抛出。</exception>
    public string ResolveGlyphKey(string actionName, GodotControllerFamily family)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        var normalizedAction = actionName.Trim();

        if (_familyOverrides.TryGetValue((normalizedAction, family), out var familyGlyph))
        {
            return familyGlyph;
        }

        if (family is GodotControllerFamily.SteamDeck or GodotControllerFamily.GenericGamepad &&
            _familyOverrides.TryGetValue((normalizedAction, GodotControllerFamily.Xbox), out var xboxFallbackGlyph))
        {
            return xboxFallbackGlyph;
        }

        if (_defaultOverrides.TryGetValue(normalizedAction, out var defaultGlyph))
        {
            return defaultGlyph;
        }

        return $"{GetFamilyPrefix(family)}.{normalizedAction}";
    }

    /// <summary>
    ///     获取控制器家族对应的规范化图标键前缀。
    /// </summary>
    /// <param name="family">目标控制器家族。</param>
    /// <returns>小写 ASCII 前缀标识。</returns>
    public static string GetFamilyPrefix(GodotControllerFamily family)
    {
        return family switch
        {
            GodotControllerFamily.KeyboardMouse => "kbm",
            GodotControllerFamily.Xbox => "xbox",
            GodotControllerFamily.PlayStation => "ps",
            GodotControllerFamily.Nintendo => "nintendo",
            GodotControllerFamily.SteamDeck => "steamdeck",
            _ => "gamepad",
        };
    }
}
#pragma warning restore CS0618
