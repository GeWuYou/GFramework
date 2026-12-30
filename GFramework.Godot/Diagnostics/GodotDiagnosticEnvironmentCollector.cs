// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     Godot 运行环境采集与通用诊断包条目装配辅助器（纯托管格式化逻辑与引擎采集分离，便于单元测试）。
/// </summary>
public static class GodotDiagnosticEnvironmentCollector
{
    /// <summary>
    ///     采集当前 Godot 运行时的脱敏软硬件环境信息（不含用户名或本机绝对路径）。
    /// </summary>
    /// <returns>脱敏环境信息快照。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Engine, OS, RenderingServer, and ProjectSettings.")]
    public static GodotEnvironmentSummary CollectCurrent() => CollectCurrent(appVersionOverride: null);

    /// <summary>
    ///     采集当前 Godot 运行时的脱敏软硬件环境信息，并支持显式覆盖应用版本号（例如读取自定义版本文件或构建元数据）。
    /// </summary>
    /// <param name="appVersionOverride">可选应用版本号覆盖；为空或空白时回退至 <c>application/config/version</c> 与 <c>"dev"</c>。</param>
    /// <returns>脱敏环境信息快照。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Engine, OS, RenderingServer, and ProjectSettings.")]
    public static GodotEnvironmentSummary CollectCurrent(string? appVersionOverride)
    {
        var projectVersion = ProjectSettings.GetSetting("application/config/version").AsString();
        var appVersion = ResolveApplicationVersion(appVersionOverride, projectVersion);
        var godotVerDict = Engine.GetVersionInfo();
        var godotVer = godotVerDict.TryGetValue("string", out var v) ? v.AsString() : "unknown";
        var renderingMethod = ProjectSettings.GetSetting("rendering/renderer/rendering_method").AsString();
        var adapter = RenderingServer.GetVideoAdapterName();

        return new GodotEnvironmentSummary(
            appVersion,
            OS.IsDebugBuild() ? "Debug" : "Release",
            SanitizeSingleLine(godotVer),
            SanitizeSingleLine(OS.GetName()),
            Math.Max(1, OS.GetProcessorCount()),
            SanitizeSingleLine(renderingMethod),
            SanitizeSingleLine(adapter));
    }

    /// <summary>
    ///     解析最终应用版本号：优先使用显式覆盖值，其次回退至 Godot 项目配置版本号，最后回退为 <c>"dev"</c>（纯托管可测试辅助）。
    /// </summary>
    /// <param name="appVersionOverride">调用方显式提供的应用版本号覆盖。</param>
    /// <param name="projectSettingVersion">项目设置中的版本号。</param>
    /// <returns>清洗为单行的有效应用版本号。</returns>
    public static string ResolveApplicationVersion(string? appVersionOverride, string? projectSettingVersion)
    {
        if (!string.IsNullOrWhiteSpace(appVersionOverride))
        {
            return SanitizeSingleLine(appVersionOverride, "dev");
        }

        return SanitizeSingleLine(projectSettingVersion, "dev");
    }

    /// <summary>
    ///     将脱敏环境信息、性能快照与告警日志装配为标准诊断包条目集合，支持追加调用方自定义条目。
    /// </summary>
    /// <param name="environment">脱敏运行环境信息。</param>
    /// <param name="snapshot">性能监控快照。</param>
    /// <param name="warningLines">会话告警日志行。</param>
    /// <param name="extraEntries">可选的自定义补充条目（例如脱敏设置或业务上下文 JSON）。</param>
    /// <returns>可直接传入 <see cref="IDiagnosticBundleWriter.WriteZip" /> 的条目列表。</returns>
    public static IReadOnlyList<DiagnosticBundleEntry> BuildBundleEntries(
        GodotEnvironmentSummary environment,
        RuntimePerformanceSnapshot snapshot,
        IReadOnlyList<string>? warningLines = null,
        IEnumerable<DiagnosticBundleEntry>? extraEntries = null)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(snapshot);

        var entries = new List<DiagnosticBundleEntry>
        {
            new("summary.txt", FormatSummaryDocument(environment, snapshot)),
            new("performance_snapshot.json", JsonSerializer.Serialize(snapshot, GodotDiagnosticJsonContext.Default.RuntimePerformanceSnapshot)),
            new("perf_warnings.log", FormatWarningsDocument(warningLines)),
        };

        if (extraEntries is not null)
        {
            entries.AddRange(extraEntries);
        }

