// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表示验收命令行参数校验的结果，汇总未知标志、缺失必需参数值或非法孤立位置参数。
/// </summary>
/// <param name="IsValid">所有参数均符合已声明规格时为 <see langword="true" />。</param>
/// <param name="Errors">诊断错误消息列表；校验通过时为空集合。</param>
public sealed record AcceptanceValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors);
