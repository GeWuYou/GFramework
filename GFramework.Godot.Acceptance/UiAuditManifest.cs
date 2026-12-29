// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     多画面 UI 可读性审计清单根对象（落盘为 <c>audit_manifest.json</c>）。
/// </summary>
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
