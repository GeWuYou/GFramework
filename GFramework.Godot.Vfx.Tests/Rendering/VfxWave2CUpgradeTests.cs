// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GFramework.Godot.Vfx.Choreography;
using GFramework.Godot.Vfx.Pooling;
using GFramework.Godot.Vfx.Rendering;
using GFramework.Godot.Vfx.Shaders;
using GFramework.Godot.Vfx.Text;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Rendering;

/// <summary>
///     验证 Wave 2C VFX、战斗手感与 <c>gl_compatibility</c> 着色器升级项：
///     <see cref="GodotSprite2DPoolOptions" /> 与重载兼容性、<see cref="VfxCoordinateSpace" /> / <c>AutoUpdate</c> / 着色器爆发模式、
///     世界飘字单条目过冲与描边覆写、程序化 8×8 曼哈顿菱形与柔边径向贴图生成器、
///     <see cref="CombatFeelCoordinator" /> 临界阻尼方向弹簧/外部拥挤度/非破坏性 <see cref="CombatFeelCoordinator.LastFrameResult" />，
///     以及 3 套新着色器与全量 <see cref="GodotVisualShaders.Uniforms" /> 静态 <see cref="StringName" /> 常量同步校验。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class VfxWave2CUpgradeTests
{
    private static readonly string[] AllBuiltInShaders =
    [
        GodotVisualShaders.EntityTintRimFlashShaderCode,
        GodotVisualShaders.DualLayerAdditiveGlowShaderCode,
        GodotVisualShaders.PaletteMaskSwapShaderCode,
        GodotVisualShaders.SteppedNormalMetallicShaderCode,
        GodotVisualShaders.DualBufferPaletteFxShaderCode,
        GodotVisualShaders.PortraitGlintShaderCode,
        GodotVisualShaders.PortraitGlintAdditiveShaderCode,
        GodotVisualShaders.DualKawaseBlurShaderCode,
        GodotVisualShaders.HitFlashDissolveShaderCode,
        GodotVisualShaders.InstancedAtlasRimFlashShaderCode,
    ];

    /// <summary>验证 <see cref="GodotSprite2DPool" /> 保留原有 3 参数构造签名并新增 <see cref="GodotSprite2DPoolOptions" /> 构造重载及保留策略。</summary>
    [Test]
    public void GodotSprite2DPoolOptions_Should_PreserveBinaryCompatibleCtorsAndResetPolicies()
    {
        var ctors = typeof(GodotSprite2DPool).GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        var hasLegacyThreeArgCtor = ctors.Any(static c =>
        {
            var p = c.GetParameters();
            return p.Length == 3 &&
                   p[0].ParameterType == typeof(Node) &&
                   p[1].ParameterType == typeof(int) &&
                   p[2].ParameterType == typeof(Func<Sprite2D>);
        });
        var hasOptionsCtor = ctors.Any(static c =>
        {
            var p = c.GetParameters();
            return p.Length == 2 &&
                   p[0].ParameterType == typeof(Node) &&
                   p[1].ParameterType == typeof(GodotSprite2DPoolOptions);
        });

        var defaultOptions = new GodotSprite2DPoolOptions();
        var customOptions = new GodotSprite2DPoolOptions
        {
            MaxCapacity = 24,
            PreserveMaterial = true,
            PreserveRegion = true,
        };

        Assert.Multiple(() =>
        {
            Assert.That(hasLegacyThreeArgCtor, Is.True);
            Assert.That(hasOptionsCtor, Is.True);
            Assert.That(defaultOptions.MaxCapacity, Is.EqualTo(64));
            Assert.That(GodotSprite2DPool.ResolveResetActions(defaultOptions), Is.EqualTo((true, true)));
            Assert.That(GodotSprite2DPool.ResolveResetActions(customOptions), Is.EqualTo((false, false)));
            Assert.That(() => new GodotSprite2DPoolOptions { MaxCapacity = 0 }, Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>验证坐标系枚举、外部步进时钟累计及双层爆发着色器模式解析。</summary>
    [Test]
    public void VfxCoordinateSpaceAndBurstShaderMode_Should_FollowAdditiveDefaultsAndOverrides()
    {
        var baseSpec = new DualLayerBurstSpec(
            new Vector2(100f, 200f),
            AlphaTexture: null,
            AdditiveTexture: null,
            Colors.White,
            Colors.Cyan);
        var forcedShaderSpec = baseSpec with
        {
            UseGlowShader = true,
            GlowIntensity = 2.0f,
            GlowCoreRadius = 0.30f,
            GlowSoftness = 1.5f,
        };
        var forcedClassicSpec = baseSpec with
        {
            UseGlowShader = false,
        };

        Assert.Multiple(() =>
        {
            Assert.That(GodotVfxService.ShouldUseGlobalPosition(VfxCoordinateSpace.Local), Is.False);
            Assert.That(GodotVfxService.ShouldUseGlobalPosition(VfxCoordinateSpace.Global), Is.True);
            Assert.That(GodotVfxService.AdvanceSimulationMsec(100d, 0.05d), Is.EqualTo(150d).Within(1e-6));
            Assert.That(GodotVfxService.AdvanceSimulationMsec(100d, -0.1d), Is.EqualTo(100d));
            Assert.That(GodotVfxService.AdvanceSimulationMsec(100d, double.NaN), Is.EqualTo(100d));

            Assert.That(DualLayerBurstOverlay.ResolveUseGlowShader(baseSpec, overlayDefaultUseGlowShader: false), Is.False);
            Assert.That(DualLayerBurstOverlay.ResolveUseGlowShader(baseSpec, overlayDefaultUseGlowShader: true), Is.True);
            Assert.That(DualLayerBurstOverlay.ResolveUseGlowShader(forcedShaderSpec, overlayDefaultUseGlowShader: false), Is.True);
            Assert.That(DualLayerBurstOverlay.ResolveUseGlowShader(forcedClassicSpec, overlayDefaultUseGlowShader: true), Is.False);
            Assert.That(DualLayerBurstOverlay.EvaluateGlowShaderIntensity(2.0f, 0.5f), Is.EqualTo(1.0f).Within(1e-5f));
            Assert.That(DualLayerBurstOverlay.EvaluateGlowShaderIntensity(float.NaN, 0.5f), Is.EqualTo(0.6f).Within(1e-5f));
        });
    }

    /// <summary>验证世界空间飘字单条目弹性过冲覆写逻辑。</summary>
    [Test]
    public void WorldTextOverlay_PerEntryPopOvershootOverride_Should_OverrideOverlayDefault()
    {
        var aggregator = new FloatingNumberAggregator();
        var critEntry = aggregator.PushNumber(
            1L,
            "crit",
            250,
            new Vector2(10f, 20f),
            Colors.Yellow,
            new FloatingTextStyleOverride
            {
                EnablePopOvershoot = true,
                PopStartScale = 0.5f,
                PopOvershootPeakScale = 1.6f,
                PopDurationNormalized = 0.30f,
            });
        var plainEntry = aggregator.PushText(
            "MISS",
            new Vector2(30f, 40f),
            Colors.White,
            new FloatingTextStyleOverride
            {
                EnablePopOvershoot = false,
            });

        var midCritEntry = critEntry with
        {
            AgeSeconds = critEntry.LifetimeSeconds * 0.135,
        };
        var critPop = GodotWorldTextOverlay.ResolveEntryPopScale(midCritEntry, defaultEnablePopOvershoot: false, 0.65f, 1.2f, 0.2f);
        var plainPop = GodotWorldTextOverlay.ResolveEntryPopScale(plainEntry, defaultEnablePopOvershoot: true);
        var reducedCritPop = GodotWorldTextOverlay.ResolveEntryPopScale(midCritEntry, defaultEnablePopOvershoot: true, reducedMotion: true);

        Assert.Multiple(() =>
        {
            Assert.That(critPop, Is.GreaterThan(1.45f));
            Assert.That(plainPop, Is.EqualTo(1f));
            Assert.That(reducedCritPop, Is.EqualTo(1f));
        });
    }

    /// <summary>验证世界空间飘字单条目原生描边与 4 向回退描边覆写逻辑。</summary>
    [Test]
    public void WorldTextOverlay_PerEntryOutlineOverride_Should_OverrideOverlayDefault()
    {
        var aggregator = new FloatingNumberAggregator();
        var critEntry = aggregator.PushNumber(
            1L,
            "crit",
            250,
            new Vector2(10f, 20f),
            Colors.Yellow,
            new FloatingTextStyleOverride
            {
                UseStringOutline = true,
                OutlineSizePx = 4,
                OutlineColor = Colors.Gold,
            });
        var plainEntry = aggregator.PushText(
            "MISS",
            new Vector2(30f, 40f),
            Colors.White,
            new FloatingTextStyleOverride
            {
                UseStringOutline = false,
                OutlineSizePx = 0,
                DrawOutline = true,
                OutlineThicknessPx = 2.5f,
                OutlineColor = Colors.DarkRed,
            });

        var (critOutlineSize, _, _, critOutlineColor) = GodotWorldTextOverlay.ResolveEntryOutlineStyle(
            critEntry,
            defaultUseStringOutline: false,
            defaultOutlineSizePx: 0,
            defaultDrawOutline: false,
            defaultOutlineThicknessPx: 1.5f,
            defaultOutlineColor: Colors.Black);
        var (plainOutlineSize, plainDrawFourWay, plainThickness, plainOutlineColor) = GodotWorldTextOverlay.ResolveEntryOutlineStyle(
            plainEntry,
            defaultUseStringOutline: true,
            defaultOutlineSizePx: 3,
            defaultDrawOutline: false,
            defaultOutlineThicknessPx: 1.5f,
            defaultOutlineColor: Colors.Black);

        Assert.Multiple(() =>
        {
            Assert.That(critOutlineSize, Is.EqualTo(4));
            Assert.That(critOutlineColor, Is.EqualTo(Colors.Gold));
            Assert.That(plainOutlineSize, Is.Zero);
            Assert.That(plainDrawFourWay, Is.True);
            Assert.That(plainThickness, Is.EqualTo(2.5f));
            Assert.That(plainOutlineColor, Is.EqualTo(Colors.DarkRed));
        });
    }

    /// <summary>验证程序化 8×8 曼哈顿菱形与柔边径向 RGBA8 像素生成器的对称性、中心高光、四角零透明与参数校验。</summary>
    [Test]
    public void ProceduralVfxTextureFactory_Should_GenerateSymmetricDiamondAndSoftRadialRgba8()
    {
        var diamond = ProceduralVfxTextureFactory.BuildManhattanDiamondRgba8(size: 8, tint: new Color(1f, 0.5f, 0.25f, 1f));
        var radial = ProceduralVfxTextureFactory.BuildSoftRadialRgba8(size: 16, falloffExponent: 2.0f, coreRadius: 0.2f);

        static byte AlphaAt(byte[] buf, int size, int x, int y) => buf[(((y * size) + x) * 4) + 3];

        Assert.Multiple(() =>
        {
            Assert.That(diamond.Length, Is.EqualTo(8 * 8 * 4));
            // 四个顶角必须完全透明，中心像素峰值不透明且呈四象限对称。
            Assert.That(AlphaAt(diamond, 8, 0, 0), Is.Zero);
            Assert.That(AlphaAt(diamond, 8, 7, 0), Is.Zero);
            Assert.That(AlphaAt(diamond, 8, 0, 7), Is.Zero);
            Assert.That(AlphaAt(diamond, 8, 7, 7), Is.Zero);
            Assert.That(AlphaAt(diamond, 8, 3, 3), Is.GreaterThan(150));
            Assert.That(AlphaAt(diamond, 8, 3, 3), Is.EqualTo(AlphaAt(diamond, 8, 4, 4)));
            Assert.That(AlphaAt(diamond, 8, 3, 4), Is.EqualTo(AlphaAt(diamond, 8, 4, 3)));
            Assert.That(diamond[(((3 * 8) + 3) * 4)], Is.EqualTo(255));
            Assert.That(diamond[(((3 * 8) + 3) * 4) + 1], Is.EqualTo(128));

            Assert.That(radial.Length, Is.EqualTo(16 * 16 * 4));
            Assert.That(AlphaAt(radial, 16, 0, 0), Is.Zero);
            Assert.That(AlphaAt(radial, 16, 15, 15), Is.Zero);
            Assert.That(AlphaAt(radial, 16, 7, 7), Is.EqualTo(255));
            Assert.That(AlphaAt(radial, 16, 7, 7), Is.GreaterThan(AlphaAt(radial, 16, 7, 2)));

            Assert.That(() => ProceduralVfxTextureFactory.BuildManhattanDiamondRgba8(size: 1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => ProceduralVfxTextureFactory.BuildSoftRadialRgba8(size: 2048), Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>验证 <see cref="CombatFeelCoordinator" /> 的临界阻尼方向弹簧、外部拥挤度输入与非破坏性 <see cref="CombatFeelCoordinator.LastFrameResult" />。</summary>
    [Test]
    public void CombatFeelCoordinator_DirectionalKickExternalDensityAndLastFrameResult_Should_WorkDeterministically()
    {
        var feel = new CombatFeelCoordinator();
        feel.RequestDirectionalKick(directionX: 1f, directionY: 0f, impulsePixelsPerSecond: 400f, stiffnessOmega: 28f, maxOffsetPx: 20f);

        var step1 = feel.Step(unscaledDeltaSeconds: 0.02, activeEntityCount: 0, externalDensity: 0.75f);
        var densityAfterStep1 = feel.Density;
        var cachedBefore = feel.LastFrameResult;
        var cachedSecondRead = feel.LastFrameResult;

        // 验证无超调（全程 OffsetX >= 0 且最终衰减至 0）。
        var minOffsetX = step1.CameraShake.OffsetX;
        var maxOffsetX = step1.CameraShake.OffsetX;
        for (var i = 0; i < 40; i++)
        {
            var next = feel.Step(0.02, activeEntityCount: 0, externalDensity: 0.75f);
            minOffsetX = MathF.Min(minOffsetX, next.CameraShake.OffsetX);
            maxOffsetX = MathF.Max(maxOffsetX, next.CameraShake.OffsetX);
        }

        var settled = feel.LastFrameResult;

        // 开启 ScreenShakeScale = 0 后方向回弹不产生任何偏移。
        feel.Reset();
        feel.ScreenShakeScale = 0f;
        feel.RequestDirectionalKick(1f, 0f, 400f);
        var muted = feel.Step(0.02);

        Assert.Multiple(() =>
        {
            Assert.That(step1.CameraShake.OffsetX, Is.GreaterThan(0f));
            Assert.That(step1.CameraShake.OffsetY, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(step1.Density, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(densityAfterStep1, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(cachedBefore, Is.EqualTo(step1));
            Assert.That(cachedSecondRead, Is.EqualTo(step1));

            Assert.That(minOffsetX, Is.GreaterThanOrEqualTo(0f));
            Assert.That(maxOffsetX, Is.LessThanOrEqualTo(20f));
            Assert.That(settled.CameraShake.OffsetX, Is.EqualTo(0f).Within(0.05f));

            Assert.That(muted.CameraShake.OffsetX, Is.Zero);
            Assert.That(muted.Density, Is.Zero);
        });
    }

    /// <summary>验证 3 套新增 <c>gl_compatibility</c> 着色器满足安全约束与核心 uniform 声明。</summary>
    [Test]
    public void NewWave2CVisualShaders_Should_SatisfyGlCompatibilitySafetyContracts()
    {
        string[] addedShaders =
        [
            GodotVisualShaders.DualKawaseBlurShaderCode,
            GodotVisualShaders.HitFlashDissolveShaderCode,
            GodotVisualShaders.InstancedAtlasRimFlashShaderCode,
        ];

        Assert.Multiple(() =>
        {
            foreach (var code in addedShaders)
            {
                Assert.That(code, Does.Contain("shader_type canvas_item;"));
                Assert.That(code, Does.Contain("varying vec4 v_modulate;"));
                Assert.That(code, Does.Contain("v_modulate = COLOR;"));
                Assert.That(code, Does.Not.Contain("texture(TEXTURE, UV) * COLOR"));
                Assert.That(code, Does.Not.Contain("texelFetch("));

                foreach (Match match in SmoothstepLiteralPattern.Matches(code))
                {
                    var low = double.Parse(match.Groups["low"].Value, CultureInfo.InvariantCulture);
                    var high = double.Parse(match.Groups["high"].Value, CultureInfo.InvariantCulture);
                    Assert.That(low, Is.LessThan(high), $"Expected ascending smoothstep bounds in '{match.Value}'.");
                }
            }

            Assert.That(GodotVisualShaders.DualKawaseBlurShaderCode, Does.Contain("uniform float blur_offset"));
            Assert.That(GodotVisualShaders.DualKawaseBlurShaderCode, Does.Contain("uniform int pass_mode"));
            Assert.That(GodotVisualShaders.HitFlashDissolveShaderCode, Does.Contain("uniform float dissolve_amount"));
            Assert.That(GodotVisualShaders.InstancedAtlasRimFlashShaderCode, Does.Contain("INSTANCE_CUSTOM"));
            Assert.That(GodotVisualShaders.InstancedAtlasRimFlashShaderCode, Does.Contain("uniform vec2 atlas_grid"));
        });
    }

    /// <summary>验证全量 10 套内置着色器声明的每个 uniform 均在 <see cref="GodotVisualShaders.UniformNames" /> 与 <see cref="GodotVisualShaders.Uniforms" /> 中注册。</summary>
    [Test]
    public void VisualShadersUniformConstants_Should_CoverEveryDeclaredUniformAcrossAllShaders()
    {
        var uniformNameValues = typeof(GodotVisualShaders.UniformNames)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(static f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(static f => f.Name, static f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal);
        var uniformNameSet = new HashSet<string>(uniformNameValues.Values, StringComparer.Ordinal);

        // 仅检查 StringName 静态字段元数据，避免在无 Godot 原生运行时的 net10.0 测试中触发 StringName 原生构造。
        var uniformStringNameFields = typeof(GodotVisualShaders.Uniforms)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(static f => f.FieldType == typeof(StringName))
            .Select(static f => f.Name)
            .ToHashSet(StringComparer.Ordinal);

        var declaredUniforms = new HashSet<string>(StringComparer.Ordinal);
        foreach (var code in AllBuiltInShaders)
        {
            foreach (Match m in UniformDeclarationPattern.Matches(code))
            {
                declaredUniforms.Add(m.Groups["name"].Value);
            }
        }

        Assert.Multiple(() =>
        {
            foreach (var uniform in declaredUniforms)
            {
                Assert.That(uniformNameSet.Contains(uniform), Is.True, $"Missing UniformNames constant for shader uniform '{uniform}'.");
            }

            foreach (var fieldName in uniformNameValues.Keys)
            {
                Assert.That(uniformStringNameFields.Contains(fieldName), Is.True, $"Missing GodotVisualShaders.Uniforms.{fieldName} StringName field.");
            }
        });
    }

    [GeneratedRegex(
        @"uniform\s+\w+\s+(?<name>[a-zA-Z_][a-zA-Z0-9_]*)",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex UniformDeclarationPattern
    {
        get;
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
