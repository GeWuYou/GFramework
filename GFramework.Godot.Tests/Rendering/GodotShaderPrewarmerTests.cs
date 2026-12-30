// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Rendering;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Rendering;

/// <summary>
///     验证 <see cref="GodotShaderPrewarmer" /> 的代次防错步进、延迟挂载决策及 <c>GpuParticles2D</c> 预热队列路由逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotShaderPrewarmerTests
{
    /// <summary>验证普通材质与粒子管线混合预热时的总数统计、类型路由与代次守卫逻辑。</summary>
    [Test]
    public void PrewarmerHelpers_Should_RouteCanvasAndParticleItemsAndGuardGenerations()
    {
        var args = new ShaderPrewarmProgressEventArgs(completed: 3, total: 5);

        Assert.Multiple(() =>
        {
            Assert.That(args.Completed, Is.EqualTo(3));
            Assert.That(args.Total, Is.EqualTo(5));

            Assert.That(GodotShaderPrewarmer.ComputeTotalPrewarmCount(2, 3), Is.EqualTo(5));
            Assert.That(GodotShaderPrewarmer.ComputeTotalPrewarmCount(-1, 2), Is.EqualTo(2));

            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(0, canvasMaterialCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.CanvasMaterial));
            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(1, canvasMaterialCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.CanvasMaterial));
            Assert.That(
                GodotShaderPrewarmer.ResolveItemKindForIndex(2, canvasMaterialCount: 2),
                Is.EqualTo(GodotShaderPrewarmer.PrewarmItemKind.GpuParticles));

            Assert.That(GodotShaderPrewarmer.ShouldProcessDeferredStep(2, 2, isRunning: true), Is.True);
            Assert.That(GodotShaderPrewarmer.ShouldProcessDeferredStep(1, 2, isRunning: true), Is.False);
            Assert.That(GodotShaderPrewarmer.ShouldProcessDeferredStep(2, 2, isRunning: false), Is.False);

            Assert.That(GodotShaderPrewarmer.ShouldScheduleQuadAttach(hasParent: false, scheduledAttachGeneration: 1, currentGeneration: 2), Is.True);
            Assert.That(GodotShaderPrewarmer.ShouldScheduleQuadAttach(hasParent: true, scheduledAttachGeneration: 1, currentGeneration: 2), Is.False);
            Assert.That(GodotShaderPrewarmer.ShouldScheduleQuadAttach(hasParent: false, scheduledAttachGeneration: 2, currentGeneration: 2), Is.False);

            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(1, 2, isValidInTree: true, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.IgnoreStale));
            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(2, 2, isValidInTree: false, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.DisposeOrphan));
            Assert.That(
                GodotShaderPrewarmer.EvaluateDeferredAttach(2, 2, isValidInTree: true, isRunning: true),
                Is.EqualTo(GodotShaderPrewarmer.DeferredAttachDecision.Attach));
        });
    }
}
