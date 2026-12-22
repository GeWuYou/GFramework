// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Diagnostics;

/// <summary>
///     脱敏后的异常与崩溃留痕报告（序列化至 <c>crash_report.json</c>）。
/// </summary>
/// <param name="OccurredUtc">异常捕获 UTC 时间。</param>
/// <param name="SessionId">所属会话标识符。</param>
/// <param name="ExceptionType">脱敏后的异常类型全名。</param>
/// <param name="Message">脱敏后的异常消息。</param>
/// <param name="StackTrace">脱敏后的异常调用栈与详情。</param>
/// <param name="ContextSummary">可选的脱敏业务上下文摘要。</param>
public sealed record DiagnosticCrashReport(
    DateTime OccurredUtc,
    string SessionId,
    string ExceptionType,
    string Message,
    string StackTrace,
    string? ContextSummary);
