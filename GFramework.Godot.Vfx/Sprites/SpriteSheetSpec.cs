// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;

namespace GFramework.Godot.Vfx.Sprites;

/// <summary>
///     纯托管精灵图集网格与动画清单规范，定义纹理路径、单帧尺寸、行列网格、锚点与全部动画切片。
/// </summary>
public sealed class SpriteSheetSpec
{
    /// <summary>
    ///     当前支持的精灵图集清单 schema 版本号。
    /// </summary>
    public const int SupportedSchemaVersion = 1;

    /// <summary>
    ///     获取或设置清单 schema 版本号（固定为 <see cref="SupportedSchemaVersion" />）。
    /// </summary>
    public int SchemaVersion { get; set; } = SupportedSchemaVersion;

    /// <summary>
    ///     获取或设置图集纹理资源路径（例如 <c>"res://assets/vfx/impact_sheet.png"</c>）。
    /// </summary>
    public string TexturePath { get; set; } = string.Empty;

    /// <summary>
    ///     获取或设置单帧宽度（像素，必须为正数）。
    /// </summary>
    public int FrameWidth
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置单帧高度（像素，必须为正数）。
    /// </summary>
    public int FrameHeight
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置图集网格总列数（必须为正数）。
    /// </summary>
    public int Columns
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置图集网格总行数（必须为正数）。
    /// </summary>
    public int Rows
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置归一化水平锚点（通常为 <c>0.5f</c> 居中）。
    /// </summary>
    public float PivotX { get; set; } = 0.5f;

    /// <summary>
    ///     获取或设置归一化垂直锚点（通常为 <c>0.5f</c> 居中或 <c>1.0f</c> 脚底对齐）。
    /// </summary>
    public float PivotY { get; set; } = 0.5f;

    /// <summary>
    ///     获取或设置该图集声明的动画切片列表。
    /// </summary>
    public IReadOnlyList<SpriteSheetAnimationSpec> Animations { get; set; } = [];

    /// <summary>
    ///     校验图集规范与所有动画切片的完整性与边界合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException">版本不支持、路径缺失、动画列表为空或动画名重复时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">帧尺寸、行列数或锚点非法时抛出。</exception>
    public void Validate(string paramName = "spec")
    {
        if (SchemaVersion != SupportedSchemaVersion)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Unsupported sprite sheet schemaVersion: {SchemaVersion}."),
                paramName);
        }

        if (string.IsNullOrWhiteSpace(TexturePath))
        {
            throw new ArgumentException("Sprite sheet texturePath cannot be null or whitespace.", paramName);
        }

        if (FrameWidth <= 0 || FrameHeight <= 0 || Columns <= 0 || Rows <= 0)
        {
            throw new ArgumentOutOfRangeException(paramName, "FrameWidth, FrameHeight, Columns, and Rows must all be positive.");
        }

        if (!float.IsFinite(PivotX) || !float.IsFinite(PivotY))
        {
            throw new ArgumentOutOfRangeException(paramName, "PivotX and PivotY must be finite numbers.");
        }

        if (Animations is null || Animations.Count == 0)
        {
            throw new ArgumentException("Sprite sheet must declare at least one animation.", paramName);
        }

        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var animation in Animations)
        {
            if (animation is null)
            {
                throw new ArgumentException("Sprite sheet animations cannot contain null entries.", paramName);
            }

            animation.Validate(Columns, Rows, paramName);
            if (!seenNames.Add(animation.Name))
            {
                throw new ArgumentException($"Duplicate sprite sheet animation name: '{animation.Name}'.", paramName);
            }
        }
    }
}
