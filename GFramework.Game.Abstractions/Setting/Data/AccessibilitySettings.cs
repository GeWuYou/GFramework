// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Setting.Data;

/// <summary>
///     通用的无障碍与视觉舒适度设置数据节（覆盖减少动态、减少闪光、震屏倍率、界面缩放、高对比度与字号档位等跨游戏共享偏好）。
/// </summary>
public class AccessibilitySettings : ISettingsData, ICloneable
{
    private float _screenShakeScale = 1.0f;
    private float _uiScale = 1.0f;
    private int _textScaleIndex;

    /// <summary>
    ///     获取或设置是否启用全局减少动态模式（禁用或跳过非必要 UI 补间与立绘动态）。
    /// </summary>
    public bool ReducedMotion
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否减弱高亮闪烁与受击闪白特效。
    /// </summary>
    public bool ReducedFlash
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置屏幕震动强度倍率（范围 <c>[0, 1]</c>，默认 <c>1.0f</c>）。
    /// </summary>
    public float ScreenShakeScale
    {
        get => _screenShakeScale;
        set => _screenShakeScale = float.IsNaN(value) || float.IsInfinity(value)
            ? 1.0f
            : Math.Clamp(value, 0.0f, 1.0f);
    }

    /// <summary>
    ///     获取或设置全局界面缩放倍率（范围 <c>[0.75, 1.5]</c>，默认 <c>1.0f</c>）。
    /// </summary>
    public float UiScale
    {
        get => _uiScale;
        set => _uiScale = float.IsNaN(value) || float.IsInfinity(value)
            ? 1.0f
            : Math.Clamp(value, 0.75f, 1.5f);
    }

    /// <summary>
    ///     获取或设置是否启用高对比度色觉辅助模式。
    /// </summary>
    public bool HighContrast
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置全局文字缩放档位索引（非负整数，默认 <c>0</c>）。
    /// </summary>
    public int TextScaleIndex
    {
        get => _textScaleIndex;
        set => _textScaleIndex = value < 0 ? 0 : value;
    }

    /// <summary>
    ///     获取或设置是否显示世界空间飘字数值（默认 <see langword="true" />）。
    /// </summary>
    public bool ShowDamageNumbers { get; set; } = true;

    /// <summary>
    ///     获取或设置是否启用逐字打字机揭示效果（默认 <see langword="true" />）。
    /// </summary>
    public bool EnableTypewriterText { get; set; } = true;

    /// <inheritdoc />
    public int Version { get; set; } = 1;

    /// <inheritdoc />
    public DateTime LastModified { get; set; } = DateTime.UtcNow;

    /// <inheritdoc />
    public virtual void Reset()
    {
        ReducedMotion = false;
        ReducedFlash = false;
        _screenShakeScale = 1.0f;
        _uiScale = 1.0f;
        HighContrast = false;
        _textScaleIndex = 0;
        ShowDamageNumbers = true;
        EnableTypewriterText = true;
    }

    /// <inheritdoc />
    public virtual void LoadFrom(ISettingsData source)
    {
        if (source is not AccessibilitySettings other)
        {
            return;
        }

        ReducedMotion = other.ReducedMotion;
        ReducedFlash = other.ReducedFlash;
        ScreenShakeScale = other.ScreenShakeScale;
        UiScale = other.UiScale;
        HighContrast = other.HighContrast;
        TextScaleIndex = other.TextScaleIndex;
        ShowDamageNumbers = other.ShowDamageNumbers;
        EnableTypewriterText = other.EnableTypewriterText;
        Version = other.Version;
        LastModified = other.LastModified;
    }

    /// <summary>
    ///     创建脱离当前实例的无障碍设置独立副本。
    /// </summary>
    /// <returns>新的 <see cref="AccessibilitySettings" /> 副本。</returns>
    public virtual object Clone()
    {
        var copy = new AccessibilitySettings();
        copy.LoadFrom(this);
        return copy;
    }
}
