// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Analyzers.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Analyzers.Helpers;

/// <summary>
///     Counts physical and non-blank lines consistently with <c>wc -l</c> and Python <c>splitlines()</c>.
/// </summary>
internal static class SourceLineCounter
{
    /// <summary>
    ///     Counts lines in <paramref name="text" /> using the requested <paramref name="mode" />.
    /// </summary>
    /// <param name="text">The source text to measure.</param>
    /// <param name="mode">The line-counting mode.</param>
    /// <returns>The computed line count.</returns>
    public static int CountLines(SourceText text, LineCountMode mode)
    {
        return mode == LineCountMode.NonBlank
            ? CountNonBlankLines(text, 0, text.Lines.Count - 1)
            : CountPhysicalLines(text);
    }

    /// <summary>
    ///     Counts physical lines in <paramref name="text" />, excluding the empty trailing line created by a final newline.
    /// </summary>
    /// <param name="text">The source text to measure.</param>
    /// <returns>The physical line count.</returns>
    public static int CountPhysicalLines(SourceText text)
    {
        var count = text.Lines.Count;
        if (count == 0)
        {
            return 0;
        }

        // Roslyn appends a zero-length TextLine after a trailing newline; subtract it to match splitlines() and wc -l.
        if (text.Lines[count - 1].Span.Length == 0)
        {
            count--;
        }

        return count;
    }

    /// <summary>
    ///     Counts lines covered by a syntax node's source span.
    /// </summary>
    /// <param name="node">The syntax node whose span is measured.</param>
    /// <param name="mode">The line-counting mode.</param>
    /// <param name="cancellationToken">Token used to cancel source text retrieval.</param>
    /// <returns>The line count spanned by <paramref name="node" />.</returns>
    public static int CountSpanLines(
        SyntaxNode node,
        LineCountMode mode,
        CancellationToken cancellationToken)
    {
        var lineSpan = node.GetLocation().GetLineSpan();
        var startLine = lineSpan.StartLinePosition.Line;
        var endLine = lineSpan.EndLinePosition.Line;
        if (endLine < startLine)
        {
            return 0;
        }

        if (mode == LineCountMode.Physical)
        {
            return endLine - startLine + 1;
        }

        var tree = node.SyntaxTree;
        if (!tree.TryGetText(out var text))
        {
            text = tree.GetText(cancellationToken);
        }

        return CountNonBlankLines(text, startLine, endLine);
    }

    /// <summary>
    ///     Returns a readable label for the specified <see cref="LineCountMode" />.
    /// </summary>
    /// <param name="mode">The line-counting mode.</param>
    /// <returns><c>"physical"</c> or <c>"non-blank"</c>.</returns>
    public static string GetModeDisplayName(LineCountMode mode)
    {
        return mode == LineCountMode.NonBlank ? "non-blank" : "physical";
    }

    private static int CountNonBlankLines(SourceText text, int startLine, int endLine)
    {
        if (text.Lines.Count == 0 || endLine < startLine)
        {
            return 0;
        }

        var clampedStart = startLine < 0 ? 0 : startLine;
        var clampedEnd = endLine >= text.Lines.Count ? text.Lines.Count - 1 : endLine;
        var count = 0;

        for (var i = clampedStart; i <= clampedEnd; i++)
        {
            var span = text.Lines[i].Span;
            for (var pos = span.Start; pos < span.End; pos++)
            {
                if (!char.IsWhiteSpace(text[pos]))
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }
}
