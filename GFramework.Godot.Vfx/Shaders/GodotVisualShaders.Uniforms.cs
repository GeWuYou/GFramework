// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Shaders;

public static partial class GodotVisualShaders
{
    /// <summary>
    ///     所有内置 2D 着色器 uniform 参数名的纯托管字符串常量（可在无 Godot 原生运行时的单元测试中安全读取）。
    /// </summary>
    public static class UniformNames
    {
        /// <summary>阵营染色目标颜色（<c>faction_color</c>）。</summary>
        public const string FactionColor = "faction_color";

        /// <summary>阵营染色强度（<c>faction_strength</c>）。</summary>
        public const string FactionStrength = "faction_strength";

        /// <summary>环境/生物群系色调颜色（<c>biome_color</c>）。</summary>
        public const string BiomeColor = "biome_color";

        /// <summary>环境/生物群系色调强度（<c>biome_strength</c>）。</summary>
        public const string BiomeStrength = "biome_strength";

        /// <summary>边缘轮廓光颜色（<c>rim_color</c>）。</summary>
        public const string RimColor = "rim_color";

        /// <summary>边缘轮廓光强度（<c>rim_strength</c>）。</summary>
        public const string RimStrength = "rim_strength";

        /// <summary>边缘轮廓光采样像素宽度（<c>rim_width_px</c>）。</summary>
        public const string RimWidthPx = "rim_width_px";

        /// <summary>图集子区域归一化 UV 矩形（<c>region_uv_rect</c>）。</summary>
        public const string RegionUvRect = "region_uv_rect";

        /// <summary>受击闪白颜色（<c>flash_color</c>）。</summary>
        public const string FlashColor = "flash_color";

        /// <summary>受击闪白混合强度（<c>flash_amount</c>）。</summary>
        public const string FlashAmount = "flash_amount";

        /// <summary>双层加法自发光核心颜色（<c>core_color</c>）。</summary>
        public const string CoreColor = "core_color";

        /// <summary>双层加法自发光外圈光晕颜色（<c>halo_color</c>）。</summary>
        public const string HaloColor = "halo_color";

        /// <summary>双层加法自发光总亮度倍率（<c>intensity</c>）。</summary>
        public const string Intensity = "intensity";

        /// <summary>双层加法自发光核心半径（<c>core_radius</c>）。</summary>
        public const string CoreRadius = "core_radius";

        /// <summary>双层加法自发光柔化衰减指数（<c>softness</c>）。</summary>
        public const string Softness = "softness";

        /// <summary>双层加法自发光脉冲角速度（<c>pulse_speed</c>）。</summary>
        public const string PulseSpeed = "pulse_speed";

        /// <summary>双层加法自发光脉冲调制幅度（<c>pulse_amount</c>）。</summary>
        public const string PulseAmount = "pulse_amount";

        /// <summary>三通道调色板替换主色（<c>primary_color</c>）。</summary>
        public const string PrimaryColor = "primary_color";

        /// <summary>三通道调色板替换辅色（<c>secondary_color</c>）。</summary>
        public const string SecondaryColor = "secondary_color";

        /// <summary>三通道调色板替换强调色（<c>accent_color</c>）。</summary>
        public const string AccentColor = "accent_color";

        /// <summary>法线贴图采样器（<c>normal_map</c>）。</summary>
        public const string NormalMap = "normal_map";

        /// <summary>金属度贴图采样器（<c>metallic_map</c>）。</summary>
        public const string MetallicMap = "metallic_map";

        /// <summary>是否启用法线贴图（<c>use_normal_map</c>）。</summary>
        public const string UseNormalMap = "use_normal_map";

        /// <summary>是否启用金属度贴图（<c>use_metallic_map</c>）。</summary>
        public const string UseMetallicMap = "use_metallic_map";

        /// <summary>平行光方向向量（<c>light_dir</c>）。</summary>
        public const string LightDir = "light_dir";

