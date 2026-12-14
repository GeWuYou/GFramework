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
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>
    ///     采集当前 Godot 运行时的脱敏软硬件环境信息（不含用户名或本机绝对路径）。
    /// </summary>
    /// <returns>脱敏环境信息快照。</returns>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Engine, OS, RenderingServer, and ProjectSettings.")]
    public static GodotEnvironmentSummary CollectCurrent()
    {
        var appVersion = ProjectSettings.GetSetting("application/config/version").AsString();
        var godotVerDict = Engine.GetVersionInfo();
        var godotVer = godotVerDict.TryGetValue("string", out var v) ? v.AsString() : "unknown";
        var renderingMethod = ProjectSettings.GetSetting("rendering/renderer/rendering_method").AsString();
        var adapter = RenderingServer.GetVideoAdapterName();

        return new GodotEnvironmentSummary(
            SanitizeSingleLine(appVersion, "dev"),
            OS.IsDebugBuild() ? "Debug" : "Release",
            SanitizeSingleLine(godotVer),
            SanitizeSingleLine(OS.GetName()),
            Math.Max(1, OS.GetProcessorCount()),
            SanitizeSingleLine(renderingMethod),
            SanitizeSingleLine(adapter));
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
            new("performance_snapshot.json", JsonSerializer.Serialize(snapshot, JsonOptions)),
            new("perf_warnings.log", FormatWarningsDocument(warningLines))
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
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"GeneratedUtc : {snapshot.CapturedAtUtc:O}"));
        sb.AppendLine($"AppVersion   : {SanitizeSingleLine(environment.ApplicationVersion, "dev")} ({SanitizeSingleLine(environment.BuildConfiguration)})");
        sb.AppendLine($"GodotVersion : {SanitizeSingleLine(environment.GodotVersion)}");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Platform     : {SanitizeSingleLine(environment.PlatformName)} | CPU Threads={Math.Max(1, environment.ProcessorCount)}"));
        sb.AppendLine($"Renderer     : {SanitizeSingleLine(environment.RenderingMethod)} | Adapter={SanitizeSingleLine(environment.VideoAdapterName)}");
        sb.AppendLine();
        sb.AppendLine(RuntimePerformanceMonitor.FormatSummary(snapshot));
        return sb.ToString().TrimEnd();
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
