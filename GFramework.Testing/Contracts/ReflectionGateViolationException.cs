// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Testing.Contracts;

/// <summary>
///     当 <see cref="ReflectionGateContractAssert" /> 断言检测到一条或多条反射、AOT 或程序集边界违规时抛出的异常。
/// </summary>
public sealed class ReflectionGateViolationException : Exception
{
    /// <summary>使用结构化扫描报告初始化异常实例。</summary>
    /// <param name="report">包含全部违规记录的扫描报告。</param>
    public ReflectionGateViolationException(ReflectionGateReport report)
        : base((report ?? throw new ArgumentNullException(nameof(report))).FormatSummary())
    {
        Report = report;
    }

    /// <summary>使用自定义消息初始化异常实例（供程序集引用边界断言复用）。</summary>
    /// <param name="message">人类可读的失败详情。</param>
    public ReflectionGateViolationException(string message)
        : base(message)
    {
    }

    /// <summary>获取触发本次异常的结构化扫描报告；由程序集引用边界断言抛出时为 <see langword="null" />。</summary>
    public ReflectionGateReport? Report
    {
        get;
    }
}
