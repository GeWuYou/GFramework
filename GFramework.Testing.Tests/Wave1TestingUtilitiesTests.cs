// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using GFramework.Testing.Contracts;
using GFramework.Testing.Fuzzing;
using GFramework.Testing.Simulation;
using NUnit.Framework;

namespace GFramework.Testing.Tests;

/// <summary>
///     纯内存单元测试：验证 <see cref="ReflectionGateContractAssert" /> 的静态源码扫描规则、白名单豁免与
///     <see cref="SimulationMatrixReportFormatter" /> 的多维度聚合、Markdown 与零反射 JSON 渲染能力。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1TestingUtilitiesTests
{
    /// <summary>
    ///     验证干净的 AOT 源码（含注释/字符串中的关键词、<see cref="JsonElement.GetProperty(string)" /> 与
    ///     显式 <c>JsonTypeInfo</c> / <c>JsonSerializerContext</c> 序列化）实现零误报通过。
    /// </summary>
    [Test]
    public void ReflectionGate_CleanAotSource_Should_PassWithZeroFalsePositives()
    {
        const string cleanSource = """
            using System.Text.Json;
            using System.Text.Json.Serialization;

            namespace Sample.Domain;

            // dynamic, using Godot;, using System.Reflection;, Activator.CreateInstance(x)
            /*
               JsonSerializer.Serialize(foo);
               using Godot.Collections;
            */
            public sealed class CleanService
            {
                private const string Note = "dynamic using Godot; System.Reflection JsonSerializer.Serialize(x)";
                private const string RawDoc = '''
                    using Godot;
                    dynamic x = null;
                    ''';

                public string ReadVersion(JsonDocument doc) => doc.RootElement.GetProperty("version").GetString() ?? Note;

                public byte[] Save(SampleDto dto, SampleJsonContext ctx) =>
                    JsonSerializer.SerializeToUtf8Bytes(dto, SampleJsonContext.Default.SampleDto);

                public SampleDto? Load(ReadOnlySpan<byte> utf8, System.Text.Json.Serialization.Metadata.JsonTypeInfo<SampleDto> typeInfo) =>
                    JsonSerializer.Deserialize(utf8, typeInfo);
            }
            """;

        // 将测试夹具中的三单引号替换为 C# 原始字符串三双引号以覆盖原始字符串掩码路径。
        var sourceWithRawString = cleanSource.Replace("'''", "\"\"\"", StringComparison.Ordinal);
        var report = ReflectionGateContractAssert.EvaluateSource("Domain/CleanService.cs", sourceWithRawString);

        Assert.Multiple(() =>
        {
            Assert.That(report.Passed, Is.True, report.FormatSummary());
            Assert.That(report.ScannedFileCount, Is.EqualTo(1));
            Assert.That(report.SkippedFileCount, Is.Zero);
            Assert.That(report.Violations, Is.Empty);
        });
    }

    /// <summary>
    ///     验证静态源码扫描准确捕获 <see langword="dynamic" />、运行时 <c>System.Reflection</c>、无元数据 <c>JsonSerializer.*</c>
    ///     与纯领域层 <c>using Godot</c> 四类违规，并产出可读行号与规则详情。
    /// </summary>
    [Test]
    public void ReflectionGate_ViolatingSource_Should_ReportAllRuleCategoriesWithExactLineNumbers()
    {
        const string violatingSource = """
            using Godot;
            using System.Reflection;
            using System.Text.Json;

            namespace Sample.Domain;

            public sealed class ViolatingService
            {
                public dynamic Build(Type t, object payload)
                {
                    var obj = Activator.CreateInstance(t);
                    var json = JsonSerializer.Serialize(payload);
                    var withOpts = JsonSerializer.Serialize(payload, JsonSerializerOptions.Default);
                    return obj ?? json ?? withOpts;
                }
            }
            """;

        var report = ReflectionGateContractAssert.EvaluateSource("Domain/ViolatingService.cs", violatingSource);
        var ruleIds = report.Violations.Select(static v => v.RuleId).ToHashSet(StringComparer.Ordinal);

        Assert.Multiple(() =>
        {
            Assert.That(report.Passed, Is.False);
            Assert.That(ruleIds, Does.Contain(ReflectionGateOptions.ForbiddenNamespaceRuleId));
            Assert.That(ruleIds, Does.Contain(ReflectionGateOptions.RuntimeReflectionRuleId));
            Assert.That(ruleIds, Does.Contain(ReflectionGateOptions.DynamicRuleId));
            Assert.That(ruleIds, Does.Contain(ReflectionGateOptions.ReflectionJsonRuleId));
            Assert.That(
                report.Violations.Any(static v =>
                    string.Equals(v.RuleId, ReflectionGateOptions.ForbiddenNamespaceRuleId, StringComparison.Ordinal) &&
                    v.LineNumber == 1),
                Is.True);
            Assert.That(
                report.Violations.Any(static v =>
                    string.Equals(v.RuleId, ReflectionGateOptions.DynamicRuleId, StringComparison.Ordinal) &&
                    v.LineNumber == 9),
                Is.True);
        });

        var exception = Assert.Throws<ReflectionGateViolationException>(() =>
            ReflectionGateContractAssert.AssertNoViolations(
                [new KeyValuePair<string, string>("Domain/ViolatingService.cs", violatingSource)]));

        Assert.Multiple(() =>
        {
            Assert.That(exception, Is.Not.Null);
            Assert.That(exception!.Report, Is.Not.Null);
            Assert.That(exception.Message, Does.Contain("Domain/ViolatingService.cs:1 [BOUNDARY001]"));
            Assert.That(exception.Message, Does.Contain("[AOT003]"));
        });
    }

    /// <summary>
    ///     验证嵌套泛型集合的 <c>JsonSerializer.*</c> 调用与插值字符串（常规、逐字与原始插值）内的可执行表达式均被准确捕获，
    ///     同时普通字面量与转义双大括号保持零误报。
    /// </summary>
    [Test]
    public void ReflectionGate_NestedGenericJsonAndInterpolatedExpressions_Should_BeScannedAccurately()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Text.Json;

            namespace Sample.Domain;

            public sealed class EdgeCaseService
            {
                public List<int>? ReadCollectionBad(string json) =>
                    JsonSerializer.Deserialize<List<int>>(json);

                public Dictionary<string, List<int>>? ReadNestedGood(string json, SampleJsonContext ctx) =>
                    JsonSerializer.Deserialize(json, SampleJsonContext.Default.NestedMap);

                public string FormatBad(object value) =>
                    $"{JsonSerializer.Serialize(value)}";

                public string FormatVerbatimBad(Type t) =>
                    $@"{Activator.CreateInstance(t)}";

                public string FormatRawBad(object value) =>
                    $$'''prefix {{JsonSerializer.Serialize(value)}} {literal dynamic}''';

                public string FormatEscapedSafe(int x) =>
                    $"{{JsonSerializer.Serialize(x)}} {x:dynamic}";
            }
            """;

        var normalizedSource = source.Replace("'''", "\"\"\"", StringComparison.Ordinal);
        var report = ReflectionGateContractAssert.EvaluateSource("Domain/EdgeCaseService.cs", normalizedSource);

        var aot003Lines = report.Violations
            .Where(static v => string.Equals(v.RuleId, ReflectionGateOptions.ReflectionJsonRuleId, StringComparison.Ordinal))
            .Select(static v => v.LineNumber)
            .ToArray();
        var aot002Lines = report.Violations
            .Where(static v => string.Equals(v.RuleId, ReflectionGateOptions.RuntimeReflectionRuleId, StringComparison.Ordinal))
            .Select(static v => v.LineNumber)
            .ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(report.Passed, Is.False);
            Assert.That(aot003Lines, Is.EqualTo((int[])[9, 15, 21]));
            Assert.That(aot002Lines, Is.EqualTo((int[])[18]));
            Assert.That(
                report.Violations.Any(static v => string.Equals(v.RuleId, ReflectionGateOptions.DynamicRuleId, StringComparison.Ordinal)),
                Is.False);
        });
    }

    /// <summary>
    ///     验证插值表达式中的比较运算符、对齐逗号以及顶层比较与泛型实参在显式提供 JSON 元数据时不会误报 <c>AOT003</c>。
    /// </summary>
    [Test]
    public void ReflectionGate_InterpolatedComparisonsAndGenericArgsWithMetadata_Should_Pass()
    {
        const string source = """
            using System.Collections.Generic;
            using System.Text.Json;

            namespace Sample.Domain;

            public sealed class SafeJsonArgSplittingService
            {
                public string FormatInterpolatedComparisonSafe(int x) =>
                    JsonSerializer.Serialize($"{x < 0}", SampleJsonContext.Default.String);

                public string FormatInterpolatedAlignmentSafe(int x) =>
                    JsonSerializer.Serialize($"{x,10}", SampleJsonContext.Default.String);

                public string FormatRawInterpolatedComparisonSafe(int x) =>
                    JsonSerializer.Serialize($$'''v={{x < 0}}''', SampleJsonContext.Default.String);

                public string FormatTopLevelComparisonSafe(int x) =>
                    JsonSerializer.Serialize(x < 0, SampleJsonContext.Default.Boolean);

                public string FormatGenericArgSafe() =>
                    JsonSerializer.Serialize(new Dictionary<string, int>(), SampleJsonContext.Default.NestedMap);
            }
            """;

        var normalizedSource = source.Replace("'''", "\"\"\"", StringComparison.Ordinal);
        var report = ReflectionGateContractAssert.EvaluateSource("Domain/SafeJsonArgSplittingService.cs", normalizedSource);

        Assert.That(report.Passed, Is.True, report.FormatSummary());
    }

    /// <summary>
    ///     验证文件白名单、路径前缀白名单、按规则细粒度豁免以及宿主层预设配置均按预期生效。
    /// </summary>
    [Test]
    public void ReflectionGate_WhitelistsAndHostLayerOptions_Should_HonorExemptions()
    {
        var sources = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Host/NodeAdapter.cs"] = "using Godot;\npublic sealed class NodeAdapter { public void Ping() => Godot.GD.Print(); }",
            ["Legacy/AllowFile.cs"] = "public sealed class AllowFile { public dynamic? Value { get; set; } }",
            ["Diagnostics/Probe.cs"] = "using System.Reflection;\npublic sealed class Probe {}",
            ["Core/PartialExempt.cs"] = "public sealed class PartialExempt { public dynamic? Tag { get; set; } }",
        };

        var options = ReflectionGateOptions.ForHostLayer();
        options.AllowedRelativeFiles = ["Legacy\\AllowFile.cs"];
        options.AllowedPathPrefixes = ["Diagnostics/"];
        options.IsExempt = static (path, ruleId) =>
            string.Equals(path, "Core/PartialExempt.cs", StringComparison.Ordinal) &&
            string.Equals(ruleId, ReflectionGateOptions.DynamicRuleId, StringComparison.Ordinal);

        var report = ReflectionGateContractAssert.EvaluateSources(sources, options);

        Assert.Multiple(() =>
        {
            Assert.That(report.Passed, Is.True, report.FormatSummary());
            Assert.That(report.ScannedFileCount, Is.EqualTo(2));
            Assert.That(report.SkippedFileCount, Is.EqualTo(2));
        });
    }

    /// <summary>
    ///     验证程序集引用边界断言放行合法依赖并拦截受限程序集前缀。
    /// </summary>
    [Test]
    public void ReflectionGate_AssertAssemblyDoesNotReference_Should_EnforceAssemblyBoundaries()
    {
        var assembly = typeof(ReflectionGateContractAssert).Assembly;
        Assert.DoesNotThrow(() =>
            ReflectionGateContractAssert.AssertAssemblyDoesNotReference(assembly, ["Godot", "NUnit"]));

        var ex = Assert.Throws<ReflectionGateViolationException>(() =>
            ReflectionGateContractAssert.AssertAssemblyDoesNotReference(assembly, ["GFramework.Core"]));

        Assert.That(ex?.Message, Does.Contain("GFramework.Core"));
    }

    /// <summary>
    ///     验证 <see cref="SimulationMatrixReportFormatter.GroupBy{TScenario, TResult}(SimulationMatrixReport{TScenario, TResult}, Func{TScenario, string}, Func{TResult, SimulationRunMetrics}, Func{TResult, bool}, IReadOnlyDictionary{string, Func{TResult, double}})" />
    ///     按维度聚合跨队列结果并计算胜率、分位数、异常计数与自定义指标均值。
    /// </summary>
    [Test]
    public void SimulationMatrixReportFormatter_GroupBy_Should_AggregateDimensionsAndCustomMetrics()
    {
        var grouped = RunSampleGroupedSummary();

        Assert.Multiple(() =>
        {
            Assert.That(grouped, Has.Count.EqualTo(2));
            Assert.That(grouped[0].DimensionKey, Is.EqualTo("Alpha|1"));
            Assert.That(grouped[0].TotalRuns, Is.EqualTo(60));
            Assert.That(grouped[1].DimensionKey, Is.EqualTo("Beta"));
            Assert.That(grouped[1].TotalRuns, Is.EqualTo(30));
            Assert.That(grouped[0].P10, Is.LessThanOrEqualTo(grouped[0].P50));
            Assert.That(grouped[0].P50, Is.LessThanOrEqualTo(grouped[0].P90));
            Assert.That(grouped[0].CustomMetricMeans.ContainsKey("avgDamage"), Is.True);
            Assert.That(double.IsFinite(grouped[0].CustomMetricMeans["avgDamage"]), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="SimulationMatrixReportFormatter.RenderMarkdown" /> 与零反射
    ///     <see cref="SimulationMatrixReportFormatter.RenderJson" /> 输出确定性表格与完整 JSON 字段。
    /// </summary>
    [Test]
    public void SimulationMatrixReportFormatter_RenderMarkdownAndJson_Should_EmitDeterministicReports()
    {
        var grouped = RunSampleGroupedSummary();
        var markdown = SimulationMatrixReportFormatter.RenderMarkdown(
            grouped,
            dimensionHeader: "Faction",
            title: "Balance Summary");
        var json = SimulationMatrixReportFormatter.RenderJson(grouped, dimensionName: "faction");

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(markdown, Does.Contain("## Balance Summary"));
            Assert.That(markdown, Does.Contain("| Faction | Runs | Win Rate | Score P10 / P50 / P90 | Duration P10 / P50 / P90 | Anomalies | avgDamage | scoreRatio |"));
            Assert.That(markdown, Does.Contain("Alpha\\|1"));
            Assert.That(markdown, Does.Contain("| Beta | 30 |"));
            Assert.That(root.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(1));
            Assert.That(root.GetProperty("dimension").GetString(), Is.EqualTo("faction"));
            Assert.That(root.GetProperty("totalGroups").GetInt32(), Is.EqualTo(2));
            Assert.That(root.GetProperty("totalRuns").GetInt32(), Is.EqualTo(90));
            Assert.That(root.GetProperty("groups").GetArrayLength(), Is.EqualTo(2));
            Assert.That(root.GetProperty("groups")[0].GetProperty("key").GetString(), Is.EqualTo("Alpha|1"));
            Assert.That(root.GetProperty("groups")[0].GetProperty("score").GetProperty("p50").GetDouble(), Is.EqualTo(grouped[0].P50));
            Assert.That(root.GetProperty("groups")[0].GetProperty("customMetrics").TryGetProperty("avgDamage", out _), Is.True);
        });
    }

    private static IReadOnlyList<SimulationDimensionSummary> RunSampleGroupedSummary()
    {
        var runner = new SimulationMatrixRunner<MatrixScenario, MatrixRun>(
            executor: static (scenario, seed, _) =>
            {
                var rng = new FuzzRandom(seed);
                var win = rng.NextDouble() < scenario.WinChance;
                var score = scenario.BaseScore + rng.NextInt(0, 40);
                var turns = 6d + rng.NextInt(0, 12);
                var anomaly = turns >= 16d;
                var damage = anomaly ? double.NaN : 100d + (score * 2d);
                return new MatrixRun(win, score, turns, anomaly, damage, scenario.Faction);
            },
            metricsExtractor: static run => new SimulationRunMetrics(run.Win, run.Score, run.Turns),
            scenarioNameSelector: static s => s.Name);

        var scenarios = new[]
        {
            new MatrixScenario("A-Easy", "Alpha|1", 0.70, 80d),
            new MatrixScenario("A-Hard", "Alpha|1", 0.40, 40d),
            new MatrixScenario("B-Std", "Beta", 0.55, 60d),
        };

        var matrixReport = runner.Run(scenarios, new SimulationMatrixOptions
        {
            BaseSeed = 2026UL,
            RunsPerScenario = 30,
            MaxDegreeOfParallelism = 2,
        });

        var customMetrics = new Dictionary<string, Func<MatrixRun, double>>(StringComparer.Ordinal)
        {
            ["avgDamage"] = static r => r.Damage,
            ["scoreRatio"] = static r => r.Score / Math.Max(1d, r.Turns),
        };

        return SimulationMatrixReportFormatter.GroupBy(
            matrixReport,
            static scenario => scenario.Faction,
            static run => new SimulationRunMetrics(run.Win, run.Score, run.Turns),
            anomalyPredicate: static run => run.IsAnomaly,
            customMetricExtractors: customMetrics);
    }

    /// <summary>
    ///     验证按结果维度聚合及空报告渲染的边界行为，且非有限自定义指标在 JSON 中安全编码为 <see langword="null" />。
    /// </summary>
    [Test]
    public void SimulationMatrixReportFormatter_EmptyAndResultDimension_Should_HandleEdgeCasesSafely()
    {
        var emptyReport = new SimulationMatrixReport<MatrixScenario, MatrixRun>([], 1UL, TimeSpan.Zero);
        var emptyGroups = SimulationMatrixReportFormatter.GroupBy(
            emptyReport,
            static (_, run) => run.Tag,
            static run => new SimulationRunMetrics(run.Win, run.Score, run.Turns));

        var emptyMarkdown = SimulationMatrixReportFormatter.RenderMarkdown(emptyGroups);
        var emptyJson = SimulationMatrixReportFormatter.RenderJson(emptyGroups, indented: false);

        var syntheticSummary = new SimulationDimensionSummary(
            DimensionKey: "Edge",
            TotalRuns: 1,
            WinCount: 1,
            WinRate: 1d,
            ScorePercentiles: PercentileSummary.Compute([10d]),
            DurationPercentiles: PercentileSummary.Compute([2d]),
            AnomalyCount: 0,
            CustomMetricMeans: new Dictionary<string, double>(StringComparer.Ordinal) { ["badMetric"] = double.NaN });
        var edgeJson = SimulationMatrixReportFormatter.RenderJson([syntheticSummary], indented: false);

        using var emptyDoc = JsonDocument.Parse(emptyJson);
        using var edgeDoc = JsonDocument.Parse(edgeJson);
        Assert.Multiple(() =>
        {
            Assert.That(emptyGroups, Is.Empty);
            Assert.That(emptyMarkdown, Does.Contain("| Dimension | Runs |"));
            Assert.That(emptyDoc.RootElement.GetProperty("totalGroups").GetInt32(), Is.Zero);
            Assert.That(
                edgeDoc.RootElement.GetProperty("groups")[0].GetProperty("customMetrics").GetProperty("badMetric").ValueKind,
                Is.EqualTo(JsonValueKind.Null));
        });
    }

    private sealed record MatrixScenario(string Name, string Faction, double WinChance, double BaseScore);

    private sealed record MatrixRun(bool Win, double Score, double Turns, bool IsAnomaly, double Damage, string Tag);
}
