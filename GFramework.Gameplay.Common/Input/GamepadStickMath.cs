// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common.Input;

/// <summary>
///     纯 C#、零分配的手柄摇杆与扳机数学工具集：
///     提供控制器键位布局家族识别、径向死区与幂曲线整形、45° 八方向扇区量化以及扳机双阈值迟滞边沿评估。
/// </summary>
/// <remarks>
///     本类型位于零引擎、零 DI 的 <c>GFramework.Gameplay.Common</c> 程序集中，可直接用于无头模拟、单元测试或任何引擎适配器。
/// </remarks>
public static class GamepadStickMath
{
    /// <summary>默认径向死区半径（范围 <c>[0, 1)</c>）。</summary>
    public const float DefaultDeadzone = 0.20f;

    /// <summary>默认摇杆响应幂指数（<c>&gt; 1</c> 时微操区更平缓、极值区保持满幅度）。</summary>
    public const float DefaultResponseExponent = 1.6f;

    /// <summary>八方向扇区量化默认的最小有效输入幅度阈值。</summary>
    public const float DefaultOctantDeadzone = 0.20f;

    /// <summary>模拟扳机进入逻辑按压态的默认上升阈值。</summary>
    public const float DefaultTriggerPressThreshold = 0.55f;

    /// <summary>模拟扳机退出逻辑按压态的默认下降阈值（低于上升阈值以消除半按抖动）。</summary>
    public const float DefaultTriggerReleaseThreshold = 0.30f;

    private const float MaxDeadzone = 0.99f;
    private const float MinResponseExponent = 0.1f;

    /// <summary>
    ///     根据手柄设备名称推断所属的按键提示布局家族（Xbox/Steam Deck、PlayStation 或 Nintendo）。
    /// </summary>
    /// <param name="joyName">手柄展示名称（例如来自引擎的 <c>Input.GetJoyName</c>）。</param>
    /// <returns>对应的 <see cref="ControllerGlyphFamily" />；未命中时默认返回 <see cref="ControllerGlyphFamily.Xbox" />。</returns>
    public static ControllerGlyphFamily DetectControllerFamily(string? joyName)
    {
        return DetectControllerFamily(joyName, joyGuid: null);
    }

    /// <summary>
    ///     根据手柄设备名称与可选 SDL GUID 推断所属的按键提示布局家族（Xbox/Steam Deck、PlayStation 或 Nintendo）。
    /// </summary>
    /// <param name="joyName">手柄展示名称。</param>
    /// <param name="joyGuid">可选的 SDL/平台手柄 GUID 字符串。</param>
    /// <returns>对应的 <see cref="ControllerGlyphFamily" />；未命中时默认返回 <see cref="ControllerGlyphFamily.Xbox" />。</returns>
    public static ControllerGlyphFamily DetectControllerFamily(string? joyName, string? joyGuid)
    {
        var name = joyName?.Trim() ?? string.Empty;
        if (name.Length > 0)
        {
            // Steam Deck 使用标准 Xbox ABXY/LB/RB/LT/RT 物理布局，优先判定避免被其他词缀误判。
            if (ContainsAnyToken(name, "steam deck", "steamdeck", "steam virtual gamepad", "neptune"))
            {
                return ControllerGlyphFamily.Xbox;
            }

            // 显式品牌词缀优先于通用蓝牙名称（例如 "Xbox Wireless Controller"、"Nintendo Switch Wireless Controller"）。
            if (ContainsAnyToken(
                name,
                "playstation",
                "dualshock",
                "dualsense",
                "ps3",
                "ps4",
                "ps5",
                "sony"))
            {
                return ControllerGlyphFamily.PlayStation;
            }

            if (ContainsAnyToken(
                name,
                "nintendo",
                "switch",
                "joy-con",
                "joycon",
                "pro controller",
                "wii"))
            {
                return ControllerGlyphFamily.Nintendo;
            }

            if (ContainsAnyToken(name, "xbox", "xinput", "x-box", "microsoft", "x360", "xone"))
            {
                return ControllerGlyphFamily.Xbox;
            }
        }

        if (TryDetectControllerFamilyFromGuid(joyGuid, out var guidFamily))
        {
            return guidFamily;
        }

        // 无品牌前缀且无已知厂商 VID 时，裸 "Wireless Controller" 常见于蓝牙模式下的 Sony DualShock / DualSense。
        if (name.Length > 0 && ContainsAnyToken(name, "wireless controller"))
        {
            return ControllerGlyphFamily.PlayStation;
        }

        return ControllerGlyphFamily.Xbox;
    }

