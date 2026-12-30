// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     程序化 2D 粒子与光晕精灵贴图工厂：提供确定性纯托管 RGBA8 像素生成与 Godot <see cref="ImageTexture" /> 封装，
///     内置 8×8 曼哈顿菱形（像素火花/受击颗粒）与柔边径向光晕贴图，无需额外外部 PNG 美术资产即可快速驱动 VFX 与爆发层。
/// </summary>
public static class ProceduralVfxTextureFactory
{
    private const int MinTextureSize = 2;
    private const int MaxTextureSize = 1024;

    /// <summary>
    ///     生成对称曼哈顿距离菱形（默认 8×8）的 RGBA8 原始字节缓冲区（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="size">正方形贴图边长像素数（范围 <c>[2, 1024]</c>，默认 <c>8</c>）。</param>
    /// <param name="tint">可选前景色；为空时默认纯白 <see cref="Colors.White" />。</param>
    /// <param name="edgeSharpness">边缘衰减指数（正有限值，默认 <c>1.0f</c>；越大中心越尖锐）。</param>
    /// <returns>长度为 <c>size * size * 4</c> 的 RGBA8 字节数组。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size" /> 超出有效范围时抛出。</exception>
    public static byte[] BuildManhattanDiamondRgba8(
        int size = 8,
        Color? tint = null,
        float edgeSharpness = 1.0f)
    {
        ValidateTextureSize(size);
        var color = tint ?? Colors.White;
        var exponent = float.IsFinite(edgeSharpness) && edgeSharpness > 0f ? edgeSharpness : 1.0f;
        var r = ToByte(color.R);
        var g = ToByte(color.G);
        var b = ToByte(color.B);
        var baseAlpha = Math.Clamp(float.IsFinite(color.A) ? color.A : 1f, 0f, 1f);

        var bytes = new byte[size * size * 4];
        var center = (size - 1) * 0.5f;
        var radius = size * 0.5f;

        for (var y = 0; y < size; y++)
        {
            var dy = MathF.Abs(y - center);
            for (var x = 0; x < size; x++)
            {
                var dx = MathF.Abs(x - center);
                var manhattan = dx + dy;
                var normalized = Math.Clamp(1f - (manhattan / radius), 0f, 1f);
                var alpha = normalized > 0f ? MathF.Pow(normalized, exponent) * baseAlpha : 0f;
                var offset = ((y * size) + x) * 4;
                bytes[offset] = r;
                bytes[offset + 1] = g;
                bytes[offset + 2] = b;
                bytes[offset + 3] = ToByte(alpha);
            }
        }

        return bytes;
    }

    /// <summary>
    ///     生成无方形裁剪边界的柔边径向光晕 RGBA8 原始字节缓冲区（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="size">正方形贴图边长像素数（范围 <c>[2, 1024]</c>，默认 <c>32</c>）。</param>
    /// <param name="tint">可选前景色；为空时默认纯白 <see cref="Colors.White" />。</param>
    /// <param name="falloffExponent">径向衰减幂次（正有限值，默认 <c>2.0f</c>；越大光晕越收敛）。</param>
    /// <param name="coreRadius">中心实心满不透明度归一化半径（<c>[0, 0.95]</c>，默认 <c>0f</c>）。</param>
    /// <returns>长度为 <c>size * size * 4</c> 的 RGBA8 字节数组。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size" /> 超出有效范围时抛出。</exception>
    public static byte[] BuildSoftRadialRgba8(
        int size = 32,
        Color? tint = null,
        float falloffExponent = 2.0f,
        float coreRadius = 0.0f)
    {
        ValidateTextureSize(size);
        var color = tint ?? Colors.White;
        var exponent = float.IsFinite(falloffExponent) && falloffExponent > 0f ? falloffExponent : 2.0f;
        var core = float.IsFinite(coreRadius) ? Math.Clamp(coreRadius, 0f, 0.95f) : 0f;
        var r = ToByte(color.R);
        var g = ToByte(color.G);
        var b = ToByte(color.B);
        var baseAlpha = Math.Clamp(float.IsFinite(color.A) ? color.A : 1f, 0f, 1f);

        var bytes = new byte[size * size * 4];
        var center = (size - 1) * 0.5f;
        var radius = MathF.Max(1f, size * 0.5f);

        for (var y = 0; y < size; y++)
        {
            var dy = (y - center) / radius;
            for (var x = 0; x < size; x++)
            {
                var dx = (x - center) / radius;
                var dist = MathF.Sqrt((dx * dx) + (dy * dy));
                float alpha;
                if (dist <= core)
                {
                    alpha = baseAlpha;
                }
                else if (dist >= 1f)
                {
                    alpha = 0f;
                }
                else
                {
                    var t = Math.Clamp(1f - ((dist - core) / (1f - core)), 0f, 1f);
                    alpha = MathF.Pow(t, exponent) * baseAlpha;
                }

                var offset = ((y * size) + x) * 4;
                bytes[offset] = r;
                bytes[offset + 1] = g;
                bytes[offset + 2] = b;
                bytes[offset + 3] = ToByte(alpha);
            }
        }

        return bytes;
    }

