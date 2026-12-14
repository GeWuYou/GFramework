// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common.Feedback;

/// <summary>
///     配置 <see cref="FeedbackDensityGovernor" /> 的实体数量阈值、事件速率阈值、统计滑动窗口与非对称平滑时长。
/// </summary>
public sealed class FeedbackDensityOptions
{
    /// <summary>
    ///     获取或设置稀疏实体数量下限；不高于该值时实体负载贡献为 <c>0</c>。默认 <c>6</c>。
    /// </summary>
    public int SparseEntityThreshold { get; init; } = 6;

    /// <summary>
    ///     获取或设置高密实体数量上限；达到或超过该值时实体负载贡献为 <c>1</c>。默认 <c>24</c>。
    /// </summary>
    public int DenseEntityThreshold { get; init; } = 24;

    /// <summary>
    ///     获取或设置稀疏事件速率下限（窗口内事件数）；不高于该值时事件负载贡献为 <c>0</c>。默认 <c>12</c>。
    /// </summary>
    public int SparseEventsPerWindow { get; init; } = 12;

    /// <summary>
    ///     获取或设置高密事件速率上限（窗口内事件数）；达到或超过该值时事件负载贡献为 <c>1</c>。默认 <c>60</c>。
    /// </summary>
    public int DenseEventsPerWindow { get; init; } = 60;

    /// <summary>
    ///     获取或设置密度上升至满载所需的平滑时长（秒），默认 <c>0.30f</c>（快速响应突发高载）。
    /// </summary>
    public float RiseSeconds { get; init; } = 0.30f;

    /// <summary>
    ///     获取或设置密度回落至稀疏所需的平滑时长（秒），默认 <c>1.50f</c>（缓慢恢复避免闪烁抖动）。
    /// </summary>
    public float FallSeconds { get; init; } = 1.50f;

    /// <summary>
    ///     获取或设置滑动统计事件速率的窗口时长（秒），默认 <c>1.0</c>。
    /// </summary>
    public double WindowSeconds { get; init; } = 1.0;

    /// <summary>
    ///     校验配置参数的合法性；当任一阈值或时长非法时抛出异常。
    /// </summary>
    /// <param name="paramName">异常中报告的参数名称。</param>
    /// <exception cref="ArgumentOutOfRangeException">任一阈值、窗口或平滑时长非法时抛出。</exception>
    public void Validate(string paramName = "options")
    {
        if (SparseEntityThreshold < 0)
        {
            throw new ArgumentOutOfRangeException(paramName, "SparseEntityThreshold must be non-negative.");
        }

        if (DenseEntityThreshold <= SparseEntityThreshold)
        {
            throw new ArgumentOutOfRangeException(paramName, "DenseEntityThreshold must exceed SparseEntityThreshold.");
        }

        if (SparseEventsPerWindow < 0)
        {
            throw new ArgumentOutOfRangeException(paramName, "SparseEventsPerWindow must be non-negative.");
        }

        if (DenseEventsPerWindow <= SparseEventsPerWindow)
        {
            throw new ArgumentOutOfRangeException(paramName, "DenseEventsPerWindow must exceed SparseEventsPerWindow.");
        }

        if (!float.IsFinite(RiseSeconds) || RiseSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "RiseSeconds must be a finite positive number.");
        }

        if (!float.IsFinite(FallSeconds) || FallSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(paramName, "FallSeconds must be a finite positive number.");
        }

        if (!double.IsFinite(WindowSeconds) || WindowSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(paramName, "WindowSeconds must be a finite positive number.");
        }
    }
}
