// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.Text.RegularExpressions;
using GFramework.Godot.Vfx.Shaders;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Shaders;

/// <summary>
///     验证 <see cref="GodotVisualShaders" /> 新增的 <c>gl_compatibility</c> 2D 着色器契约、uniform 声明与单次主纹理采样约束。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class GodotVisualShadersTests
{
    private static readonly string[] NewShaders =
    [
        GodotVisualShaders.SteppedNormalMetallicShaderCode,
        GodotVisualShaders.DualBufferPaletteFxShaderCode,
        GodotVisualShaders.PortraitGlintShaderCode,
        GodotVisualShaders.PortraitGlintAdditiveShaderCode,
    ];

    /// <summary>
    ///     验证新增的三套 2D 着色器均遵守 <c>gl_compatibility</c> 的 <c>canvas_item</c>、调制传递、单次主纹理采样与递增 <c>smoothstep</c> 契约。
    /// </summary>
    [Test]
    public void NewVisualShaders_Should_SatisfyGlCompatibilitySafetyContracts()
    {
        Assert.Multiple(() =>
        {
            foreach (var code in NewShaders)
            {
                Assert.That(code, Does.Contain("shader_type canvas_item;"));
                Assert.That(code, Does.Contain("varying vec4 v_modulate;"));
                Assert.That(code, Does.Contain("v_modulate = COLOR;"));
                Assert.That(code, Does.Not.Contain("texture(TEXTURE, UV) * COLOR"));
                Assert.That(CountOccurrences(code, "texture(TEXTURE, UV)"), Is.EqualTo(1));

                foreach (Match match in SmoothstepLiteralPattern.Matches(code))
                {
                    var low = double.Parse(match.Groups["low"].Value, CultureInfo.InvariantCulture);
                    var high = double.Parse(match.Groups["high"].Value, CultureInfo.InvariantCulture);
                    Assert.That(low, Is.LessThan(high), $"Expected ascending smoothstep bounds in '{match.Value}'.");
                }
            }
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotVisualShaders.SteppedNormalMetallicShaderCode" /> 声明全部预期的法线、金属度、阶梯漫反射、白模与闪白 uniform。
    /// </summary>
    [Test]
    public void SteppedNormalMetallicShaderCode_Should_ExposeExpectedUniformsAndLightingTerms()
    {
        var code = GodotVisualShaders.SteppedNormalMetallicShaderCode;

        Assert.Multiple(() =>
        {
            Assert.That(code, Does.Contain("uniform sampler2D normal_map : hint_normal;"));
            Assert.That(code, Does.Contain("uniform sampler2D metallic_map;"));
            Assert.That(code, Does.Contain("uniform bool use_normal_map = false;"));
            Assert.That(code, Does.Contain("uniform bool use_metallic_map = false;"));
            Assert.That(code, Does.Contain("uniform vec3 light_dir = vec3(-0.55, -0.55, 0.63);"));
            Assert.That(code, Does.Contain("uniform vec4 light_color : source_color = vec4(1.0, 0.96, 0.90, 1.0);"));
            Assert.That(code, Does.Contain("uniform vec4 ambient_color : source_color = vec4(0.24, 0.27, 0.34, 1.0);"));
            Assert.That(code, Does.Contain("uniform float diffuse_steps : hint_range(0.0, 12.0) = 4.0;"));
            Assert.That(code, Does.Contain("uniform float normal_strength : hint_range(0.0, 2.0) = 1.0;"));
            Assert.That(code, Does.Contain("uniform float specular_strength : hint_range(0.0, 2.0) = 0.75;"));
            Assert.That(code, Does.Contain("uniform float shininess : hint_range(2.0, 64.0) = 18.0;"));
            Assert.That(code, Does.Contain("uniform float clay_mode : hint_range(0.0, 1.0) = 0.0;"));
            Assert.That(code, Does.Contain("uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);"));
            Assert.That(code, Does.Contain("uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;"));
            Assert.That(code, Does.Contain("vec3(0.68)"));
            Assert.That(code, Does.Contain("length(light_dir) > 0.0001"));
            Assert.That(code, Does.Contain("ndoth > 0.0001"));
            Assert.That(GodotVisualShaders.EntityTintRimFlashShaderCode, Does.Contain("uniform vec4 region_uv_rect = vec4(0.0, 0.0, 1.0, 1.0);"));
            Assert.That(GodotVisualShaders.DualLayerAdditiveGlowShaderCode, Does.Contain("radial > 0.0001 ? pow(radial, softness) : 0.0;"));
            Assert.That(GodotVisualShaders.DualLayerAdditiveGlowShaderCode, Does.Contain("float peak = max(rgb.r, max(rgb.g, rgb.b));"));
            Assert.That(GodotVisualShaders.DualLayerAdditiveGlowShaderCode, Does.Contain("float out_alpha = clamp(peak, 0.0, 1.0);"));
            Assert.That(GodotVisualShaders.DualLayerAdditiveGlowShaderCode, Does.Not.Contain("glow_alpha"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotVisualShaders.DualBufferPaletteFxShaderCode" /> 声明全部预期的渐变贴图（含 <c>repeat_disable</c>）、辉光与受击闪白 uniform。
    /// </summary>
    [Test]
    public void DualBufferPaletteFxShaderCode_Should_ExposeExpectedUniforms()
    {
        var code = GodotVisualShaders.DualBufferPaletteFxShaderCode;

        Assert.Multiple(() =>
        {
            Assert.That(code, Does.Contain("uniform sampler2D palette_ramp : filter_nearest, repeat_disable;"));
            Assert.That(code, Does.Contain("uniform bool use_palette_ramp = false;"));
            Assert.That(code, Does.Contain("uniform vec4 glow_color : source_color = vec4(1.0, 0.85, 0.45, 1.0);"));
            Assert.That(code, Does.Contain("uniform float glow_strength : hint_range(0.0, 3.0) = 0.0;"));
            Assert.That(code, Does.Contain("uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;"));
            Assert.That(code, Does.Contain("uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);"));
            Assert.That(code, Does.Contain("texture(palette_ramp, vec2(clamp(luma, 0.0, 1.0), 0.5)).rgb"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotVisualShaders.PortraitGlintShaderCode" /> 声明与扫光控制器一致的全部 uniform 及三段递增 <c>smoothstep</c> 表达式。
    /// </summary>
    [Test]
    public void PortraitGlintShaderCode_Should_ExposeExpectedUniformsAndAscendingSmoothsteps()
    {
        var code = GodotVisualShaders.PortraitGlintShaderCode;
        var additiveCode = GodotVisualShaders.PortraitGlintAdditiveShaderCode;
        var smoothstepMatches = SmoothstepLiteralPattern.Matches(code);

        Assert.Multiple(() =>
        {
            Assert.That(code, Does.Contain("uniform float glint_strength : hint_range(0.0, 2.0) = 0.0;"));
            Assert.That(code, Does.Contain("uniform float glint_phase = 0.0;"));
            Assert.That(code, Does.Contain("uniform float glint_dark_boost : hint_range(0.0, 1.0) = 0.25;"));
            Assert.That(code, Does.Contain("uniform vec2 glint_dir = vec2(0.75, 0.66);"));
            Assert.That(code, Does.Contain("uniform float glint_sweep_start = -0.25;"));
            Assert.That(code, Does.Contain("uniform float glint_sweep_span = 1.5;"));
            Assert.That(code, Does.Contain("uniform vec4 warm_tint : source_color = vec4(1.0, 0.93, 0.72, 1.0);"));
            Assert.That(code, Does.Contain("uniform vec4 cool_tint : source_color = vec4(0.76, 0.97, 1.0, 1.0);"));
            Assert.That(code, Does.Contain("smoothstep(0.45, 0.92, luma)"));
            Assert.That(code, Does.Contain("smoothstep(0.04, 0.30, luma)"));
            Assert.That(code, Does.Contain("smoothstep(-0.04, 0.14, col.b - col.r)"));
            Assert.That(smoothstepMatches, Has.Count.EqualTo(3));
            Assert.That(additiveCode, Does.Contain("render_mode blend_add, unshaded;"));
            Assert.That(additiveCode, Does.Contain("uniform float glint_strength : hint_range(0.0, 2.0) = 0.0;"));
        });
    }

    private static int CountOccurrences(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    [GeneratedRegex(
        @"smoothstep\(\s*(?<low>-?\d+(?:\.\d+)?)\s*,\s*(?<high>-?\d+(?:\.\d+)?)\s*,",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex SmoothstepLiteralPattern
    {
        get;
    }
}
