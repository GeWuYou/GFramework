// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GFramework.Testing.Simulation;

/// <summary>
///     面向 <see cref="SimulationMatrixReport{TScenario, TResult}" /> 的维度聚合与平衡报告渲染工具：
///     支持按场景或单局结果维度分组统计胜率、P10/P50/P90 分位数、异常计数与自定义指标均值，
///     并输出确定性的 Markdown 表格与零反射 <see cref="Utf8JsonWriter" /> JSON 报告。
/// </summary>
public static class SimulationMatrixReportFormatter
{
    private const string UnspecifiedDimensionKey = "(unspecified)";

    /// <summary>
    ///     按场景级维度键聚合仿真矩阵报告中的所有单局结果，生成按维度键字典序排列的
    ///     <see cref="SimulationDimensionSummary" /> 列表。
    /// </summary>
    /// <typeparam name="TScenario">仿真场景定义类型。</typeparam>
    /// <typeparam name="TResult">单局仿真输出类型。</typeparam>
    /// <param name="report">由 <see cref="SimulationMatrixRunner{TScenario, TResult}" /> 生成的仿真矩阵报告。</param>
    /// <param name="dimensionKeySelector">从场景定义提取分组维度键的委托。</param>
    /// <param name="metricsExtractor">从单局结果提取胜负、得分与时长的委托。</param>
    /// <param name="anomalyPredicate">可选的异常局判定谓词（例如超时、僵局或越界）；为 <see langword="null" /> 时异常计数为 <c>0</c>。</param>
    /// <param name="customMetricExtractors">可选的自定义数值指标提取器映射（自动忽略非有限样本）。</param>
    /// <returns>按维度键 <see cref="StringComparer.Ordinal" /> 排序的聚合摘要只读列表。</returns>
    public static IReadOnlyList<SimulationDimensionSummary> GroupBy<TScenario, TResult>(
        SimulationMatrixReport<TScenario, TResult> report,
        Func<TScenario, string> dimensionKeySelector,
        Func<TResult, SimulationRunMetrics> metricsExtractor,
        Func<TResult, bool>? anomalyPredicate = null,
        IReadOnlyDictionary<string, Func<TResult, double>>? customMetricExtractors = null)
    {
        ArgumentNullException.ThrowIfNull(dimensionKeySelector);
        return GroupBy(
            report,
            (scenario, _) => dimensionKeySelector(scenario),
            metricsExtractor,
            anomalyPredicate,
            customMetricExtractors);
    }

    /// <summary>
    ///     按场景与单局结果联合维度键聚合仿真矩阵报告中的所有单局结果，生成按维度键字典序排列的
    ///     <see cref="SimulationDimensionSummary" /> 列表。
    /// </summary>
    /// <typeparam name="TScenario">仿真场景定义类型。</typeparam>
    /// <typeparam name="TResult">单局仿真输出类型。</typeparam>
    /// <param name="report">仿真矩阵报告。</param>
    /// <param name="dimensionKeySelector">从场景定义与单局结果提取分组维度键的委托。</param>
    /// <param name="metricsExtractor">从单局结果提取胜负、得分与时长的委托。</param>
    /// <param name="anomalyPredicate">可选的异常局判定谓词。</param>
    /// <param name="customMetricExtractors">可选的自定义数值指标提取器映射。</param>
    /// <returns>按维度键 <see cref="StringComparer.Ordinal" /> 排序的聚合摘要只读列表。</returns>
    public static IReadOnlyList<SimulationDimensionSummary> GroupBy<TScenario, TResult>(
        SimulationMatrixReport<TScenario, TResult> report,
        Func<TScenario, TResult, string> dimensionKeySelector,
        Func<TResult, SimulationRunMetrics> metricsExtractor,
        Func<TResult, bool>? anomalyPredicate = null,
        IReadOnlyDictionary<string, Func<TResult, double>>? customMetricExtractors = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(dimensionKeySelector);
        ArgumentNullException.ThrowIfNull(metricsExtractor);

        var validatedMetrics = ValidateCustomMetrics(customMetricExtractors);
        var buckets = new Dictionary<string, DimensionAccumulator>(StringComparer.Ordinal);

        for (var c = 0; c < report.Cohorts.Count; c++)
        {
            var cohort = report.Cohorts[c];
            var results = cohort.Results;
            for (var r = 0; r < results.Count; r++)
            {
                var run = results[r];
                var rawKey = dimensionKeySelector(cohort.Scenario, run);
                var key = string.IsNullOrWhiteSpace(rawKey) ? UnspecifiedDimensionKey : rawKey.Trim();
                if (!buckets.TryGetValue(key, out var accumulator))
                {
                    accumulator = new DimensionAccumulator(validatedMetrics.Count);
                    buckets.Add(key, accumulator);
                }

                accumulator.Add(metricsExtractor(run), anomalyPredicate?.Invoke(run) == true, run, validatedMetrics);
            }
        }

        return FinalizeBuckets(buckets, validatedMetrics);
    }

