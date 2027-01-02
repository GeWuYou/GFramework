// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GFramework.Testing.Contracts;

/// <summary>
///     汇总一次反射、AOT 与程序集边界静态源码扫描的完整结果。
/// </summary>
/// <param name="RootDirectory">被扫描的根目录路径或逻辑作用域标识。</param>
/// <param name="ScannedFileCount">实际扫描的源文件数量。</param>
/// <param name="SkippedFileCount">因白名单或生成文件规则跳过的源文件数量。</param>
/// <param name="Violations">按路径、行号与规则标识确定性排序的全部违规记录。</param>
public sealed record ReflectionGateReport(
    string RootDirectory,
    int ScannedFileCount,
    int SkippedFileCount,
    IReadOnlyList<ReflectionGateViolation> Violations)
{
    /// <summary>获取本次扫描是否零违规通过。</summary>
    public bool Passed => Violations.Count == 0;

    /// <summary>生成多行人类可读的扫描摘要与全部违规详情。</summary>
    /// <returns>格式化摘要文本。</returns>
    public string FormatSummary()
    {
        if (Passed)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"Reflection/AOT contract gate passed for '{RootDirectory}' ({ScannedFileCount} scanned, {SkippedFileCount} skipped).");
        }

        var sb = new StringBuilder(256);
        sb.Append(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Reflection/AOT contract gate failed for '{RootDirectory}' with {Violations.Count} violation(s) ({ScannedFileCount} scanned, {SkippedFileCount} skipped):"))
            .AppendLine();

        for (var i = 0; i < Violations.Count; i++)
        {
            sb.Append("  - ")
                .AppendLine(Violations[i].FormatLine());
        }

        return sb.ToString();
    }
}
