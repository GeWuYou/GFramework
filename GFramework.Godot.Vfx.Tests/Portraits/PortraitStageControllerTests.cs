// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using GFramework.Godot.Vfx.Portraits;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Portraits;

/// <summary>
///     验证 <see cref="PortraitStageController" /> 承载的 <see cref="GodotLayeredPortrait2D" /> 核心控制行为：
///     原子化纹理预校验、自动/手动相位步进、暂停、减少动态与静态底图模式、窗口缩放适配以及发光扫光混合模式保留。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PortraitStageControllerTests
{
    /// <summary>
    ///     验证配置替换期间若有后续图层缺失纹理，会在抛出异常的同时保留原有已提交骨架与相位。
    /// </summary>
    [Test]
    public void PrepareLayers_Should_FailBeforeMutatingExistingRigWhenTextureMissing()
    {
        var controller = new PortraitStageController();
        var originalRig = CreateRig("bg", "head");
        var originalTextures = new Dictionary<string, string>(System.StringComparer.Ordinal)
        {
            ["bg"] = "tex_bg",
            ["head"] = "tex_head",
        };

        var prepared = PortraitStageController.PrepareLayers(originalRig, originalTextures);
        controller.CommitRig(originalRig);
        controller.TryAdvance(1.0d, out _);
        var savedPhase = controller.Phase;

        var replacementRig = CreateRig("bg", "missing_layer");
        var partialTextures = new Dictionary<string, string>(System.StringComparer.Ordinal)
        {
            ["bg"] = "tex_bg_new",
        };

        Assert.Throws<KeyNotFoundException>(() => PortraitStageController.PrepareLayers(replacementRig, partialTextures));

        Assert.Multiple(() =>
        {
            Assert.That(prepared, Has.Length.EqualTo(2));
            Assert.That(controller.Rig, Is.SameAs(originalRig));
            Assert.That(controller.Phase, Is.EqualTo(savedPhase).Within(1e-9d));
        });
    }

    /// <summary>
    ///     验证正常推进、暂停冻结、无障碍减少动态以及静态底图模式下的相位与静态姿态判定分支。
    /// </summary>
    [Test]
    public void TryAdvance_Should_RespectPausedReducedMotionAndShowStaticMasterModes()
    {
        var controller = new PortraitStageController();
        Assert.That(controller.TryAdvance(0.5d, out var unconfiguredStatic), Is.False);
        Assert.That(unconfiguredStatic, Is.True);

        controller.CommitRig(CreateRig("bg"));

        Assert.That(controller.TryAdvance(1.0d, out var activeStatic), Is.True);
        Assert.That(activeStatic, Is.False);
        Assert.That(controller.Phase, Is.EqualTo(0.25d).Within(1e-9d));

        controller.Paused = true;
        Assert.That(controller.TryAdvance(1.0d, out var pausedStatic), Is.True);
        Assert.That(pausedStatic, Is.False);
        Assert.That(controller.Phase, Is.EqualTo(0.25d).Within(1e-9d));

        controller.Paused = false;
        controller.ReducedMotion = true;
        Assert.That(controller.TryAdvance(1.0d, out var reducedStatic), Is.True);
        Assert.That(reducedStatic, Is.True);
        Assert.That(controller.Phase, Is.EqualTo(0.0d));

        controller.ReducedMotion = false;
        controller.ShowStaticMaster = true;
        Assert.That(controller.TryAdvance(1.0d, out var masterStatic), Is.True);
        Assert.That(masterStatic, Is.True);
        Assert.That(controller.Phase, Is.EqualTo(0.0d));
    }

    /// <summary>
    ///     验证 <see cref="PortraitStageController.TryAdvanceIfDirty" /> 在暂停或静态位姿下跳过未变化帧，并在模式或相位变动后立即恢复提交。
    /// </summary>
    [Test]
    public void TryAdvanceIfDirty_Should_SkipUnchangedPausedOrStaticFrames()
    {
        var controller = new PortraitStageController();
        controller.CommitRig(CreateRig("bg"));
        controller.MarkPoseApplied(useStaticPose: false);

        controller.Paused = true;
        Assert.That(controller.TryAdvanceIfDirty(0.5d, out _), Is.False);

        controller.Phase = 0.5d;
        Assert.That(controller.TryAdvanceIfDirty(0.5d, out var pausedChangedStatic), Is.True);
        Assert.That(pausedChangedStatic, Is.False);
        Assert.That(controller.TryAdvanceIfDirty(0.5d, out _), Is.False);

        controller.ReducedMotion = true;
        Assert.That(controller.TryAdvanceIfDirty(0.5d, out var enteredStatic), Is.True);
        Assert.That(enteredStatic, Is.True);
        Assert.That(controller.TryAdvanceIfDirty(0.5d, out _), Is.False);

        // 静态或暂停状态下若外部修改了可变图层不透明度，也应立即触发重新渲染提交。
        controller.Rig!.Layers[0].Opacity = 0.5f;
        Assert.That(controller.TryAdvanceIfDirty(0.5d, out _), Is.True);
        Assert.That(controller.TryAdvanceIfDirty(0.5d, out _), Is.False);
    }

    /// <summary>
    ///     验证等比居中缩放变换在宽屏、竖屏与零尺寸控件下均正确计算缩放比与居中偏移。
    /// </summary>
    [Test]
    public void ComputeStageFitTransform_Should_LetterboxAndHandleZeroSize()
    {
        var wide = PortraitStageController.ComputeStageFitTransform(400f, 200f, 256, 256);
        var tall = PortraitStageController.ComputeStageFitTransform(200f, 400f, 256, 256);
        var zero = PortraitStageController.ComputeStageFitTransform(0f, 200f, 256, 256);

        Assert.Multiple(() =>
        {
            Assert.That(wide.Scale, Is.EqualTo(200f / 256f).Within(1e-5f));
            Assert.That(wide.OffsetX, Is.EqualTo(100f).Within(1e-4f));
            Assert.That(wide.OffsetY, Is.EqualTo(0f).Within(1e-4f));

            Assert.That(tall.Scale, Is.EqualTo(200f / 256f).Within(1e-5f));
            Assert.That(tall.OffsetX, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(tall.OffsetY, Is.EqualTo(100f).Within(1e-4f));

            Assert.That(zero.Scale, Is.EqualTo(1f));
            Assert.That(zero.OffsetX, Is.EqualTo(0f));
            Assert.That(zero.OffsetY, Is.EqualTo(0f));
        });
    }

    /// <summary>
    ///     验证 <see cref="PortraitLayerKind.Glow" /> 同时配置 <see cref="PortraitGlintSpec" /> 时保留加法混合模式，
    ///     并在预解析阶段正确绑定眨眼层的头部有效形变规范与深度排序。
    /// </summary>
    [Test]
    public void PrepareLayers_Should_PreserveAdditiveGlowWithGlintAndResolveBlinkHead()
    {
        var rig = new PortraitRigSpec
        {
            CanvasWidth = 512,
            CanvasHeight = 512,
            LoopDurationSeconds = 4.0d,
            Layers =
            [
                new PortraitLayerSpec
                {
                    Id = "blink",
                    Kind = PortraitLayerKind.Blink,
                    ZDepth = 30f,
                    Blink = new PortraitBlinkSpec { HeadLayerId = "head" },
                },
                new PortraitLayerSpec
                {
                    Id = "glow_glint",
                    Kind = PortraitLayerKind.Glow,
                    ZDepth = 20f,
                    Glint = new PortraitGlintSpec { Strength = 0.5f },
                },
                new PortraitLayerSpec
                {
                    Id = "head",
                    Kind = PortraitLayerKind.Part,
                    ZDepth = 10f,
                    Pin = new PortraitPinSpec(0.5f, 0.6f, 0.5f, 0.2f),
                    Motion = new PortraitMotionSpec { PendulumDeg = 2.5f },
                },
            ],
        };
        var textures = new Dictionary<string, string>(System.StringComparer.Ordinal)
        {
            ["head"] = "t_head",
            ["glow_glint"] = "t_glow",
            ["blink"] = "t_blink",
        };

        var prepared = PortraitStageController.PrepareLayers(rig, textures);

        Assert.Multiple(() =>
        {
            Assert.That(prepared[0].Spec.Id, Is.EqualTo("head"));
            Assert.That(prepared[0].MaterialKind, Is.EqualTo(PortraitStageController.LayerMaterialKind.Default));
            Assert.That(prepared[1].Spec.Id, Is.EqualTo("glow_glint"));
            Assert.That(prepared[1].MaterialKind, Is.EqualTo(PortraitStageController.LayerMaterialKind.GlintAdditive));
            Assert.That(prepared[2].Spec.Id, Is.EqualTo("blink"));
            Assert.That(prepared[2].DeformSpec.Motion?.PendulumDeg, Is.EqualTo(2.5f));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotLayeredPortrait2D.ValidateMainThreadAccess" /> 在所属主线程通过，并在跨线程调用时抛出 <see cref="System.InvalidOperationException" />。
    /// </summary>
    [Test]
    public void GodotLayeredPortrait2D_ValidateMainThreadAccess_ShouldRejectOffThreadAccess()
    {
        Assert.DoesNotThrow(() => GodotLayeredPortrait2D.ValidateMainThreadAccess(ownerThreadId: 7, currentThreadId: 7));
        Assert.Throws<System.InvalidOperationException>(() => GodotLayeredPortrait2D.ValidateMainThreadAccess(ownerThreadId: 7, currentThreadId: 8));
    }

    private static PortraitRigSpec CreateRig(params string[] layerIds)
    {
        var layers = new PortraitLayerSpec[layerIds.Length];
        for (var i = 0; i < layerIds.Length; i++)
        {
            layers[i] = new PortraitLayerSpec { Id = layerIds[i], ZDepth = i * 10f };
        }

        return new PortraitRigSpec
        {
            CanvasWidth = 256,
            CanvasHeight = 256,
            LoopDurationSeconds = 4.0d,
            Layers = layers,
        };
    }
}
