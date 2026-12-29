// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using GFramework.Core.Abstractions.Serializer;

namespace GFramework.Game.Serializer;

/// <summary>
///     基于 <see cref="System.Text.Json" /> 源生成元数据的零反射运行时 JSON 序列化器，完全兼容 NativeAOT 与 IL 裁剪。
/// </summary>
/// <remarks>
///     本类型严格禁止反射回退：构造时必须显式提供 <see cref="IJsonTypeInfoResolver" />（通常为源生成
///     <see cref="JsonSerializerContext" />）或已配置 <see cref="JsonSerializerOptions.TypeInfoResolver" /> /
///     <see cref="JsonSerializerOptions.TypeInfoResolverChain" /> 的 <see cref="JsonSerializerOptions" />。
///     首次执行序列化或反序列化时，<see cref="System.Text.Json" /> 会冻结选项实例以保证并发读安全。
/// </remarks>
public sealed class JsonSerializer : IRuntimeTypeSerializer
{
    private readonly JsonSerializerOptions _options;

    /// <summary>
    ///     使用显式 <see cref="IJsonTypeInfoResolver" />（例如源生成 <see cref="JsonSerializerContext" />）初始化零反射 JSON 序列化器。
    /// </summary>
    /// <param name="typeInfoResolver">提供目标类型 <see cref="JsonTypeInfo" /> 的元数据解析器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="typeInfoResolver" /> 为 <see langword="null" /> 时抛出。</exception>
    public JsonSerializer(IJsonTypeInfoResolver typeInfoResolver)
    {
        ArgumentNullException.ThrowIfNull(typeInfoResolver);

        var options = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            TypeInfoResolver = typeInfoResolver,
        };
        options.MakeReadOnly();
        _options = options;
    }

    /// <summary>
    ///     使用已配置显式 <see cref="IJsonTypeInfoResolver" /> 的 <see cref="JsonSerializerOptions" /> 初始化零反射 JSON 序列化器。
    /// </summary>
    /// <param name="options">
    ///     必须配置 <see cref="JsonSerializerOptions.TypeInfoResolver" /> 或非空
    ///     <see cref="JsonSerializerOptions.TypeInfoResolverChain" /> 的序列化配置实例。
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="options" /> 未配置任何类型元数据解析器时抛出。</exception>
    public JsonSerializer(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        EnsureHasTypeInfoResolver(options, nameof(options));
        _options = options;
    }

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
        var runtimeType = value is null ? typeof(T) : value.GetType();
        var typeInfo = ResolveTypeInfo(runtimeType);
        return System.Text.Json.JsonSerializer.Serialize(value, typeInfo);
    }

    /// <summary>
    ///     使用调用方显式提供的 <see cref="JsonTypeInfo{T}" /> 将指定对象序列化为 JSON 字符串。
    /// </summary>
    /// <typeparam name="T">目标对象类型。</typeparam>
    /// <param name="value">要序列化的对象实例。</param>
    /// <param name="jsonTypeInfo">源生成的类型元数据。</param>
    /// <returns>序列化后的 JSON 字符串。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="jsonTypeInfo" /> 为 <see langword="null" /> 时抛出。</exception>
    public static string Serialize<T>(T value, JsonTypeInfo<T> jsonTypeInfo)
    {
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        return System.Text.Json.JsonSerializer.Serialize(value, jsonTypeInfo);
    }

    /// <inheritdoc />
    public string Serialize(object obj, Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        var typeInfo = ResolveTypeInfo(type);
        return System.Text.Json.JsonSerializer.Serialize(obj, typeInfo);
    }

    /// <inheritdoc />
    public T Deserialize<T>(string data)
    {
        return (T)DeserializeCore(
            data,
            typeof(T),
            (json, targetType) => System.Text.Json.JsonSerializer.Deserialize(json, ResolveTypeInfo(targetType)));
    }

    /// <summary>
    ///     使用调用方显式提供的 <see cref="JsonTypeInfo{T}" /> 将 JSON 字符串反序列化为目标类型实例。
    /// </summary>
    /// <typeparam name="T">目标对象类型。</typeparam>
    /// <param name="data">待反序列化的 JSON 字符串。</param>
    /// <param name="jsonTypeInfo">源生成的类型元数据。</param>
    /// <returns>反序列化后的非空对象实例。</returns>
    /// <exception cref="ArgumentException"><paramref name="data" /> 为空或空白时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="jsonTypeInfo" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">反序列化失败或结果为 <see langword="null" /> 时抛出。</exception>
    public static T Deserialize<T>(string data, JsonTypeInfo<T> jsonTypeInfo)
    {
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        return (T)DeserializeCore(
            data,
            typeof(T),
            (json, _) => System.Text.Json.JsonSerializer.Deserialize(json, jsonTypeInfo));
    }

    /// <inheritdoc />
    public object Deserialize(string data, Type type)
    {
        return DeserializeCore(
            data,
            type,
            (json, targetType) => System.Text.Json.JsonSerializer.Deserialize(json, ResolveTypeInfo(targetType)));
    }

    /// <summary>
    ///     将对象直接序列化为 <see cref="JsonNode" />，避免经过中间 JSON 字符串编码，供统一设置文档等嵌套结构使用。
    /// </summary>
    /// <param name="value">要序列化的对象实例。</param>
    /// <param name="type">目标序列化类型。</param>
    /// <returns>对应的 <see cref="JsonNode" /> 表示。</returns>
    internal JsonNode? SerializeToNode(object? value, Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        var typeInfo = ResolveTypeInfo(type);
        return System.Text.Json.JsonSerializer.SerializeToNode(value, typeInfo);
    }

    /// <summary>
    ///     直接从 <see cref="JsonNode" /> 反序列化指定运行时类型的非空对象实例。
    /// </summary>
    /// <param name="node">源 JSON 节点。</param>
    /// <param name="type">目标对象类型。</param>
    /// <returns>反序列化后的非空对象实例。</returns>
    internal object DeserializeNode(JsonNode node, Type type)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(type);
        var typeInfo = ResolveTypeInfo(type);
        object? result;
        try
        {
            result = System.Text.Json.JsonSerializer.Deserialize(node, typeInfo);
        }
        catch (Exception ex) when (ex is not ArgumentException)
        {
            throw new InvalidOperationException(
                $"Failed to deserialize JSON node to target type '{type.FullName}'.",
                ex);
        }

        return result ?? throw new InvalidOperationException(
            $"Deserialization returned null for target type '{type.FullName}'.");
    }

    private JsonTypeInfo ResolveTypeInfo(Type targetType)
    {
        EnsureHasTypeInfoResolver(_options, nameof(_options));

        if (!_options.IsReadOnly)
        {
            _options.MakeReadOnly();
        }

        if (_options.TryGetTypeInfo(targetType, out var typeInfo))
        {
            return typeInfo;
        }

        throw new NotSupportedException(
            $"No System.Text.Json metadata was resolved for type '{targetType.FullName}'. " +
            $"Register the type in the configured {nameof(IJsonTypeInfoResolver)} or {nameof(JsonSerializerContext)}.");
    }

    private static void EnsureHasTypeInfoResolver(JsonSerializerOptions options, string paramName)
    {
        if (options.TypeInfoResolver is null && options.TypeInfoResolverChain.Count == 0)
        {
            throw new ArgumentException(
                $"Reflection-based JSON serialization is not supported. Configure {nameof(JsonSerializerOptions)}.{nameof(JsonSerializerOptions.TypeInfoResolver)} " +
                $"with a source-generated {nameof(JsonSerializerContext)} or explicit {nameof(IJsonTypeInfoResolver)}.",
                paramName);
        }
    }

    private static object DeserializeCore(
        string data,
        Type targetType,
        Func<string, Type, object?> deserialize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(data);
        ArgumentNullException.ThrowIfNull(targetType);
        ArgumentNullException.ThrowIfNull(deserialize);

        object? result;
        try
        {
            result = deserialize(data, targetType);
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
