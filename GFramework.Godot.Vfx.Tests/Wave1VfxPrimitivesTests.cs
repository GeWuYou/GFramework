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
    private static readonly int[] ExpectedFourPassIndices = [0, 1, 2, 3];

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
            Assert.That(buffer.PassCount, Is.EqualTo(4));
            Assert.That(buffer.IsDisposed, Is.True);
            Assert.That(buffer.IsAttached, Is.False);
        });
    }

    /// <summary>验证多级双 Kawase 模糊计划按迭代组数生成逐级降/升采样尺寸并实际执行全部 scheduled passes。</summary>
    [Test]
    public void GodotPingPongBlurBuffer_MultiIterationPassPlan_Should_ScaleWithIterationsAndExecuteAllStages()
    {
        var planOne = GodotPingPongBlurBuffer.ComputeDualKawasePassPlan(new Vector2I(1920, 1080), downsampleFactor: 2, iterations: 1);
        var planThree = GodotPingPongBlurBuffer.ComputeDualKawasePassPlan(new Vector2I(1920, 1080), downsampleFactor: 2, iterations: 3, baseOffset: 1.0f, stepIncrement: 0.5f);

        List<(int PassIndex, int InputStage, int PassMode, float Offset, Vector2I Size)> executed = [];
        var ranCount = GodotPingPongBlurBuffer.ExecuteScheduledPasses(
            planThree,
            (passIndex, inputStage, passMode, offset, size) => executed.Add((passIndex, inputStage, passMode, offset, size)));

        Assert.Multiple(() =>
        {
            Assert.That(planOne, Has.Length.EqualTo(2));
            Assert.That(planThree, Has.Length.EqualTo(6));
            Assert.That(ranCount, Is.EqualTo(6));
            Assert.That(executed[0], Is.EqualTo((0, -1, 0, 1.0f, new Vector2I(960, 540))));
            Assert.That(executed[1], Is.EqualTo((1, 0, 0, 1.5f, new Vector2I(480, 270))));
            Assert.That(executed[2], Is.EqualTo((2, 1, 0, 2.0f, new Vector2I(240, 135))));
            Assert.That(executed[3], Is.EqualTo((3, 2, 1, 2.0f, new Vector2I(480, 270))));
            Assert.That(executed[4], Is.EqualTo((4, 3, 1, 1.5f, new Vector2I(960, 540))));
            Assert.That(executed[5], Is.EqualTo((5, 4, 1, 1.0f, new Vector2I(960, 540))));
        });
    }

    /// <summary>验证通道计划在源尺寸未变化时复用缓存数组引用（不重复重建），并在源尺寸变化时即时刷新。</summary>
    [Test]
    public void GodotPingPongBlurBuffer_CachedPassPlan_Should_ReuseOnSameSizeAndRefreshOnResize()
    {
        using var buffer = new GodotPingPongBlurBuffer(downsampleFactor: 2, iterations: 2, baseBlurOffset: 1.0f);
        var plan1 = buffer.GetOrUpdateCachedPassPlan(new Vector2I(1920, 1080), out var rebuilt1);
        var plan2 = buffer.GetOrUpdateCachedPassPlan(new Vector2I(1920, 1080), out var rebuilt2);
        var plan3 = buffer.GetOrUpdateCachedPassPlan(new Vector2I(1280, 720), out var rebuilt3);
        var plan4 = buffer.GetOrUpdateCachedPassPlan(new Vector2I(1280, 720), out var rebuilt4);

        List<int> visitedIndices = [];
        var executedCount = GodotPingPongBlurBuffer.ExecuteScheduledPasses(
            plan4,
            visitedIndices,
            static (sink, passIndex, _, _, _, _) => sink.Add(passIndex));

        Assert.Multiple(() =>
        {
            Assert.That(rebuilt1, Is.True);
            Assert.That(rebuilt2, Is.False);
            Assert.That(plan2, Is.SameAs(plan1));
            Assert.That(rebuilt3, Is.True);
            Assert.That(plan3, Is.Not.SameAs(plan1));
            Assert.That(plan3[0].StageSize, Is.EqualTo(new Vector2I(640, 360)));
            Assert.That(rebuilt4, Is.False);
            Assert.That(plan4, Is.SameAs(plan3));
            Assert.That(executedCount, Is.EqualTo(4));
            Assert.That(visitedIndices, Is.EqualTo(ExpectedFourPassIndices));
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

    /// <summary>验证多键共享同一受管资源时仅在最后一个引用移除后释放一次，且 <c>Clear</c>/<c>Dispose</c> 不产生二次释放。</summary>
    [Test]
    public void GodotVisualAssetRegistry_SharedOwnedAsset_Should_DisposeOnceOnlyAfterLastReferenceRemoved()
    {
        var disposeCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        using var registry = new GodotVisualAssetRegistry<StubAsset>(
            disposer: asset => disposeCounts[asset.Id] = disposeCounts.TryGetValue(asset.Id, out var c) ? c + 1 : 1);

        var shared = new StubAsset("shared_atlas");
        registry.Register("alias_a", shared, ownsLifetime: true);
        registry.Register("alias_b", shared, ownsLifetime: false);
        registry.Register("alias_c", shared, ownsLifetime: true);

        // 失效 alias_a 与 alias_c 后，alias_b 仍存活，不得提前释放。
        var removedA = registry.Invalidate("alias_a");
        var removedC = registry.Invalidate("alias_c");
        var disposedWhileAliased = disposeCounts.ContainsKey("shared_atlas");
        var stillReadable = registry.TryGet("alias_b", out var remaining);

        // 最后一个引用 alias_b 移除后才释放一次。
        var removedB = registry.Invalidate("alias_b");
        var countAfterLast = disposeCounts.GetValueOrDefault("shared_atlas");

        // 同一受管对象挂在多个键上后执行 Clear 与 Dispose 也仅释放一次。
        var batchShared = new StubAsset("batch_shared");
        registry.Register("k1", batchShared, ownsLifetime: true);
        registry.Register("k2", batchShared, ownsLifetime: true);
        registry.Clear();
        registry.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(removedA, Is.True);
            Assert.That(removedC, Is.True);
            Assert.That(disposedWhileAliased, Is.False);
            Assert.That(stillReadable, Is.True);
            Assert.That(remaining, Is.SameAs(shared));
            Assert.That(removedB, Is.True);
            Assert.That(countAfterLast, Is.EqualTo(1));
            Assert.That(disposeCounts.GetValueOrDefault("batch_shared"), Is.EqualTo(1));
        });
    }

    /// <summary>验证加载期间注册表并发释放时，新创建的受管资源会被安全释放并抛出 <see cref="ObjectDisposedException" /> 而绝不返回已销毁对象。</summary>
    [Test]
    public void GodotVisualAssetRegistry_DisposeDuringLoad_Should_DisposeLoadedAssetAndThrowObjectDisposed()
    {
        List<string> disposed = [];
        GodotVisualAssetRegistry<StubAsset>? registry = null;
        registry = new GodotVisualAssetRegistry<StubAsset>(
            loader: key =>
            {
                registry!.Dispose();
                return new StubAsset($"in_flight:{key}");
            },
            disposer: asset => disposed.Add(asset.Id));

        Assert.Multiple(() =>
        {
            Assert.That(() => registry.GetOrLoad("late_tex", ownsLoadedLifetime: true), Throws.TypeOf<ObjectDisposedException>());
            Assert.That(disposed, Has.Count.EqualTo(1));
            Assert.That(disposed[0], Is.EqualTo("in_flight:late_tex"));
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
            Assert.That(GodotVisualShaders.PixelGridDissolveShaderCode, Does.Contain("vec2 quantized_uv = ((grid_cell + vec2(0.5)) * block_px) / tex_dims;"));
            Assert.That(GodotVisualShaders.PixelGridDissolveShaderCode, Does.Contain("vec2 local_uv = clamp((quantized_uv - region_uv_rect.xy) / region_size, vec2(0.0), vec2(1.0));"));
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
