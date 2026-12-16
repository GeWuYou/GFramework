// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Text.Json;
using GFramework.Godot.Vfx.Portraits;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Portraits;

/// <summary>
///     验证 <see cref="PortraitRigParser" /> 与 <see cref="PortraitRigSpec" /> 的多图层解析、默认值回退以及非法输入拒绝契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PortraitRigParserTests
{
    private const string FullRigJson = """
        {
          "schemaVersion": 1,
          "canvasWidth": 1024,
          "canvasHeight": 1536,
          "loopDurationSeconds": 4.5,
          "gridCols": 14,
          "gridRows": 16,
          "layers": [
            {
              "id": "bg",
              "file": "00_bg.png",
              "kind": "background",
              "role": "backdrop",
              "opacity": 0.95,
              "zDepth": -10,
              "bounds": [0.0, 0.0, 1.0, 1.0]
            },
            {
              "id": "body",
              "texturePath": "01_body.png",
              "kind": "part",
              "role": "torso",
              "zDepth": 0,
              "bounds": { "x0": 0.15, "y0": 0.25, "x1": 0.85, "y1": 1.0 },
              "pin": { "x0": 0.5, "y0": 0.88, "x1": 0.5, "y1": 0.35, "fixedRadius": 0.06, "influenceRadius": 0.3 },
              "sway": { "mode": "rigid", "amplitude": 0.0, "periodMult": 1 },
              "motion": { "pendulumDeg": 0.8, "periodMult": 1, "phaseOffset": 0.1, "floatEnabled": true },
              "chestBounce": { "cx": 0.5, "cy": 0.54, "rx": 0.08, "ry": 0.06, "breathLift": 0.006, "jiggleAmp": 0.0015, "breathSwell": 0.0, "periodMult": 1 },
              "glint": { "strength": 0.75, "darkBoost": 0.3, "dirX": 0.8, "dirY": 0.6, "sweepStart": -0.2, "sweepSpan": 1.4, "periodMult": 2, "phaseOffset": 0.25 }
            },
            {
              "id": "cape",
              "texturePath": "02_cape.png",
              "kind": "part",
              "zDepth": 1,
              "pin": { "x0": 0.5, "y0": 0.32, "x1": 0.5, "y1": 0.92 },
              "sway": { "mode": "linear", "amplitude": 0.018, "waveFreq": 1.2, "periodMult": 1, "phaseOffset": 0.15, "directionDeg": 90.0, "irregularity": 0.2 }
            },
            {
              "id": "hair_front",
              "texturePath": "03_hair_front.png",
              "kind": "part",
              "zDepth": 3,
              "pin": { "x0": 0.5, "y0": 0.18, "x1": 0.5, "y1": 0.58 },
              "sway": { "mode": "strand_flow", "amplitude": 0.015, "waveFreq": 1.1, "periodMult": 2, "strandSpread": 1.4 },
              "parentPivot": { "x": 0.5, "y": 0.24, "pendulumDeg": 1.5, "periodMult": 1, "phaseOffset": 0.05 }
            },
            {
              "id": "ribbon",
              "texturePath": "04_ribbon.png",
              "kind": "part",
              "zDepth": 4,
              "pin": { "x0": 0.62, "y0": 0.38, "x1": 0.74, "y1": 0.84 },
              "sway": { "mode": "spline_flow", "amplitude": 0.02, "waveFreq": 1.0, "periodMult": 1, "irregularity": 0.15 }
            },
            {
              "id": "eyes_closed",
              "texturePath": "05_blink.png",
              "kind": "blink",
              "zDepth": 5,
              "blink": {
                "headLayerId": "body",
                "blinkDurationSec": 0.18,
                "blinkPhase": 0.62,
                "eyeEllipses": [
                  { "cx": 0.44, "cy": 0.28, "rx": 0.03, "ry": 0.018 },
                  { "cx": 0.56, "cy": 0.28, "rx": 0.03, "ry": 0.018 }
                ]
              }
            },
            {
              "id": "aura",
              "texturePath": "06_glow.png",
              "kind": "glow",
              "opacity": 0.85,
              "zDepth": 6,
              "pulse": { "minOpacity": 0.35, "maxOpacity": 0.95, "periodMult": 2, "phaseOffset": 0.2 }
            }
          ]
        }
        """;

    /// <summary>
    ///     验证包含全部形变模式、眨眼、局部呼吸、脉冲与扫光字段的完整多图层 JSON 可被精确解析。
    /// </summary>
    [Test]
    public void Parse_Should_ReadMultiLayerRigWithAllComponents()
    {
        var spec = PortraitRigParser.Parse(FullRigJson);

        Assert.Multiple(() =>
        {
            Assert.That(spec.SchemaVersion, Is.EqualTo(1));
            Assert.That(spec.CanvasWidth, Is.EqualTo(1024));
            Assert.That(spec.CanvasHeight, Is.EqualTo(1536));
            Assert.That(spec.LoopDurationSeconds, Is.EqualTo(4.5d));
            Assert.That(spec.GridCols, Is.EqualTo(14));
            Assert.That(spec.GridRows, Is.EqualTo(16));
            Assert.That(spec.Layers, Has.Count.EqualTo(7));

            Assert.That(spec.Layers[0].TexturePath, Is.EqualTo("00_bg.png"));
            Assert.That(spec.Layers[0].Kind, Is.EqualTo(PortraitLayerKind.Background));
            Assert.That(spec.Layers[0].Bounds, Is.EqualTo(PortraitBounds.Full));

            var body = spec.Layers[1];
            Assert.That(body.Sway?.Mode, Is.EqualTo(PortraitDeformMode.Rigid));
            Assert.That(body.Motion?.FloatEnabled, Is.True);
            Assert.That(body.ChestBounce?.BreathLift, Is.EqualTo(0.006f));
            Assert.That(body.ChestBounce?.BreathSwell, Is.EqualTo(0f));
            Assert.That(body.Glint?.Strength, Is.EqualTo(0.75f));
            Assert.That(body.Glint?.PeriodMult, Is.EqualTo(2));

            Assert.That(spec.Layers[2].Sway?.Mode, Is.EqualTo(PortraitDeformMode.Linear));
            Assert.That(spec.Layers[3].Sway?.Mode, Is.EqualTo(PortraitDeformMode.StrandFlow));
            Assert.That(spec.Layers[3].ParentPivot?.PendulumDeg, Is.EqualTo(1.5f));
            Assert.That(spec.Layers[4].Sway?.Mode, Is.EqualTo(PortraitDeformMode.SplineFlow));

            var blink = spec.Layers[5];
            Assert.That(blink.Kind, Is.EqualTo(PortraitLayerKind.Blink));
            Assert.That(blink.Blink?.HeadLayerId, Is.EqualTo("body"));
            Assert.That(blink.Blink?.EyeEllipses, Has.Count.EqualTo(2));
            Assert.That(blink.Blink?.BlinkDurationSec, Is.EqualTo(0.18f));
            Assert.That(blink.Blink?.BlinkPhase, Is.EqualTo(0.62f));

            var glow = spec.Layers[6];
            Assert.That(glow.Kind, Is.EqualTo(PortraitLayerKind.Glow));
            Assert.That(glow.Pulse?.MinOpacity, Is.EqualTo(0.35f));
            Assert.That(glow.Pulse?.MaxOpacity, Is.EqualTo(0.95f));
        });
    }

    /// <summary>
    ///     验证省略可选顶层配置与图层默认属性时自动回退至规范默认值。
    /// </summary>
    [Test]
    public void Parse_Should_ApplyDefaultValuesWhenOptionalFieldsOmitted()
    {
        const string MinimalJson = """
            {
              "layers": [
                { "id": "base" }
              ]
            }
            """;

        var spec = PortraitRigParser.Parse(MinimalJson);

        Assert.Multiple(() =>
        {
            Assert.That(spec.SchemaVersion, Is.EqualTo(PortraitRigSpec.SupportedSchemaVersion));
            Assert.That(spec.CanvasWidth, Is.EqualTo(1024));
            Assert.That(spec.CanvasHeight, Is.EqualTo(1024));
            Assert.That(spec.LoopDurationSeconds, Is.EqualTo(4.0d));
            Assert.That(spec.GridCols, Is.EqualTo(12));
            Assert.That(spec.GridRows, Is.EqualTo(12));
            Assert.That(spec.Layers, Has.Count.EqualTo(1));
            Assert.That(spec.Layers[0].Kind, Is.EqualTo(PortraitLayerKind.Part));
            Assert.That(spec.Layers[0].Opacity, Is.EqualTo(1f));
            Assert.That(spec.Layers[0].Bounds, Is.EqualTo(PortraitBounds.Full));
        });
    }

    /// <summary>
    ///     验证非法 JSON 语法、非正画布尺寸、未知形变模式、负振幅、非正周期倍率与重复图层标识均被拒绝。
    /// </summary>
    [Test]
    public void Parse_Should_RejectMalformedJsonAndInvalidParameters()
    {
        Assert.Throws<ArgumentException>(() => PortraitRigParser.Parse("   "));
        Assert.Catch<JsonException>(() => PortraitRigParser.Parse("{not-valid-json"));
        Assert.Throws<ArgumentException>(() => PortraitRigParser.Parse("[]"));
        Assert.Throws<ArgumentException>(() => PortraitRigParser.Parse("""{"schemaVersion":2,"layers":[{"id":"a"}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"canvasWidth":0,"layers":[{"id":"a"}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"canvasHeight":-128,"layers":[{"id":"a"}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"loopDurationSeconds":0,"layers":[{"id":"a"}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"gridCols":1,"layers":[{"id":"a"}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"gridRows":64,"layers":[{"id":"a"}]}"""));
        Assert.Throws<ArgumentException>(() => PortraitRigParser.Parse("""{"layers":[]}"""));
        Assert.Throws<ArgumentException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"dup"},{"id":"dup"}]}"""));
        Assert.Throws<ArgumentException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"a","kind":"unknown"}]}"""));
        Assert.Throws<ArgumentException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"a","sway":{"mode":"rubber"}}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"a","sway":{"mode":"linear","amplitude":-0.01}}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"a","sway":{"mode":"linear","amplitude":0.01,"periodMult":0}}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"a","motion":{"pendulumDeg":2.0,"periodMult":0}}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"a","pulse":{"minOpacity":0.8,"maxOpacity":0.3}}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => PortraitRigParser.Parse("""{"layers":[{"id":"a","glint":{"dirX":0,"dirY":0}}]}"""));
    }
}
