// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.SourceGenerators.Common.Incremental;

/// <summary>
///     表示单个增量源生成单元的纯值相等输出，仅包含生成文件名、源码文本与诊断信息。
/// </summary>
/// <param name="HintName">可选的生成文件提示名。</param>
/// <param name="SourceText">可选的生成源码文本。</param>
/// <param name="Diagnostics">需要上报的诊断集合。</param>
public readonly record struct GeneratedSourceOutput(
    string? HintName,
    string? SourceText,
    EquatableArray<DiagnosticInfo> Diagnostics)
{
    /// <summary>
    ///     创建仅包含诊断的输出项。
    /// </summary>
    /// <param name="diagnostics">诊断集合。</param>
    /// <returns>不包含生成源码的 <see cref="GeneratedSourceOutput" />。</returns>
    public static GeneratedSourceOutput FromDiagnostics(EquatableArray<DiagnosticInfo> diagnostics)
    {
        return new GeneratedSourceOutput(HintName: null, SourceText: null, diagnostics);
    }

    /// <summary>
    ///     将当前输出中的诊断与源码写入 <see cref="SourceProductionContext" />。
    /// </summary>
    /// <param name="context">Roslyn 源输出上下文。</param>
    public void Emit(SourceProductionContext context)
    {
        Emit(context, compilation: null);
    }

    /// <summary>
    ///     将当前输出中的诊断与源码写入 <see cref="SourceProductionContext" />，并在提供 <paramref name="compilation" /> 时将 C# 诊断重连到对应 <see cref="SyntaxTree" />。
    /// </summary>
    /// <param name="context">Roslyn 源输出上下文。</param>
    /// <param name="compilation">可选的当前编译上下文。</param>
    public void Emit(SourceProductionContext context, Compilation? compilation)
    {
        foreach (var diagnostic in Diagnostics)
        {
            context.ReportDiagnostic(diagnostic.ToDiagnostic(compilation));
        }

        if (!string.IsNullOrEmpty(HintName) && SourceText is not null)
        {
            context.AddSource(HintName!, Microsoft.CodeAnalysis.Text.SourceText.From(SourceText, Encoding.UTF8));
        }
    }
}
