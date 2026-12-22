// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Diagnostics;

/// <summary>
///     单次运行会话的持久化元数据记录（序列化至 <c>meta.json</c>）。
/// </summary>
/// <param name="SessionId">全局唯一会话标识符。</param>
/// <param name="AppVersion">脱敏后的应用版本号。</param>
/// <param name="StartedUtc">会话启动 UTC 时间。</param>
/// <param name="EndedUtc">会话正常结束 UTC 时间；异常退出或运行中时为 <see langword="null" />。</param>
/// <param name="CleanShutdown">标记该会话是否完成了预期正常退出流程。</param>
/// <param name="CrashDetected">标记该会话是否记录过未处理异常或崩溃报告。</param>
/// <param name="CrashSummary">脱敏后的单行崩溃摘要；未发生崩溃时为 <see langword="null" />。</param>
public sealed record DiagnosticSessionMetadata(
    string SessionId,
    string AppVersion,
    DateTime StartedUtc,
    DateTime? EndedUtc,
    bool CleanShutdown,
    bool CrashDetected,
    string? CrashSummary);