        return entries;
    }

    /// <summary>
    ///     生成人类可读的脱敏运行环境与性能排查摘要正文。
    /// </summary>
    /// <param name="environment">脱敏运行环境信息。</param>
    /// <param name="snapshot">性能监控快照。</param>
    /// <returns>多行诊断摘要文本。</returns>
    public static string FormatSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(snapshot);

        var sb = new StringBuilder(1024);
        sb.AppendLine("=== Runtime Diagnostic Summary ===");
        sb.AppendLine($"GeneratedUtc : {snapshot.CapturedAtUtc:O}");
        sb.AppendLine($"AppVersion   : {SanitizeSingleLine(environment.ApplicationVersion, "dev")} ({SanitizeSingleLine(environment.BuildConfiguration)})");
        sb.AppendLine($"GodotVersion : {SanitizeSingleLine(environment.GodotVersion)}");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Platform     : {SanitizeSingleLine(environment.PlatformName)} | CPU Threads={Math.Max(1, environment.ProcessorCount)}"));
        sb.AppendLine($"Renderer     : {SanitizeSingleLine(environment.RenderingMethod)} | Adapter={SanitizeSingleLine(environment.VideoAdapterName)}");
        sb.AppendLine();
        sb.AppendLine(RuntimePerformanceMonitor.FormatSummary(snapshot));
        return sb.ToString().TrimEnd();
    }

    /// <summary>
    ///     构建标准化的脱敏诊断包 <c>summary.txt</c> 正文，自动融合环境信息、性能快照、会话/导出序号、
    ///     异常退出提示、0.5 秒周期引擎峰值、卡顿统计、诊断水印计数器及自定义元数据段落。
    /// </summary>
    /// <param name="environment">脱敏运行环境信息。</param>
    /// <param name="snapshot">运行时性能快照。</param>
    /// <param name="options">可选摘要构建扩展选项。</param>
    /// <returns>经过路径与凭据脱敏的多行标准 <c>summary.txt</c> 正文。</returns>
    public static string BuildStandardSummaryDocument(
        GodotEnvironmentSummary environment,
        RuntimePerformanceSnapshot snapshot,
        DiagnosticSummaryOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(snapshot);

        var sb = new StringBuilder(1536);
        sb.AppendLine(FormatSummaryDocument(environment, snapshot));

        if (options is not null)
        {
            AppendSessionMetadataLines(sb, options);
            AppendEnginePeaksSummary(sb, options.EnginePeaks);
            AppendKeyValueSection(sb, "Watermark Counters:", options.WatermarkCounters);
            AppendKeyValueSection(sb, "Extra Metadata:", options.ExtraMetadata);
            AppendExtraSections(sb, options.ExtraSections);
        }

        return DiagnosticTextSanitizer.SanitizePathAndSecrets(sb.ToString()).TrimEnd();
    }

    private static void AppendSessionMetadataLines(StringBuilder sb, DiagnosticSummaryOptions options)
    {
        var wroteHeader = false;
        if (!string.IsNullOrWhiteSpace(options.SessionId))
        {
            EnsureSectionBreak(sb, ref wroteHeader);
            sb.AppendLine($"SessionId    : {SanitizeSingleLine(options.SessionId)}");
        }

        if (options.ExportIndex is > 0)
        {
            EnsureSectionBreak(sb, ref wroteHeader);
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"ExportIndex  : {options.ExportIndex.Value}"));
        }

        if (options.TotalHitchCount.HasValue || options.LatestHitchSequence.HasValue)
        {
            EnsureSectionBreak(sb, ref wroteHeader);
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"Hitches      : total={options.TotalHitchCount ?? 0} latestSeq={options.LatestHitchSequence ?? 0}"));
        }

        if (!string.IsNullOrWhiteSpace(options.PreviousUncleanSummaryLine))
        {
            EnsureSectionBreak(sb, ref wroteHeader);
            sb.AppendLine(SanitizeSingleLine(options.PreviousUncleanSummaryLine));
        }
    }

    private static void AppendEnginePeaksSummary(StringBuilder sb, GodotEngineGaugePeaksSnapshot? peaks)
    {
        if (peaks is not { SampleCount: > 0 } p)
        {
            return;
        }

        sb.AppendLine();
        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Engine Peaks ({p.SampleCount} samples) | process={p.PeakProcessMs:0.00}ms physics={p.PeakPhysicsMs:0.00}ms dc={p.PeakDrawCalls:0} prim={p.PeakPrimitives:0} nodes={p.PeakNodes:0} orphans={p.PeakOrphanNodes:0} managed={p.PeakManagedMemoryBytes / (1024.0 * 1024.0):0.0}MB"));
    }

    private static void AppendKeyValueSection(
        StringBuilder sb,
        string heading,
        IReadOnlyDictionary<string, string>? values)
    {
        if (values is null || values.Count == 0)
        {
            return;
        }

        sb.AppendLine();
        sb.AppendLine(heading);
        foreach (var pair in values)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                continue;
            }

            sb.AppendLine($"  - {SanitizeSingleLine(pair.Key)}: {SanitizeSingleLine(pair.Value, string.Empty)}");
        }
    }

    private static void AppendExtraSections(StringBuilder sb, IReadOnlyList<string>? extraSections)
    {
        if (extraSections is null || extraSections.Count == 0)
        {
            return;
        }

        for (var i = 0; i < extraSections.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(extraSections[i]))
            {
                continue;
            }

            sb.AppendLine();
            sb.AppendLine(extraSections[i].TrimEnd());
        }
    }

    private static void EnsureSectionBreak(StringBuilder sb, ref bool wroteHeader)
    {
        if (!wroteHeader)
        {
            sb.AppendLine();
            wroteHeader = true;
        }
    }

    /// <summary>
    ///     将告警日志行格式化为纯文本日志内容。
    /// </summary>
    /// <param name="warningLines">告警日志行。</param>
    /// <returns>合并后的文本内容。</returns>
    public static string FormatWarningsDocument(IReadOnlyList<string>? warningLines)
    {
        if (warningLines is null || warningLines.Count == 0)
        {
            return "(no performance warnings recorded in this session)";
        }

        return string.Join('\n', warningLines);
    }

    /// <summary>
    ///     清洗单行文本字段，移除换行符并回退默认值。
    /// </summary>
    /// <param name="raw">原始文本。</param>
    /// <param name="fallback">空值回退文本。</param>
    /// <returns>安全的单行字符串。</returns>
    public static string SanitizeSingleLine(string? raw, string fallback = "unknown")
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }

        return raw.Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}
