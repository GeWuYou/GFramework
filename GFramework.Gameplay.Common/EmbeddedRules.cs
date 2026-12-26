// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace GFramework.Gameplay.Common;

/// <summary>读取程序集内嵌的规则资源，不持有流或全局配置。</summary>
public static class EmbeddedRules
{
    /// <summary>读取原始字节，可用于内容指纹计算。</summary>
    /// <param name="assembly">拥有内嵌资源的程序集。</param>
    /// <param name="name">含命名空间的完整逻辑资源名。</param>
    /// <returns>原始资源字节。</returns>
    /// <exception cref="ArgumentException">资源名为空白。</exception>
    /// <exception cref="InvalidDataException">资源不存在或无有效数据。</exception>
    public static byte[] ReadBytes(Assembly assembly, string name)
    {
        using var stream = Open(assembly, name);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>按调用方提供的序列化策略读取规则，返回前执行领域校验。</summary>
    /// <typeparam name="T">规则数据类型。</typeparam>
    /// <param name="assembly">拥有内嵌资源的程序集。</param>
    /// <param name="name">含命名空间的完整逻辑资源名。</param>
    /// <param name="options">可选的 JSON 反序列化配置。</param>
    /// <param name="validate">可选的应用校验，异常原样传递。</param>
    /// <returns>非空规则对象。</returns>
    /// <exception cref="ArgumentException">资源名为空白。</exception>
    /// <exception cref="InvalidDataException">资源不存在或无有效数据。</exception>
    /// <exception cref="JsonException">内容无法解析为目标类型。</exception>
    [RequiresUnreferencedCode("JSON serialization and deserialization might require types that cannot be statically analyzed. Use the overload that takes a JsonTypeInfo<T> instead.")]
    [RequiresDynamicCode("JSON serialization and deserialization might require types that cannot be statically analyzed and might need runtime code generation. Use the overload that takes a JsonTypeInfo<T> instead.")]
    public static T ReadJson<T>(Assembly assembly, string name, JsonSerializerOptions? options = null, Action<T>? validate = null)
    {
        using var stream = Open(assembly, name);
        var value = JsonSerializer.Deserialize<T>(stream, options) ??
            throw new InvalidDataException($"Empty JSON resource: {name}");
        validate?.Invoke(value);
        return value;
    }

    /// <summary>按源生成的 <see cref="JsonTypeInfo{T}" /> 读取规则，兼容 NativeAOT / 裁剪环境，返回前执行领域校验。</summary>
    /// <typeparam name="T">规则数据类型。</typeparam>
    /// <param name="assembly">拥有内嵌资源的程序集。</param>
    /// <param name="name">含命名空间的完整逻辑资源名。</param>
    /// <param name="jsonTypeInfo">System.Text.Json 源生成类型元数据。</param>
    /// <param name="validate">可选的应用校验，异常原样传递。</param>
    /// <returns>非空规则对象。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="assembly" /> 或 <paramref name="jsonTypeInfo" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentException">资源名为空白。</exception>
    /// <exception cref="InvalidDataException">资源不存在或无有效数据。</exception>
    /// <exception cref="JsonException">内容无法解析为目标类型。</exception>
    public static T ReadJson<T>(
        Assembly assembly,
        string name,
        JsonTypeInfo<T> jsonTypeInfo,
        Action<T>? validate = null)
    {
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        using var stream = Open(assembly, name);
        var value = JsonSerializer.Deserialize(stream, jsonTypeInfo) ??
            throw new InvalidDataException($"Empty JSON resource: {name}");
        validate?.Invoke(value);
        return value;
    }

    private static Stream Open(Assembly assembly, string name)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return assembly.GetManifestResourceStream(name) ??
            throw new InvalidDataException($"Missing embedded resource: {name}");
    }
}
