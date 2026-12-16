// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Choreography;

/// <summary>
///     动作演出编排的静态时序摘要，用于预览面板、打击感调参和自动化回归断言。
/// </summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ActTimingSummary
{
    /// <summary>
    ///     使用默认值初始化动作时序摘要。
    /// </summary>
    public ActTimingSummary()
    {
    }

    /// <summary>
    ///     获取所属动作编排的唯一标识键。
    /// </summary>
    public string ActId { get; init; } = string.Empty;

    /// <summary>
    ///     获取动作编排的总时长（秒）。
    /// </summary>
    public double DurationSeconds
    {
        get; init;
    }

    /// <summary>
    ///     获取动作前摇时长（秒）。
    /// </summary>
    public double WindupSeconds
    {
        get; init;
    }

    /// <summary>
    ///     获取动作后摇时长（秒）。
    /// </summary>
    public double RecoverySeconds
    {
        get; init;
    }

    /// <summary>
    ///     获取包含顿帧或震屏创伤（<c>HitstopSeconds &gt; 0d || Trauma &gt; 0f</c>）的打击节拍数量。
    /// </summary>
    public int HitCount
    {
        get; init;
    }

    /// <summary>
    ///     获取编排中登记的全部时间轴节拍数量。
    /// </summary>
    public int TotalBeatCount
    {
        get; init;
    }

    /// <summary>
    ///     获取最早一次打击节拍的触发时刻（秒）；若编排中不存在打击节拍则为 <see langword="null" />。
    /// </summary>
    public double? FirstHitSeconds
    {
        get; init;
    }

    /// <summary>
    ///     获取编排内所有节拍声明的顿帧时长累计值（秒）。
    /// </summary>
    public double TotalHitstopSeconds
    {
        get; init;
    }
}
