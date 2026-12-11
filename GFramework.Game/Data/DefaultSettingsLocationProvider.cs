// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Enums;

namespace GFramework.Game.Data;

/// <summary>
///     基于约定的默认设置位置提供者，消除各游戏重复手写设置分区键映射样板。
/// </summary>
/// <remarks>
///     默认规则会去除设置类型名尾部的 <c>Settings</c> 后缀（若剩余名称非空）并转换为小写 <c>snake_case</c>
///     （例如 <c>AudioSettings</c> → <c>audio</c>、<c>InputBindingsSettings</c> → <c>input_bindings</c>）。
///     调用方可通过构造函数映射表或 <see cref="Register{T}(string)" /> 显式覆盖特定类型的键名。
///     该类型线程安全并缓存解析后的 <see cref="IDataLocation" /> 实例。
/// </remarks>
public sealed class DefaultSettingsLocationProvider : IDataLocationProvider
{
    private const string SettingsSuffix = "Settings";

    private readonly StorageKinds _kinds;
    private readonly string? _namespaceName;
    private readonly ConcurrentDictionary<Type, string> _overrides = new();
    private readonly ConcurrentDictionary<Type, IDataLocation> _cache = new();

    /// <summary>
    ///     初始化默认设置位置提供者。
    /// </summary>
    /// <param name="overrides">可选的类型到显式键名覆盖映射。</param>
    /// <param name="kinds">生成位置所使用的存储类别，默认 <see cref="StorageKinds.Local" />。</param>
    /// <param name="namespaceName">可选的命名空间前缀。</param>
    /// <exception cref="ArgumentException">覆盖映射包含空键或空白键名时抛出。</exception>
    public DefaultSettingsLocationProvider(
        IReadOnlyDictionary<Type, string>? overrides = null,
        StorageKinds kinds = StorageKinds.Local,
        string? namespaceName = null)
    {
        _kinds = kinds;
        _namespaceName = namespaceName;

        if (overrides is null)
        {
            return;
        }

        foreach (var pair in overrides)
        {
            Register(pair.Key, pair.Value);
        }
    }

    /// <summary>
    ///     为指定设置类型显式注册持久化键名，覆盖默认约定。
    /// </summary>
    /// <typeparam name="T">设置数据类型。</typeparam>
    /// <param name="key">非空持久化键名。</param>
    /// <returns>当前提供者实例，支持链式调用。</returns>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅包含空白字符时抛出。</exception>
    public DefaultSettingsLocationProvider Register<T>(string key)
    {
        return Register(typeof(T), key);
    }

    /// <summary>
    ///     为指定运行时类型显式注册持久化键名，覆盖默认约定。
    /// </summary>
    /// <param name="type">设置数据类型。</param>
    /// <param name="key">非空持久化键名。</param>
    /// <returns>当前提供者实例，支持链式调用。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或仅包含空白字符时抛出。</exception>
    public DefaultSettingsLocationProvider Register(Type type, string key)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var trimmedKey = key.Trim();
        _overrides[type] = trimmedKey;
        _cache[type] = CreateLocation(trimmedKey);
        return this;
    }

    /// <inheritdoc />
    public IDataLocation GetLocation(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _cache.GetOrAdd(type, ResolveLocation);
    }

    private IDataLocation ResolveLocation(Type type)
    {
        var key = _overrides.TryGetValue(type, out var explicitKey)
            ? explicitKey
            : DeriveKey(type);
        return CreateLocation(key);
    }

    private DataLocation CreateLocation(string key)
    {
        return new DataLocation(key, _kinds, _namespaceName);
    }

    private static string DeriveKey(Type type)
    {
        var name = type.Name;
        var genericTick = name.IndexOf('`', StringComparison.Ordinal);
        if (genericTick > 0)
        {
            name = name[..genericTick];
        }

        if (name.Length > SettingsSuffix.Length &&
            name.EndsWith(SettingsSuffix, StringComparison.Ordinal))
        {
            name = name[..^SettingsSuffix.Length];
        }

        return ToSnakeCase(name);
    }

    private static string ToSnakeCase(string identifier)
    {
        var builder = new StringBuilder(identifier.Length + 4);
        for (var i = 0; i < identifier.Length; i++)
        {
            var current = identifier[i];
            if (char.IsUpper(current))
            {
                var hasPrevious = i > 0;
                var previousIsLowerOrDigit = hasPrevious && (char.IsLower(identifier[i - 1]) || char.IsDigit(identifier[i - 1]));
                var nextIsLower = i + 1 < identifier.Length && char.IsLower(identifier[i + 1]);
                if (hasPrevious && (previousIsLowerOrDigit || (char.IsUpper(identifier[i - 1]) && nextIsLower)))
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(current));
            }
            else
            {
                builder.Append(current);
            }
        }

        return builder.ToString();
    }
}
