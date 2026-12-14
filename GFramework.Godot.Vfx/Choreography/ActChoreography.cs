// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     纯托管动作演出编排定义：以单调递增的时间节拍描述一次技能、打击或演出序列的视听触发点。
/// </summary>
public sealed class ActChoreography
{
    /// <summary>
    ///     获取或设置编排唯一标识键。
    /// </summary>
    public string ActId { get; set; } = string.Empty;

    /// <summary>
    ///     获取或设置编排总时长（秒，必须为有限正数）。
    /// </summary>
    public double DurationSeconds { get; set; } = 0.5d;

    /// <summary>
    ///     获取或设置该编排包含的打击节拍列表。
    /// </summary>
    public IReadOnlyList<ActHitBeat> Beats { get; set; } = Array.Empty<ActHitBeat>();

    /// <summary>
    ///     校验编排标识、总时长以及全部节拍时刻与参数的合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException">标识空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">总时长、节拍时刻、顿帧或创伤参数越界时抛出。</exception>
    public void Validate(string paramName = "choreography")
    {
        if (string.IsNullOrWhiteSpace(ActId))
        {
            throw new ArgumentException("Act choreography ActId cannot be null or whitespace.", paramName);
        }

        if (!double.IsFinite(DurationSeconds) || DurationSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(paramName, DurationSeconds, "DurationSeconds must be a finite positive number.");
        }

        if (Beats is null)
        {
            throw new ArgumentNullException(paramName, "Beats cannot be null.");
        }

        foreach (var beat in Beats)
        {
            if (!double.IsFinite(beat.TimeSeconds) || beat.TimeSeconds < 0d || beat.TimeSeconds > DurationSeconds)
            {
                throw new ArgumentOutOfRangeException(paramName, beat.TimeSeconds, "Beat TimeSeconds must be within [0, DurationSeconds].");
            }

            if (!double.IsFinite(beat.HitstopSeconds) || beat.HitstopSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(paramName, beat.HitstopSeconds, "Beat HitstopSeconds must be finite and non-negative.");
            }

            if (!float.IsFinite(beat.Trauma) || beat.Trauma < 0f || beat.Trauma > 1f)
            {
                throw new ArgumentOutOfRangeException(paramName, beat.Trauma, "Beat Trauma must be within [0, 1].");
            }
        }
    }
}
