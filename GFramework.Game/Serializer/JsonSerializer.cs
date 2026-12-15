// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Core.Abstractions.Serializer;

namespace GFramework.Game.Serializer;

/// <summary>
///     基于 <see cref="System.Text.Json" /> 的运行时 JSON 序列化器，无需任何第三方 JSON 依赖。
/// </summary>
/// <remarks>
///     该类型会直接持有并复用外部提供的 <see cref="JsonSerializerOptions" /> 实例及其转换器集合，而不会在构造时复制配置。
///     请在组合根或启动阶段完成全部配置，并在注册给其他组件后将这些配置视为只读；
///     首次执行序列化或反序列化后，<see cref="System.Text.Json" /> 会冻结该选项实例以保证并发读安全。
/// </remarks>
/// <param name="options">
///     可选的 <see cref="JsonSerializerOptions" /> 配置实例；不提供时使用默认配置。
/// </param>
public sealed class JsonSerializer(JsonSerializerOptions? options = null)
    : IRuntimeTypeSerializer
{
    private readonly JsonSerializerOptions _options = options ?? new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    ///     获取当前序列化器使用的 <see cref="JsonSerializerOptions" /> 配置实例。
    /// </summary>
    public JsonSerializerOptions Options => _options;

    /// <summary>
    ///     获取当前序列化器使用的自定义转换器集合。
    /// </summary>
    public IList<JsonConverter> Converters => _options.Converters;

    /// <inheritdoc />
    public string Serialize<T>(T value)
    {
        return value is null
            ? System.Text.Json.JsonSerializer.Serialize(value, _options)
            : System.Text.Json.JsonSerializer.Serialize(value, value.GetType(), _options);
    }

    /// <inheritdoc />
    public string Serialize(object obj, Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return System.Text.Json.JsonSerializer.Serialize(obj, type, _options);
    }

    /// <inheritdoc />
    public T Deserialize<T>(string data)
    {
        return (T)DeserializeCore(
            data,
            typeof(T),
            static (json, _, opts) => System.Text.Json.JsonSerializer.Deserialize<T>(json, opts));
    }

    /// <inheritdoc />
    public object Deserialize(string data, Type type)
    {
        return DeserializeCore(
            data,
            type,
            static (json, targetType, opts) => System.Text.Json.JsonSerializer.Deserialize(json, targetType, opts));
    }

    private object DeserializeCore(
        string data,
        Type targetType,
        Func<string, Type, JsonSerializerOptions, object?> deserialize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(data);
        ArgumentNullException.ThrowIfNull(targetType);
        ArgumentNullException.ThrowIfNull(deserialize);

        object? result;
        try
        {
            result = deserialize(data, targetType, _options);
        }
        catch (Exception ex) when (ex is not ArgumentException)
        {
            throw new InvalidOperationException(
                $"Failed to deserialize JSON to target type '{targetType.FullName}'.",
                ex);
        }

        if (result is null)
        {
            throw new InvalidOperationException(
                $"Deserialization returned null for target type '{targetType.FullName}'.");
        }

        return result;
    }
}
