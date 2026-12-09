// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.SourceGenerators.Common.Incremental;

/// <summary>
///     保存与语法树引用解耦的值相等源码位置信息，避免在增量生成器缓存模型中持有 <see cref="SyntaxTree" /> 或 <see cref="Location" />。
/// </summary>
/// <param name="FilePath">源文件路径。</param>
/// <param name="TextSpan">源码字符跨度。</param>
/// <param name="LineSpan">源码行列跨度。</param>
public readonly record struct LocationInfo(
    string FilePath,
    TextSpan TextSpan,
    LinePositionSpan LineSpan)
{
    /// <summary>
    ///     从 Roslyn <see cref="Location" /> 提取值相等位置信息；若无关联语法树则返回 <see langword="null" />。
    /// </summary>
    /// <param name="location">源位置实例。</param>
    /// <returns>值相等位置信息；无有效源码位置时返回 <see langword="null" />。</returns>
    public static LocationInfo? From(Location? location)
    {
        if (location is null || location == Location.None)
        {
            return null;
        }

        if (location.SourceTree is not null)
        {
            var mappedSpan = location.GetLineSpan();
            return new LocationInfo(
                location.SourceTree.FilePath,
                location.SourceSpan,
                mappedSpan.Span);
        }

        if (location.Kind == LocationKind.ExternalFile)
        {
            var mappedSpan = location.GetLineSpan();
            return new LocationInfo(
                mappedSpan.Path,
                location.SourceSpan,
                mappedSpan.Span);
        }

        return null;
    }

    /// <summary>
    ///     将当前值相等位置重建为可供 <see cref="Diagnostic.Create(DiagnosticDescriptor, Location, object[])" /> 使用的 <see cref="Location" />。
    /// </summary>
    /// <returns>重建后的 Roslyn 外部文件位置实例。</returns>
    public Location ToLocation()
    {
        return Location.Create(FilePath, TextSpan, LineSpan);
    }

    /// <summary>
    ///     在存在匹配 C# 语法树时重建绑定到 <see cref="SyntaxTree" /> 的源码位置，以保留 <c>#pragma warning disable</c> 与 <c>#line</c> 语义；
    ///     若为附加文件或未命中语法树，则回退到外部文件位置。
    /// </summary>
    /// <param name="compilation">当前编译上下文；可为 <see langword="null" />。</param>
    /// <returns>重建后的 Roslyn 位置实例。</returns>
    public Location ToLocation(Compilation? compilation)
    {
        if (compilation is not null)
        {
            SyntaxTree? singlePathlessMatch = null;
            var pathlessMatchCount = 0;

            foreach (var tree in compilation.SyntaxTrees)
            {
                if (TextSpan.End > tree.Length)
                    continue;

                if (!string.IsNullOrEmpty(FilePath))
                {
                    if (string.Equals(tree.FilePath, FilePath, StringComparison.Ordinal))
                        return Location.Create(tree, TextSpan);
                }
                else if (string.IsNullOrEmpty(tree.FilePath))
                {
                    singlePathlessMatch = tree;
                    pathlessMatchCount++;
                }
            }

            if (pathlessMatchCount == 1 && singlePathlessMatch is not null)
            {
                return Location.Create(singlePathlessMatch, TextSpan);
            }
        }

        return ToLocation();
    }
}
