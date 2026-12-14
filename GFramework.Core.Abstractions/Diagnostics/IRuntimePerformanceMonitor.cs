// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     通用的运行时帧性能监控与看门狗告警契约。
/// </summary>
public interface IRuntimePerformanceMonitor
{
    /// <summary>
    ///     当性能看门狗触发告警时触发。
    /// </summary>
    event EventHandler<PerformanceAlertEventArgs>? AlertRaised;

    /// <summary>
    ///     获取当前监控是否处于启用状态（无分配热路径只读访问）。
    /// </summary>
    bool IsEnabled
    {
        get;
    }

    /// <summary>
    ///     获取当前生效的配置快照。
    /// </summary>
    RuntimePerformanceOptions Options
    {
        get;
    }

    /// <summary>
    ///     获取当前是否处于任意抑制源生效状态（如场景切换或窗口失焦）。
    /// </summary>
    bool IsSuppressed
    {
        get;
    }

    /// <summary>
    ///     获取当前是否应执行细分阶段计时采样。
    /// </summary>
    bool IsDetailedScopeSamplingActive
    {
        get;
    }

    /// <summary>
    ///     热更新运行时监控开关与阈值。
    /// </summary>
    /// <param name="configure">配置修改回调。</param>
    void Configure(Action<RuntimePerformanceOptions> configure);

    /// <summary>
    ///     开启一个零稳态分配的阶段计时作用域。
    /// </summary>
    /// <param name="scopeName">阶段标识名。</param>
    /// <returns>作用域结束时自动提交耗时的令牌。</returns>
    PerformanceScopeToken BeginScope(string scopeName);

    /// <summary>
    ///     结束由 <see cref="BeginScope(string)" /> 开启的阶段计时作用域并提交耗时。
    /// </summary>
    /// <param name="scopeName">阶段标识名。</param>
    /// <param name="startTimestamp">作用域开始时记录的高精度计时器刻度。</param>
    void EndScope(string scopeName, long startTimestamp);

    /// <summary>
    ///     直接提交某阶段在高精度计时器下的耗时刻度差。
    /// </summary>
    /// <param name="scopeName">阶段标识名。</param>
    /// <param name="elapsedTimestampTicks">高精度计时器刻度差。</param>
    void RecordScope(string scopeName, long elapsedTimestampTicks);

    /// <summary>
    ///     提交一帧的持续时长（秒），更新滚动统计、提交当帧阶段数据并评估告警规则。
    /// </summary>
    /// <param name="frameDeltaSeconds">帧耗时（秒）。</param>
    void RecordFrame(double frameDeltaSeconds);

    /// <summary>
    ///     更新或注册一个数值型运行时诊断指标（键首次注册后稳态零分配）。
    /// </summary>
    /// <param name="key">指标键名。</param>
    /// <param name="value">当前指标值。</param>
    void SetGauge(string key, double value);

    /// <summary>
    ///     压入一个告警抑制原因，期间跳过告警评估。
    /// </summary>
    /// <param name="reason">抑制来源标识。</param>
    void Suppress(string reason);

    /// <summary>
    ///     移除指定抑制原因；全部抑制解除后附加宽限帧以过滤恢复首帧跳变。
    /// </summary>
    /// <param name="reason">抑制来源标识。</param>
    void Resume(string reason);

    /// <summary>
    ///     采集当前滚动统计、细分阶段、指标与近期告警的不可变快照。
    /// </summary>
    /// <returns>不可变性能快照。</returns>
    RuntimePerformanceSnapshot CaptureSnapshot();

    /// <summary>
    ///     清空滚动窗口、阶段累计数据与告警历史。
    /// </summary>
    void Reset();
}
