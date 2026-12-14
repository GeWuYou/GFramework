// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     自包含诊断压缩包写入器契约。
/// </summary>
public interface IDiagnosticBundleWriter
{
    /// <summary>
    ///     将给定诊断条目集合安全打包写入目标 ZIP 文件。
    /// </summary>
    /// <param name="outputPath">目标 ZIP 文件路径。</param>
    /// <param name="entries">待写入的条目集合。</param>
    /// <returns>生成的压缩文件字节大小。</returns>
    long WriteZip(string outputPath, IEnumerable<DiagnosticBundleEntry> entries);
}
