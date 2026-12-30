// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     提供摇杆单轴与二维径向死区整形、外圈饱和重映射与非线性响应曲线计算。
/// </summary>
[Obsolete("Use ControllerGlyphFamily / GamepadStickMath; scheduled for removal in v6.0.0.")]
public static class GodotStickDeadzoneShaper
{
    /// <summary>默认内圈死区阈值。</summary>
    public const float DefaultInnerDeadzone = 0.2f;

    /// <summary>默认外圈饱和阈值。</summary>
    public const float DefaultOuterThreshold = 1.0f;

    /// <summary>默认响应曲线指数（1.0 表示线性）。</summary>
    public const float DefaultResponseExponent = 1.0f;

    /// <summary>
    ///     对单个摇杆或扳机输入轴执行对称死区裁剪、范围重映射与响应曲线整形。
    /// </summary>
    /// <param name="rawValue">原始轴输入值（通常在 <c>[-1, 1]</c> 范围内）。</param>
    /// <param name="innerDeadzone">内圈死区阈值（范围 <c>[0, 1)</c>）。</param>
    /// <param name="outerThreshold">外圈饱和阈值（必须大于 <paramref name="innerDeadzone" /> 且不超过 <c>1</c>）。</param>
    /// <param name="responseExponent">响应曲线指数（必须为正有限数，大于 1 时中心更细腻）。</param>
    /// <returns>整形后的有符号轴值，范围 <c>[-1, 1]</c>；非有限输入返回 <c>0</c>。</returns>
    /// <exception cref="ArgumentOutOfRangeException">死区、外圈或曲线指数超出合法范围时抛出。</exception>
    public static float ShapeAxis(
        float rawValue,
        float innerDeadzone = DefaultInnerDeadzone,
        float outerThreshold = DefaultOuterThreshold,
        float responseExponent = DefaultResponseExponent)
    {
        ValidateParameters(innerDeadzone, outerThreshold, responseExponent);
        if (!float.IsFinite(rawValue))
        {
            return 0f;
        }

        var magnitude = MathF.Abs(rawValue);
        if (magnitude <= innerDeadzone)
        {
            return 0f;
        }

        var normalized = Math.Clamp((magnitude - innerDeadzone) / (outerThreshold - innerDeadzone), 0f, 1f);
        var curved = MathF.Pow(normalized, responseExponent);
        return MathF.CopySign(curved, rawValue);
    }

    /// <summary>
    ///     对二维摇杆向量执行径向（圆形）死区裁剪、外圈饱和归一化与响应曲线整形，同时保留方向角精度。
    /// </summary>
    /// <param name="rawInput">原始二维摇杆向量。</param>
    /// <param name="innerDeadzone">内圈径向死区阈值（范围 <c>[0, 1)</c>）。</param>
    /// <param name="outerThreshold">外圈饱和阈值（必须大于 <paramref name="innerDeadzone" /> 且不超过 <c>1</c>）。</param>
    /// <param name="responseExponent">响应曲线指数（必须为正有限数）。</param>
    /// <returns>整形后的二维摇杆向量，模长不超过 <c>1</c>；非有限输入返回 <see cref="Vector2.Zero" />。</returns>
    /// <exception cref="ArgumentOutOfRangeException">死区、外圈或曲线指数超出合法范围时抛出。</exception>
    public static Vector2 ShapeStick(
        Vector2 rawInput,
        float innerDeadzone = DefaultInnerDeadzone,
        float outerThreshold = DefaultOuterThreshold,
        float responseExponent = DefaultResponseExponent)
    {
        ValidateParameters(innerDeadzone, outerThreshold, responseExponent);
        if (!float.IsFinite(rawInput.X) || !float.IsFinite(rawInput.Y))
        {
            return Vector2.Zero;
        }

        var length = rawInput.Length();
        if (length <= innerDeadzone || length <= float.Epsilon)
        {
            return Vector2.Zero;
        }

        var normalized = Math.Clamp((length - innerDeadzone) / (outerThreshold - innerDeadzone), 0f, 1f);
        var curved = MathF.Pow(normalized, responseExponent);
        return (rawInput / length) * curved;
    }

    private static void ValidateParameters(float innerDeadzone, float outerThreshold, float responseExponent)
    {
        if (!float.IsFinite(innerDeadzone) || innerDeadzone < 0f || innerDeadzone >= 1f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(innerDeadzone),
                innerDeadzone,
                "Inner deadzone must be finite and in [0, 1).");
        }

        if (!float.IsFinite(outerThreshold) || outerThreshold <= innerDeadzone || outerThreshold > 1f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(outerThreshold),
                outerThreshold,
                "Outer threshold must be finite, greater than innerDeadzone, and <= 1.");
        }

        if (!float.IsFinite(responseExponent) || responseExponent <= 0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(responseExponent),
                responseExponent,
                "Response exponent must be a positive finite number.");
        }
    }
}
