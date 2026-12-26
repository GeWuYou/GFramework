// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     单调递增的诊断包导出水位游标快照，用于标记相邻两次导出之间的增量边界。
/// </summary>
/// <param name="ExportIndex">当前导出序号（尚未导出时为 <c>0</c>）。</param>
/// <param name="LastExportedUtc">最近一次成功导出的 UTC 时间；尚未导出时为 <see langword="null" />。</param>
/// <param name="LastExportedAlertSequence">最近一次导出已覆盖的告警计数/序列号。</param>
/// <param name="LastExportedHitchSequence">最近一次导出已覆盖的卡顿样本序列号。</param>
/// <param name="LastExportedEventSequence">最近一次导出已覆盖的结构化诊断事件序列号。</param>
/// <param name="LastEngineLogByteOffset">最近一次导出时引擎活动日志已读取到的字节偏移量。</param>
public sealed record DiagnosticExportWatermarkSnapshot(
    int ExportIndex,
    DateTime? LastExportedUtc,
    long LastExportedAlertSequence,
    long LastExportedHitchSequence,
    long LastExportedEventSequence,
    long LastEngineLogByteOffset);