    /// <summary>
    ///     将维度聚合摘要列表渲染为确定性的 GitHub Flavored Markdown 表格（自动包含全部自定义指标列）。
    /// </summary>
    /// <param name="summaries">由 <see cref="GroupBy{TScenario, TResult}(SimulationMatrixReport{TScenario, TResult}, Func{TScenario, string}, Func{TResult, SimulationRunMetrics}, Func{TResult, bool}, IReadOnlyDictionary{string, Func{TResult, double}})" /> 生成的维度摘要列表。</param>
    /// <param name="dimensionHeader">首列维度表头名称（默认 <c>"Dimension"</c>）。</param>
    /// <param name="title">可选的二级标题文本。</param>
    /// <returns>格式化后的 Markdown 报告文本。</returns>
    public static string RenderMarkdown(
        IReadOnlyList<SimulationDimensionSummary> summaries,
        string dimensionHeader = "Dimension",
        string? title = null)
    {
        ArgumentNullException.ThrowIfNull(summaries);
        ArgumentException.ThrowIfNullOrWhiteSpace(dimensionHeader);

        var customMetricColumns = CollectSortedCustomMetricNames(summaries);
        var sb = new StringBuilder(512);
        if (!string.IsNullOrWhiteSpace(title))
        {
            sb.Append("## ").AppendLine(title.Trim()).AppendLine();
        }

        AppendMarkdownHeader(sb, dimensionHeader.Trim(), customMetricColumns);
        for (var i = 0; i < summaries.Count; i++)
        {
            AppendMarkdownRow(sb, summaries[i], customMetricColumns);
        }

        return sb.ToString();
    }

    /// <summary>
    ///     使用零反射 <see cref="Utf8JsonWriter" /> 将维度聚合摘要序列化为确定性、NativeAOT 兼容的 JSON 报告。
    /// </summary>
    /// <param name="summaries">维度聚合摘要列表。</param>
    /// <param name="dimensionName">写入 JSON 根节点的维度逻辑名称（默认 <c>"dimension"</c>）。</param>
    /// <param name="indented">是否启用缩进输出（默认 <see langword="true" />）。</param>
    /// <returns>UTF-8 编码解码后的 JSON 字符串。</returns>
    public static string RenderJson(
        IReadOnlyList<SimulationDimensionSummary> summaries,
        string dimensionName = "dimension",
        bool indented = true)
    {
        ArgumentNullException.ThrowIfNull(summaries);
        ArgumentException.ThrowIfNullOrWhiteSpace(dimensionName);

        var totalRuns = 0;
        var totalAnomalies = 0;
        for (var i = 0; i < summaries.Count; i++)
        {
            totalRuns += summaries[i].TotalRuns;
            totalAnomalies += summaries[i].AnomalyCount;
        }

        var buffer = new ArrayBufferWriter<byte>(512);
        var writerOptions = new JsonWriterOptions
        {
            Indented = indented,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        using (var writer = new Utf8JsonWriter(buffer, writerOptions))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", 1);
            writer.WriteString("dimension", dimensionName.Trim());
            writer.WriteNumber("totalGroups", summaries.Count);
            writer.WriteNumber("totalRuns", totalRuns);
            writer.WriteNumber("totalAnomalies", totalAnomalies);
            writer.WritePropertyName("groups");
            writer.WriteStartArray();
            for (var i = 0; i < summaries.Count; i++)
            {
                WriteGroupJson(writer, summaries[i]);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static List<(string Name, Func<TResult, double> Extractor)> ValidateCustomMetrics<TResult>(
        IReadOnlyDictionary<string, Func<TResult, double>>? extractors)
    {
        if (extractors is null || extractors.Count == 0)
        {
            return [];
        }

        var list = new List<(string Name, Func<TResult, double> Extractor)>(extractors.Count);
        foreach (var pair in extractors)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(pair.Key, nameof(extractors));
            ArgumentNullException.ThrowIfNull(pair.Value, nameof(extractors));
            list.Add((pair.Key.Trim(), pair.Value));
        }

        list.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
        return list;
    }

    private static ReadOnlyCollection<SimulationDimensionSummary> FinalizeBuckets<TResult>(
        Dictionary<string, DimensionAccumulator> buckets,
        List<(string Name, Func<TResult, double> Extractor)> validatedMetrics)
    {
        if (buckets.Count == 0)
        {
            return Array.AsReadOnly(Array.Empty<SimulationDimensionSummary>());
        }

        var sortedKeys = new List<string>(buckets.Keys);
        sortedKeys.Sort(StringComparer.Ordinal);
        var summaries = new List<SimulationDimensionSummary>(sortedKeys.Count);
        for (var i = 0; i < sortedKeys.Count; i++)
        {
            var key = sortedKeys[i];
            summaries.Add(buckets[key].Build(key, validatedMetrics));
        }

        return summaries.AsReadOnly();
    }

    private static List<string> CollectSortedCustomMetricNames(IReadOnlyList<SimulationDimensionSummary> summaries)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < summaries.Count; i++)
        {
            foreach (var key in summaries[i].CustomMetricMeans.Keys)
            {
                names.Add(key);
            }
        }

        return [.. names];
    }

