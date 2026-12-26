// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using GFramework.Core.Abstractions.Serializer;

namespace GFramework.Game.Serializer;

/// <summary>
///     基于 <see cref="System.Text.Json" /> 的运行时 JSON 序列化器，无需任何第三方 JSON 依赖。
/// </summary>
/// <remarks>
///     该类型会直接持有并复用外部提供的 <see cref="JsonSerializerOptions" /> 实例及其转换器集合，而不会在构造时复制配置。
///     请在组合根或启动阶段完成全部配置，并在注册给其他组件后将这些配置视为只读；
///     首次执行序列化或反序列化后，<see cref="System.Text.Json" /> 会冻结该选项实例以保证并发读安全。
///     在 NativeAOT 或 IL 裁剪场景中，请向构造函数传入已配置源生成 <see cref="JsonSerializerContext" /> 的
///     <see cref="JsonSerializerOptions" />，序列化器将优先通过 <see cref="JsonTypeInfo" /> 执行零反射路径。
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
        var runtimeType = value is null ? typeof(T) : value.GetType();
        if (TryResolveTypeInfo(runtimeType, out var typeInfo))
        {
            return System.Text.Json.JsonSerializer.Serialize(value, typeInfo);
        }

        return value is null
            ? SerializeGenericReflectionFallback(value, _options)
            : SerializeRuntimeReflectionFallback(value, runtimeType, _options);
    }

    /// <inheritdoc />
    public string Serialize(object obj, Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (TryResolveTypeInfo(type, out var typeInfo))
        {
            return System.Text.Json.JsonSerializer.Serialize(obj, typeInfo);
        }

        return SerializeRuntimeReflectionFallback(obj, type, _options);
    }

    /// <inheritdoc />
    public T Deserialize<T>(string data)
    {
        return (T)DeserializeCore(
            data,
            typeof(T),
            (json, targetType, opts) => TryResolveTypeInfo(targetType, out var typeInfo)
                ? System.Text.Json.JsonSerializer.Deserialize(json, typeInfo)
                : DeserializeGenericReflectionFallback<T>(json, opts));
    }

    /// <inheritdoc />
    public object Deserialize(string data, Type type)
    {
        return DeserializeCore(
            data,
            type,
            (json, targetType, opts) => TryResolveTypeInfo(targetType, out var typeInfo)
                ? System.Text.Json.JsonSerializer.Deserialize(json, typeInfo)
                : DeserializeRuntimeReflectionFallback(json, targetType, opts));
    }

    private bool TryResolveTypeInfo(Type targetType, [NotNullWhen(true)] out JsonTypeInfo? typeInfo)
    {
        if (_options.TypeInfoResolver is null && _options.TypeInfoResolverChain.Count == 0)
        {
            typeInfo = null;
            return false;
        }

        if (!_options.IsReadOnly)
        {
            _options.MakeReadOnly();
        }

        if (_options.TryGetTypeInfo(targetType, out typeInfo))
        {
            return true;
        }

        throw new NotSupportedException(
            $"No System.Text.Json metadata was resolved for type '{targetType.FullName}'. " +
            $"Register the type in the configured {nameof(IJsonTypeInfoResolver)} or {nameof(JsonSerializerContext)}.");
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

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050:RequiresDynamicCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    private static string SerializeGenericReflectionFallback<T>(T value, JsonSerializerOptions options)
    {
        EnsureReflectionSerializationSupported(typeof(T));
        return System.Text.Json.JsonSerializer.Serialize(value, options);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050:RequiresDynamicCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    private static string SerializeRuntimeReflectionFallback(object? value, Type type, JsonSerializerOptions options)
    {
        EnsureReflectionSerializationSupported(type);
        return System.Text.Json.JsonSerializer.Serialize(value, type, options);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050:RequiresDynamicCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    private static object? DeserializeGenericReflectionFallback<T>(string json, JsonSerializerOptions options)
    {
        EnsureReflectionSerializationSupported(typeof(T));
        return System.Text.Json.JsonSerializer.Deserialize<T>(json, options);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050:RequiresDynamicCode",
        Justification = "Guarded by JsonSerializer.IsReflectionEnabledByDefault; AOT consumers configure JsonSerializerOptions.TypeInfoResolver with a JsonSerializerContext and take the JsonTypeInfo path.")]
    private static object? DeserializeRuntimeReflectionFallback(string json, Type type, JsonSerializerOptions options)
    {
        EnsureReflectionSerializationSupported(type);
        return System.Text.Json.JsonSerializer.Deserialize(json, type, options);
    }

    private static void EnsureReflectionSerializationSupported(Type targetType)
    {
        if (!System.Text.Json.JsonSerializer.IsReflectionEnabledByDefault)
        {
            throw new NotSupportedException(
                $"Reflection-based JSON serialization is disabled for type '{targetType.FullName}'. " +
                $"Configure {nameof(JsonSerializerOptions)}.{nameof(JsonSerializerOptions.TypeInfoResolver)} with a {nameof(JsonSerializerContext)}.");
        }
    }
}
