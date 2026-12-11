// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Authority;

/// <summary>
///     标识一次被 <see cref="SeatCommandSequenceGuard{TVerdict}" /> 接受的命令序号记录，
///     用于确保 <see cref="SeatCommandSequenceGuard{TVerdict}.TryRecordVerdict" /> 只能写入对应的接受代际，
///     避免在重置或恢复状态后被旧请求的迟到裁决覆盖。
/// </summary>
/// <param name="Seat">权威席位编号。</param>
/// <param name="Sequence">被接受的单调命令序号。</param>
/// <param name="AcceptToken">单调递增的唯一接受代际标识。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SeatCommandAcceptHandle(
    int Seat,
    long Sequence,
    long AcceptToken);