    private static void AppendMarkdownHeader(StringBuilder sb, string dimensionHeader, List<string> customMetricColumns)
    {
        sb.Append("| ")
            .Append(EscapeMarkdownCell(dimensionHeader))
            .Append(" | Runs | Win Rate | Score P10 / P50 / P90 | Duration P10 / P50 / P90 | Anomalies");
        for (var i = 0; i < customMetricColumns.Count; i++)
        {
            sb.Append(" | ").Append(EscapeMarkdownCell(customMetricColumns[i]));
        }

        sb.AppendLine(" |");
        sb.Append("|---|---:|---:|---:|---:|---:");
        for (var i = 0; i < customMetricColumns.Count; i++)
        {
            sb.Append("|---:");
        }

        sb.AppendLine("|");
    }

    private static void AppendMarkdownRow(
        StringBuilder sb,
        SimulationDimensionSummary summary,
        List<string> customMetricColumns)
    {
        sb.Append("| ")
            .Append(EscapeMarkdownCell(summary.DimensionKey))
            .Append(" | ")
            .Append(summary.TotalRuns.ToString(CultureInfo.InvariantCulture))
            .Append(" | ")
            .Append((summary.WinRate * 100d).ToString("F1", CultureInfo.InvariantCulture))
            .Append("% | ")
            .Append(FormatTriplePercentiles(summary.ScorePercentiles))
            .Append(" | ")
            .Append(FormatTriplePercentiles(summary.DurationPercentiles))
            .Append(" | ")
            .Append(summary.AnomalyCount.ToString(CultureInfo.InvariantCulture));

        for (var i = 0; i < customMetricColumns.Count; i++)
        {
            sb.Append(" | ");
            if (summary.CustomMetricMeans.TryGetValue(customMetricColumns[i], out var value) && double.IsFinite(value))
            {
                sb.Append(value.ToString("F2", CultureInfo.InvariantCulture));
            }
            else
            {
                sb.Append('-');
            }
        }

        sb.AppendLine(" |");
    }

    private static string FormatTriplePercentiles(PercentileSummary percentiles) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{percentiles.P10:F2} / {percentiles.P50:F2} / {percentiles.P90:F2}");

    private static string EscapeMarkdownCell(string text) =>
        text.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ');

    private static void WriteGroupJson(Utf8JsonWriter writer, SimulationDimensionSummary summary)
    {
        writer.WriteStartObject();
        writer.WriteString("key", summary.DimensionKey);
        writer.WriteNumber("totalRuns", summary.TotalRuns);
        writer.WriteNumber("winCount", summary.WinCount);
        WriteFiniteNumber(writer, "winRate", Math.Round(summary.WinRate, 6, MidpointRounding.ToEven));
        writer.WriteNumber("anomalies", summary.AnomalyCount);
        writer.WritePropertyName("score");
        WritePercentilesJson(writer, summary.ScorePercentiles);
        writer.WritePropertyName("duration");
        WritePercentilesJson(writer, summary.DurationPercentiles);
        WriteCustomMetricsJson(writer, summary.CustomMetricMeans);
        writer.WriteEndObject();
    }

