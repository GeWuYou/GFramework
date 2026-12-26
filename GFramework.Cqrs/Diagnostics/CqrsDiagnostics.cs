// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace GFramework.Cqrs.Diagnostics;

/// <summary>
///     提供 CQRS 运行时内置的零外部依赖诊断原语（<see cref="System.Diagnostics.ActivitySource" /> 与
///     <see cref="System.Diagnostics.Metrics.Meter" />）。
/// </summary>
/// <remarks>
///     <para>所有追踪与指标设施均直接基于 .NET BCL 内置类型构建，不引入第三方可观测性 NuGet 包。</para>
///     <para>宿主可通过 <see cref="ActivityListener" />、<see cref="MeterListener" /> 或任意 OpenTelemetry 导出器订阅
///     <see cref="ActivitySourceName" /> 与 <see cref="MeterName" />。</para>
/// </remarks>
public static class CqrsDiagnostics
{
    /// <summary>
    ///     CQRS 分布式追踪 <see cref="System.Diagnostics.ActivitySource" /> 的名称。
    /// </summary>
    public const string ActivitySourceName = "GFramework.Cqrs";

    /// <summary>
    ///     CQRS 运行时指标 <see cref="System.Diagnostics.Metrics.Meter" /> 的名称。
    /// </summary>
    public const string MeterName = "GFramework.Cqrs";

    /// <summary>
    ///     请求总次数计数器的指标名称。
    /// </summary>
    public const string RequestCountInstrumentName = "gframework.cqrs.requests";

    /// <summary>
    ///     请求失败或取消次数计数器的指标名称。
    /// </summary>
    public const string RequestErrorCountInstrumentName = "gframework.cqrs.request.errors";

    /// <summary>
    ///     请求处理耗时直方图的指标名称（单位：毫秒）。
    /// </summary>
    public const string RequestDurationInstrumentName = "gframework.cqrs.request.duration";

    /// <summary>
    ///     标记请求类型的追踪与指标标签键。
    /// </summary>
    public const string RequestTypeTag = "cqrs.request.type";

    /// <summary>
    ///     标记响应类型的追踪与指标标签键。
    /// </summary>
    public const string ResponseTypeTag = "cqrs.response.type";

    /// <summary>
    ///     标记请求执行结果的追踪与指标标签键。
    /// </summary>
    public const string OutcomeTag = "cqrs.outcome";

    /// <summary>
    ///     标记失败或取消时异常类型的追踪与指标标签键。
    /// </summary>
    public const string ExceptionTypeTag = "error.type";

    /// <summary>
    ///     表示请求成功完成的 <see cref="OutcomeTag" /> 标签值。
    /// </summary>
    public const string OutcomeSuccess = "success";

    /// <summary>
    ///     表示请求被取消的 <see cref="OutcomeTag" /> 标签值。
    /// </summary>
    public const string OutcomeCancelled = "cancelled";

    /// <summary>
    ///     表示请求因未处理异常失败的 <see cref="OutcomeTag" /> 标签值。
    /// </summary>
    public const string OutcomeError = "error";

    /// <summary>
    ///     获取 CQRS 请求追踪使用的共享 <see cref="System.Diagnostics.ActivitySource" />。
    /// </summary>
    public static ActivitySource ActivitySource { get; } = new(ActivitySourceName);

    /// <summary>
    ///     获取 CQRS 运行时指标使用的共享 <see cref="System.Diagnostics.Metrics.Meter" />。
    /// </summary>
    public static Meter Meter { get; } = new(MeterName);

    /// <summary>
    ///     获取记录已处理 CQRS 请求总次数的计数器。
    /// </summary>
    public static Counter<long> RequestCount
    {
        get;
    } = Meter.CreateCounter<long>(
        RequestCountInstrumentName,
        unit: "{request}",
        description: "Total number of CQRS requests handled.");

    /// <summary>
    ///     获取记录失败或取消 CQRS 请求次数的计数器。
    /// </summary>
    public static Counter<long> RequestErrorCount
    {
        get;
    } = Meter.CreateCounter<long>(
        RequestErrorCountInstrumentName,
        unit: "{error}",
        description: "Total number of CQRS requests that failed or were cancelled.");

    /// <summary>
    ///     获取记录 CQRS 请求处理耗时（毫秒）的直方图。
    /// </summary>
    public static Histogram<double> RequestDurationMilliseconds
    {
        get;
    } = Meter.CreateHistogram<double>(
        RequestDurationInstrumentName,
        unit: "ms",
        description: "Duration of CQRS request execution in milliseconds.");

    /// <summary>
    ///     获取当前是否存在任何订阅了 <see cref="ActivitySource" /> 的追踪监听器。
    /// </summary>
    public static bool HasActivityListeners => ActivitySource.HasListeners();

    /// <summary>
    ///     获取当前是否存在任何订阅了 CQRS 内置指标仪器的监听器。
    /// </summary>
    public static bool HasMetricListeners =>
        RequestCount.Enabled || RequestErrorCount.Enabled || RequestDurationMilliseconds.Enabled;
}
