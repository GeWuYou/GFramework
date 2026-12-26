// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="MarginContainer" /> 的安全区自适应容器，自动读取 <see cref="DisplayServer.GetDisplaySafeArea()" />
///     并叠加可选的自定义内边距，响应视口尺寸变化实时刷新四边外扩留白。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot MarginContainer and DisplayServer native runtime.")]
public partial class GodotSafeAreaContainer : MarginContainer
{
    private Viewport? _subscribedViewport;
    private SafeAreaInsets _extraPadding;
    private bool _applyLeft = true;
    private bool _applyTop = true;
    private bool _applyRight = true;
    private bool _applyBottom = true;
    private bool _scaleToViewport = true;

    /// <summary>
    ///     获取或设置在屏幕安全区之上额外叠加的四边自定义内边距。
    /// </summary>
    public SafeAreaInsets ExtraPadding
    {
        get => _extraPadding;
        set
        {
            if (_extraPadding == value)
            {
                return;
            }

            _extraPadding = value;
            if (IsInsideTree())
            {
                RefreshSafeArea();
            }
        }
    }

    /// <summary>获取或设置是否应用左侧安全区边距，默认 <see langword="true" />。</summary>
    public bool ApplyLeft
    {
        get => _applyLeft;
        set => UpdateToggle(ref _applyLeft, value);
    }

    /// <summary>获取或设置是否应用顶部安全区边距，默认 <see langword="true" />。</summary>
    public bool ApplyTop
    {
        get => _applyTop;
        set => UpdateToggle(ref _applyTop, value);
    }

    /// <summary>获取或设置是否应用右侧安全区边距，默认 <see langword="true" />。</summary>
    public bool ApplyRight
    {
        get => _applyRight;
        set => UpdateToggle(ref _applyRight, value);
    }

    /// <summary>获取或设置是否应用底部安全区边距，默认 <see langword="true" />。</summary>
    public bool ApplyBottom
    {
        get => _applyBottom;
        set => UpdateToggle(ref _applyBottom, value);
    }

    /// <summary>获取或设置是否将物理像素安全区按比例缩放到当前视口逻辑坐标，默认 <see langword="true" />。</summary>
    public bool ScaleToViewport
    {
        get => _scaleToViewport;
        set => UpdateToggle(ref _scaleToViewport, value);
    }

    /// <summary>获取最近一次应用到容器上的最终四边边距。</summary>
    public SafeAreaInsets CurrentInsets
    {
        get;
        private set;
    }

    /// <summary>进入或重新加入场景树时幂等订阅当前视口尺寸变化并立即刷新安全区边距。</summary>
    public override void _EnterTree()
    {
        EnsureViewportConnected();
        RefreshSafeArea();
    }

    /// <summary>进入场景树并就绪后确保视口已订阅并立即应用安全区边距。</summary>
    public override void _Ready()
    {
        EnsureViewportConnected();
        RefreshSafeArea();
    }

    /// <summary>离开场景树时解绑视口尺寸变化信号，防止悬空委托。</summary>
    public override void _ExitTree()
    {
        DisconnectViewport();
    }

    /// <summary>
    ///     立即重新采样当前显示安全区并更新 <see cref="MarginContainer" /> 的四边主题常量覆盖值。
    /// </summary>
    public void RefreshSafeArea()
    {
        var safeArea = DisplayServer.GetDisplaySafeArea();
        var displaySize = DisplayServer.ScreenGetSize();
        if (displaySize.X <= 0 || displaySize.Y <= 0)
        {
            displaySize = DisplayServer.WindowGetSize();
        }

        SafeAreaInsets insets;
        if (_scaleToViewport && GetViewport() is { } viewport)
        {
            var viewportSize = viewport.GetVisibleRect().Size;
            insets = GodotSafeAreaCalculator.CalculateScaledInsets(
                safeArea,
                displaySize,
                viewportSize,
                _extraPadding,
                _applyLeft,
                _applyTop,
                _applyRight,
                _applyBottom);
        }
        else
        {
            insets = GodotSafeAreaCalculator.CalculateInsets(
                safeArea,
                displaySize,
                _extraPadding,
                _applyLeft,
                _applyTop,
                _applyRight,
                _applyBottom);
        }

        ApplyInsets(insets);
    }

    private void ApplyInsets(SafeAreaInsets insets)
    {
        CurrentInsets = insets;
        AddThemeConstantOverride("margin_left", insets.Left);
        AddThemeConstantOverride("margin_top", insets.Top);
        AddThemeConstantOverride("margin_right", insets.Right);
        AddThemeConstantOverride("margin_bottom", insets.Bottom);
    }

    private void UpdateToggle(ref bool field, bool value)
    {
        if (field == value)
        {
            return;
        }

        field = value;
        if (IsInsideTree())
        {
            RefreshSafeArea();
        }
    }

    private void EnsureViewportConnected()
    {
        var viewport = GetViewport();
        if (ReferenceEquals(_subscribedViewport, viewport))
        {
            return;
        }

        DisconnectViewport();
        if (viewport is not null && IsInstanceValid(viewport))
        {
            _subscribedViewport = viewport;
            _subscribedViewport.SizeChanged += RefreshSafeArea;
        }
    }

    private void DisconnectViewport()
    {
        if (_subscribedViewport is not null && IsInstanceValid(_subscribedViewport))
        {
            _subscribedViewport.SizeChanged -= RefreshSafeArea;
        }

        _subscribedViewport = null;
    }
}