        /// <summary>主光源颜色（<c>light_color</c>）。</summary>
        public const string LightColor = "light_color";

        /// <summary>环境光颜色（<c>ambient_color</c>）。</summary>
        public const string AmbientColor = "ambient_color";

        /// <summary>阶梯漫反射量化色阶数（<c>diffuse_steps</c>）。</summary>
        public const string DiffuseSteps = "diffuse_steps";

        /// <summary>法线扰动强度（<c>normal_strength</c>）。</summary>
        public const string NormalStrength = "normal_strength";

        /// <summary>金属高光强度（<c>specular_strength</c>）。</summary>
        public const string SpecularStrength = "specular_strength";

        /// <summary>Blinn-Phong 高光锐度指数（<c>shininess</c>）。</summary>
        public const string Shininess = "shininess";

        /// <summary>白模灰度检视混合系数（<c>clay_mode</c>）。</summary>
        public const string ClayMode = "clay_mode";

        /// <summary>双缓冲调色板 1D 渐变映射纹理（<c>palette_ramp</c>）。</summary>
        public const string PaletteRamp = "palette_ramp";

        /// <summary>是否启用调色板渐变映射（<c>use_palette_ramp</c>）。</summary>
        public const string UsePaletteRamp = "use_palette_ramp";

        /// <summary>双缓冲特效附加辉光颜色（<c>glow_color</c>）。</summary>
        public const string GlowColor = "glow_color";

        /// <summary>双缓冲特效附加辉光强度（<c>glow_strength</c>）。</summary>
        public const string GlowStrength = "glow_strength";

        /// <summary>立绘扫光强度（<c>glint_strength</c>）。</summary>
        public const string GlintStrength = "glint_strength";

        /// <summary>立绘扫光相位（<c>glint_phase</c>）。</summary>
        public const string GlintPhase = "glint_phase";

        /// <summary>立绘扫光暗部补偿权重（<c>glint_dark_boost</c>）。</summary>
        public const string GlintDarkBoost = "glint_dark_boost";

        /// <summary>立绘扫光斜向方向向量（<c>glint_dir</c>）。</summary>
        public const string GlintDir = "glint_dir";

        /// <summary>立绘扫光起始偏移（<c>glint_sweep_start</c>）。</summary>
        public const string GlintSweepStart = "glint_sweep_start";

        /// <summary>立绘扫光跨度（<c>glint_sweep_span</c>）。</summary>
        public const string GlintSweepSpan = "glint_sweep_span";

        /// <summary>立绘扫光暖色调（<c>warm_tint</c>）。</summary>
        public const string WarmTint = "warm_tint";

        /// <summary>立绘扫光冷色调（<c>cool_tint</c>）。</summary>
        public const string CoolTint = "cool_tint";

        /// <summary>双 Kawase 模糊像素采样偏移（<c>blur_offset</c>）。</summary>
        public const string BlurOffset = "blur_offset";

        /// <summary>双 Kawase 模糊通道模式（<c>0</c> 降采样，<c>1</c> 升采样；<c>pass_mode</c>）。</summary>
        public const string PassMode = "pass_mode";

        /// <summary>双 Kawase 模糊或实例化图集叠加色调（<c>tint_color</c>）。</summary>
        public const string TintColor = "tint_color";

        /// <summary>双 Kawase 模糊色调融合强度（<c>tint_strength</c>）。</summary>
        public const string TintStrength = "tint_strength";

        /// <summary>溶解进度（<c>dissolve_amount</c>）。</summary>
        public const string DissolveAmount = "dissolve_amount";

        /// <summary>溶解灼烧边缘宽度（<c>dissolve_edge_width</c>）。</summary>
        public const string DissolveEdgeWidth = "dissolve_edge_width";

        /// <summary>溶解灼烧边缘颜色（<c>dissolve_edge_color</c>）。</summary>
        public const string DissolveEdgeColor = "dissolve_edge_color";

        /// <summary>程序化溶解噪声缩放频率（<c>noise_scale</c>）。</summary>
        public const string NoiseScale = "noise_scale";

