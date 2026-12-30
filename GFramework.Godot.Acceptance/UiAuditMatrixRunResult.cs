// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     多分辨率 × 文字缩放矩阵单次执行的配对结果。
/// </summary>
/// <typeparam name="TResult">单个矩阵单元产出的结果类型。</typeparam>
/// <param name="Entry">对应的分辨率与文字缩放矩阵单元。</param>
/// <param name="Result">该单元执行得到的验收结果。</param>
public sealed record UiAuditMatrixRunResult<TResult>(UiAuditMatrixEntry Entry, TResult Result);
