// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common;

/// <summary>
///     用于解析 <see cref="BoundedExpressionEvaluator" /> 自定义数值函数的委托（接收函数名与只读数值参数切片）。
/// </summary>
/// <param name="name">函数标识符名称。</param>
/// <param name="arguments">已求值的数值参数只读切片。</param>
/// <returns>解析成功时返回有限数值结果；无法识别或参数数量不匹配时返回 <see langword="null" />。</returns>
public delegate double? BoundedExpressionFunctionResolver(string name, ReadOnlySpan<double> arguments);
