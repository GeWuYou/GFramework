// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.Internal;

/// <summary>
///     提供以两段 <see cref="Type" /> 为键的弱引用缓存。
///     适用于请求/响应或流请求/响应这类组合类型元数据的复用场景。
/// </summary>
/// <typeparam name="TValue">缓存值类型。</typeparam>
/// <remarks>
///     第一层和第二层键都使用弱键缓存，因此只要任一类型不再被外部引用，
///     对应条目都允许被 GC 清理，并在后续首次访问时重新建立。
///     线程安全：该类型支持并发访问，读写与清理由底层弱键缓存实现保证一致性。
///     失败模式：键被 GC 回收或调用 <see cref="Clear" /> 后，后续读取可能未命中并触发重建。
/// </remarks>
internal sealed class WeakTypePairCache<TValue>
    where TValue : class
{
    private readonly WeakKeyCache<Type, SecondaryCache> _entries = new();
    private readonly WeakKeyCache<Type, SecondaryCache> _reversedEntries = new();

    /// <summary>
    ///     获取指定类型对对应的缓存值；若未命中则创建并写入。
    /// </summary>
    /// <param name="primaryType">第一段类型键。</param>
    /// <param name="secondaryType">第二段类型键。</param>
    /// <param name="valueFactory">创建缓存值的工厂方法。</param>
    /// <returns>已存在或新创建的缓存值。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="primaryType" />、<paramref name="secondaryType" /> 或
    ///     <paramref name="valueFactory" /> 为 <see langword="null" />。
    /// </exception>
    /// <exception cref="InvalidOperationException"><paramref name="valueFactory" /> 返回 <see langword="null" />。</exception>
    public TValue GetOrAdd(Type primaryType, Type secondaryType, Func<Type, Type, TValue> valueFactory)
    {
        ArgumentNullException.ThrowIfNull(primaryType);
        ArgumentNullException.ThrowIfNull(secondaryType);
        ArgumentNullException.ThrowIfNull(valueFactory);

        // Route (non-collectible, collectible) pairs through _reversedEntries so the collectible type
        // is always the outer ConditionalWeakTable key. When the inner key is non-collectible,
        // SecondaryCache stores it in a Dictionary to avoid cross-level ephemeron pinning in CoreCLR.
        if (ShouldReverse(primaryType, secondaryType))
        {
            var reversedSecondary = _reversedEntries.GetOrAdd(secondaryType, static _ => new SecondaryCache());
            return reversedSecondary.GetOrAdd(
                primaryType,
                (PrimaryType: primaryType, SecondaryType: secondaryType, Factory: valueFactory),
                static (_, state) => state.Factory(state.PrimaryType, state.SecondaryType));
        }

        var secondaryEntries = _entries.GetOrAdd(primaryType, static _ => new SecondaryCache());
        return secondaryEntries.GetOrAdd(
            secondaryType,
            (PrimaryType: primaryType, SecondaryType: secondaryType, Factory: valueFactory),
            static (_, state) => state.Factory(state.PrimaryType, state.SecondaryType));
    }

    /// <summary>
    ///     尝试读取指定类型对的缓存值，而不触发新的创建逻辑。
    /// </summary>
    /// <param name="primaryType">第一段类型键。</param>
    /// <param name="secondaryType">第二段类型键。</param>
    /// <param name="value">命中时返回的缓存值。</param>
    /// <returns>若命中当前缓存则为 <see langword="true" />；否则为 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="primaryType" /> 或 <paramref name="secondaryType" /> 为 <see langword="null" />。
    /// </exception>
    public bool TryGetValue(Type primaryType, Type secondaryType, out TValue? value)
    {
        ArgumentNullException.ThrowIfNull(primaryType);
        ArgumentNullException.ThrowIfNull(secondaryType);

        if (ShouldReverse(primaryType, secondaryType))
        {
            if (_reversedEntries.TryGetValue(secondaryType, out var reversedSecondary) &&
                reversedSecondary is not null)
            {
                return reversedSecondary.TryGetValue(primaryType, out value);
            }

            value = null;
            return false;
        }

        if (_entries.TryGetValue(primaryType, out var secondaryEntries) &&
            secondaryEntries is not null)
        {
            return secondaryEntries.TryGetValue(secondaryType, out value);
        }

        value = null;
        return false;
    }

    /// <summary>
    ///     清空当前缓存实例。
    /// </summary>
    /// <remarks>
    ///     该方法主要服务于测试，避免同一进程里的静态缓存污染后续断言。
    /// </remarks>
    public void Clear()
    {
        _entries.Clear();
        _reversedEntries.Clear();
    }

    /// <summary>
    ///     返回指定类型对当前命中的缓存对象；若未命中则返回 <see langword="null" />。
    /// </summary>
    /// <param name="primaryType">第一段类型键。</param>
    /// <param name="secondaryType">第二段类型键。</param>
    /// <returns>当前缓存对象，或 <see langword="null" />。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="primaryType" /> 或 <paramref name="secondaryType" /> 为 <see langword="null" />。
    /// </exception>
    /// <remarks>
    ///     该入口仅用于测试通过反射观察缓存状态，不应用于运行时代码路径。
    /// </remarks>
    public TValue? GetValueOrDefaultForTesting(Type primaryType, Type secondaryType)
    {
        return TryGetValue(primaryType, secondaryType, out var value) ? value : null;
    }

    private static bool ShouldReverse(Type primaryType, Type secondaryType) =>
        !IsCollectibleType(primaryType) && IsCollectibleType(secondaryType);

    /// <summary>
    ///     递归判断类型及其泛型实参、元素类型是否来自可回收程序集，防止通过非可回收外层泛型类型将可回收 ALC 钉死在强引用字典中。
    /// </summary>
    private static bool IsCollectibleType(Type type)
    {
        if (type.Assembly.IsCollectible)
        {
            return true;
        }

        if (type.IsGenericType)
        {
            var arguments = type.GetGenericArguments();
            for (var i = 0; i < arguments.Length; i++)
            {
                if (IsCollectibleType(arguments[i]))
                {
                    return true;
                }
            }
        }

        if (type.HasElementType)
        {
            var elementType = type.GetElementType();
            if (elementType is not null && IsCollectibleType(elementType))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class SecondaryCache
    {
#if NET9_0_OR_GREATER
        private readonly System.Threading.Lock _gate = new();
#else
        private readonly object _gate = new();
#endif
        private Dictionary<Type, TValue>? _nonCollectible;
        private WeakKeyCache<Type, TValue>? _collectible;

        public TValue GetOrAdd<TState>(Type key, TState state, Func<Type, TState, TValue> valueFactory)
        {
            if (IsCollectibleType(key))
            {
                var weak = Volatile.Read(ref _collectible);
                if (weak is null)
                {
                    lock (_gate)
                    {
                        weak = _collectible ??= new WeakKeyCache<Type, TValue>();
                    }
                }

                return weak.GetOrAdd(key, state, valueFactory);
            }

            var map = Volatile.Read(ref _nonCollectible);
            if (map is not null && map.TryGetValue(key, out var existing))
                return existing;

            lock (_gate)
            {
                map = _nonCollectible;
                if (map is not null && map.TryGetValue(key, out existing))
                    return existing;

                var created = valueFactory(key, state) ??
                              throw new InvalidOperationException("The value factory returned null.");
                // Copy-on-write so lock-free readers always observe an immutable snapshot.
                var next = map is null
                    ? new Dictionary<Type, TValue>(capacity: 1)
                    : new Dictionary<Type, TValue>(map);
                next[key] = created;
                Volatile.Write(ref _nonCollectible, next);
                return created;
            }
        }

        public bool TryGetValue(Type key, out TValue? value)
        {
            if (IsCollectibleType(key))
            {
                var weak = Volatile.Read(ref _collectible);
                if (weak is not null)
                    return weak.TryGetValue(key, out value);

                value = null;
                return false;
            }

            var map = Volatile.Read(ref _nonCollectible);
            if (map is not null)
                return map.TryGetValue(key, out value);

            value = null;
            return false;
        }
    }
}
