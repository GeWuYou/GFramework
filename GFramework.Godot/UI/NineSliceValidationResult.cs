// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     描述 <see cref="NineSliceButtonChrome" /> 的纯托管合规校验结果。
/// </summary>
/// <param name="IsValid">是否全部通过 <c>UIB002</c> / <c>UIB005</c> / <c>UIB006</c> 约束。</param>
/// <param name="MinControlSize">根据纹理切片边距推导出的安全最小控件尺寸。</param>
/// <param name="FailureReason">失败原因（通过时为 <see langword="null" />）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct NineSliceValidationResult(
    bool IsValid,
    Vector2 MinControlSize,
    string? FailureReason);
