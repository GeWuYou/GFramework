// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Testing.Simulation;

/// <summary>
///     描述单个仿真场景的可选胜率健康区间（Win-Band）与展示名称配置。
/// </summary>
/// <param name="MinWinRate">允许的最低胜率（<c>[0, 1]</c>）；为空表示不限制下界。</param>
/// <param name="MaxWinRate">允许的最高胜率（<c>[0, 1]</c>）；为空表示不限制上界。</param>
public sealed record SimulationWinBand(double? MinWinRate = null, double? MaxWinRate = null)
{
    /// <summary>校验区间上下界的合法性。</summary>
    /// <exception cref="InvalidOperationException">上下界超出 <c>[0, 1]</c>、非有限或下界大于上界时抛出。</exception>
    public void Validate()
    {
        if (MinWinRate is { } min && (!double.IsFinite(min) || min < 0d || min > 1d))
        {
            throw new InvalidOperationException("MinWinRate must be in [0, 1].");
        }

        if (MaxWinRate is { } max && (!double.IsFinite(max) || max < 0d || max > 1d))
        {
            throw new InvalidOperationException("MaxWinRate must be in [0, 1].");
        }

        if (MinWinRate.HasValue && MaxWinRate.HasValue && MinWinRate.Value > MaxWinRate.Value)
        {
            throw new InvalidOperationException("MinWinRate cannot exceed MaxWinRate.");
        }
    }

    /// <summary>判断给定胜率是否落在本区间内。</summary>
    /// <param name="winRate">待检胜率。</param>
    /// <returns>落入区间返回 <see langword="true" />。</returns>
    public bool Contains(double winRate)
    {
        if (!double.IsFinite(winRate))
        {
            return false;
        }

        if (MinWinRate is { } min && winRate < min)
        {
            return false;
        }

        if (MaxWinRate is { } max && winRate > max)
        {
            return false;
        }

        return true;
    }
}
