// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Data;

/// <summary>
///     表示调用方反序列化委托对单文件文档原始文本的解析结果。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
/// <param name="Status">解析状态，仅允许 <see cref="DocumentLoadStatus.Valid" />、<see cref="DocumentLoadStatus.IncompatibleVersion" /> 或 <see cref="DocumentLoadStatus.Corrupt" />。</param>
/// <param name="Value">当状态为 <see cref="DocumentLoadStatus.Valid" /> 时解析得到的对象。</param>
/// <param name="Message">可选的诊断或用户提示消息。</param>
/// <param name="Error">可选的原始解析异常。</param>
public sealed record DocumentParseResult<T>(
    DocumentLoadStatus Status,
    T? Value,
    string? Message = null,
    Exception? Error = null);

/// <summary>
///     提供用于构造 <see cref="DocumentParseResult{T}" /> 的静态工厂方法，支持隐式泛型类型推断。
/// </summary>
public static class DocumentParseResult
{
    /// <summary>
    ///     创建解析成功的结果。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="value">解析得到的非空业务对象。</param>
    /// <returns>状态为 <see cref="DocumentLoadStatus.Valid" /> 的解析结果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value" /> 为 <see langword="null" /> 时抛出。</exception>
    public static DocumentParseResult<T> Valid<T>(T value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        return new DocumentParseResult<T>(DocumentLoadStatus.Valid, value);
    }

    /// <summary>
    ///     创建版本不兼容的解析结果。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="message">可选的不兼容说明或本地化键。</param>
    /// <param name="error">可选的底层异常。</param>
    /// <returns>状态为 <see cref="DocumentLoadStatus.IncompatibleVersion" /> 的解析结果。</returns>
    public static DocumentParseResult<T> IncompatibleVersion<T>(string? message = null, Exception? error = null)
    {
        return new DocumentParseResult<T>(DocumentLoadStatus.IncompatibleVersion, default, message, error);
    }

    /// <summary>
    ///     创建文档内容损坏的解析结果。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="message">可选的损坏说明或本地化键。</param>
    /// <param name="error">可选的底层异常。</param>
    /// <returns>状态为 <see cref="DocumentLoadStatus.Corrupt" /> 的解析结果。</returns>
    public static DocumentParseResult<T> Corrupt<T>(string? message = null, Exception? error = null)
    {
        return new DocumentParseResult<T>(DocumentLoadStatus.Corrupt, default, message, error);
    }
}
