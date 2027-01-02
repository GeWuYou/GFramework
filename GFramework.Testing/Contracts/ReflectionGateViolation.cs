// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace GFramework.Testing.Contracts;

/// <summary>
///     表示 <see cref="ReflectionGateContractAssert" /> 在静态源码扫描中发现的单条契约违规记录。
/// </summary>
/// <param name="RuleId">违规规则标识（如 <c>AOT001</c>、<c>AOT002</c>、<c>AOT003</c>、<c>BOUNDARY001</c>）。</param>
/// <param name="RelativePath">使用正斜杠归一化的相对源文件路径。</param>
/// <param name="LineNumber">从 <c>1</c> 开始的精确源码行号。</param>
/// <param name="MatchedText">触发违规的源码片段。</param>
/// <param name="Message">人类可读的违规说明与修复建议。</param>
public sealed record ReflectionGateViolation(
    string RuleId,
    string RelativePath,
    int LineNumber,
    string MatchedText,
    string Message)
{
    /// <summary>将单条违规记录格式化为标准 <c>path:line [RuleId] message (matched)</c> 诊断行。</summary>
    /// <returns>格式化后的单行诊断文本。</returns>
    public string FormatLine() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{RelativePath}:{LineNumber} [{RuleId}] {Message} (matched: `{MatchedText}`)");
}
