// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Godot.Vfx.Pooling;
using GFramework.Godot.Vfx.Shaders;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Pooling;

/// <summary>
///     验证 <see cref="VfxBudgetPool" /> 的并发上限、高密限流、优先级抢占、过期回收以及内置着色器源码契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VfxBudgetPoolTests
{
    /// <summary>
    ///     验证限流冷却随拥挤度拉长、同类并发上限复用最旧槽位以及拒绝结果返回 <c>SlotIndex = -1</c>。
    /// </summary>
    [Test]
    public void TryAcquire_Should_EnforceCooldownDensityAndSameEffectConcurrency()
    {
        var pool = new VfxBudgetPool(maxActiveSlots: 4);
        pool.RegisterPolicy(new VfxEffectPolicy
        {
            EffectId = "spark",
            MaxConcurrent = 2,
            MinIntervalMsec = 50UL,
            MaxDensityAddedIntervalMsec = 100UL,
            DefaultDurationSeconds = 0.5f,
        });

        var first = pool.TryAcquire(new VfxSpawnRequest("spark"), nowMsec: 100UL, density: 1f);
        var throttled = pool.TryAcquire(new VfxSpawnRequest("spark"), nowMsec: 200UL, density: 1f);
        var second = pool.TryAcquire(new VfxSpawnRequest("spark"), nowMsec: 260UL, density: 1f);
        var recycledOldest = pool.TryAcquire(new VfxSpawnRequest("spark"), nowMsec: 420UL, density: 1f);

        Assert.Multiple(() =>
        {
            Assert.That(first.Admitted, Is.True);
            Assert.That(throttled.Admitted, Is.False);
            Assert.That(throttled.SlotIndex, Is.EqualTo(-1));
            Assert.That(second.Admitted, Is.True);
            Assert.That(second.SlotIndex, Is.Not.EqualTo(first.SlotIndex));
            Assert.That(recycledOldest.Admitted, Is.True);
            Assert.That(recycledOldest.Preempted, Is.True);
            Assert.That(recycledOldest.SlotIndex, Is.EqualTo(first.SlotIndex));
            Assert.That(pool.ActiveCount, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     验证全局满载时高优先级特效可抢占低优先级槽位，而低优先级特效不能抢占高优先级槽位。
    /// </summary>
    [Test]
    public void TryAcquire_Should_HonorPriorityPreemptionAndSaturatingExpiry()
    {
        var pool = new VfxBudgetPool(maxActiveSlots: 2);
        pool.RegisterPolicy(new VfxEffectPolicy { EffectId = "low", Priority = 1, MinIntervalMsec = 0UL, MaxDensityAddedIntervalMsec = 0UL });
        pool.RegisterPolicy(new VfxEffectPolicy { EffectId = "boss", Priority = 5, MinIntervalMsec = 0UL, MaxDensityAddedIntervalMsec = 0UL });

        var a = pool.TryAcquire(new VfxSpawnRequest("low"), nowMsec: 10UL);
        var b = pool.TryAcquire(new VfxSpawnRequest("boss"), nowMsec: 20UL);
        var bossPreempt = pool.TryAcquire(new VfxSpawnRequest("boss"), nowMsec: 30UL);
        var lowRejected = pool.TryAcquire(new VfxSpawnRequest("low"), nowMsec: 40UL);

        Assert.Multiple(() =>
        {
            Assert.That(a.Admitted, Is.True);
            Assert.That(b.Admitted, Is.True);
            Assert.That(bossPreempt.Admitted, Is.True);
            Assert.That(bossPreempt.Preempted, Is.True);
            Assert.That(bossPreempt.SlotIndex, Is.EqualTo(a.SlotIndex));
            Assert.That(lowRejected.Admitted, Is.False);
            Assert.That(lowRejected.SlotIndex, Is.EqualTo(-1));
        });

        var expired = pool.ExpireAt(1000UL);
        Assert.That(expired, Has.Length.EqualTo(2));
        Assert.That(pool.ActiveCount, Is.EqualTo(0));

        var maxTimestamp = pool.TryAcquire(new VfxSpawnRequest("boss"), nowMsec: ulong.MaxValue - 10UL);
        Assert.That(maxTimestamp.Admitted, Is.True);

        // 验证零分配 Span<int> 过期回收重载。
        pool.Reset();
        var s0 = pool.TryAcquire(new VfxSpawnRequest("low"), nowMsec: 10UL);
        var s1 = pool.TryAcquire(new VfxSpawnRequest("boss"), nowMsec: 20UL);
        Span<int> scratch = stackalloc int[2];
        var expiredCount = pool.ExpireAt(1000UL, scratch);
        Assert.Multiple(() =>
        {
            Assert.That(s0.Admitted && s1.Admitted, Is.True);
            Assert.That(expiredCount, Is.EqualTo(2));
            Assert.That(pool.ActiveCount, Is.Zero);
        });
    }

    /// <summary>
    ///     验证策略快照隔离、同类上限下调拒绝超限续命、同类优先级保护以及失败回滚恢复槽位与冷却记录。
    /// </summary>
    [Test]
    public void VfxBudgetPool_Should_IsolatePolicySnapshotsProtectPriorityAndRollbackAtomically()
    {
        var pool = new VfxBudgetPool(maxActiveSlots: 4);
        var mutablePolicy = new VfxEffectPolicy
        {
            EffectId = "burst",
            MaxConcurrent = 3,
            MinIntervalMsec = 0UL,
            MaxDensityAddedIntervalMsec = 0UL,
            Priority = 1,
            DefaultDurationSeconds = 1.0f,
        };
        pool.RegisterPolicy(mutablePolicy);
        mutablePolicy.DefaultDurationSeconds = float.NaN;

        var a = pool.TryAcquire(new VfxSpawnRequest("burst", PriorityOverride: 5), nowMsec: 10UL);
        var b = pool.TryAcquire(new VfxSpawnRequest("burst", PriorityOverride: 5), nowMsec: 20UL);
        var c = pool.TryAcquire(new VfxSpawnRequest("burst", PriorityOverride: 5), nowMsec: 30UL);
        Assert.That(a.EffectiveDurationSeconds, Is.EqualTo(1.0f));
        Assert.That(a.Admitted && b.Admitted && c.Admitted, Is.True);

        pool.RegisterPolicy(new VfxEffectPolicy
        {
            EffectId = "burst",
            MaxConcurrent = 1,
            MinIntervalMsec = 0UL,
            MaxDensityAddedIntervalMsec = 0UL,
            Priority = 1,
            DefaultDurationSeconds = 1.0f,
        });
        var overCapRejected = pool.TryAcquire(new VfxSpawnRequest("burst", PriorityOverride: 10), nowMsec: 40UL);
        Assert.That(overCapRejected.Admitted, Is.False);

        pool.Reset();
        var high = pool.TryAcquire(new VfxSpawnRequest("burst", PriorityOverride: 5), nowMsec: 100UL);
        var lowSameRejected = pool.TryAcquire(new VfxSpawnRequest("burst", PriorityOverride: 1), nowMsec: 110UL);
        Assert.Multiple(() =>
        {
            Assert.That(high.Admitted, Is.True);
            Assert.That(lowSameRejected.Admitted, Is.False);
        });

        pool.Reset();
        pool.RegisterPolicy(new VfxEffectPolicy
        {
            EffectId = "cd",
            MaxConcurrent = 1,
            MinIntervalMsec = 500UL,
            MaxDensityAddedIntervalMsec = 0UL,
            DefaultDurationSeconds = 1.0f,
        });
        var req = new VfxSpawnRequest("cd");
        var began = pool.TryBeginAcquire(in req, nowMsec: 1000UL, density: 0f, reducedMotion: false, out _, out var rollback);
        Assert.That(began, Is.True);
        pool.RollbackAcquire(in rollback);
        var retry = pool.TryAcquire(in req, nowMsec: 1010UL);
        Assert.Multiple(() =>
        {
            Assert.That(retry.Admitted, Is.True);
            Assert.That(pool.ActiveCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证内置 <c>gl_compatibility</c> 2D 着色器源码声明了预期的渲染模式、调制传递与递增 smoothstep 契约。
    /// </summary>
    [Test]
    public void VisualShaders_Should_ExposeExpectedGlCompatibilityContracts()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotVisualShaders.EntityTintRimFlashShaderCode, Does.Contain("shader_type canvas_item;"));
            Assert.That(GodotVisualShaders.EntityTintRimFlashShaderCode, Does.Contain("varying vec4 v_modulate;"));
            Assert.That(GodotVisualShaders.EntityTintRimFlashShaderCode, Does.Not.Contain("texture(TEXTURE, UV) * COLOR"));
            Assert.That(GodotVisualShaders.EntityTintRimFlashShaderCode, Does.Contain("uniform float flash_amount"));
            Assert.That(GodotVisualShaders.EntityTintRimFlashShaderCode, Does.Contain("uniform float rim_strength"));
            Assert.That(GodotVisualShaders.DualLayerAdditiveGlowShaderCode, Does.Contain("render_mode blend_add, unshaded;"));
            Assert.That(GodotVisualShaders.DualLayerAdditiveGlowShaderCode, Does.Contain("1.0 - smoothstep(0.0, core_radius * 2.0, dist)"));
            Assert.That(GodotVisualShaders.PaletteMaskSwapShaderCode, Does.Contain("varying vec4 v_modulate;"));
            Assert.That(GodotVisualShaders.PaletteMaskSwapShaderCode, Does.Contain("uniform vec4 primary_color"));
        });
    }
}
