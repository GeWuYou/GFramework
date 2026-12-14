// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Godot.Vfx.Sprites;
using NUnit.Framework;

namespace GFramework.Godot.Vfx.Tests.Sprites;

/// <summary>
///     验证 <see cref="SpriteSheetManifestParser" />、<see cref="SpriteSheetSpec" /> 与 <see cref="SpriteFramesBuilder" /> 的解析、边界校验与空参拒绝契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SpriteSheetManifestParserTests
{
    private const string ValidJson = """
        {
          "schemaVersion": 1,
          "texturePath": "res://assets/vfx/impact_sheet.png",
          "frameWidth": 64,
          "frameHeight": 64,
          "columns": 4,
          "rows": 2,
          "pivotX": 0.5,
          "pivotY": 0.75,
          "animations": [
            { "name": "burst", "row": 0, "startColumn": 0, "frameCount": 4, "fps": 18, "loop": false },
            { "name": "linger", "row": 1, "startColumn": 1, "frameCount": 2, "fps": 10, "loop": true }
          ]
        }
        """;

    /// <summary>
    ///     验证合法的图集清单 JSON 被完整解析并保留帧尺寸、锚点与全部动画切片属性。
    /// </summary>
    [Test]
    public void Parse_Should_ReadValidManifest()
    {
        var spec = SpriteSheetManifestParser.Parse(ValidJson);

        Assert.Multiple(() =>
        {
            Assert.That(spec.SchemaVersion, Is.EqualTo(1));
            Assert.That(spec.TexturePath, Is.EqualTo("res://assets/vfx/impact_sheet.png"));
            Assert.That(spec.FrameWidth, Is.EqualTo(64));
            Assert.That(spec.FrameHeight, Is.EqualTo(64));
            Assert.That(spec.Columns, Is.EqualTo(4));
            Assert.That(spec.Rows, Is.EqualTo(2));
            Assert.That(spec.PivotX, Is.EqualTo(0.5f));
            Assert.That(spec.PivotY, Is.EqualTo(0.75f));
            Assert.That(spec.Animations, Has.Count.EqualTo(2));
            Assert.That(spec.Animations[0].Name, Is.EqualTo("burst"));
            Assert.That(spec.Animations[0].Loop, Is.False);
            Assert.That(spec.Animations[1].StartColumn, Is.EqualTo(1));
            Assert.That(spec.Animations[1].Fps, Is.EqualTo(10f));
        });
    }

    /// <summary>
    ///     验证非法或缺失的 schemaVersion、缺失必填字段、越界切片、重复动画名以及空参调用均被拒绝。
    /// </summary>
    [Test]
    public void Parse_AndBuilder_Should_RejectMalformedInputs()
    {
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":2,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","frameCount":1}]}"""));
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":"1","texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","frameCount":1}]}"""));
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","frameCount":1}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":1,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","row":0,"startColumn":1,"frameCount":2}]}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":1,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","row":0,"startColumn":1,"frameCount":2147483647}]}"""));
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":1,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","row":"1","frameCount":1}]}"""));
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":1,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","row":0.5,"frameCount":1}]}"""));
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":1,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","fps":"fast","frameCount":1}]}"""));
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":1,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"a","loop":"yes","frameCount":1}]}"""));
        Assert.Throws<ArgumentException>(() => SpriteSheetManifestParser.Parse("""{"schemaVersion":1,"texturePath":"a","frameWidth":16,"frameHeight":16,"columns":2,"rows":1,"animations":[{"name":"dup","frameCount":1},{"name":"dup","frameCount":1}]}"""));

        var valid = SpriteSheetManifestParser.Parse(ValidJson);
        Assert.Throws<ArgumentNullException>(() => SpriteFramesBuilder.Build(null!, null!));
        Assert.Throws<ArgumentNullException>(() => SpriteFramesBuilder.Build(valid, null!));
    }
}
