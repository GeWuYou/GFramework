// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using Godot;

namespace GFramework.Godot.Vfx.Shaders;

/// <summary>
///     内置 <c>gl_compatibility</c> 安全的 2D <c>canvas_item</c> 着色器源码与材质工厂：
///     覆盖阵营/环境染色与受击闪白、双层加法自发光（<c>blend_add</c>）、三通道遮罩调色板替换、
///     阶梯漫反射法线金属高光、双缓冲调色板渐变特效以及立绘斜向扫光。
/// </summary>
/// <remarks>
///     <para>
///         <strong>线程与所有权约定：</strong>底层共享 <see cref="Shader" /> 缓存必须在 Godot 主线程调用材质工厂方法时访问；
///         托管并发字典仅保护集合完整性，不代表允许在后台工作线程创建或校验原生 Godot <see cref="Shader" /> 资源。
///     </para>
///     <para>
///         调用方独占每次工厂调用返回的 <see cref="ShaderMaterial" /> 实例，可自由覆写 uniform 参数或释放该材质，
///         但不得修改其引用的共享 <see cref="Shader.Code" /> 或手动销毁共享 <see cref="Shader" /> 实例。
///         调用 <see cref="ClearShaderCache" /> 仅移除静态缓存表中的托管引用，不影响已创建的 <see cref="ShaderMaterial" />
///         （它们仍通过 Godot <see cref="RefCounted" /> 持有各自着色器引用）；后续工厂调用将重新编译并缓存新的 <see cref="Shader" />。
///     </para>
/// </remarks>
public static partial class GodotVisualShaders
{
    private static readonly Lock _shaderCacheLock = new();
    private static readonly Dictionary<string, Shader> _shaderCache = new(StringComparer.Ordinal);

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
        uniform vec4 region_uv_rect = vec4(0.0, 0.0, 1.0, 1.0);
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
                vec2 half_texel = TEXTURE_PIXEL_SIZE * 0.5;
                vec2 uv_min = region_uv_rect.xy + half_texel;
                vec2 uv_max = max(uv_min, region_uv_rect.xy + region_uv_rect.zw - half_texel);
                float a_right = texture(TEXTURE, clamp(UV + vec2(step_uv.x, 0.0), uv_min, uv_max)).a;
                float a_left = texture(TEXTURE, clamp(UV - vec2(step_uv.x, 0.0), uv_min, uv_max)).a;
                float a_down = texture(TEXTURE, clamp(UV + vec2(0.0, step_uv.y), uv_min, uv_max)).a;
                float a_up = texture(TEXTURE, clamp(UV - vec2(0.0, step_uv.y), uv_min, uv_max)).a;
                float min_neighbor = min(min(a_right, a_left), min(a_down, a_up));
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
            float radial = clamp(1.0 - dist, 0.0, 1.0);
            float halo = radial > 0.0001 ? pow(radial, softness) : 0.0;
            float core = 1.0 - smoothstep(0.0, core_radius * 2.0, dist);
            float pulse = 1.0 + sin(TIME * pulse_speed) * pulse_amount;
            vec3 rgb = (halo_color.rgb * halo * halo_color.a + core_color.rgb * core * core_color.a) * intensity * pulse * v_modulate.rgb * v_modulate.a;
            float peak = max(rgb.r, max(rgb.g, rgb.b));
            float out_alpha = clamp(peak, 0.0, 1.0);
            vec3 out_rgb = out_alpha > 0.0001 ? (rgb / out_alpha) : vec3(0.0);
            COLOR = vec4(out_rgb, out_alpha);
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
    ///     阶梯漫反射法线与 Blinn-Phong 金属高光着色器源码：支持法线贴图、金属度贴图、白模灰度检视与受击闪白（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string SteppedNormalMetallicShaderCode = """
        shader_type canvas_item;

        uniform sampler2D normal_map : hint_normal;
        uniform sampler2D metallic_map;
        uniform bool use_normal_map = false;
        uniform bool use_metallic_map = false;
        uniform vec3 light_dir = vec3(-0.55, -0.55, 0.63);
        uniform vec4 light_color : source_color = vec4(1.0, 0.96, 0.90, 1.0);
        uniform vec4 ambient_color : source_color = vec4(0.24, 0.27, 0.34, 1.0);
        uniform float diffuse_steps : hint_range(0.0, 12.0) = 4.0;
        uniform float normal_strength : hint_range(0.0, 2.0) = 1.0;
        uniform float specular_strength : hint_range(0.0, 2.0) = 0.75;
        uniform float shininess : hint_range(2.0, 64.0) = 18.0;
        uniform float clay_mode : hint_range(0.0, 1.0) = 0.0;
        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec4 tex = texture(TEXTURE, UV);
            vec3 base_albedo = tex.rgb * v_modulate.rgb;
            vec3 albedo = base_albedo;
            if (clay_mode > 0.0) {
                albedo = mix(base_albedo, vec3(0.68), clay_mode);
            }

