// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     提供纯托管的屏幕安全区（刘海、圆角、状态栏与手势条）边距计算与视口缩放辅助方法。
/// </summary>
public static class GodotSafeAreaCalculator
{
    /// <summary>
    ///     根据物理屏幕尺寸与 <c>DisplayServer.GetDisplaySafeArea()</c> 返回的安全矩形计算四边安全边距，
    ///     并叠加可选的附加内边距。
    /// </summary>
    /// <param name="safeArea">显示设备报告的安全矩形区域。</param>
    /// <param name="displaySize">显示设备总尺寸（像素）。</param>
    /// <param name="extraPadding">在安全边距之上叠加的附加内边距。</param>
    /// <param name="applyLeft">是否应用左侧安全区边距。</param>
    /// <param name="applyTop">是否应用顶部安全区边距。</param>
    /// <param name="applyRight">是否应用右侧安全区边距。</param>
    /// <param name="applyBottom">是否应用底部安全区边距。</param>
    /// <returns>计算并钳制为非负值后的最终四边边距。</returns>
    public static SafeAreaInsets CalculateInsets(
        Rect2I safeArea,
        Vector2I displaySize,
        SafeAreaInsets extraPadding = default,
        bool applyLeft = true,
        bool applyTop = true,
        bool applyRight = true,
        bool applyBottom = true)
    {
        var raw = ComputeRawSafeInsets(safeArea, displaySize);
        var masked = new SafeAreaInsets(
            applyLeft ? raw.Left : 0,
            applyTop ? raw.Top : 0,
            applyRight ? raw.Right : 0,
            applyBottom ? raw.Bottom : 0);
        return masked.Add(extraPadding);
    }

    /// <summary>
    ///     计算屏幕安全边距，并在显示分辨率与逻辑视口尺寸不一致时按比例缩放到视口坐标系后再叠加附加内边距。
    /// </summary>
    /// <param name="safeArea">显示设备报告的安全矩形区域。</param>
    /// <param name="displaySize">显示设备总尺寸（像素）。</param>
    /// <param name="viewportSize">当前 UI 视口的逻辑尺寸。</param>
    /// <param name="extraPadding">在缩放后的安全边距之上叠加的视口单位附加内边距。</param>
    /// <param name="applyLeft">是否应用左侧安全区边距。</param>
    /// <param name="applyTop">是否应用顶部安全区边距。</param>
    /// <param name="applyRight">是否应用右侧安全区边距。</param>
    /// <param name="applyBottom">是否应用底部安全区边距。</param>
    /// <returns>按视口比例缩放并叠加附加内边距后的四边边距。</returns>
    public static SafeAreaInsets CalculateScaledInsets(
        Rect2I safeArea,
        Vector2I displaySize,
        Vector2 viewportSize,
        SafeAreaInsets extraPadding = default,
        bool applyLeft = true,
        bool applyTop = true,
        bool applyRight = true,
        bool applyBottom = true)
    {
        var raw = ComputeRawSafeInsets(safeArea, displaySize);
        var scaleX = displaySize.X > 0 && float.IsFinite(viewportSize.X) && viewportSize.X > 0f
            ? viewportSize.X / displaySize.X
            : 1f;
        var scaleY = displaySize.Y > 0 && float.IsFinite(viewportSize.Y) && viewportSize.Y > 0f
            ? viewportSize.Y / displaySize.Y
            : 1f;

        var scaled = new SafeAreaInsets(
            applyLeft ? (int)MathF.Round(raw.Left * scaleX, MidpointRounding.AwayFromZero) : 0,
            applyTop ? (int)MathF.Round(raw.Top * scaleY, MidpointRounding.AwayFromZero) : 0,
            applyRight ? (int)MathF.Round(raw.Right * scaleX, MidpointRounding.AwayFromZero) : 0,
            applyBottom ? (int)MathF.Round(raw.Bottom * scaleY, MidpointRounding.AwayFromZero) : 0);
        return scaled.Add(extraPadding);
    }

    private static SafeAreaInsets ComputeRawSafeInsets(Rect2I safeArea, Vector2I displaySize)
    {
        if (displaySize.X <= 0 || displaySize.Y <= 0 || safeArea.Size.X <= 0 || safeArea.Size.Y <= 0)
        {
            return SafeAreaInsets.Zero;
        }

        var left = Math.Max(0, safeArea.Position.X);
        var top = Math.Max(0, safeArea.Position.Y);
        var right = Math.Max(0, displaySize.X - (safeArea.Position.X + safeArea.Size.X));
        var bottom = Math.Max(0, displaySize.Y - (safeArea.Position.Y + safeArea.Size.Y));
        return new SafeAreaInsets(left, top, right, bottom);
    }
}
