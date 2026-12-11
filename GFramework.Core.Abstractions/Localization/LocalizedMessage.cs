// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Localization;

/// <summary>
///     表示引擎无关、可延迟解析的结构化本地化消息，由消息键与有序格式化参数组成。
/// </summary>
/// <remarks>
///     该值对象不依赖任何宿主或特定序列化库，可在纯 C# 领域层或跨语言联机协议中直接传递，
///     并由最终展示边界按客户端当前语言环境进行翻译与格式化。
/// </remarks>
public sealed record LocalizedMessage
{
    private static readonly IReadOnlyList<LocalizedMessageArg> _emptyArguments =
        Array.AsReadOnly(Array.Empty<LocalizedMessageArg>());

    /// <summary>
    ///     使用消息键与可选参数列表初始化一条不可变本地化消息。
    /// </summary>
    /// <param name="key">本地化消息键；传入 <see langword="null" /> 时规范化为空字符串。</param>
    /// <param name="arguments">可选的格式化参数列表；构造时会执行防御性拷贝以保持不可变性。</param>
    public LocalizedMessage(string key, IReadOnlyList<LocalizedMessageArg>? arguments = null)
    {
        Key = key ?? string.Empty;
        if (arguments is null || arguments.Count == 0)
        {
            Arguments = _emptyArguments;
        }
        else
        {
            var copy = new LocalizedMessageArg[arguments.Count];
            for (var i = 0; i < arguments.Count; i++)
            {
                copy[i] = arguments[i];
            }

            Arguments = Array.AsReadOnly(copy);
        }
    }

    /// <summary>
    ///     获取空本地化消息单例。
    /// </summary>
    public static LocalizedMessage Empty { get; } = new(string.Empty);

    /// <summary>
    ///     获取本地化消息键。
    /// </summary>
    public string Key
    {
        get;
    }

    /// <summary>
    ///     获取有序的只读格式化参数集合。
    /// </summary>
    public IReadOnlyList<LocalizedMessageArg> Arguments
    {
        get;
    }

    /// <summary>
    ///     获取一个值，指示该消息是否为空键且不包含任何参数。
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(Key) && Arguments.Count == 0;

    /// <summary>
    ///     使用消息键与参数数组创建一条本地化消息。
    /// </summary>
    /// <param name="key">本地化消息键。</param>
    /// <param name="arguments">有序格式化参数。</param>
    /// <returns>新的本地化消息实例。</returns>
    public static LocalizedMessage Of(string key, params LocalizedMessageArg[]? arguments)
    {
        return new LocalizedMessage(key, arguments);
    }

    /// <summary>
    ///     从可空消息键创建本地化消息；键为空时返回 <see cref="Empty" />。
    /// </summary>
    /// <param name="key">可选本地化消息键。</param>
    /// <returns>对应的本地化消息。</returns>
    public static LocalizedMessage From(string? key)
    {
        return string.IsNullOrEmpty(key) ? Empty : new LocalizedMessage(key);
    }

    /// <summary>
    ///     规范化可空本地化消息引用；为 <see langword="null" /> 时返回 <see cref="Empty" />。
    /// </summary>
    /// <param name="message">可选本地化消息。</param>
    /// <returns>非空本地化消息。</returns>
    public static LocalizedMessage From(LocalizedMessage? message)
    {
        return message ?? Empty;
    }

    /// <summary>
    ///     使用二元分隔模板键将多条本地化消息按顺序左折叠拼接为嵌套消息。
    /// </summary>
    /// <param name="separatorKey">接收两个参数（前项与后项）的分隔模板键。</param>
    /// <param name="parts">待拼接的消息序列。</param>
    /// <returns>拼接后的本地化消息；序列为空时返回 <see cref="Empty" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parts" /> 为 <see langword="null" /> 时抛出。</exception>
    public static LocalizedMessage Join(string separatorKey, IEnumerable<LocalizedMessage> parts)
    {
        if (parts is null)
        {
            throw new ArgumentNullException(nameof(parts));
        }

        var resolvedSeparator = separatorKey ?? string.Empty;
        using var enumerator = parts.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            return Empty;
        }

        var result = enumerator.Current ?? Empty;
        while (enumerator.MoveNext())
        {
            result = Of(resolvedSeparator, result, enumerator.Current ?? Empty);
        }

        return result;
    }

    /// <summary>
    ///     将字符串键隐式提升为无参本地化消息。
    /// </summary>
    /// <param name="key">可选本地化消息键。</param>
    /// <returns>对应的本地化消息。</returns>
    public static implicit operator LocalizedMessage(string? key)
    {
        return From(key);
    }

    /// <inheritdoc />
    public bool Equals(LocalizedMessage? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (!StringComparer.Ordinal.Equals(Key, other.Key) || Arguments.Count != other.Arguments.Count)
        {
            return false;
        }

        for (var i = 0; i < Arguments.Count; i++)
        {
            if (!Arguments[i].Equals(other.Arguments[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Key, StringComparer.Ordinal);
        for (var i = 0; i < Arguments.Count; i++)
        {
            hash.Add(Arguments[i]);
        }

        return hash.ToHashCode();
    }
}
