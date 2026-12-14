// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Vfx.Shaders;

/// <summary>
///     内置 <c>gl_compatibility</c> 安全的 2D <c>canvas_item</c> 着色器源码与材质工厂：
///     覆盖 GPU 阵营/环境色调 + 边缘轮廓高光 + 受击闪白、双层加法自发光（<c>blend_add</c>）以及三通道遮罩调色板替换。
/// </summary>
public static class GodotVisualShaders
{
    /// <summary>
    ///     GPU 阵营染色 + 环境色调融合 + 1 像素轮廓边缘光 + 受击闪白着色器源码（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string EntityTintRimFlashShaderCode = """
        shader_type canvas_item;

        uniform vec4 faction_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float faction_strength : hint_range(0.0, 1.0) = 0.0;
        uniform vec4 biome_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float biome_strength : hint_range(0.0, 1.0) = 0.0;
        uniform vec4 rim_color : source_color = vec4(1.0, 0.95, 0.85, 1.0);
        uniform float rim_strength : hint_range(0.0, 1.0) = 0.0;
        uniform float rim_width_px : hint_range(0.5, 4.0) = 1.25;
        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec4 tex = texture(TEXTURE, UV);
            vec3 base_rgb = tex.rgb * v_modulate.rgb;
            float luma = dot(base_rgb, vec3(0.299, 0.587, 0.114));
            vec3 tinted = mix(base_rgb, faction_color.rgb * mix(0.45, 1.35, luma), faction_strength);
            tinted = mix(tinted, tinted * biome_color.rgb, biome_strength);

            if (rim_strength > 0.001 && tex.a > 0.15) {
                vec2 step_uv = TEXTURE_PIXEL_SIZE * rim_width_px;
                float min_neighbor = min(
                    min(texture(TEXTURE, UV + vec2(step_uv.x, 0.0)).a, texture(TEXTURE, UV - vec2(step_uv.x, 0.0)).a),
                    min(texture(TEXTURE, UV + vec2(0.0, step_uv.y)).a, texture(TEXTURE, UV - vec2(0.0, step_uv.y)).a)
                );
                float edge = clamp((tex.a - min_neighbor) * 2.0, 0.0, 1.0);
                tinted = mix(tinted, rim_color.rgb, edge * rim_strength);
            }

            vec3 final_rgb = mix(tinted, flash_color.rgb, flash_amount);
            COLOR = vec4(final_rgb, tex.a * v_modulate.a);
        }
        """;

    /// <summary>
    ///     双层加法自发光着色器源码（核心白炽 + 外圈光晕，使用 <c>blend_add, unshaded</c>，兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string DualLayerAdditiveGlowShaderCode = """
        shader_type canvas_item;
        render_mode blend_add, unshaded;

        uniform vec4 core_color : source_color = vec4(1.0, 0.96, 0.88, 1.0);
        uniform vec4 halo_color : source_color = vec4(0.25, 0.85, 1.0, 0.75);
        uniform float intensity : hint_range(0.0, 4.0) = 1.2;
        uniform float core_radius : hint_range(0.05, 0.6) = 0.22;
        uniform float softness : hint_range(0.2, 4.0) = 1.8;
        uniform float pulse_speed : hint_range(0.0, 20.0) = 0.0;
        uniform float pulse_amount : hint_range(0.0, 0.5) = 0.0;

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec2 centered = (UV - vec2(0.5)) * 2.0;
            float dist = length(centered);
            float halo = pow(clamp(1.0 - dist, 0.0, 1.0), softness);
            float core = 1.0 - smoothstep(0.0, core_radius * 2.0, dist);
            float pulse = 1.0 + sin(TIME * pulse_speed) * pulse_amount;
            vec3 rgb = (halo_color.rgb * halo + core_color.rgb * core) * intensity * pulse * v_modulate.rgb;
            float alpha = clamp((halo * halo_color.a + core * core_color.a) * v_modulate.a, 0.0, 1.0);
            COLOR = vec4(rgb, alpha);
        }
        """;

    /// <summary>
    ///     RGB 通道遮罩调色板替换着色器源码：将纹理 R/G/B 通道分别映射至主色、辅色、强调色，并支持受击闪白（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string PaletteMaskSwapShaderCode = """
        shader_type canvas_item;

        uniform vec4 primary_color : source_color = vec4(0.18, 0.22, 0.28, 1.0);
        uniform vec4 secondary_color : source_color = vec4(0.75, 0.62, 0.34, 1.0);
        uniform vec4 accent_color : source_color = vec4(0.32, 0.88, 0.96, 1.0);
        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec4 mask = texture(TEXTURE, UV);
            vec3 mapped = (primary_color.rgb * mask.r) + (secondary_color.rgb * mask.g) + (accent_color.rgb * mask.b);
            vec3 final_rgb = mix(mapped * v_modulate.rgb, flash_color.rgb, flash_amount);
            COLOR = vec4(final_rgb, mask.a * v_modulate.a);
        }
        """;

    /// <summary>
    ///     创建配置好 GPU 阵营染色、环境色调、边缘轮廓光与受击闪白着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例（调用方可在 Godot 节点上覆写各项 uniform）。</returns>
    public static ShaderMaterial CreateEntityTintRimFlashMaterial()
    {
        return CreateMaterialFromCode(EntityTintRimFlashShaderCode);
    }

    /// <summary>
    ///     创建配置好双层加法自发光（<c>blend_add, unshaded</c>）着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateDualLayerGlowMaterial()
    {
        return CreateMaterialFromCode(DualLayerAdditiveGlowShaderCode);
    }

    /// <summary>
    ///     创建配置好三通道遮罩调色板替换着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreatePaletteMaskMaterial()
    {
        return CreateMaterialFromCode(PaletteMaskSwapShaderCode);
    }

    private static ShaderMaterial CreateMaterialFromCode(string code)
    {
        var shader = new Shader
        {
            Code = code,
        };
        return new ShaderMaterial
        {
            Shader = shader,
        };
    }
}