    private static void WritePercentilesJson(Utf8JsonWriter writer, PercentileSummary summary)
    {
        writer.WriteStartObject();
        writer.WriteNumber("count", summary.Count);
        WriteFiniteNumber(writer, "min", summary.Min);
        WriteFiniteNumber(writer, "p10", summary.P10);
        WriteFiniteNumber(writer, "p25", summary.P25);
        WriteFiniteNumber(writer, "p50", summary.P50);
        WriteFiniteNumber(writer, "p75", summary.P75);
        WriteFiniteNumber(writer, "p90", summary.P90);
        WriteFiniteNumber(writer, "p95", summary.P95);
        WriteFiniteNumber(writer, "p99", summary.P99);
        WriteFiniteNumber(writer, "max", summary.Max);
        WriteFiniteNumber(writer, "mean", summary.Mean);
        WriteFiniteNumber(writer, "stdDev", summary.StandardDeviation);
        writer.WriteEndObject();
    }

    private static void WriteCustomMetricsJson(
        Utf8JsonWriter writer,
        IReadOnlyDictionary<string, double> customMetrics)
    {
        writer.WritePropertyName("customMetrics");
        writer.WriteStartObject();
        if (customMetrics.Count > 0)
        {
            var sortedNames = new List<string>(customMetrics.Keys);
            sortedNames.Sort(StringComparer.Ordinal);
            for (var i = 0; i < sortedNames.Count; i++)
            {
                var name = sortedNames[i];
                WriteFiniteNumber(writer, name, customMetrics[name]);
            }
        }

        writer.WriteEndObject();
    }

    private static void WriteFiniteNumber(Utf8JsonWriter writer, string propertyName, double value)
    {
        if (double.IsFinite(value))
        {
            writer.WriteNumber(propertyName, value);
        }
        else
        {
            writer.WriteNull(propertyName);
        }
    }

    private sealed class DimensionAccumulator(int customMetricCount)
    {
        private readonly List<double> _scores = [];
        private readonly List<double> _durations = [];
        private readonly double[] _metricSums = customMetricCount > 0 ? new double[customMetricCount] : [];
        private readonly int[] _metricCounts = customMetricCount > 0 ? new int[customMetricCount] : [];
        private int _totalRuns;
        private int _winCount;
        private int _anomalyCount;

        public void Add<TResult>(
            SimulationRunMetrics metrics,
            bool isAnomaly,
            TResult result,
            List<(string Name, Func<TResult, double> Extractor)> customMetrics)
        {
            _totalRuns++;
            if (metrics.IsWin)
            {
                _winCount++;
            }

            if (isAnomaly)
            {
                _anomalyCount++;
            }

            _scores.Add(metrics.Score);
            _durations.Add(metrics.Duration);

            for (var i = 0; i < customMetrics.Count; i++)
            {
                var sample = customMetrics[i].Extractor(result);
                if (double.IsFinite(sample))
                {
                    _metricSums[i] += sample;
                    _metricCounts[i]++;
                }
            }
        }

        public SimulationDimensionSummary Build<TResult>(
            string key,
            List<(string Name, Func<TResult, double> Extractor)> customMetrics)
        {
            var winRate = _totalRuns > 0 ? (double)_winCount / _totalRuns : 0d;
            var means = new Dictionary<string, double>(customMetrics.Count, StringComparer.Ordinal);
            for (var i = 0; i < customMetrics.Count; i++)
            {
                var count = _metricCounts[i];
                means[customMetrics[i].Name] = count > 0 ? _metricSums[i] / count : 0d;
            }

            return new SimulationDimensionSummary(
                DimensionKey: key,
                TotalRuns: _totalRuns,
                WinCount: _winCount,
                WinRate: winRate,
                ScorePercentiles: PercentileSummary.Compute(_scores),
                DurationPercentiles: PercentileSummary.Compute(_durations),
                AnomalyCount: _anomalyCount,
                CustomMetricMeans: means.AsReadOnly());
        }
    }
}
