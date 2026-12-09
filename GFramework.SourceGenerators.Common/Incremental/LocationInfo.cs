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
    /// <returns>重建后的 Roslyn 位置实例。</returns>
    public Location ToLocation()
    {
        return Location.Create(FilePath, TextSpan, LineSpan);
    }
}
