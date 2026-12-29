// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common;

/// <summary>
///     用于解析 <see cref="BoundedExpressionEvaluator" /> 自定义字符串参数函数的委托（如 <c>hasTag("fire")</c>）。
/// </summary>
/// <param name="name">函数标识符名称。</param>
/// <param name="arguments">字符串字面量参数只读切片。</param>
/// <returns>解析成功时返回有限数值或布尔数值（<c>1.0</c>/<c>0.0</c>）；无法识别时返回 <see langword="null" />。</returns>
public delegate double? BoundedExpressionStringFunctionResolver(string name, ReadOnlySpan<string> arguments);
