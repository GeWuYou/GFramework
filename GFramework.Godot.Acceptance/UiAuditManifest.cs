// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     多画面 UI 可读性审计清单根对象（落盘为 <c>audit_manifest.json</c>）。
/// </summary>
/// <param name="SchemaVersion">审计清单格式版本号。</param>
/// <param name="Resolution">审计运行使用的分辨率标签（例如 <c>1920x1080</c>）。</param>
/// <param name="ViewportWidth">审计视口宽度（像素）。</param>
/// <param name="ViewportHeight">审计视口高度（像素）。</param>
/// <param name="GeneratedAtUtc">清单生成时间的 ISO-8601 UTC 字符串。</param>
/// <param name="OverallPass">所有画面是否均通过可读性误差门禁。</param>
/// <param name="TotalErrors">所有画面累计发现的错误级问题数。</param>
/// <param name="TotalWarnings">所有画面累计发现的警告级问题数。</param>
/// <param name="Screens">按采集顺序排列的各画面审计结果列表。</param>
public sealed record UiAuditManifest(
    int SchemaVersion,
    string Resolution,
    int ViewportWidth,
    int ViewportHeight,
    string GeneratedAtUtc,
    bool OverallPass,
    int TotalErrors,
    int TotalWarnings,
    IReadOnlyList<UiAuditScreenEntry> Screens);
