// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     自包含诊断压缩包的体积硬预算与分层裁剪策略配置。
/// </summary>
public sealed class DiagnosticBundleBudgetOptions
{
    /// <summary>
    ///     获取或设置诊断压缩包的目标最大字节数（默认 512 KiB）。
    /// </summary>
    public long MaxBundleBytes { get; set; } = 512L * 1024L;

    /// <summary>
    ///     获取或设置超出预算时按先后顺序优先整体移除的压缩包内路径前缀（默认优先移除 <c>recent_sessions/</c>）。
    /// </summary>
    public IReadOnlyList<string> DroppablePrefixes { get; set; } = ["recent_sessions/"];

    /// <summary>
    ///     获取或设置移除前缀后仍超出预算时按尾部截断的条目相对路径列表（默认截断 <c>godot_engine.log</c>）。
    /// </summary>
    public IReadOnlyList<string> TrimmableEntryPaths { get; set; } = ["godot_engine.log"];

    /// <summary>
    ///     获取或设置对可截断大日志条目保留的尾部最大字符数（默认 48 KiB 字符）。
    /// </summary>
    public int FallbackTailMaxChars { get; set; } = 48 * 1024;
}
