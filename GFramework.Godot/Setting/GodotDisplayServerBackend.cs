// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Setting;

/// <summary>
///     基于 Godot 原生 <see cref="DisplayServer" /> 与主 <see cref="SceneTree" /> 的默认显示后端实现。
/// </summary>
/// <param name="targetWindow">可选显式目标窗口引用，用于嵌入式窗口检测与缩放因子读写。</param>
[ExcludeFromCodeCoverage(Justification = "Invokes Godot DisplayServer and SceneTree in live Godot runtime.")]
internal sealed class GodotDisplayServerBackend(Window? targetWindow = null) : IGodotDisplayBackend
{
    /// <inheritdoc />
    public bool IsHeadless()
    {
        return string.Equals(DisplayServer.GetName(), "headless", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public bool IsEmbeddedWindow()
    {
        return Engine.IsEmbeddedInEditor()
               || (targetWindow is not null && GodotObject.IsInstanceValid(targetWindow) && targetWindow.IsEmbedded())
               || (Engine.GetMainLoop() is SceneTree { Root: { } root } && root.IsEmbedded());
    }

    /// <inheritdoc />
    public int GetScreenCount()
    {
        return DisplayServer.GetScreenCount();
    }

    /// <inheritdoc />
    public int GetCurrentScreen()
    {
        return DisplayServer.WindowGetCurrentScreen();
    }

    /// <inheritdoc />
    public int GetPrimaryScreen()
    {
        return DisplayServer.GetPrimaryScreen();
    }

    /// <inheritdoc />
    public Rect2I GetScreenUsableRect(int screen)
    {
        var screenCount = DisplayServer.GetScreenCount();
        var safeScreen = GodotGraphicsSettings.ResolveSafeScreenIndex(
            screen,
            DisplayServer.GetPrimaryScreen(),
            screenCount);
        return safeScreen >= 0 ? DisplayServer.ScreenGetUsableRect(safeScreen) : default;
    }

    /// <inheritdoc />
    public DisplayServer.WindowMode GetWindowMode()
    {
        return DisplayServer.WindowGetMode();
    }

    /// <inheritdoc />
    public Vector2I GetWindowSize()
    {
        return DisplayServer.WindowGetSize();
    }

    /// <inheritdoc />
    public Vector2I GetWindowPosition()
    {
        return DisplayServer.WindowGetPosition();
    }

    /// <inheritdoc />
    public bool GetWindowBorderless()
    {
        return DisplayServer.WindowGetFlag(DisplayServer.WindowFlags.Borderless);
    }

    /// <inheritdoc />
    public void SetWindowBorderless(bool borderless)
    {
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, borderless);
    }

    /// <inheritdoc />
    public void SetWindowMode(DisplayServer.WindowMode mode)
    {
        DisplayServer.WindowSetMode(mode);
    }

    /// <inheritdoc />
    public void SetWindowSize(Vector2I size)
    {
        DisplayServer.WindowSetSize(size);
    }

    /// <inheritdoc />
    public void SetWindowPosition(Vector2I position)
    {
        DisplayServer.WindowSetPosition(position);
    }

    /// <inheritdoc />
    public void SetVsyncMode(DisplayServer.VSyncMode mode)
    {
        DisplayServer.WindowSetVsyncMode(mode);
    }

    /// <inheritdoc />
    public void SetMaxFps(int maxFps)
    {
        Engine.MaxFps = Math.Max(0, maxFps);
    }

    /// <inheritdoc />
    public Vector2I GetScaleTargetSize()
    {
        return ResolveTargetWindow() is { } window && window.Size.X > 0 && window.Size.Y > 0
            ? window.Size
            : DisplayServer.WindowGetSize();
    }

    /// <inheritdoc />
    public float GetContentScaleFactor()
    {
        return ResolveTargetWindow() is { } window ? window.ContentScaleFactor : 1f;
    }

    /// <inheritdoc />
    public void SetContentScaleFactor(float factor)
    {
        if (ResolveTargetWindow() is { } window)
        {
            window.ContentScaleFactor = factor;
        }
    }

    private Window? ResolveTargetWindow()
    {
        if (targetWindow is not null && GodotObject.IsInstanceValid(targetWindow))
        {
            return targetWindow;
        }

        return Engine.GetMainLoop() is SceneTree { Root: { } root } ? root : null;
    }
}
