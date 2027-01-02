// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Vfx.Shaders;

/// <summary>
///     Wave 1 新增的引擎级通用 <c>gl_compatibility</c> 2D 着色器：
///     2D 图集坐标实例化（<c>(col, row)</c> + 水平镜像 + 闪白/去饱和）、屏幕空间亚克力磨砂模糊以及像素网格对齐硬边溶解。
/// </summary>
public static partial class GodotVisualShaders
{
    /// <summary>
    ///     面向 <c>MultiMeshInstance2D</c> 的 2D 网格坐标图集实例化着色器：
    ///     通过 <c>INSTANCE_CUSTOM = vec4(col, row, flash_amount, flip_h_sign)</c> 直接按二维图集行列切帧，
    ///     支持单实例水平镜像（<c>INSTANCE_CUSTOM.w &lt; 0.0</c>）、<c>uv_flip_y</c> 网格纵轴适配、半像素内缩防渗色、去饱和度与受击闪白。
    /// </summary>
    public const string Atlas2DInstancedShaderCode = """
        shader_type canvas_item;

        uniform vec2 atlas_grid = vec2(1.0, 1.0);
        uniform bool uv_flip_y = false;
        uniform float atlas_inset_px : hint_range(0.0, 2.0) = 0.5;
        uniform vec4 tint_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float desaturate_amount : hint_range(0.0, 1.0) = 0.0;
        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;

        varying vec4 v_modulate;
        varying vec4 v_instance_custom;

        void vertex() {
            v_modulate = COLOR;
            v_instance_custom = INSTANCE_CUSTOM;
        }

        void fragment() {
            vec2 grid = max(floor(atlas_grid + vec2(0.5)), vec2(1.0));
            float col = clamp(floor(v_instance_custom.x + 0.5), 0.0, grid.x - 1.0);
            float row = clamp(floor(v_instance_custom.y + 0.5), 0.0, grid.y - 1.0);

            vec2 local_uv = UV;
            if (uv_flip_y) {
                local_uv.y = 1.0 - local_uv.y;
            }
            if (v_instance_custom.w < 0.0) {
                local_uv.x = 1.0 - local_uv.x;
            }

            vec2 cell_size = vec2(1.0) / grid;
            vec2 cell_origin = vec2(col, row) * cell_size;
            vec2 inset_uv = TEXTURE_PIXEL_SIZE * max(atlas_inset_px, 0.0);
            vec2 uv_min = cell_origin + inset_uv;
            vec2 uv_max = max(uv_min, cell_origin + cell_size - inset_uv);
            vec2 cell_uv = clamp(cell_origin + (local_uv * cell_size), uv_min, uv_max);

            vec4 tex = texture(TEXTURE, cell_uv);
            vec3 rgb = tex.rgb * v_modulate.rgb * tint_color.rgb;
            if (desaturate_amount > 0.001) {
                float luma = dot(rgb, vec3(0.299, 0.587, 0.114));
                rgb = mix(rgb, vec3(luma), clamp(desaturate_amount, 0.0, 1.0));
            }

            float eff_flash = clamp(max(flash_amount, v_instance_custom.z), 0.0, 1.0);
            rgb = mix(rgb, flash_color.rgb, eff_flash);
            COLOR = vec4(rgb, tex.a * v_modulate.a * tint_color.a);
        }
        """;

    /// <summary>
    ///     屏幕空间 Kawase 磨砂亚克力背景着色器（兼容 <c>gl_compatibility</c> 后端，仅需单层 <c>hint_screen_texture</c>）：
    ///     执行 8 采样双环 Kawase 模糊、磨砂叠色与亮度微调，并可选应用像素级圆角矩形 SDF 裁切与细边框高光。
    /// </summary>
    public const string ScreenSpaceAcrylicBlurShaderCode = """
        shader_type canvas_item;

        uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;
        uniform float blur_radius_px : hint_range(0.0, 24.0) = 4.0;
        uniform vec4 tint_color : source_color = vec4(0.10, 0.12, 0.16, 0.72);
        uniform float tint_strength : hint_range(0.0, 1.0) = 0.55;
        uniform float backdrop_brightness : hint_range(0.2, 2.0) = 1.0;
        uniform vec2 rect_size_px = vec2(0.0, 0.0);
        uniform float corner_radius_px : hint_range(0.0, 128.0) = 0.0;
        uniform float border_width_px : hint_range(0.0, 16.0) = 0.0;
        uniform vec4 border_color : source_color = vec4(1.0, 1.0, 1.0, 0.18);

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        void fragment() {
            vec2 px = SCREEN_PIXEL_SIZE * max(blur_radius_px, 0.0);
            vec2 diag = px * 0.70710678;

            vec4 sum = texture(screen_texture, SCREEN_UV) * 2.0;
            sum += texture(screen_texture, SCREEN_UV + vec2(px.x, 0.0));
            sum += texture(screen_texture, SCREEN_UV - vec2(px.x, 0.0));
            sum += texture(screen_texture, SCREEN_UV + vec2(0.0, px.y));
            sum += texture(screen_texture, SCREEN_UV - vec2(0.0, px.y));
            sum += texture(screen_texture, SCREEN_UV + diag);
            sum += texture(screen_texture, SCREEN_UV - diag);
            sum += texture(screen_texture, SCREEN_UV + vec2(diag.x, -diag.y));
            sum += texture(screen_texture, SCREEN_UV + vec2(-diag.x, diag.y));
            vec3 blurred = (sum.rgb / 10.0) * backdrop_brightness;

            vec3 tinted = mix(blurred, tint_color.rgb * v_modulate.rgb, clamp(tint_strength, 0.0, 1.0));
            float mask_alpha = 1.0;

            if (rect_size_px.x > 1.0 && rect_size_px.y > 1.0 && (corner_radius_px > 0.001 || border_width_px > 0.001)) {
                vec2 half_size = rect_size_px * 0.5;
                float radius = min(corner_radius_px, min(half_size.x, half_size.y));
                vec2 p = abs((UV - vec2(0.5)) * rect_size_px) - (half_size - vec2(radius));
                float sdf = length(max(p, vec2(0.0))) + min(max(p.x, p.y), 0.0) - radius;
                mask_alpha = smoothstep(-0.75, 0.75, -sdf);

                if (border_width_px > 0.001) {
                    float border_band = smoothstep(-border_width_px - 0.5, -border_width_px + 0.5, sdf) * mask_alpha;
                    tinted = mix(tinted, border_color.rgb, border_band * border_color.a);
                }
            }

            COLOR = vec4(tinted, clamp(tint_color.a * v_modulate.a * mask_alpha, 0.0, 1.0));
        }
        """;

