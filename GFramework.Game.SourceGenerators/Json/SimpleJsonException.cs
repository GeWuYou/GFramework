// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.SourceGenerators.Json;

/// <summary>
///     表示解析 JSON schema 文本时遇到的语法或结构错误。
/// </summary>
internal sealed class SimpleJsonException : Exception
{
    /// <summary>
    ///     使用描述语法错误位置与原因的消息初始化异常实例。
    /// </summary>
    /// <param name="message">面向诊断输出的错误详情。</param>
    public SimpleJsonException(string message)
        : base(message)
    {
    }

    /// <summary>
    ///     使用错误消息与内部异常初始化异常实例。
    /// </summary>
    /// <param name="message">面向诊断输出的错误详情。</param>
    /// <param name="innerException">导致解析失败的内部异常。</param>
    public SimpleJsonException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
