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
    ///     获取或设置前摇时长（秒，必须为有限非负数，且与后摇时长之和不超过 <see cref="DurationSeconds" />）。
    /// </summary>
    public double WindupSeconds
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置后摇时长（秒，必须为有限非负数，且与前摇时长之和不超过 <see cref="DurationSeconds" />）。
    /// </summary>
    public double RecoverySeconds
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置该编排包含的打击节拍列表。
    /// </summary>
    public IReadOnlyList<ActHitBeat> Beats { get; set; } = [];

    /// <summary>
    ///     校验编排标识、总时长、前后摇窗口以及全部节拍时刻与参数的合法性。
    /// </summary>
    /// <param name="paramName">外部参数名称。</param>
    /// <exception cref="ArgumentException">标识空白时抛出。</exception>
    /// <exception cref="ArgumentNullException">节拍集合为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">总时长、前后摇时长、节拍时刻、顿帧或创伤参数越界时抛出。</exception>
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

        if (!double.IsFinite(WindupSeconds) || WindupSeconds < 0d)
        {
            throw new ArgumentOutOfRangeException(paramName, WindupSeconds, "WindupSeconds must be finite and non-negative.");
        }

        if (!double.IsFinite(RecoverySeconds) || RecoverySeconds < 0d)
        {
            throw new ArgumentOutOfRangeException(paramName, RecoverySeconds, "RecoverySeconds must be finite and non-negative.");
        }

        if (WindupSeconds + RecoverySeconds > DurationSeconds + 1e-9d)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                WindupSeconds + RecoverySeconds,
                "WindupSeconds + RecoverySeconds cannot exceed DurationSeconds.");
        }

        if (Beats is null)
        {
            throw new ArgumentNullException(paramName, "Beats cannot be null.");
        }

        foreach (var beat in Beats)
        {
            ValidateBeat(in beat, paramName);
        }
    }

    /// <summary>
    ///     校验当前编排并生成静态时序摘要；其中 <see cref="ActTimingSummary.HitCount" /> 统计满足
    ///     <c>HitstopSeconds &gt; 0d || Trauma &gt; 0f</c> 的打击节拍数，<see cref="ActTimingSummary.TotalBeatCount" /> 统计全部节拍数。
    /// </summary>
    /// <returns>反映总时长、前后摇、命中节拍与总顿帧时长的 <see cref="ActTimingSummary" />。</returns>
    /// <exception cref="ArgumentException">编排标识空白时抛出。</exception>
    /// <exception cref="ArgumentNullException">节拍集合为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">编排时长、前后摇或任一节拍参数非法时抛出。</exception>
    public ActTimingSummary GetTimingSummary()
    {
        Validate();

        var hitCount = 0;
        double? firstHitSeconds = null;
        var totalHitstopSeconds = 0d;

        foreach (var beat in Beats)
        {
            totalHitstopSeconds += beat.HitstopSeconds;
            if (beat.HitstopSeconds > 0d || beat.Trauma > 0f)
            {
                hitCount++;
                if (!firstHitSeconds.HasValue || beat.TimeSeconds < firstHitSeconds.Value)
                {
                    firstHitSeconds = beat.TimeSeconds;
                }
            }
        }

        return new ActTimingSummary
        {
            ActId = ActId,
            DurationSeconds = DurationSeconds,
            WindupSeconds = WindupSeconds,
            RecoverySeconds = RecoverySeconds,
            HitCount = hitCount,
            TotalBeatCount = Beats.Count,
            FirstHitSeconds = firstHitSeconds,
            TotalHitstopSeconds = totalHitstopSeconds,
        };
    }

    private void ValidateBeat(in ActHitBeat beat, string paramName)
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