        /// <summary>自定义溶解噪声贴图采样器（<c>noise_texture</c>）。</summary>
        public const string NoiseTexture = "noise_texture";

        /// <summary>是否使用自定义溶解噪声贴图（<c>use_noise_texture</c>）。</summary>
        public const string UseNoiseTexture = "use_noise_texture";

        /// <summary>实例化图集网格行列数 <c>(columns, rows)</c>（<c>atlas_grid</c>）。</summary>
        public const string AtlasGrid = "atlas_grid";

        /// <summary>是否翻转图集局部纵轴 UV（<c>uv_flip_y</c>）。</summary>
        public const string UvFlipY = "uv_flip_y";

        /// <summary>实例化图集单元防渗色像素内缩量（<c>atlas_inset_px</c>）。</summary>
        public const string AtlasInsetPx = "atlas_inset_px";

        /// <summary>去饱和度混合系数（<c>desaturate_amount</c>）。</summary>
        public const string DesaturateAmount = "desaturate_amount";

        /// <summary>屏幕空间背景采样纹理（<c>screen_texture</c>）。</summary>
        public const string ScreenTexture = "screen_texture";

        /// <summary>屏幕空间磨砂模糊像素半径（<c>blur_radius_px</c>）。</summary>
        public const string BlurRadiusPx = "blur_radius_px";

        /// <summary>磨砂背景亮度乘子（<c>backdrop_brightness</c>）。</summary>
        public const string BackdropBrightness = "backdrop_brightness";

        /// <summary>圆角矩形 SDF 裁切区域像素尺寸（<c>rect_size_px</c>）。</summary>
        public const string RectSizePx = "rect_size_px";

        /// <summary>圆角矩形 SDF 圆角像素半径（<c>corner_radius_px</c>）。</summary>
        public const string CornerRadiusPx = "corner_radius_px";

        /// <summary>圆角矩形内描边像素宽度（<c>border_width_px</c>）。</summary>
        public const string BorderWidthPx = "border_width_px";

        /// <summary>圆角矩形内描边颜色（<c>border_color</c>）。</summary>
        public const string BorderColor = "border_color";

        /// <summary>像素网格对齐溶解的块尺寸（单位：纹素；<c>pixel_block_size</c>）。</summary>
        public const string PixelBlockSize = "pixel_block_size";

        /// <summary>方向性溶解梯度向量（<c>dissolve_direction</c>）。</summary>
        public const string DissolveDirection = "dissolve_direction";

        /// <summary>方向性溶解梯度权重（<c>directional_weight</c>）。</summary>
        public const string DirectionalWeight = "directional_weight";
    }

    /// <summary>
    ///     所有内置 2D 着色器 uniform 的静态预缓存 <see cref="StringName" /> 常量，
    ///     供热路径调用 <see cref="ShaderMaterial.SetShaderParameter(StringName, Variant)" /> 时实现零字符串分配。
    /// </summary>
    [ExcludeFromCodeCoverage(Justification = "Constructs Godot StringName instances backed by native Godot runtime.")]
    public static class Uniforms
    {
        /// <summary><see cref="UniformNames.FactionColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName FactionColor = new(UniformNames.FactionColor);

        /// <summary><see cref="UniformNames.FactionStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName FactionStrength = new(UniformNames.FactionStrength);

        /// <summary><see cref="UniformNames.BiomeColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName BiomeColor = new(UniformNames.BiomeColor);

        /// <summary><see cref="UniformNames.BiomeStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName BiomeStrength = new(UniformNames.BiomeStrength);

        /// <summary><see cref="UniformNames.RimColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName RimColor = new(UniformNames.RimColor);

        /// <summary><see cref="UniformNames.RimStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName RimStrength = new(UniformNames.RimStrength);

        /// <summary><see cref="UniformNames.RimWidthPx" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName RimWidthPx = new(UniformNames.RimWidthPx);

