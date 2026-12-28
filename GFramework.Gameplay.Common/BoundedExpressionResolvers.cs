// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common;

/// <summary>
///     组合 <see cref="BoundedExpressionEvaluator" /> 求值所需的变量与自定义函数解析委托。
/// </summary>
public readonly struct BoundedExpressionResolvers
{
    /// <summary>获取或设置可选变量解析委托。</summary>
    public Func<string, double?>? VariableResolver
    {
        get;
        init;
    }

    /// <summary>获取或设置可选自定义数值函数解析委托。</summary>
    public BoundedExpressionFunctionResolver? FunctionResolver
    {
        get;
        init;
    }

    /// <summary>获取或设置可选自定义字符串参数函数解析委托。</summary>
    public BoundedExpressionStringFunctionResolver? StringFunctionResolver
    {
        get;
        init;
    }
}
