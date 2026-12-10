// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     表示可安全序列化并传递给本地化消息的格式化参数联合值。
/// </summary>
/// <param name="Text">不经二次翻译的纯文本参数。</param>
/// <param name="Integer">精确整数参数。</param>
/// <param name="Number">双精度浮点参数，用于在展示边界按区域文化格式化。</param>
/// <param name="Boolean">布尔参数。</param>
/// <param name="Message">在展示边界递归翻译的嵌套本地化消息。</param>
public readonly record struct LocalizedMessageArg(
    string? Text = null,
    long? Integer = null,
    double? Number = null,
    bool? Boolean = null,
    LocalizedMessage? Message = null)
{
    /// <summary>
    ///     创建纯文本参数。
    /// </summary>
    /// <param name="value">文本值。</param>
    /// <returns>文本参数实例。</returns>
    public static LocalizedMessageArg FromText(string? value)
    {
        return new LocalizedMessageArg(Text: value);
    }

    /// <summary>
    ///     创建整数参数。
    /// </summary>
    /// <param name="value">整数值。</param>
    /// <returns>整数参数实例。</returns>
    public static LocalizedMessageArg FromInteger(long value)
    {
        return new LocalizedMessageArg(Integer: value);
    }

    /// <summary>
    ///     创建浮点数值参数。
    /// </summary>
    /// <param name="value">浮点数值。</param>
    /// <returns>浮点参数实例。</returns>
    public static LocalizedMessageArg FromNumber(double value)
    {
        return new LocalizedMessageArg(Number: value);
    }

    /// <summary>
    ///     创建布尔参数。
    /// </summary>
    /// <param name="value">布尔值。</param>
    /// <returns>布尔参数实例。</returns>
    public static LocalizedMessageArg FromBoolean(bool value)
    {
        return new LocalizedMessageArg(Boolean: value);
    }

    /// <summary>
    ///     创建嵌套本地化消息参数。
    /// </summary>
    /// <param name="value">嵌套消息。</param>
    /// <returns>嵌套消息参数实例。</returns>
    public static LocalizedMessageArg FromMessage(LocalizedMessage? value)
    {
        return new LocalizedMessageArg(Message: value);
    }

    /// <summary>
    ///     将当前参数投影为可用于 .NET 复合格式化的展示层对象值。
    /// </summary>
    /// <param name="translate">用于递归解析嵌套 <see cref="LocalizedMessage" /> 的翻译回调。</param>
    /// <returns>可供 <see cref="string.Format(IFormatProvider?, string, object?[])" /> 使用的参数值。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="translate" /> 为 <see langword="null" /> 时抛出。</exception>
    public object? ToFormatValue(Func<LocalizedMessage, string> translate)
    {
        if (translate is null)
        {
            throw new ArgumentNullException(nameof(translate));
        }

        if (Message is not null)
        {
            return translate(Message);
        }

        if (Integer.HasValue)
        {
            return Integer.Value;
        }

        if (Number.HasValue)
        {
            return Number.Value;
        }

        if (Boolean.HasValue)
        {
            return Boolean.Value;
        }

        return Text;
    }

    /// <summary>
    ///     将纯文本隐式转换为本地化消息参数。
    /// </summary>
    /// <param name="value">文本值。</param>
    /// <returns>文本参数实例。</returns>
    public static implicit operator LocalizedMessageArg(string? value)
    {
        return FromText(value);
    }

    /// <summary>
    ///     将整数隐式转换为本地化消息参数。
    /// </summary>
    /// <param name="value">整数值。</param>
    /// <returns>整数参数实例。</returns>
    public static implicit operator LocalizedMessageArg(long value)
    {
        return FromInteger(value);
    }

    /// <summary>
    ///     将浮点数隐式转换为本地化消息参数。
    /// </summary>
    /// <param name="value">浮点值。</param>
    /// <returns>浮点参数实例。</returns>
    public static implicit operator LocalizedMessageArg(double value)
    {
        return FromNumber(value);
    }

    /// <summary>
    ///     将布尔值隐式转换为本地化消息参数。
    /// </summary>
    /// <param name="value">布尔值。</param>
    /// <returns>布尔参数实例。</returns>
    public static implicit operator LocalizedMessageArg(bool value)
    {
        return FromBoolean(value);
    }

    /// <summary>
    ///     将嵌套本地化消息隐式转换为本地化消息参数。
    /// </summary>
    /// <param name="value">嵌套消息。</param>
    /// <returns>嵌套消息参数实例。</returns>
    public static implicit operator LocalizedMessageArg(LocalizedMessage? value)
    {
        return FromMessage(value);
    }
}