            vec3 n = vec3(0.0, 0.0, 1.0);
            if (use_normal_map) {
                vec3 raw_n = mix(vec3(0.0, 0.0, 1.0), texture(normal_map, UV).rgb * 2.0 - 1.0, normal_strength);
                n = length(raw_n) > 0.0001 ? normalize(raw_n) : vec3(0.0, 0.0, 1.0);
            }

            vec3 l = length(light_dir) > 0.0001 ? normalize(light_dir) : vec3(0.0, 0.0, 1.0);
            float ndotl = max(dot(n, l), 0.0);
            if (diffuse_steps >= 1.0) {
                ndotl = floor(ndotl * diffuse_steps + 0.5) / diffuse_steps;
            }

            float metallic = 1.0;
            if (use_metallic_map) {
                metallic = clamp(texture(metallic_map, UV).r, 0.0, 1.0);
            }

            vec3 raw_half = l + vec3(0.0, 0.0, 1.0);
            vec3 half_vec = length(raw_half) > 0.0001 ? normalize(raw_half) : vec3(0.0, 0.0, 1.0);
            float ndoth = max(dot(n, half_vec), 0.0);
            float spec = ndoth > 0.0001 ? pow(ndoth, shininess) * specular_strength * metallic : 0.0;
            vec3 lit = albedo * (ambient_color.rgb + light_color.rgb * ndotl) + light_color.rgb * spec;
            vec3 final_rgb = mix(lit, flash_color.rgb, flash_amount);
            COLOR = vec4(final_rgb, tex.a * v_modulate.a);
        }
        """;

    /// <summary>
    ///     双缓冲亮度调色板重映射与附加辉光特效着色器源码：支持最近邻 1D 渐变映射、亮度辉光与受击闪白（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string DualBufferPaletteFxShaderCode = """
        shader_type canvas_item;

        uniform sampler2D palette_ramp : filter_nearest, repeat_disable;
        uniform bool use_palette_ramp = false;
        uniform vec4 glow_color : source_color = vec4(1.0, 0.85, 0.45, 1.0);
        uniform float glow_strength : hint_range(0.0, 3.0) = 0.0;
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec4 tex = texture(TEXTURE, UV);
            float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
            vec3 mapped = tex.rgb;
            if (use_palette_ramp) {
                mapped = texture(palette_ramp, vec2(clamp(luma, 0.0, 1.0), 0.5)).rgb;
            }

            vec3 shaded = (mapped + glow_color.rgb * luma * glow_strength) * v_modulate.rgb;
            vec3 final_rgb = mix(shaded, flash_color.rgb, flash_amount);
            COLOR = vec4(final_rgb, tex.a * v_modulate.a);
        }
        """;

    /// <summary>
    ///     立绘斜向高光扫光着色器源码：结合高光亮度权重、暗部微光补偿与冷暖色温自适应混合（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string PortraitGlintShaderCode = """
        shader_type canvas_item;

        uniform float glint_strength : hint_range(0.0, 2.0) = 0.0;
        uniform float glint_phase = 0.0;
        uniform float glint_dark_boost : hint_range(0.0, 1.0) = 0.25;
        uniform vec2 glint_dir = vec2(0.75, 0.66);
        uniform float glint_sweep_start = -0.25;
        uniform float glint_sweep_span = 1.5;
        uniform vec4 warm_tint : source_color = vec4(1.0, 0.93, 0.72, 1.0);
        uniform vec4 cool_tint : source_color = vec4(0.76, 0.97, 1.0, 1.0);

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec4 tex = texture(TEXTURE, UV);
            vec3 col = tex.rgb * v_modulate.rgb;
            if (glint_strength > 0.001) {
                float diag = dot(UV, glint_dir);
                float sweep = glint_sweep_start + fract(glint_phase) * glint_sweep_span;
                float delta = (diag - sweep) * 14.0;
                float band = exp(-(delta * delta));
                float luma = dot(col, vec3(0.299, 0.587, 0.114));
                float hi = max(smoothstep(0.45, 0.92, luma), glint_dark_boost * smoothstep(0.04, 0.30, luma));
                float cool_ratio = smoothstep(-0.04, 0.14, col.b - col.r);
                vec3 tint = mix(warm_tint.rgb, cool_tint.rgb, cool_ratio);
                col += tint * band * hi * glint_strength * 1.35;
            }

            COLOR = vec4(col, tex.a * v_modulate.a);
        }
        """;

    /// <summary>
    ///     立绘斜向高光扫光着色器源码（加法混合变体，适用于 <c>Glow</c> 自发光层叠加扫光，兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string PortraitGlintAdditiveShaderCode = """
        shader_type canvas_item;
        render_mode blend_add, unshaded;

        uniform float glint_strength : hint_range(0.0, 2.0) = 0.0;
        uniform float glint_phase = 0.0;
        uniform float glint_dark_boost : hint_range(0.0, 1.0) = 0.25;
        uniform vec2 glint_dir = vec2(0.75, 0.66);
        uniform float glint_sweep_start = -0.25;
        uniform float glint_sweep_span = 1.5;
        uniform vec4 warm_tint : source_color = vec4(1.0, 0.93, 0.72, 1.0);
        uniform vec4 cool_tint : source_color = vec4(0.76, 0.97, 1.0, 1.0);

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec4 tex = texture(TEXTURE, UV);
            vec3 col = tex.rgb * v_modulate.rgb;
            if (glint_strength > 0.001) {
                float diag = dot(UV, glint_dir);
                float sweep = glint_sweep_start + fract(glint_phase) * glint_sweep_span;
                float delta = (diag - sweep) * 14.0;
                float band = exp(-(delta * delta));
                float luma = dot(col, vec3(0.299, 0.587, 0.114));
                float hi = max(smoothstep(0.45, 0.92, luma), glint_dark_boost * smoothstep(0.04, 0.30, luma));
                float cool_ratio = smoothstep(-0.04, 0.14, col.b - col.r);
                vec3 tint = mix(warm_tint.rgb, cool_tint.rgb, cool_ratio);
                col += tint * band * hi * glint_strength * 1.35;
            }

            COLOR = vec4(col, tex.a * v_modulate.a);
        }
        """;

    /// <summary>
    ///     双 Kawase 降采样/升采样 2D 模糊着色器源码：通过 <c>pass_mode</c>（<c>0</c> 为 5 采样降采样，<c>1</c> 为 8 采样升采样）
    ///     在 <c>SubViewport</c> 或 <c>TextureRect</c> 上高效构建多级 UI/场景背景模糊与可选色调融合（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string DualKawaseBlurShaderCode = """
        shader_type canvas_item;

        uniform float blur_offset : hint_range(0.0, 8.0) = 1.5;
        uniform int pass_mode : hint_range(0, 1) = 0;
        uniform vec4 tint_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float tint_strength : hint_range(0.0, 1.0) = 0.0;

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec2 half_texel = TEXTURE_PIXEL_SIZE * 0.5;
            vec2 uv_min = half_texel;
            vec2 uv_max = max(uv_min, vec2(1.0) - half_texel);
            vec2 step_uv = TEXTURE_PIXEL_SIZE * blur_offset;
            vec4 center = texture(TEXTURE, UV);
            vec4 sum;

            if (pass_mode == 0) {
                sum = center * 4.0;
                sum += texture(TEXTURE, clamp(UV + vec2(-step_uv.x, -step_uv.y), uv_min, uv_max));
                sum += texture(TEXTURE, clamp(UV + vec2(step_uv.x, -step_uv.y), uv_min, uv_max));
                sum += texture(TEXTURE, clamp(UV + vec2(-step_uv.x, step_uv.y), uv_min, uv_max));
                sum += texture(TEXTURE, clamp(UV + vec2(step_uv.x, step_uv.y), uv_min, uv_max));
                sum *= 0.125;
            } else {
                sum = texture(TEXTURE, clamp(UV + vec2(-step_uv.x * 2.0, 0.0), uv_min, uv_max));
                sum += texture(TEXTURE, clamp(UV + vec2(step_uv.x * 2.0, 0.0), uv_min, uv_max));
                sum += texture(TEXTURE, clamp(UV + vec2(0.0, -step_uv.y * 2.0), uv_min, uv_max));
                sum += texture(TEXTURE, clamp(UV + vec2(0.0, step_uv.y * 2.0), uv_min, uv_max));
                sum += texture(TEXTURE, clamp(UV + vec2(-step_uv.x, -step_uv.y), uv_min, uv_max)) * 2.0;
                sum += texture(TEXTURE, clamp(UV + vec2(step_uv.x, -step_uv.y), uv_min, uv_max)) * 2.0;
                sum += texture(TEXTURE, clamp(UV + vec2(-step_uv.x, step_uv.y), uv_min, uv_max)) * 2.0;
                sum += texture(TEXTURE, clamp(UV + vec2(step_uv.x, step_uv.y), uv_min, uv_max)) * 2.0;
                sum *= 0.083333333;
            }

            vec3 rgb = mix(sum.rgb * v_modulate.rgb, tint_color.rgb, tint_strength);
            COLOR = vec4(rgb, sum.a * v_modulate.a);
        }
        """;

    /// <summary>
    ///     受击闪白与灼烧边缘溶解着色器源码：内置无纹理程序化哈希噪声并支持可选自定义噪声贴图，
    ///     适合单位阵亡消散、护盾击碎与传送溶解特效（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string HitFlashDissolveShaderCode = """
        shader_type canvas_item;

        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
        uniform float dissolve_amount : hint_range(0.0, 1.0) = 0.0;
        uniform float dissolve_edge_width : hint_range(0.005, 0.35) = 0.08;
        uniform vec4 dissolve_edge_color : source_color = vec4(1.0, 0.45, 0.12, 1.0);
        uniform float noise_scale : hint_range(1.0, 64.0) = 16.0;
        uniform sampler2D noise_texture;
        uniform bool use_noise_texture = false;

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        float gf_hash21(vec2 p) {
            vec2 q = fract(p * vec2(123.34, 456.21));
            q += dot(q, q + 45.32);
            return fract(q.x * q.y);
        }

        void fragment() {
            vec4 tex = texture(TEXTURE, UV);
            float n = use_noise_texture
                ? texture(noise_texture, UV).r
                : gf_hash21(floor(UV * noise_scale));

            float alpha_mask = 1.0;
            float edge_factor = 0.0;
            if (dissolve_amount > 0.001) {
                float threshold = dissolve_amount * (1.0 + dissolve_edge_width);
                alpha_mask = smoothstep(threshold - dissolve_edge_width, threshold, n);
                float edge_outer = smoothstep(threshold - dissolve_edge_width, threshold, n);
                float edge_inner = smoothstep(threshold, threshold + dissolve_edge_width, n);
                edge_factor = clamp(edge_outer - edge_inner, 0.0, 1.0);
            }

            vec3 base_rgb = tex.rgb * v_modulate.rgb;
            vec3 burned_rgb = mix(base_rgb, dissolve_edge_color.rgb, edge_factor * dissolve_edge_color.a);
            vec3 final_rgb = mix(burned_rgb, flash_color.rgb, flash_amount);
            COLOR = vec4(final_rgb, tex.a * v_modulate.a * alpha_mask);
        }
        """;

    /// <summary>
    ///     <c>MultiMeshInstance2D</c> 实例化图集切帧 + 轮廓边缘光 + 受击闪白着色器源码：
    ///     从 <c>INSTANCE_CUSTOM</c> 读取每实例图集格索引（<c>x</c>）、闪白强度（<c>y</c>）、边缘光强度（<c>z</c>）与染色权重（<c>w</c>），
    ///     并在子图集单元格内做半像素夹取采样防止邻格渗色（兼容 <c>gl_compatibility</c>）。
    /// </summary>
    public const string InstancedAtlasRimFlashShaderCode = """
        shader_type canvas_item;

        uniform vec2 atlas_grid = vec2(1.0, 1.0);
        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
        uniform vec4 rim_color : source_color = vec4(1.0, 0.95, 0.85, 1.0);
        uniform float rim_strength : hint_range(0.0, 1.0) = 0.0;
        uniform float rim_width_px : hint_range(0.5, 4.0) = 1.25;
        uniform vec4 tint_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);

        varying vec4 v_modulate;
        varying vec4 v_instance_custom;

        void vertex() {
            v_modulate = COLOR;
            v_instance_custom = INSTANCE_CUSTOM;
        }

        void fragment() {
            vec2 grid = max(floor(atlas_grid + vec2(0.5)), vec2(1.0));
            float total_cells = grid.x * grid.y;
            float cell_idx = clamp(floor(v_instance_custom.x + 0.5), 0.0, max(0.0, total_cells - 1.0));
            float col = mod(cell_idx, grid.x);
            float row = floor(cell_idx / grid.x);
            vec2 cell_size = vec2(1.0) / grid;
            vec2 cell_origin = vec2(col, row) * cell_size;
            vec2 half_texel = TEXTURE_PIXEL_SIZE * 0.5;
            vec2 uv_min = cell_origin + half_texel;
            vec2 uv_max = max(uv_min, cell_origin + cell_size - half_texel);
            vec2 cell_uv = clamp(cell_origin + (UV * cell_size), uv_min, uv_max);

            vec4 tex = texture(TEXTURE, cell_uv);
            float inst_tint = clamp(v_instance_custom.w, 0.0, 1.0);
            vec3 base_rgb = mix(tex.rgb * v_modulate.rgb, tex.rgb * v_modulate.rgb * tint_color.rgb, inst_tint);

            float eff_rim = clamp(max(rim_strength, v_instance_custom.z), 0.0, 1.0);
            if (eff_rim > 0.001 && tex.a > 0.15) {
                vec2 step_uv = TEXTURE_PIXEL_SIZE * rim_width_px;
                float a_right = texture(TEXTURE, clamp(cell_uv + vec2(step_uv.x, 0.0), uv_min, uv_max)).a;
                float a_left = texture(TEXTURE, clamp(cell_uv - vec2(step_uv.x, 0.0), uv_min, uv_max)).a;
                float a_down = texture(TEXTURE, clamp(cell_uv + vec2(0.0, step_uv.y), uv_min, uv_max)).a;
                float a_up = texture(TEXTURE, clamp(cell_uv - vec2(0.0, step_uv.y), uv_min, uv_max)).a;
                float min_neighbor = min(min(a_right, a_left), min(a_down, a_up));
                float edge = clamp((tex.a - min_neighbor) * 2.0, 0.0, 1.0);
                base_rgb = mix(base_rgb, rim_color.rgb, edge * eff_rim);
            }

            float eff_flash = clamp(max(flash_amount, v_instance_custom.y), 0.0, 1.0);
            vec3 final_rgb = mix(base_rgb, flash_color.rgb, eff_flash);
            COLOR = vec4(final_rgb, tex.a * v_modulate.a);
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

    /// <summary>
    ///     创建配置好阶梯漫反射法线与 Blinn-Phong 金属高光着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateSteppedNormalMetallicMaterial()
    {
        return CreateMaterialFromCode(SteppedNormalMetallicShaderCode);
    }

    /// <summary>
    ///     创建配置好双缓冲亮度调色板重映射与附加辉光特效着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateDualBufferPaletteFxMaterial()
    {
        return CreateMaterialFromCode(DualBufferPaletteFxShaderCode);
    }

    /// <summary>
    ///     创建配置好立绘斜向高光扫光着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreatePortraitGlintMaterial()
    {
        return CreateMaterialFromCode(PortraitGlintShaderCode);
    }

    /// <summary>
    ///     创建配置好立绘斜向高光扫光加法混合着色器（<c>blend_add, unshaded</c>）的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreatePortraitGlintAdditiveMaterial()
    {
        return CreateMaterialFromCode(PortraitGlintAdditiveShaderCode);
    }

    /// <summary>
    ///     创建配置好双 Kawase 降采样/升采样模糊着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateDualKawaseBlurMaterial()
    {
        return CreateMaterialFromCode(DualKawaseBlurShaderCode);
    }

    /// <summary>
    ///     创建配置好受击闪白与灼烧边缘溶解着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateHitFlashDissolveMaterial()
    {
        return CreateMaterialFromCode(HitFlashDissolveShaderCode);
    }

    /// <summary>
    ///     创建配置好 <c>MultiMeshInstance2D</c> 实例化图集切帧、轮廓边缘光与受击闪白着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateInstancedAtlasRimFlashMaterial()
    {
        return CreateMaterialFromCode(InstancedAtlasRimFlashShaderCode);
    }

    /// <summary>
    ///     清空已缓存的内置共享 <see cref="Shader" /> 资源（通常用于测试隔离或进程关闭前释放原生引用）。
    /// </summary>
    /// <remarks>
    ///     必须在 Godot 主线程或无并发材质创建时调用。清空缓存仅丢弃静态表中的托管引用，不会释放或失效已经分发给调用方的
    ///     <see cref="ShaderMaterial" />（这些材质仍通过 Godot 引用计数持有其着色器）；下一次创建材质时会编译并缓存新实例。
    /// </remarks>
    public static void ClearShaderCache()
    {
        lock (_shaderCacheLock)
        {
            _shaderCache.Clear();
        }
    }

    private static ShaderMaterial CreateMaterialFromCode(string code)
    {
        var shader = GetOrCreateShader(code);
        return new ShaderMaterial
        {
            Shader = shader,
        };
    }

    private static Shader GetOrCreateShader(string code)
    {
        lock (_shaderCacheLock)
        {
            if (_shaderCache.TryGetValue(code, out var cached) && GodotObject.IsInstanceValid(cached))
            {
                return cached;
            }

            var created = new Shader
            {
                Code = code,
            };
            _shaderCache[code] = created;
            return created;
        }
    }
}
