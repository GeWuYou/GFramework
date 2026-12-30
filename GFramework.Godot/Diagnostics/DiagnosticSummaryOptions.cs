// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     配置标准诊断包 <c>summary.txt</c> 构建辅助器的附加元数据、峰值摘要与自定义分段内容。
/// </summary>
public sealed class DiagnosticSummaryOptions
{
    /// <summary>获取或设置可选会话标识符。</summary>
    public string? SessionId
    {
        get;
        set;
    }

    /// <summary>获取或设置可选导出序号（大于 0 时输出）。</summary>
    public int? ExportIndex
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的上一次异常退出会话单行摘要。</summary>
    public string? PreviousUncleanSummaryLine
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的 0.5 秒周期引擎峰值指标快照。</summary>
    public GodotEngineGaugePeaksSnapshot? EnginePeaks
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的累计检测到的卡顿次数（用于快速概览）。</summary>
    public long? TotalHitchCount
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的最新卡顿单调序列号。</summary>
    public long? LatestHitchSequence
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的诊断水印计数器快照字典。</summary>
    public IReadOnlyDictionary<string, string>? WatermarkCounters
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的附加键值对元数据（自动做单行与敏感路径脱敏）。</summary>
    public IReadOnlyDictionary<string, string>? ExtraMetadata
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的附加自定义文本段落（自动做敏感路径与凭据脱敏）。</summary>
    public IReadOnlyList<string>? ExtraSections
    {
        get;
        set;
    }
}