        /// <summary><see cref="UniformNames.RegionUvRect" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName RegionUvRect = new(UniformNames.RegionUvRect);

        /// <summary><see cref="UniformNames.FlashColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName FlashColor = new(UniformNames.FlashColor);

        /// <summary><see cref="UniformNames.FlashAmount" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName FlashAmount = new(UniformNames.FlashAmount);

        /// <summary><see cref="UniformNames.CoreColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName CoreColor = new(UniformNames.CoreColor);

        /// <summary><see cref="UniformNames.HaloColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName HaloColor = new(UniformNames.HaloColor);

        /// <summary><see cref="UniformNames.Intensity" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName Intensity = new(UniformNames.Intensity);

        /// <summary><see cref="UniformNames.CoreRadius" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName CoreRadius = new(UniformNames.CoreRadius);

        /// <summary><see cref="UniformNames.Softness" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName Softness = new(UniformNames.Softness);

        /// <summary><see cref="UniformNames.PulseSpeed" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName PulseSpeed = new(UniformNames.PulseSpeed);

        /// <summary><see cref="UniformNames.PulseAmount" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName PulseAmount = new(UniformNames.PulseAmount);

        /// <summary><see cref="UniformNames.PrimaryColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName PrimaryColor = new(UniformNames.PrimaryColor);

        /// <summary><see cref="UniformNames.SecondaryColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName SecondaryColor = new(UniformNames.SecondaryColor);

        /// <summary><see cref="UniformNames.AccentColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName AccentColor = new(UniformNames.AccentColor);

        /// <summary><see cref="UniformNames.NormalMap" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName NormalMap = new(UniformNames.NormalMap);

        /// <summary><see cref="UniformNames.MetallicMap" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName MetallicMap = new(UniformNames.MetallicMap);

        /// <summary><see cref="UniformNames.UseNormalMap" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName UseNormalMap = new(UniformNames.UseNormalMap);

        /// <summary><see cref="UniformNames.UseMetallicMap" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName UseMetallicMap = new(UniformNames.UseMetallicMap);

        /// <summary><see cref="UniformNames.LightDir" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName LightDir = new(UniformNames.LightDir);

        /// <summary><see cref="UniformNames.LightColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName LightColor = new(UniformNames.LightColor);

        /// <summary><see cref="UniformNames.AmbientColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName AmbientColor = new(UniformNames.AmbientColor);

        /// <summary><see cref="UniformNames.DiffuseSteps" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName DiffuseSteps = new(UniformNames.DiffuseSteps);

        /// <summary><see cref="UniformNames.NormalStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName NormalStrength = new(UniformNames.NormalStrength);

        /// <summary><see cref="UniformNames.SpecularStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName SpecularStrength = new(UniformNames.SpecularStrength);

        /// <summary><see cref="UniformNames.Shininess" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName Shininess = new(UniformNames.Shininess);

        /// <summary><see cref="UniformNames.ClayMode" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName ClayMode = new(UniformNames.ClayMode);

        /// <summary><see cref="UniformNames.PaletteRamp" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName PaletteRamp = new(UniformNames.PaletteRamp);

        /// <summary><see cref="UniformNames.UsePaletteRamp" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName UsePaletteRamp = new(UniformNames.UsePaletteRamp);

        /// <summary><see cref="UniformNames.GlowColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlowColor = new(UniformNames.GlowColor);

        /// <summary><see cref="UniformNames.GlowStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlowStrength = new(UniformNames.GlowStrength);

        /// <summary><see cref="UniformNames.GlintStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlintStrength = new(UniformNames.GlintStrength);

        /// <summary><see cref="UniformNames.GlintPhase" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlintPhase = new(UniformNames.GlintPhase);

        /// <summary><see cref="UniformNames.GlintDarkBoost" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlintDarkBoost = new(UniformNames.GlintDarkBoost);

