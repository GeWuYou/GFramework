// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     诊断包中的单个 UTF-8 文本条目。
/// </summary>
/// <param name="EntryPath">压缩包内的相对路径（如 <c>summary.txt</c> 或 <c>logs/warnings.log</c>）。</param>
/// <param name="Content">条目 UTF-8 文本内容。</param>
public readonly record struct DiagnosticBundleEntry(
    string EntryPath,
    string Content);
