// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace GFramework.Testing.Simulation;

/// <summary>
///     多场景并行蒙特卡洛仿真矩阵的整体报告，支持输出 Markdown 表格与零反射 JSON 产物。
/// </summary>
/// <typeparam name="TScenario">场景定义类型。</typeparam>
/// <typeparam name="TResult">单轮仿真结果类型。</typeparam>
public sealed class SimulationMatrixReport<TScenario, TResult>
{
    /// <summary>
    ///     初始化仿真矩阵报告。
    /// </summary>
    /// <param name="cohorts">按输入场景顺序排列的各队列报告。</param>
    /// <param name="baseSeed">本次矩阵运行的基种子。</param>
    /// <param name="elapsed">总耗时。</param>
    public SimulationMatrixReport(
        IReadOnlyList<SimulationCohortReport<TScenario, TResult>> cohorts,
        ulong baseSeed,
        TimeSpan elapsed)
    {
        Cohorts = cohorts ?? throw new ArgumentNullException(nameof(cohorts));
        BaseSeed = baseSeed;
        Elapsed = elapsed;
        AllWithinWinBand = cohorts.All(static cohort => cohort.IsWithinWinBand);
    }

    /// <summary>获取各场景队列的统计报告列表。</summary>
    public IReadOnlyList<SimulationCohortReport<TScenario, TResult>> Cohorts
    {
        get;
    }

    /// <summary>获取本次矩阵执行使用的 64 位基种子。</summary>
    public ulong BaseSeed
    {
        get;
    }

    /// <summary>获取整个仿真矩阵的总耗时。</summary>
    public TimeSpan Elapsed
    {
        get;
    }

    /// <summary>获取所有场景队列是否均满足各自的胜率健康区间约束。</summary>
    public bool AllWithinWinBand
    {
        get;
    }

    /// <summary>将各队列胜率、区间状态及核心分位数格式化为 Markdown 表格摘要。</summary>
    /// <returns>Markdown 文本。</returns>
    public string ToMarkdownSummary()
    {
        var sb = new StringBuilder(512);
        sb.AppendLine("| Scenario | Runs | Win Rate | Band | Score P50 / P90 | Duration P50 / P90 |");
        sb.AppendLine("|---|---:|---:|:---:|---:|---:|");

        foreach (var cohort in Cohorts)
        {
            var status = cohort.IsWithinWinBand ? "PASS" : "FAIL";
            sb.Append("| ")
                .Append(cohort.ScenarioName)
                .Append(" | ")
                .Append(cohort.TotalRuns.ToString(CultureInfo.InvariantCulture))
                .Append(" | ")
                .Append((cohort.WinRate * 100d).ToString("F1", CultureInfo.InvariantCulture))
                .Append("% | ")
                .Append(status)
                .Append(" | ")
                .Append(cohort.ScorePercentiles.P50.ToString("F2", CultureInfo.InvariantCulture))
                .Append(" / ")
                .Append(cohort.ScorePercentiles.P90.ToString("F2", CultureInfo.InvariantCulture))
                .Append(" | ")
                .Append(cohort.DurationPercentiles.P50.ToString("F2", CultureInfo.InvariantCulture))
                .Append(" / ")
                .Append(cohort.DurationPercentiles.P90.ToString("F2", CultureInfo.InvariantCulture))
                .AppendLine(" |");
        }

        return sb.ToString();
    }

    /// <summary>将矩阵统计摘要序列化为确定性、零反射（NativeAOT 兼容）的 JSON 字符串。</summary>
    /// <param name="indented">是否输出缩进格式（默认 <see langword="true" />）。</param>
    /// <returns>JSON 字符串。</returns>
    public string ToJson(bool indented = true)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = indented }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", 1);
            writer.WriteNumber("baseSeed", BaseSeed);
            writer.WriteBoolean("allWithinWinBand", AllWithinWinBand);
            writer.WriteNumber("elapsedMs", Math.Round(Elapsed.TotalMilliseconds, 3));
            writer.WritePropertyName("cohorts");
            writer.WriteStartArray();
            foreach (var cohort in Cohorts)
            {
                WriteCohort(writer, cohort);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteCohort(Utf8JsonWriter writer, SimulationCohortReport<TScenario, TResult> cohort)
    {
        writer.WriteStartObject();
        writer.WriteString("scenario", cohort.ScenarioName);
        writer.WriteNumber("totalRuns", cohort.TotalRuns);
        writer.WriteNumber("winCount", cohort.WinCount);
        writer.WriteNumber("winRate", Math.Round(cohort.WinRate, 6));
        writer.WriteBoolean("isWithinWinBand", cohort.IsWithinWinBand);
        if (cohort.WinBand?.MinWinRate is { } minBand)
        {
            writer.WriteNumber("minWinRate", minBand);
        }

        if (cohort.WinBand?.MaxWinRate is { } maxBand)
        {
            writer.WriteNumber("maxWinRate", maxBand);
        }

        writer.WritePropertyName("score");
        WritePercentiles(writer, cohort.ScorePercentiles);
        writer.WritePropertyName("duration");
        WritePercentiles(writer, cohort.DurationPercentiles);
        writer.WriteEndObject();
    }

    private static void WritePercentiles(Utf8JsonWriter writer, PercentileSummary summary)
    {
        writer.WriteStartObject();
        writer.WriteNumber("count", summary.Count);
        writer.WriteNumber("min", summary.Min);
        writer.WriteNumber("p10", summary.P10);
        writer.WriteNumber("p25", summary.P25);
        writer.WriteNumber("p50", summary.P50);
        writer.WriteNumber("p75", summary.P75);
        writer.WriteNumber("p90", summary.P90);
        writer.WriteNumber("p95", summary.P95);
        writer.WriteNumber("p99", summary.P99);
        writer.WriteNumber("max", summary.Max);
        writer.WriteNumber("mean", summary.Mean);
        writer.WriteNumber("stdDev", summary.StandardDeviation);
        writer.WriteEndObject();
    }
}