    /// <summary>
    ///     像素网格严格对齐硬边溶解着色器：
    ///     将程序化哈希噪声锁定至精灵真实纹素网格（<c>1.0 / TEXTURE_PIXEL_SIZE</c> 及可选整数 <c>pixel_block_size</c>），
    ///     支持图集子区域 <c>region_uv_rect</c>、方向性消散偏向、硬边灼烧轮廓带与受击闪白，避免像素风边缘出现半透明模糊噪点。
    /// </summary>
    public const string PixelGridDissolveShaderCode = """
        shader_type canvas_item;

        uniform vec4 region_uv_rect = vec4(0.0, 0.0, 1.0, 1.0);
        uniform float pixel_block_size : hint_range(1.0, 16.0) = 1.0;
        uniform float dissolve_amount : hint_range(0.0, 1.0) = 0.0;
        uniform float dissolve_edge_width : hint_range(0.0, 0.4) = 0.10;
        uniform vec4 dissolve_edge_color : source_color = vec4(1.0, 0.62, 0.18, 1.0);
        uniform vec2 dissolve_direction = vec2(0.0, 1.0);
        uniform float directional_weight : hint_range(0.0, 1.0) = 0.35;
        uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
        uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;

        varying vec4 v_modulate;

        void vertex() {
            v_modulate = COLOR;
        }

        float gf_texel_hash(vec2 cell) {
            return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453123);
        }

        void fragment() {
            vec4 tex = texture(TEXTURE, UV);
            vec2 tex_dims = vec2(1.0) / max(TEXTURE_PIXEL_SIZE, vec2(0.00001));
            float block_px = max(1.0, floor(pixel_block_size + 0.5));
            vec2 grid_cell = floor((UV * tex_dims) / block_px);
            vec2 quantized_uv = ((grid_cell + vec2(0.5)) * block_px) / tex_dims;

            vec2 region_size = max(region_uv_rect.zw, vec2(0.0001));
            vec2 local_uv = clamp((quantized_uv - region_uv_rect.xy) / region_size, vec2(0.0), vec2(1.0));
            vec2 dir = length(dissolve_direction) > 0.0001 ? normalize(dissolve_direction) : vec2(0.0, 1.0);
            float dir_grad = clamp(dot(local_uv - vec2(0.5), dir) + 0.5, 0.0, 1.0);

            float random_val = gf_texel_hash(grid_cell);
            float threshold_field = mix(random_val, dir_grad, clamp(directional_weight, 0.0, 1.0));
            float progress = clamp(dissolve_amount, 0.0, 1.0);
            float keep_mask = step(progress, threshold_field + 0.0001);
            if (progress <= 0.0001) {
                keep_mask = 1.0;
            } else if (progress >= 0.9999) {
                keep_mask = 0.0;
            }

            float edge_band = progress > 0.0001
                ? keep_mask * (1.0 - step(progress + max(dissolve_edge_width, 0.0), threshold_field))
                : 0.0;

            vec3 rgb = tex.rgb * v_modulate.rgb;
            rgb = mix(rgb, dissolve_edge_color.rgb, edge_band * dissolve_edge_color.a);
            rgb = mix(rgb, flash_color.rgb, clamp(flash_amount, 0.0, 1.0));
            COLOR = vec4(rgb, tex.a * v_modulate.a * keep_mask);
        }
        """;

    /// <summary>
    ///     创建配置好 2D 图集坐标（<c>(col, row)</c>）实例化、单实例水平镜像与闪白着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateAtlas2DInstancedMaterial()
    {
        return CreateMaterialFromCode(Atlas2DInstancedShaderCode);
    }

    /// <summary>
    ///     创建配置好屏幕空间 Kawase 磨砂亚克力背景着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreateScreenSpaceAcrylicBlurMaterial()
    {
        return CreateMaterialFromCode(ScreenSpaceAcrylicBlurShaderCode);
    }

    /// <summary>
    ///     创建配置好像素网格对齐硬边溶解着色器的 <see cref="ShaderMaterial" />。
    /// </summary>
    /// <returns>新的 <see cref="ShaderMaterial" /> 实例。</returns>
    public static ShaderMaterial CreatePixelGridDissolveMaterial()
    {
        return CreateMaterialFromCode(PixelGridDissolveShaderCode);
    }
}
