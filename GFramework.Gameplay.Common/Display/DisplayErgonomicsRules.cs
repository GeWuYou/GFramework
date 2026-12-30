// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common.Display;

/// <summary>
///     纯 C# 显示器人机工学推荐规则：
///     根据分辨率、屏幕 DPI、物理对角线英寸数与 Steam Deck / 掌机特征，计算首次启动时的默认字号档位与 UI 缩放倍率建议。
/// </summary>
public static class DisplayErgonomicsRules
{
    /// <summary>推荐 UI 缩放倍率的允许下限。</summary>
    public const float MinUiScale = 0.75f;

    /// <summary>推荐 UI 缩放倍率的允许上限。</summary>
    public const float MaxUiScale = 1.50f;

    /// <summary>Steam Deck 原生屏幕像素宽度。</summary>
    public const int SteamDeckNativeWidth = 1280;

    /// <summary>Steam Deck 原生屏幕像素高度。</summary>
    public const int SteamDeckNativeHeight = 800;

    /// <summary>
    ///     根据像素宽高与每英寸像素数（DPI）估算显示器物理对角线尺寸（英寸）。
    /// </summary>
    /// <param name="screenWidthPx">屏幕水平像素数。</param>
    /// <param name="screenHeightPx">屏幕垂直像素数。</param>
    /// <param name="dpi">显示器每英寸像素数（DPI）。</param>
    /// <returns>估算对角线英寸数；任一参数非正时返回 <c>0f</c>。</returns>
    public static float ComputeDiagonalInches(int screenWidthPx, int screenHeightPx, int dpi)
    {
        if (screenWidthPx <= 0 || screenHeightPx <= 0 || dpi <= 0)
        {
            return 0f;
        }

        var diagonalPx = MathF.Sqrt(((float)screenWidthPx * screenWidthPx) + ((float)screenHeightPx * screenHeightPx));
        return diagonalPx / dpi;
    }

    /// <summary>
    ///     根据分辨率、DPI 与可选环境变量（如 <c>SteamDeck=1</c>）启发式判定当前显示输出是否属于 Steam Deck 或同规格掌机屏幕。
    /// </summary>
    /// <param name="screenWidthPx">屏幕水平像素数。</param>
    /// <param name="screenHeightPx">屏幕垂直像素数。</param>
    /// <param name="dpi">显示器 DPI。</param>
    /// <param name="steamDeckEnvValue">可选环境变量 <c>SteamDeck</c> 的值。</param>
    /// <returns>命中 Steam Deck 环境变量或 1280×800 高密 7 英寸屏幕特征时返回 <see langword="true" />。</returns>
    public static bool IsLikelySteamDeckDisplay(
        int screenWidthPx,
        int screenHeightPx,
        int dpi,
        string? steamDeckEnvValue = null)
    {
        if (!string.IsNullOrWhiteSpace(steamDeckEnvValue) &&
            (string.Equals(steamDeckEnvValue.Trim(), "1", StringComparison.Ordinal) ||
             string.Equals(steamDeckEnvValue.Trim(), "true", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (screenWidthPx == SteamDeckNativeWidth && screenHeightPx == SteamDeckNativeHeight)
        {
            if (dpi <= 0)
            {
                return false;
            }

            var diagonal = ComputeDiagonalInches(screenWidthPx, screenHeightPx, dpi);
            return diagonal is >= 6.0f and <= 8.5f;
        }

        return false;
    }

    /// <summary>
    ///     基于屏幕分辨率、DPI 与设备形态计算首次启动的字号档位与 UI 缩放倍率推荐。
    /// </summary>
    /// <param name="screenWidthPx">屏幕水平像素数。</param>
    /// <param name="screenHeightPx">屏幕垂直像素数。</param>
    /// <param name="dpi">显示器每英寸像素数（未知时传 <c>0</c> 或 <c>96</c>）。</param>
    /// <param name="isSteamDeck">是否明确处于 Steam Deck 运行环境。</param>
    /// <param name="isHandheld">是否明确处于通用掌机运行环境。</param>
    /// <returns>包含字号档位、档位索引、UI 缩放倍率与诊断原因码的推荐结果。</returns>
    public static DisplayErgonomicsRecommendation RecommendFirstBoot(
        int screenWidthPx,
        int screenHeightPx,
        int dpi,
        bool isSteamDeck = false,
        bool isHandheld = false)
    {
        var diagonal = ComputeDiagonalInches(screenWidthPx, screenHeightPx, dpi);
        var detectedSteamDeck = isSteamDeck || IsLikelySteamDeckDisplay(screenWidthPx, screenHeightPx, dpi);
        var handheld = detectedSteamDeck || isHandheld || (diagonal > 0f && diagonal <= 9.0f);

        if (detectedSteamDeck)
        {
            return CreateRecommendation(DisplayTextSizePreset.Large, 1.15f, diagonal, isHandheld: true, "steam_deck_handheld");
        }

        if (handheld)
        {
            var preset = diagonal is > 0f and < 6.5f ? DisplayTextSizePreset.ExtraLarge : DisplayTextSizePreset.Large;
            var uiScale = preset == DisplayTextSizePreset.ExtraLarge ? 1.25f : 1.15f;
            return CreateRecommendation(preset, uiScale, diagonal, isHandheld: true, "compact_handheld");
        }

        return RecommendDesktopFirstBoot(screenWidthPx, screenHeightPx, dpi, diagonal);
    }

    private static DisplayErgonomicsRecommendation RecommendDesktopFirstBoot(
        int screenWidthPx,
        int screenHeightPx,
        int dpi,
        float diagonal)
    {
        // 4K 及以上超高分辨率桌面屏（或极高 DPI）：适当提升 UI 缩放并采用大字号确保远距与高分清晰度。
        if (screenHeightPx >= 2160 || dpi >= 168)
        {
            var scale = dpi >= 192 ? 1.35f : 1.25f;
            return CreateRecommendation(DisplayTextSizePreset.Large, scale, diagonal, isHandheld: false, "uhd_high_dpi_desktop");
        }

        // 紧凑高分笔记本（10~15.5 英寸且 DPI >= 130）：适度放大 UI 与字号避免小字疲劳。
        if (diagonal is > 9.0f and <= 15.5f && dpi >= 130)
        {
            return CreateRecommendation(DisplayTextSizePreset.Large, 1.10f, diagonal, isHandheld: false, "compact_hidpi_laptop");
        }

        // 低分辨率（720p 及以下桌面窗口）避免过度放大导致控件溢出。
        if (screenWidthPx > 0 && screenHeightPx > 0 && screenHeightPx <= 768 && dpi is > 0 and < 130)
        {
            return CreateRecommendation(DisplayTextSizePreset.Standard, 0.95f, diagonal, isHandheld: false, "low_res_desktop");
        }

        return CreateRecommendation(DisplayTextSizePreset.Standard, 1.0f, diagonal, isHandheld: false, "standard_desktop");
    }

    private static DisplayErgonomicsRecommendation CreateRecommendation(
        DisplayTextSizePreset preset,
        float uiScale,
        float diagonal,
        bool isHandheld,
        string reasonCode) =>
        new(preset, (int)preset, ClampUiScale(uiScale), diagonal, isHandheld, reasonCode);

    private static float ClampUiScale(float value) =>
        float.IsFinite(value) ? Math.Clamp(value, MinUiScale, MaxUiScale) : 1.0f;
}