    /// <summary>
    ///     对二维模拟摇杆输入应用径向死区裁剪、单位圆归一化与幂曲线响应整形，消除轴向十字吸附并保持斜向最大模长不超过 <c>1</c>。
    /// </summary>
    /// <param name="x">原始水平轴分量。</param>
    /// <param name="y">原始垂直轴分量。</param>
    /// <param name="deadzone">径向死区半径（自动夹取至 <c>[0, 0.99]</c>）。</param>
    /// <param name="responseExponent">幂曲线响应指数（自动下限夹取至 <c>0.1</c>，<c>1.0</c> 为线性响应）。</param>
    /// <returns>整形后的二维摇杆向量；非有限输入或落在死区内时返回 <c>(0, 0)</c>。</returns>
    public static (float X, float Y) ShapeAnalogVector(
        float x,
        float y,
        float deadzone = DefaultDeadzone,
        float responseExponent = DefaultResponseExponent)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y))
        {
            return (0f, 0f);
        }

        var safeDeadzone = float.IsFinite(deadzone) ? Math.Clamp(deadzone, 0f, MaxDeadzone) : DefaultDeadzone;
        var safeExponent = float.IsFinite(responseExponent)
            ? MathF.Max(MinResponseExponent, responseExponent)
            : DefaultResponseExponent;

        var magnitudeSq = (x * x) + (y * y);
        if (magnitudeSq <= 0f)
        {
            return (0f, 0f);
        }

        var magnitude = MathF.Sqrt(magnitudeSq);
        if (magnitude <= safeDeadzone)
        {
            return (0f, 0f);
        }

        var normalizedMagnitude = Math.Clamp((magnitude - safeDeadzone) / (1f - safeDeadzone), 0f, 1f);
        var shapedMagnitude = MathF.Pow(normalizedMagnitude, safeExponent);
        var scale = shapedMagnitude / magnitude;
        return (x * scale, y * scale);
    }

    /// <summary>
    ///     将二维模拟摇杆向量按以 8 个主/对角方向为中心的 45° 等分扇区量化为整数方向网格向量（各分量取值 <c>-1</c>、<c>0</c> 或 <c>+1</c>）。
    /// </summary>
    /// <param name="x">输入水平分量（正值向右）。</param>
    /// <param name="y">输入垂直分量（按调用方坐标系原样保留符号）。</param>
    /// <param name="deadzone">触发方向量化所需的最小径向幅度阈值（默认 <see cref="DefaultOctantDeadzone" />）。</param>
    /// <returns>量化后的八方向整数向量；非有限输入或模长低于死区时返回 <c>(0, 0)</c>。</returns>
    public static (int X, int Y) QuantizeOctant(
        float x,
        float y,
        float deadzone = DefaultOctantDeadzone)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y))
        {
            return (0, 0);
        }

        var safeDeadzone = float.IsFinite(deadzone) ? Math.Clamp(deadzone, 0f, MaxDeadzone) : DefaultOctantDeadzone;
        var magnitudeSq = (x * x) + (y * y);
        if (magnitudeSq <= 0f || magnitudeSq < safeDeadzone * safeDeadzone)
        {
            return (0, 0);
        }

        var angle = MathF.Atan2(y, x);
        // 每个扇区宽 45° (pi / 4)，以 0° 为中心按四舍五入映射至 [0..7] 索引。
        var sector = ((int)MathF.Round(angle / (MathF.PI / 4f), MidpointRounding.ToEven) % 8 + 8) % 8;
        return sector switch
        {
            0 => (1, 0),
            1 => (1, 1),
            2 => (0, 1),
            3 => (-1, 1),
            4 => (-1, 0),
            5 => (-1, -1),
            6 => (0, -1),
            7 => (1, -1),
            _ => (0, 0),
        };
    }

    /// <summary>
    ///     基于双阈值施密特触发器评估模拟扳机轴的按压状态与上升/下降边沿，避免手指悬停在半程位置时产生高频误触。
    /// </summary>
    /// <param name="axisValue">当前帧扳机模拟值（通常位于 <c>[0, 1]</c>；非有限值按 <c>0</c> 处理）。</param>
    /// <param name="wasPressed">上一帧扳机是否处于逻辑按压态。</param>
    /// <param name="pressThreshold">进入按压态所需的上升阈值（默认 <c>0.55f</c>）。</param>
    /// <param name="releaseThreshold">退出按压态所需的下降阈值（默认 <c>0.30f</c>；若高于上升阈值则自动夹取至不超过上升阈值）。</param>
    /// <returns>包含当前状态与边沿标志的 <see cref="TriggerHysteresisResult" />。</returns>
    public static TriggerHysteresisResult EvaluateTriggerHysteresis(
        float axisValue,
        bool wasPressed,
        float pressThreshold = DefaultTriggerPressThreshold,
        float releaseThreshold = DefaultTriggerReleaseThreshold)
    {
        var safeValue = float.IsFinite(axisValue) ? axisValue : 0f;
        var safePress = float.IsFinite(pressThreshold)
            ? Math.Clamp(pressThreshold, 0.01f, 1f)
            : DefaultTriggerPressThreshold;
        var safeRelease = float.IsFinite(releaseThreshold)
            ? Math.Clamp(releaseThreshold, 0f, safePress)
            : MathF.Min(DefaultTriggerReleaseThreshold, safePress);

        if (wasPressed)
        {
            if (safeValue <= safeRelease)
            {
                return new TriggerHysteresisResult(IsPressed: false, JustPressed: false, JustReleased: true);
            }

            return new TriggerHysteresisResult(IsPressed: true, JustPressed: false, JustReleased: false);
        }

        if (safeValue >= safePress)
        {
            return new TriggerHysteresisResult(IsPressed: true, JustPressed: true, JustReleased: false);
        }

        return new TriggerHysteresisResult(IsPressed: false, JustPressed: false, JustReleased: false);
    }

    private static bool TryDetectControllerFamilyFromGuid(string? joyGuid, out ControllerGlyphFamily family)
    {
        var guid = joyGuid?.Trim() ?? string.Empty;
        // Standard SDL GUID layout encodes bus+CRC in hex chars 0..7 and little-endian USB VID in chars 8..11.
        if (guid.Length < 12)
        {
            family = ControllerGlyphFamily.Xbox;
            return false;
        }

        var vid = guid.AsSpan(8, 4);

        // Sony USB VID 0x054C ("4c05" in little-endian SDL GUID)
        if (vid.Equals("4c05".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            family = ControllerGlyphFamily.PlayStation;
            return true;
        }

        // Nintendo USB VID 0x057E ("7e05" in little-endian SDL GUID)
        if (vid.Equals("7e05".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            family = ControllerGlyphFamily.Nintendo;
            return true;
        }

        // Valve (0x28DE / "de28") and Microsoft (0x045E / "5e04") both use Xbox ABXY glyphs.
        if (vid.Equals("de28".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            vid.Equals("5e04".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            family = ControllerGlyphFamily.Xbox;
            return true;
        }

        family = ControllerGlyphFamily.Xbox;
        return false;
    }

    private static bool ContainsAnyToken(string source, params string[] tokens)
    {
        for (var i = 0; i < tokens.Length; i++)
        {
            if (source.Contains(tokens[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
