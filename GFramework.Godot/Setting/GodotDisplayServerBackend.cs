// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Setting;

/// <summary>
///     基于 Godot 原生 <see cref="DisplayServer" /> 与主 <see cref="SceneTree" /> 的默认显示后端实现。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes Godot DisplayServer and SceneTree in live Godot runtime.")]
internal sealed class GodotDisplayServerBackend : IGodotDisplayBackend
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
               || (Engine.GetMainLoop() is SceneTree { Root: { } root } && root.IsEmbedded());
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
    public Vector2I GetPrimaryScreenSize()
    {
        var screen = DisplayServer.GetPrimaryScreen();
        return DisplayServer.ScreenGetSize(screen);
    }

    /// <inheritdoc />
    public float GetContentScaleFactor()
    {
        return Engine.GetMainLoop() is SceneTree { Root: { } root }
            ? root.ContentScaleFactor
            : 1f;
    }

    /// <inheritdoc />
    public void SetContentScaleFactor(float factor)
    {
        if (Engine.GetMainLoop() is SceneTree { Root: { } root })
        {
            root.ContentScaleFactor = factor;
        }
    }
}
