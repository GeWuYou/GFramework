// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace GFramework.SourceGenerators.Common.Incremental;

/// <summary>
///     表示与 <see cref="Compilation" /> 及 <see cref="SyntaxTree" /> 解耦的值相等诊断描述符，用于跨 Roslyn 增量阶段安全缓存。
/// </summary>
/// <param name="Descriptor">诊断描述符。</param>
/// <param name="Location">可选的值相等源码位置。</param>
/// <param name="MessageArgs">格式化诊断消息的参数列表。</param>
public readonly record struct DiagnosticInfo(
    DiagnosticDescriptor Descriptor,
    LocationInfo? Location,
    EquatableArray<string> MessageArgs)
{
    /// <summary>
    ///     创建值相等诊断模型。
    /// </summary>
    /// <param name="descriptor">诊断描述符。</param>
    /// <param name="location">可选的 Roslyn 源码位置。</param>
    /// <param name="messageArgs">诊断消息参数。</param>
    /// <returns>可缓存的 <see cref="DiagnosticInfo" />。</returns>
    public static DiagnosticInfo Create(
        DiagnosticDescriptor descriptor,
        Location? location,
        params string[] messageArgs)
    {
        return Create(descriptor, LocationInfo.From(location), messageArgs);
    }

    /// <summary>
    ///     使用值相等位置信息创建可缓存诊断模型。
    /// </summary>
    /// <param name="descriptor">诊断描述符。</param>
    /// <param name="location">可选的值相等位置信息。</param>
    /// <param name="messageArgs">诊断消息参数。</param>
    /// <returns>可缓存的 <see cref="DiagnosticInfo" />。</returns>
    public static DiagnosticInfo Create(
        DiagnosticDescriptor descriptor,
        LocationInfo? location,
        params string[] messageArgs)
    {
        return new DiagnosticInfo(
            descriptor,
            location,
            new EquatableArray<string>(
                messageArgs.Length == 0
                    ? []
                    : ImmutableArray.Create(messageArgs)));
    }

    /// <summary>
    ///     转换为可向 <see cref="SourceProductionContext" /> 上报的 Roslyn <see cref="Diagnostic" />。
    /// </summary>
    /// <returns>重建后的诊断对象。</returns>
    public Diagnostic ToDiagnostic()
    {
        return ToDiagnostic(compilation: null);
    }

    /// <summary>
    ///     在给定 <see cref="Compilation" /> 下重建 Roslyn <see cref="Diagnostic" />，尽可能将 C# 源码位置重新绑定到当前 <see cref="SyntaxTree" />。
    /// </summary>
    /// <param name="compilation">当前编译上下文；可为 <see langword="null" />。</param>
    /// <returns>重建后的诊断对象。</returns>
    public Diagnostic ToDiagnostic(Compilation? compilation)
    {
        var location = Location?.ToLocation(compilation) ?? Microsoft.CodeAnalysis.Location.None;
        if (MessageArgs.IsDefaultOrEmpty)
        {
            return Diagnostic.Create(Descriptor, location);
        }

        var args = new object[MessageArgs.Length];
        for (var i = 0; i < MessageArgs.Length; i++)
        {
            args[i] = MessageArgs[i];
        }

        return Diagnostic.Create(Descriptor, location, args);
    }
}