    /// <summary>
    ///     创建 8×8（或自定义尺寸）曼哈顿菱形程序化 <see cref="ImageTexture" />。
    /// </summary>
    /// <param name="size">正方形贴图边长像素数（默认 <c>8</c>）。</param>
    /// <param name="tint">可选前景色；为空时默认纯白。</param>
    /// <param name="edgeSharpness">边缘衰减指数（默认 <c>1.0f</c>）。</param>
    /// <returns>可直接用于 <see cref="Sprite2D" /> 或粒子的 <see cref="ImageTexture" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Constructs native Godot Image and ImageTexture objects.")]
    public static ImageTexture CreateManhattanDiamondTexture(
        int size = 8,
        Color? tint = null,
        float edgeSharpness = 1.0f)
    {
        var bytes = BuildManhattanDiamondRgba8(size, tint, edgeSharpness);
        return CreateTextureFromRgba8(size, bytes);
    }

    /// <summary>
    ///     创建柔边径向光晕程序化 <see cref="ImageTexture" />。
    /// </summary>
    /// <param name="size">正方形贴图边长像素数（默认 <c>32</c>）。</param>
    /// <param name="tint">可选前景色；为空时默认纯白。</param>
    /// <param name="falloffExponent">径向衰减幂次（默认 <c>2.0f</c>）。</param>
    /// <param name="coreRadius">中心实心满不透明度归一化半径（默认 <c>0f</c>）。</param>
    /// <returns>可直接用于辉光或爆发层的 <see cref="ImageTexture" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Constructs native Godot Image and ImageTexture objects.")]
    public static ImageTexture CreateSoftRadialTexture(
        int size = 32,
        Color? tint = null,
        float falloffExponent = 2.0f,
        float coreRadius = 0.0f)
    {
        var bytes = BuildSoftRadialRgba8(size, tint, falloffExponent, coreRadius);
        return CreateTextureFromRgba8(size, bytes);
    }

    [ExcludeFromCodeCoverage(Justification = "Constructs native Godot Image and ImageTexture objects.")]
    private static ImageTexture CreateTextureFromRgba8(int size, byte[] rgba8Bytes)
    {
        using var image = Image.CreateFromData(size, size, useMipmaps: false, Image.Format.Rgba8, rgba8Bytes);
        return ImageTexture.CreateFromImage(image);
    }

    private static void ValidateTextureSize(int size)
    {
        if (size < MinTextureSize || size > MaxTextureSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(size),
                size,
                $"Procedural texture size must be between {MinTextureSize} and {MaxTextureSize}.");
        }
    }

    private static byte ToByte(float normalized)
    {
        var clamped = float.IsFinite(normalized) ? Math.Clamp(normalized, 0f, 1f) : 0f;
        return (byte)MathF.Round(clamped * 255f, MidpointRounding.AwayFromZero);
    }
}
