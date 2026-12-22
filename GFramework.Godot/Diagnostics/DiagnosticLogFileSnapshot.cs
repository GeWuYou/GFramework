// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     单个引擎日志文件的读取快照。
/// </summary>
/// <param name="FileName">日志文件名（不含目录路径）。</param>
/// <param name="Content">已剥离 UTF-8 BOM 并按需截断和脱敏的日志尾部文本。</param>
/// <param name="LastWriteTimeUtc">日志文件的最后修改 UTC 时间。</param>
public sealed record DiagnosticLogFileSnapshot(
    string FileName,
    string Content,
    DateTime LastWriteTimeUtc);
