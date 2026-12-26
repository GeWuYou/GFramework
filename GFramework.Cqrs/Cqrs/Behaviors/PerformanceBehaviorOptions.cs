// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Cqrs.Cqrs.Behaviors;

/// <summary>
///     配置 <see cref="PerformanceBehavior{TRequest, TResponse}" /> 的慢请求告警阈值、启用开关与回调接收器。
/// </summary>
/// <remarks>
///     <para>默认启用监控，慢请求阈值为 <c>500 ms</c>（<see cref="DefaultWarningThreshold" />），与既有行为保持完全兼容。</para>
///     <para>通常应在组合根完成配置并作为单例注册到依赖注入容器。</para>
/// </remarks>
public sealed class PerformanceBehaviorOptions
{
    /// <summary>
    ///     默认的慢请求警告阈值（500 毫秒）。
    /// </summary>
    public static readonly TimeSpan DefaultWarningThreshold = TimeSpan.FromMilliseconds(500);

    private TimeSpan _warningThreshold = DefaultWarningThreshold;

    /// <summary>
    ///     获取或设置是否启用性能监控。
    ///     设为 <see langword="false" /> 时将完全绕过计时、日志与慢请求回调，直接调用下游委托。
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     获取或设置触发慢请求告警的耗时阈值。
    ///     当请求实际耗时大于或等于该阈值时触发警告日志与 <see cref="OnSlowRequest" /> 回调。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">赋予了小于 <see cref="TimeSpan.Zero" /> 的负值。</exception>
    public TimeSpan WarningThreshold
    {
        get => _warningThreshold;
        set
        {
            if (value < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Warning threshold must be greater than or equal to TimeSpan.Zero.");
            }

            _warningThreshold = value;
        }
    }

    /// <summary>
    ///     以毫秒为单位获取或设置 <see cref="WarningThreshold" />。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     赋予了负数、<see cref="double.NaN" />、无穷大或超出 <see cref="TimeSpan.MaxValue" /> 范围的值。
    /// </exception>
    public double WarningThresholdMilliseconds
    {
        get => _warningThreshold.TotalMilliseconds;
        set
        {
            if (double.IsNaN(value) ||
                double.IsInfinity(value) ||
                value < 0 ||
                value > TimeSpan.MaxValue.TotalMilliseconds)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Warning threshold in milliseconds must be a finite, non-negative value within TimeSpan bounds.");
            }

            _warningThreshold = TimeSpan.FromMilliseconds(value);
        }
    }

    /// <summary>
    ///     获取或设置慢请求触发时的可选自定义回调。
    ///     该回调即使在未配置日志器或 <see cref="Microsoft.Extensions.Logging.LogLevel.Warning" /> 被禁用时也会在超阈值后触发，
    ///     且回调内抛出的异常会被行为隔离以避免覆盖请求结果或原始异常。
    /// </summary>
    public Action<PerformanceBehaviorSlowRequestContext>? OnSlowRequest
    {
        get; set;
    }
}
