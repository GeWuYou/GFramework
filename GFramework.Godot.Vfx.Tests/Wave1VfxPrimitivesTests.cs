// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GFramework.Godot.Vfx.Choreography;
using GFramework.Godot.Vfx.Rendering;
using GFramework.Godot.Vfx.Shaders;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests;

/// <summary>
///     验证 Wave 1 VFX、打击感与通用渲染原语升级项：
///     <see cref="CombatFeelCoordinator.RequestImmediateKick" /> 与 <see cref="CombatFeelCoordinator.DensityAttenuationCurve" />、
///     <see cref="GodotPingPongBlurBuffer" /> 纯托管尺寸与双 Kawase 通道计算、
///     <see cref="GodotVisualAssetRegistry{TAsset}" /> LRU/回退/所有权清理以及 3 套新增 <c>gl_compatibility</c> 通用着色器。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class Wave1VfxPrimitivesTests
{
    private static readonly string[] Wave1Shaders =
    [
        GodotVisualShaders.Atlas2DInstancedShaderCode,
        GodotVisualShaders.ScreenSpaceAcrylicBlurShaderCode,
        GodotVisualShaders.PixelGridDissolveShaderCode,
    ];

    /// <summary>验证即时像素位移方向冲击在零帧立即生效、受最大幅值约束、无超调衰减且响应 ReducedMotion 开关。</summary>
    [Test]
    public void CombatFeelCoordinator_RequestImmediateKick_Should_ApplyZeroFrameOffsetAndDecayWithoutOvershoot()
    {
        var feel = new CombatFeelCoordinator();
        feel.RequestImmediateKick(directionX: 1f, directionY: 0f, displacementPixels: 10f, stiffnessOmega: 28f, maxOffsetPx: 14f);
        var immediateX = feel.KickOffsetX;

        // 连续叠加受 maxOffsetPx 钳制。
        feel.RequestImmediateKick(directionX: 1f, directionY: 0f, displacementPixels: 10f, stiffnessOmega: 28f, maxOffsetPx: 14f);
        var clampedX = feel.KickOffsetX;

        var minX = clampedX;
        for (var i = 0; i < 40; i++)
        {
            var frame = feel.Step(0.02);
            minX = MathF.Min(minX, frame.CameraShake.OffsetX);
        }

        var settledX = feel.KickOffsetX;

        // ReducedMotion 默认抑制即时冲击；显式 suppressWhenReducedMotion: false 时柔化保留。
        feel.Reset();
        feel.ReducedMotion = true;
        feel.RequestImmediateKick(1f, 0f, 10f, suppressWhenReducedMotion: true);
        var suppressedX = feel.KickOffsetX;
        feel.RequestImmediateKick(1f, 0f, 10f, suppressWhenReducedMotion: false);
        var softenedX = feel.KickOffsetX;

        Assert.Multiple(() =>
        {
            Assert.That(immediateX, Is.EqualTo(10f).Within(1e-4f));
            Assert.That(clampedX, Is.EqualTo(14f).Within(1e-4f));
            Assert.That(minX, Is.GreaterThanOrEqualTo(0f));
            Assert.That(settledX, Is.EqualTo(0f).Within(0.05f));
            Assert.That(suppressedX, Is.Zero);
            Assert.That(softenedX, Is.EqualTo(3.5f).Within(1e-4f));
        });
    }

    /// <summary>验证 <see cref="CombatFeelCoordinator.DensityAttenuationCurve" /> 自定义衰减曲线、安全钳制与重置保留行为。</summary>
    [Test]
    public void CombatFeelCoordinator_DensityAttenuationCurve_Should_OverrideDefaultAndClampInvalidValues()
    {
        var feel = new CombatFeelCoordinator();
        var defaultAtHalf = feel.EvaluateDensityScale(0.5f);

        // 自定义平方衰减曲线：density=0.5 -> 1 - 0.25 = 0.75，density=1.0 -> 0.10。
        feel.DensityAttenuationCurve = static density => MathF.Max(0.10f, 1f - (density * density));
        var customAtHalf = feel.EvaluateDensityScale(0.5f);
        var customAtFull = feel.EvaluateDensityScale(1.0f);

        _ = feel.Step(0.016, activeEntityCount: 0, externalDensity: 1.0f);
        feel.RequestImmediateKick(1f, 0f, 20f);
        var attenuatedKick = feel.KickOffsetX;

        // 重置运行状态后保留自定义衰减曲线配置；非法输出值自动回退安全范围。
        feel.Reset();
        var preservedCurve = feel.DensityAttenuationCurve is not null;
        feel.DensityAttenuationCurve = static _ => float.NaN;
        var nanFallback = feel.EvaluateDensityScale(0.5f);
        feel.DensityAttenuationCurve = static _ => 3.5f;
        var clampedHigh = feel.EvaluateDensityScale(0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(defaultAtHalf, Is.EqualTo(0.675f).Within(1e-4f));
            Assert.That(customAtHalf, Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(customAtFull, Is.EqualTo(0.10f).Within(1e-4f));
            Assert.That(attenuatedKick, Is.EqualTo(2.0f).Within(1e-4f));
            Assert.That(preservedCurve, Is.True);
            Assert.That(nanFallback, Is.EqualTo(1f));
            Assert.That(clampedHigh, Is.EqualTo(1f));
        });
    }

    /// <summary>验证 <see cref="GodotPingPongBlurBuffer" /> 纯托管降采样尺寸、重设判定、双 Kawase 通道序列与幂等释放。</summary>
    [Test]
    public void GodotPingPongBlurBuffer_SizingAndSchedule_Should_ComputeSafelyAndDisposeIdempotently()
    {
        var halfSize = GodotPingPongBlurBuffer.ComputeBufferSize(new Vector2I(1920, 1080), downsampleFactor: 2);
        var quarterOdd = GodotPingPongBlurBuffer.ComputeBufferSize(new Vector2I(101, 61), downsampleFactor: 4);
        var clampedMin = GodotPingPongBlurBuffer.ComputeBufferSize(new Vector2I(0, -10), downsampleFactor: 2, minDimension: 32);
        var clampedMax = GodotPingPongBlurBuffer.ComputeBufferSize(new Vector2I(8192, 4096), downsampleFactor: 1, maxDimension: 1024);
        var schedule = GodotPingPongBlurBuffer.ComputeDualKawaseSchedule(iterations: 3, baseOffset: 1.0f, stepIncrement: 0.5f);
        var emptySchedule = GodotPingPongBlurBuffer.ComputeDualKawaseSchedule(iterations: 0);

        using var buffer = new GodotPingPongBlurBuffer(downsampleFactor: 4, iterations: 2, baseBlurOffset: 1.5f);
        buffer.Dispose();
        buffer.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(halfSize, Is.EqualTo(new Vector2I(960, 540)));
            Assert.That(quarterOdd, Is.EqualTo(new Vector2I(26, 16)));
            Assert.That(clampedMin, Is.EqualTo(new Vector2I(32, 32)));
            Assert.That(clampedMax, Is.EqualTo(new Vector2I(1024, 1024)));
            Assert.That(GodotPingPongBlurBuffer.ShouldResizeBuffer(new Vector2I(64, 64), new Vector2I(64, 64)), Is.False);
            Assert.That(GodotPingPongBlurBuffer.ShouldResizeBuffer(new Vector2I(64, 64), new Vector2I(128, 64)), Is.True);
            Assert.That(GodotPingPongBlurBuffer.ShouldResizeBuffer(new Vector2I(64, 64), Vector2I.Zero), Is.False);
            Assert.That(schedule, Has.Length.EqualTo(6));
            Assert.That(schedule[0], Is.EqualTo((0, 1.0f)));
            Assert.That(schedule[2], Is.EqualTo((0, 2.0f)));
            Assert.That(schedule[3], Is.EqualTo((1, 2.0f)));
            Assert.That(schedule[5], Is.EqualTo((1, 1.0f)));
            Assert.That(emptySchedule, Is.Empty);
            Assert.That(buffer.IsDisposed, Is.True);
            Assert.That(buffer.IsAttached, Is.False);
        });
    }

    /// <summary>验证 <see cref="GodotVisualAssetRegistry{TAsset}" /> 路径别名、回退占位、LRU 淘汰与所有权安全释放。</summary>
    [Test]
    public void GodotVisualAssetRegistry_Should_ManageCachingFallbacksLruEvictionAndOwnership()
    {
        var backingStore = new Dictionary<string, StubAsset>(StringComparer.Ordinal)
        {
            ["res://tex/hero.png"] = new("hero"),
            ["res://tex/boss.png"] = new("boss"),
        };
        var disposedIds = new List<string>();
        var registry = new GodotVisualAssetRegistry<StubAsset>(
            loader: path => backingStore.TryGetValue(path, out var asset) ? asset : null,
            fallbackFactory: key => new StubAsset($"fallback:{key}"),
            disposer: asset => disposedIds.Add(asset.Id),
            maxEntries: 2);

        registry.RegisterPath("hero", "res://tex/hero.png");
        registry.RegisterPath("boss", "res://tex/boss.png");

        var hero = registry.GetOrLoad("hero", ownsLoadedLifetime: true);
        var missing = registry.GetOrLoad("missing", ownsLoadedLifetime: true);
        var hitHero = registry.TryGet("hero", out var cachedHero);

        // 加载第三个键时应淘汰最久未用的 "missing"（因为刚才访问过 "hero"）。
        var boss = registry.GetOrLoad("boss", ownsLoadedLifetime: false);
        var evictedMissing = !registry.ContainsKey("missing");

        // 注入回退并验证 InvalidateFallbacks 仅清除回退条目而保留真实资源。
        _ = registry.GetOrLoad("placeholder", ownsLoadedLifetime: true);
        var clearedFallbacks = registry.InvalidateFallbacks();

        registry.Dispose();
        registry.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(hero?.Id, Is.EqualTo("hero"));
            Assert.That(missing?.Id, Is.EqualTo("fallback:missing"));
            Assert.That(hitHero, Is.True);
            Assert.That(cachedHero, Is.SameAs(hero));
            Assert.That(boss?.Id, Is.EqualTo("boss"));
            Assert.That(evictedMissing, Is.True);
            Assert.That(registry.EvictionCount, Is.EqualTo(2L));
            Assert.That(registry.FallbackCount, Is.EqualTo(2L));
            Assert.That(clearedFallbacks, Is.EqualTo(1));
            Assert.That(disposedIds, Does.Contain("fallback:missing"));
            Assert.That(disposedIds, Does.Contain("fallback:placeholder"));
            Assert.That(disposedIds, Does.Not.Contain("boss"));
            Assert.That(registry.IsDisposed, Is.True);
            Assert.That(() => registry.GetOrLoad("hero"), Throws.TypeOf<ObjectDisposedException>());
        });
    }

    /// <summary>验证 3 套 Wave 1 通用着色器满足 <c>gl_compatibility</c> 安全契约与全量 uniform 常量同步。</summary>
    [Test]
    public void Wave1VisualShaders_Should_SatisfyGlCompatibilityContractsAndUniformRegistration()
    {
        var uniformNameValues = typeof(GodotVisualShaders.UniformNames)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(static f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(static f => f.Name, static f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal);
        var uniformNameSet = new HashSet<string>(uniformNameValues.Values, StringComparer.Ordinal);
        var uniformStringNameFields = typeof(GodotVisualShaders.Uniforms)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(static f => f.FieldType == typeof(StringName))
            .Select(static f => f.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Multiple(() =>
        {
            foreach (var code in Wave1Shaders)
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

                foreach (Match uniformMatch in UniformDeclarationPattern.Matches(code))
                {
                    var uniformName = uniformMatch.Groups["name"].Value;
                    Assert.That(uniformNameSet.Contains(uniformName), Is.True, $"Missing UniformNames constant for '{uniformName}'.");
                }
            }

            foreach (var fieldName in uniformNameValues.Keys)
            {
                Assert.That(uniformStringNameFields.Contains(fieldName), Is.True, $"Missing Uniforms.{fieldName} StringName field.");
            }

            Assert.That(GodotVisualShaders.Atlas2DInstancedShaderCode, Does.Contain("INSTANCE_CUSTOM"));
            Assert.That(GodotVisualShaders.Atlas2DInstancedShaderCode, Does.Contain("uniform bool uv_flip_y"));
            Assert.That(GodotVisualShaders.ScreenSpaceAcrylicBlurShaderCode, Does.Contain("hint_screen_texture"));
            Assert.That(GodotVisualShaders.ScreenSpaceAcrylicBlurShaderCode, Does.Contain("uniform float blur_radius_px"));
            Assert.That(GodotVisualShaders.PixelGridDissolveShaderCode, Does.Contain("TEXTURE_PIXEL_SIZE"));
            Assert.That(GodotVisualShaders.PixelGridDissolveShaderCode, Does.Contain("uniform float pixel_block_size"));
        });
    }

    private sealed class StubAsset(string id)
    {
        public string Id { get; } = id;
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