        /// <summary><see cref="UniformNames.GlintDir" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlintDir = new(UniformNames.GlintDir);

        /// <summary><see cref="UniformNames.GlintSweepStart" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlintSweepStart = new(UniformNames.GlintSweepStart);

        /// <summary><see cref="UniformNames.GlintSweepSpan" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName GlintSweepSpan = new(UniformNames.GlintSweepSpan);

        /// <summary><see cref="UniformNames.WarmTint" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName WarmTint = new(UniformNames.WarmTint);

        /// <summary><see cref="UniformNames.CoolTint" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName CoolTint = new(UniformNames.CoolTint);

        /// <summary><see cref="UniformNames.BlurOffset" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName BlurOffset = new(UniformNames.BlurOffset);

        /// <summary><see cref="UniformNames.PassMode" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName PassMode = new(UniformNames.PassMode);

        /// <summary><see cref="UniformNames.TintColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName TintColor = new(UniformNames.TintColor);

        /// <summary><see cref="UniformNames.TintStrength" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName TintStrength = new(UniformNames.TintStrength);

        /// <summary><see cref="UniformNames.DissolveAmount" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName DissolveAmount = new(UniformNames.DissolveAmount);

        /// <summary><see cref="UniformNames.DissolveEdgeWidth" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName DissolveEdgeWidth = new(UniformNames.DissolveEdgeWidth);

        /// <summary><see cref="UniformNames.DissolveEdgeColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName DissolveEdgeColor = new(UniformNames.DissolveEdgeColor);

        /// <summary><see cref="UniformNames.NoiseScale" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName NoiseScale = new(UniformNames.NoiseScale);

        /// <summary><see cref="UniformNames.NoiseTexture" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName NoiseTexture = new(UniformNames.NoiseTexture);

        /// <summary><see cref="UniformNames.UseNoiseTexture" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName UseNoiseTexture = new(UniformNames.UseNoiseTexture);

        /// <summary><see cref="UniformNames.AtlasGrid" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName AtlasGrid = new(UniformNames.AtlasGrid);

        /// <summary><see cref="UniformNames.UvFlipY" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName UvFlipY = new(UniformNames.UvFlipY);

        /// <summary><see cref="UniformNames.AtlasInsetPx" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName AtlasInsetPx = new(UniformNames.AtlasInsetPx);

        /// <summary><see cref="UniformNames.DesaturateAmount" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName DesaturateAmount = new(UniformNames.DesaturateAmount);

        /// <summary><see cref="UniformNames.ScreenTexture" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName ScreenTexture = new(UniformNames.ScreenTexture);

        /// <summary><see cref="UniformNames.BlurRadiusPx" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName BlurRadiusPx = new(UniformNames.BlurRadiusPx);

        /// <summary><see cref="UniformNames.BackdropBrightness" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName BackdropBrightness = new(UniformNames.BackdropBrightness);

        /// <summary><see cref="UniformNames.RectSizePx" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName RectSizePx = new(UniformNames.RectSizePx);

        /// <summary><see cref="UniformNames.CornerRadiusPx" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName CornerRadiusPx = new(UniformNames.CornerRadiusPx);

        /// <summary><see cref="UniformNames.BorderWidthPx" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName BorderWidthPx = new(UniformNames.BorderWidthPx);

        /// <summary><see cref="UniformNames.BorderColor" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName BorderColor = new(UniformNames.BorderColor);

        /// <summary><see cref="UniformNames.PixelBlockSize" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName PixelBlockSize = new(UniformNames.PixelBlockSize);

        /// <summary><see cref="UniformNames.DissolveDirection" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName DissolveDirection = new(UniformNames.DissolveDirection);

        /// <summary><see cref="UniformNames.DirectionalWeight" /> 对应的缓存 <see cref="StringName" />。</summary>
        public static readonly StringName DirectionalWeight = new(UniformNames.DirectionalWeight);
    }
}
