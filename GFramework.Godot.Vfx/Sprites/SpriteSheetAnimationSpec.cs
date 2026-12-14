// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Vfx.Sprites;

/// <summary>
///     精灵图集单条动画切片描述，用于声明图集行号、起始列、帧数、帧率与循环策略。
/// </summary>
public sealed class SpriteSheetAnimationSpec
{
    /// <summary>
    ///     获取或设置动画名称（例如 <c>"idle"</c>、<c>"attack"</c>）。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     获取或设置动画在图集网格中的零基行号。
    /// </summary>
    public int Row
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置动画在当前行中的零基起始列号。
    /// </summary>
    public int StartColumn
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置当前动画包含的连续帧数（必须为正数）。
    /// </summary>
    public int FrameCount { get; set; } = 1;

    /// <summary>
    ///     获取或设置动画播放帧率（FPS，必须为有限正数）。
    /// </summary>
    public float Fps { get; set; } = 12f;

    /// <summary>
    ///     获取或设置动画是否循环播放。
    /// </summary>
    public bool Loop { get; set; } = true;

    /// <summary>
    ///     校验单条动画切片配置是否在图集网格范围内且参数合法。
    /// </summary>
    /// <param name="columns">图集总列数。</param>
    /// <param name="rows">图集总行数。</param>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException">动画名称空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">行号、列号、帧数或帧率越界时抛出。</exception>
    public void Validate(int columns, int rows, string paramName = "animation")
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new ArgumentException("Sprite sheet animation name cannot be null or whitespace.", paramName);
        }

        if (Row < 0 || Row >= rows)
        {
            throw new ArgumentOutOfRangeException(paramName, Row, "Animation row is outside the sprite sheet row range.");
        }

        if (StartColumn < 0 || StartColumn >= columns)
        {
            throw new ArgumentOutOfRangeException(paramName, StartColumn, "Animation startColumn is outside the sprite sheet column range.");
        }

        if (FrameCount <= 0 || StartColumn + FrameCount > columns)
        {
            throw new ArgumentOutOfRangeException(paramName, FrameCount, "Animation frameCount exceeds the remaining columns in its row.");
        }

        if (!float.IsFinite(Fps) || Fps <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, Fps, "Animation fps must be a finite positive number.");
        }
    }
}
