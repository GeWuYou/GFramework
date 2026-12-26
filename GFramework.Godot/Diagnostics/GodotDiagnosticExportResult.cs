// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     自包含诊断包或性能报告导出的结构化结果。
/// </summary>
/// <param name="Succeeded">是否成功写出目标文件。</param>
/// <param name="FilePath">导出成功时的目标文件完整路径；失败时为空字符串。</param>
/// <param name="FileNameOrError">成功时为文件名，失败时为错误描述。</param>
/// <param name="ByteLength">导出成功时的文件字节大小。</param>
/// <param name="ExportIndex">本次导出分配的单调递增导出序号。</param>
public sealed record GodotDiagnosticExportResult(
    bool Succeeded,
    string FilePath,
    string FileNameOrError,
    long ByteLength = 0,
    int ExportIndex = 0);
